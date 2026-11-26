using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading;

namespace MagicEastern.ADOExt.IQueryable
{
    /// <summary>
    /// Translates a LINQ chain made of Where / OrderBy / OrderByDescending /
    /// ThenBy / ThenByDescending / Skip / Take into a SQL Server SELECT statement.
    /// Instances keep per-call state and are not thread-safe (use one instance per thread).
    /// </summary>
    public class SqlExpressionVisitor : ExpressionVisitor
    {
        /// <summary>Counter used to generate unique parameter names across calls.</summary>
        private static int _sequence;

        /// <summary>Value types that are always emitted as bound parameters.</summary>
        private static readonly HashSet<Type> ParameterizedTypes = new HashSet<Type>
        {
            typeof(string), typeof(char), typeof(DateTime), typeof(DateTimeOffset), typeof(byte[]),
            typeof(float), typeof(double), typeof(decimal),
            typeof(byte), typeof(sbyte), typeof(short), typeof(ushort),
            typeof(int), typeof(uint), typeof(long), typeof(ulong)
        };

        // ---- per-call state (reset in GetSqlQuery) ----
        /// <summary>Sequence number of the current call, used in generated parameter names.</summary>
        private int _seq;
        /// <summary>The parameter placeholder symbol used by the target database.</summary>
        private string _paraSymbol = "@";
        /// <summary>The bound parameters collected while translating the current query.</summary>
        private List<Parameter> _parameters;
        /// <summary>Maps a property name to its database column name.</summary>
        private Func<string, string> _getColumnName;

        /// <summary>The WHERE clause being built for the current query.</summary>
        private readonly StringBuilder _where = new StringBuilder();
        /// <summary>Scratch builder used to translate ORDER BY expressions.</summary>
        private readonly StringBuilder _scratch = new StringBuilder();
        /// <summary>
        /// ORDER BY groups. Each OrderBy starts a new group placed in front of the previous ones
        /// (LINQ semantics: the last OrderBy is the primary key); ThenBy appends to the first group.
        /// </summary>
        private readonly List<List<string>> _orderGroups = new List<List<string>>();
        /// <summary>The number of rows to skip (OFFSET), when Skip is used.</summary>
        private int? _skip;
        /// <summary>The maximum number of rows to return (FETCH NEXT), when Take is used.</summary>
        private int? _take;

        /// <summary>Nodes (by reference) that reference a lambda parameter; computed once per lambda.</summary>
        private readonly HashSet<Expression> _dependent = new HashSet<Expression>();
        /// <summary>Cache of evaluated parameter-independent expressions, per call.</summary>
        private readonly Dictionary<Expression, object> _evalCache = new Dictionary<Expression, object>();
        /// <summary>Analyzer that records which nodes depend on the lambda parameter.</summary>
        private readonly DependencyAnalyzer _analyzer;

        /// <summary>The target builder; non-null only while a lambda body is being translated.</summary>
        private StringBuilder _sb;

        /// <summary>Initializes a new instance of the <see cref="SqlExpressionVisitor" /> class.</summary>
        public SqlExpressionVisitor()
        {
            _analyzer = new DependencyAnalyzer(_dependent);
        }

        /// <summary>
        /// Translates the LINQ expression tree into a SQL statement by appending WHERE,
        /// ORDER BY, and OFFSET/FETCH clauses to the base query.
        /// </summary>
        /// <param name="node">The LINQ expression tree.</param>
        /// <param name="basequery">Base select query that has neither WHERE nor ORDER BY.</param>
        /// <param name="columnNameFunc">Maps a property name to a column name.</param>
        /// <param name="parameterSymbol">SQL Server uses "@"; Oracle uses ":".</param>
        /// <returns>The generated SQL statement, including its bound parameters.</returns>
        public Sql GetSqlQuery(Expression node, Sql basequery, Func<string, string> columnNameFunc = null, string parameterSymbol = "@")
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (basequery == null) throw new ArgumentNullException(nameof(basequery));

            _where.Clear();
            _orderGroups.Clear();
            _dependent.Clear();
            _evalCache.Clear();
            _skip = null;
            _take = null;
            _sb = null;

            _seq = Interlocked.Increment(ref _sequence);
            _paraSymbol = parameterSymbol;
            _parameters = new List<Parameter>();
            _getColumnName = columnNameFunc ?? (n => "[" + n.Replace("]", "]]") + "]");

            Visit(node);

            var sql = new StringBuilder(basequery.Text, basequery.Text.Length + _where.Length + 128);

            if (_where.Length > 0)
            {
                sql.Append(" WHERE ").Append(_where);
            }

            if (_orderGroups.Count > 0)
            {
                sql.Append(" ORDER BY ");
                bool first = true;
                foreach (List<string> group in _orderGroups)
                {
                    foreach (string item in group)
                    {
                        if (!first) sql.Append(", ");
                        sql.Append(item);
                        first = false;
                    }
                }
            }

            // FETCH is only valid after OFFSET in SQL Server.
            if (_skip.HasValue || _take.HasValue)
            {
                sql.Append(" OFFSET ")
                   .Append((_skip ?? 0).ToString(CultureInfo.InvariantCulture))
                   .Append(" ROWS");
            }

            if (_take.HasValue)
            {
                sql.Append(" FETCH NEXT ")
                   .Append(_take.Value.ToString(CultureInfo.InvariantCulture))
                   .Append(" ROWS ONLY");
            }

            return new Sql(sql.ToString(), _parameters);
        }

        #region Entry point: fold parameter-independent subtrees

        /// <summary>
        /// While translating a lambda body, any subtree that doesn't reference the lambda
        /// parameter (closure variables, DateTime.Now, local lists...) is evaluated once
        /// and emitted as a SQL value.
        /// </summary>
        public override Expression Visit(Expression node)
        {
            if (node == null)
            {
                return null;
            }

            if (_sb != null && !_dependent.Contains(node))
            {
                _sb.Append(FormatValue(Evaluate(node)));
                return node;
            }

            return base.Visit(node);
        }

        #endregion

        #region Queryable chain

        /// <summary>
        /// Translates a method call: <see cref="System.Linq.Queryable" /> operators (Where, OrderBy, ...)
        /// at the top level, or scalar methods (string functions, Contains) inside a predicate.
        /// </summary>
        /// <param name="node">The method call expression to translate.</param>
        /// <returns>The input node, unchanged (translation writes to the target builder).</returns>
        /// <exception cref="NotSupportedException">The method is not supported outside of a predicate.</exception>
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(System.Linq.Queryable))
            {
                return VisitQueryableCall(node);
            }

            if (_sb == null)
            {
                throw new NotSupportedException(
                    "Method '" + node.Method.Name + "' is not supported outside of a predicate.");
            }

            return VisitScalarMethodCall(node);
        }

        /// <summary>
        /// Translates a <see cref="System.Linq.Queryable" /> operator (Where, OrderBy, OrderByDescending,
        /// ThenBy, ThenByDescending, Skip, Take) into the corresponding SQL clause.
        /// </summary>
        /// <param name="node">The Queryable method call to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        /// <exception cref="NotSupportedException">The Queryable operator is not supported.</exception>
        private Expression VisitQueryableCall(MethodCallExpression node)
        {
            // Visit the source first so operators are recorded in call order.
            Visit(node.Arguments[0]);

            switch (node.Method.Name)
            {
                case "Where":
                    if (_where.Length > 0) _where.Append(" AND ");
                    _where.Append('(');
                    Translate(GetLambda(node.Arguments[1]), _where, true);
                    _where.Append(')');
                    break;

                case "OrderBy":
                    _orderGroups.Insert(0, new List<string> { TranslateOrder(node, " ASC") });
                    break;

                case "OrderByDescending":
                    _orderGroups.Insert(0, new List<string> { TranslateOrder(node, " DESC") });
                    break;

                case "ThenBy":
                    GetCurrentOrderGroup().Add(TranslateOrder(node, " ASC"));
                    break;

                case "ThenByDescending":
                    GetCurrentOrderGroup().Add(TranslateOrder(node, " DESC"));
                    break;

                case "Skip":
                    _skip = Convert.ToInt32(Evaluate(node.Arguments[1]), CultureInfo.InvariantCulture);
                    break;

                case "Take":
                    _take = Convert.ToInt32(Evaluate(node.Arguments[1]), CultureInfo.InvariantCulture);
                    break;

                default:
                    throw new NotSupportedException("Queryable." + node.Method.Name + " is not supported.");
            }

            return node;
        }

        /// <summary>Gets the first ORDER BY group, to which ThenBy/ThenByDescending append.</summary>
        /// <returns>The first ORDER BY group.</returns>
        /// <exception cref="InvalidOperationException">No OrderBy has been seen yet.</exception>
        private List<string> GetCurrentOrderGroup()
        {
            if (_orderGroups.Count == 0)
            {
                throw new InvalidOperationException("ThenBy must follow an OrderBy.");
            }

            return _orderGroups[0];
        }

        /// <summary>Unwraps a quoted expression and validates that it is a single-parameter lambda.</summary>
        /// <param name="argument">The expression expected to be a (possibly quoted) lambda.</param>
        /// <returns>The unwrapped lambda expression.</returns>
        /// <exception cref="NotSupportedException">The expression is not a single-parameter lambda.</exception>
        private static LambdaExpression GetLambda(Expression argument)
        {
            while (argument.NodeType == ExpressionType.Quote)
            {
                argument = ((UnaryExpression)argument).Operand;
            }

            var lambda = argument as LambdaExpression;
            if (lambda == null || lambda.Parameters.Count != 1)
            {
                throw new NotSupportedException("Only single-parameter lambdas are supported (indexed overloads are not).");
            }

            return lambda;
        }

        /// <summary>Translates the ORDER BY key of an ordering operator and appends the sort direction.</summary>
        /// <param name="node">The OrderBy/ThenBy method call to translate.</param>
        /// <param name="direction">The sort direction suffix (" ASC" or " DESC").</param>
        /// <returns>The ORDER BY item, including the direction.</returns>
        private string TranslateOrder(MethodCallExpression node, string direction)
        {
            _scratch.Clear();
            Translate(GetLambda(node.Arguments[1]), _scratch, false);
            return _scratch.Append(direction).ToString();
        }

        /// <summary>Writes the lambda body straight into <paramref name="target"/> (no intermediate builders).</summary>
        private void Translate(LambdaExpression lambda, StringBuilder target, bool asCondition)
        {
            _analyzer.Analyze(lambda.Body); // one pass instead of one walk per node
            _sb = target;
            try
            {
                if (asCondition)
                {
                    VisitCondition(lambda.Body);
                }
                else
                {
                    Visit(lambda.Body);
                }
            }
            finally
            {
                _sb = null;
            }
        }

        #endregion

        #region Predicate / value translation

        /// <summary>
        /// Translates a binary expression: logical operators (AND/OR), ISNULL, null comparisons
        /// (IS [NOT] NULL), and the remaining arithmetic/comparison operators.
        /// </summary>
        /// <param name="node">The binary expression to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        /// <exception cref="NotSupportedException">The binary operator is not supported.</exception>
        protected override Expression VisitBinary(BinaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.AndAlso:
                case ExpressionType.OrElse:
                    WriteLogical(node, node.NodeType == ExpressionType.AndAlso ? " AND " : " OR ");
                    return node;

                case ExpressionType.And:
                case ExpressionType.Or:
                    if (node.Type == typeof(bool) || node.Type == typeof(bool?))
                    {
                        WriteLogical(node, node.NodeType == ExpressionType.And ? " AND " : " OR ");
                        return node;
                    }
                    break;

                case ExpressionType.Coalesce:
                    _sb.Append("ISNULL(");
                    Visit(node.Left);
                    _sb.Append(", ");
                    Visit(node.Right);
                    _sb.Append(')');
                    return node;

                case ExpressionType.Equal:
                case ExpressionType.NotEqual:
                    // "= NULL" never matches in SQL, so comparisons with null become IS [NOT] NULL.
                    string nullTest = node.NodeType == ExpressionType.Equal ? " IS NULL" : " IS NOT NULL";
                    if (IsNullValue(node.Right))
                    {
                        _sb.Append('(');
                        Visit(node.Left);
                        _sb.Append(nullTest).Append(')');
                        return node;
                    }
                    if (IsNullValue(node.Left))
                    {
                        _sb.Append('(');
                        Visit(node.Right);
                        _sb.Append(nullTest).Append(')');
                        return node;
                    }
                    break;
            }

            string op = GetBinaryOperator(node.NodeType);

            _sb.Append('(');
            Visit(node.Left);
            _sb.Append(' ').Append(op).Append(' ');
            Visit(node.Right);
            _sb.Append(')');
            return node;
        }

        /// <summary>Gets the SQL operator for a binary expression type.</summary>
        /// <param name="type">The binary expression type.</param>
        /// <returns>The SQL operator symbol.</returns>
        /// <exception cref="NotSupportedException">The binary operator is not supported.</exception>
        private static string GetBinaryOperator(ExpressionType type)
        {
            switch (type)
            {
                case ExpressionType.Equal: return "=";
                case ExpressionType.NotEqual: return "<>";
                case ExpressionType.LessThan: return "<";
                case ExpressionType.LessThanOrEqual: return "<=";
                case ExpressionType.GreaterThan: return ">";
                case ExpressionType.GreaterThanOrEqual: return ">=";
                case ExpressionType.Add:
                case ExpressionType.AddChecked: return "+";
                case ExpressionType.Subtract:
                case ExpressionType.SubtractChecked: return "-";
                case ExpressionType.Multiply:
                case ExpressionType.MultiplyChecked: return "*";
                case ExpressionType.Divide: return "/";
                case ExpressionType.Modulo: return "%";
                case ExpressionType.And: return "&";
                case ExpressionType.Or: return "|";
                case ExpressionType.ExclusiveOr: return "^";
                default:
                    throw new NotSupportedException("Binary operator '" + type + "' is not supported.");
            }
        }

        /// <summary>Writes a logical (AND/OR) expression as a parenthesized search condition.</summary>
        /// <param name="node">The binary expression to write.</param>
        /// <param name="sqlOperator">The SQL logical operator (" AND " or " OR ").</param>
        private void WriteLogical(BinaryExpression node, string sqlOperator)
        {
            _sb.Append('(');
            VisitCondition(node.Left);
            _sb.Append(sqlOperator);
            VisitCondition(node.Right);
            _sb.Append(')');
        }

        /// <summary>
        /// Translates a unary expression: NOT, negation, and transparent conversions
        /// (e.g. int to int?, enum to int).
        /// </summary>
        /// <param name="node">The unary expression to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        /// <exception cref="NotSupportedException">The unary operator is not supported.</exception>
        protected override Expression VisitUnary(UnaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.Not:
                    if (node.Type == typeof(bool) || node.Type == typeof(bool?))
                    {
                        _sb.Append("(NOT ");
                        VisitCondition(node.Operand);
                    }
                    else
                    {
                        _sb.Append("(~");
                        Visit(node.Operand);
                    }
                    _sb.Append(')');
                    return node;

                case ExpressionType.Negate:
                case ExpressionType.NegateChecked:
                    _sb.Append("(-");
                    Visit(node.Operand);
                    _sb.Append(')');
                    return node;

                case ExpressionType.Convert:
                case ExpressionType.ConvertChecked:
                case ExpressionType.TypeAs:
                case ExpressionType.Quote:
                    // Conversions (e.g. int -> int?, enum -> int) are transparent in SQL.
                    Visit(node.Operand);
                    return node;

                default:
                    throw new NotSupportedException("Unary operator '" + node.NodeType + "' is not supported.");
            }
        }

        /// <summary>
        /// Translates a member access: nullable HasValue/Value, string Length, and direct
        /// properties of the row type (emitted as column names).
        /// </summary>
        /// <param name="node">The member expression to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        /// <exception cref="NotSupportedException">The member access is not supported.</exception>
        protected override Expression VisitMember(MemberExpression node)
        {
            Type declaringType = node.Member.DeclaringType;

            if (declaringType != null && Nullable.GetUnderlyingType(declaringType) != null)
            {
                if (node.Member.Name == "HasValue")
                {
                    _sb.Append('(');
                    Visit(node.Expression);
                    _sb.Append(" IS NOT NULL)");
                    return node;
                }

                if (node.Member.Name == "Value")
                {
                    Visit(node.Expression);
                    return node;
                }
            }

            if (declaringType == typeof(string) && node.Member.Name == "Length")
            {
                _sb.Append("LEN(");
                Visit(node.Expression);
                _sb.Append(')');
                return node;
            }

            if (StripConvert(node.Expression) is ParameterExpression)
            {
                _sb.Append(_getColumnName(node.Member.Name));
                return node;
            }

            throw new NotSupportedException(
                "Member access '" + node + "' is not supported (only direct properties of the row type).");
        }

        /// <summary>Translates a conditional (ternary) expression into a CASE WHEN ... END expression.</summary>
        /// <param name="node">The conditional expression to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        protected override Expression VisitConditional(ConditionalExpression node)
        {
            _sb.Append("(CASE WHEN ");
            VisitCondition(node.Test);
            _sb.Append(" THEN ");
            Visit(node.IfTrue);
            _sb.Append(" ELSE ");
            Visit(node.IfFalse);
            _sb.Append(" END)");
            return node;
        }

        /// <summary>
        /// Translates a scalar method call inside a predicate: LIKE methods (Contains, StartsWith,
        /// EndsWith), IN (Contains on a collection), and string functions (ToUpper, ToLower, Trim).
        /// </summary>
        /// <param name="node">The method call expression to translate.</param>
        /// <returns>The input node, unchanged.</returns>
        /// <exception cref="NotSupportedException">The method is not supported.</exception>
        private Expression VisitScalarMethodCall(MethodCallExpression node)
        {
            MethodInfo method = node.Method;

            if (IsLikeMethod(method))
            {
                WriteLike(node);
                return node;
            }

            if (IsInMethod(method))
            {
                WriteIn(node);
                return node;
            }

            if (method.DeclaringType == typeof(string) && node.Object != null)
            {
                switch (method.Name)
                {
                    case "ToUpper":
                    case "ToUpperInvariant":
                        return WriteFunction("UPPER(", node.Object, ")", node);
                    case "ToLower":
                    case "ToLowerInvariant":
                        return WriteFunction("LOWER(", node.Object, ")", node);
                    case "Trim":
                        if (method.GetParameters().Length == 0)
                        {
                            return WriteFunction("LTRIM(RTRIM(", node.Object, "))", node);
                        }
                        break;
                }
            }

            throw new NotSupportedException("Method '" + method.Name + "' is not supported.");
        }

        /// <summary>Writes a SQL function call wrapping the translated operand.</summary>
        /// <param name="prefix">The function name and opening parenthesis (e.g. "UPPER(").</param>
        /// <param name="operand">The expression to translate inside the function.</param>
        /// <param name="suffix">The closing parenthesis (e.g. ")").</param>
        /// <param name="node">The input node, returned unchanged.</param>
        /// <returns>The input node, unchanged.</returns>
        private Expression WriteFunction(string prefix, Expression operand, string suffix, Expression node)
        {
            _sb.Append(prefix);
            Visit(operand);
            _sb.Append(suffix);
            return node;
        }

        /// <summary>
        /// Translates a string LIKE method (Contains, StartsWith, EndsWith) into a LIKE predicate,
        /// escaping wildcards in constant patterns.
        /// </summary>
        /// <param name="node">The method call expression to translate.</param>
        /// <exception cref="NotSupportedException">The pattern is null.</exception>
        private void WriteLike(MethodCallExpression node)
        {
            string name = node.Method.Name;
            string prefix = name == "StartsWith" ? string.Empty : "%";
            string suffix = name == "EndsWith" ? string.Empty : "%";
            Expression argument = node.Arguments[0];

            _sb.Append('(');
            Visit(node.Object);
            _sb.Append(" LIKE ");

            if (!_dependent.Contains(argument))
            {
                var value = Evaluate(argument) as string;
                if (value == null)
                {
                    throw new NotSupportedException("A null pattern is not supported in " + name + ".");
                }

                _sb.Append(FormatValue(prefix + EscapeLike(value) + suffix));
            }
            else
            {
                // Column-to-column pattern: concatenate the wildcards (no escaping possible).
                if (prefix.Length > 0) _sb.Append('\'').Append(prefix).Append("' + ");
                Visit(argument);
                if (suffix.Length > 0) _sb.Append(" + '").Append(suffix).Append('\'');
            }

            _sb.Append(')');
        }

        /// <summary>
        /// Translates a Contains call on a collection into an IN predicate with the
        /// collection values inlined.
        /// </summary>
        /// <param name="node">The method call expression to translate.</param>
        /// <exception cref="NotSupportedException">The collection is a row member or null.</exception>
        private void WriteIn(MethodCallExpression node)
        {
            // Either list.Contains(item) (instance) or Enumerable.Contains(list, item) (static).
            Expression collection = node.Object ?? node.Arguments[0];
            Expression item = node.Object != null ? node.Arguments[0] : node.Arguments[1];

            if (_dependent.Contains(collection))
            {
                throw new NotSupportedException("Contains on a row member is not supported.");
            }

            var values = Evaluate(collection) as IEnumerable;
            if (values == null)
            {
                throw new NotSupportedException("Contains requires a non-null collection.");
            }

            IEnumerator enumerator = values.GetEnumerator();
            try
            {
                if (!enumerator.MoveNext())
                {
                    _sb.Append("(1 = 0)");
                    return;
                }

                _sb.Append('(');
                Visit(item);
                _sb.Append(" IN (");

                do
                {
                    _sb.Append(FormatValue(enumerator.Current));
                    if (!enumerator.MoveNext()) break;
                    _sb.Append(", ");
                }
                while (true);

                _sb.Append("))");
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }

        /// <summary>
        /// Writes an expression in a boolean (search-condition) position. SQL Server has no
        /// boolean value type, so a bare bool column or value needs "= 1".
        /// </summary>
        private void VisitCondition(Expression node)
        {
            Visit(node);
            if (!IsPredicate(node))
            {
                _sb.Append(" = 1");
            }
        }

        /// <summary>Determines whether an expression already produces a SQL search condition.</summary>
        /// <param name="node">The expression to check.</param>
        /// <returns><c>true</c> when the expression is a search condition; otherwise <c>false</c> (a value that needs "= 1").</returns>
        private bool IsPredicate(Expression node)
        {
            if (!_dependent.Contains(node))
            {
                return false; // evaluated to a 1/0 value
            }

            switch (node.NodeType)
            {
                case ExpressionType.Equal:
                case ExpressionType.NotEqual:
                case ExpressionType.LessThan:
                case ExpressionType.LessThanOrEqual:
                case ExpressionType.GreaterThan:
                case ExpressionType.GreaterThanOrEqual:
                case ExpressionType.AndAlso:
                case ExpressionType.OrElse:
                    return true;

                case ExpressionType.And:
                case ExpressionType.Or:
                case ExpressionType.Not:
                    return node.Type == typeof(bool) || node.Type == typeof(bool?);

                case ExpressionType.Call:
                    MethodInfo method = ((MethodCallExpression)node).Method;
                    return IsLikeMethod(method) || IsInMethod(method);

                case ExpressionType.MemberAccess:
                    var member = (MemberExpression)node;
                    return member.Member.Name == "HasValue"
                           && member.Member.DeclaringType != null
                           && Nullable.GetUnderlyingType(member.Member.DeclaringType) != null;

                default:
                    return false;
            }
        }

        #endregion

        #region Unsupported node types (fail loudly instead of emitting broken SQL)

        /// <summary>Throws <see cref="NotSupportedException" />; object construction is not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitNew(NewExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; array construction is not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitNewArray(NewArrayExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; delegate invocation is not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitInvocation(InvocationExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; object initializers are not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitMemberInit(MemberInitExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; collection initializers are not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitListInit(ListInitExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; type tests are not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitTypeBinary(TypeBinaryExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; index access is not supported in predicates.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitIndex(IndexExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; a bare lambda parameter is not a value.</summary>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitParameter(ParameterExpression node) { throw Unsupported(node); }
        /// <summary>Throws <see cref="NotSupportedException" />; nested lambdas are not supported in predicates.</summary>
        /// <typeparam name="T">The lambda type.</typeparam>
        /// <param name="node">The unsupported expression.</param>
        protected override Expression VisitLambda<T>(Expression<T> node) { throw Unsupported(node); }

        /// <summary>Creates a <see cref="NotSupportedException" /> describing the unsupported expression.</summary>
        /// <param name="node">The unsupported expression.</param>
        /// <returns>The exception to throw.</returns>
        private static NotSupportedException Unsupported(Expression node)
        {
            return new NotSupportedException(
                "Expression '" + node + "' (" + node.NodeType + ") is not supported.");
        }

        #endregion

        #region Helpers

        /// <summary>Determines whether a method is a string LIKE method (Contains, StartsWith, EndsWith).</summary>
        /// <param name="method">The method to check.</param>
        /// <returns><c>true</c> when the method is a single-string-parameter string method; otherwise <c>false</c>.</returns>
        private static bool IsLikeMethod(MethodInfo method)
        {
            if (method.DeclaringType != typeof(string)) return false;

            string name = method.Name;
            if (name != "Contains" && name != "StartsWith" && name != "EndsWith") return false;

            ParameterInfo[] parameters = method.GetParameters();
            return parameters.Length == 1 && parameters[0].ParameterType == typeof(string);
        }

        /// <summary>Determines whether a method is a collection Contains (translated to IN).</summary>
        /// <param name="method">The method to check.</param>
        /// <returns><c>true</c> when the method is a non-string Contains; otherwise <c>false</c>.</returns>
        private static bool IsInMethod(MethodInfo method)
        {
            return method.Name == "Contains" && method.DeclaringType != typeof(string);
        }

        /// <summary>Strips Convert/ConvertChecked wrappers to reach the underlying expression.</summary>
        /// <param name="node">The expression to unwrap.</param>
        /// <returns>The innermost expression, or <c>null</c> when the input is <c>null</c>.</returns>
        private static Expression StripConvert(Expression node)
        {
            while (node != null
                   && (node.NodeType == ExpressionType.Convert || node.NodeType == ExpressionType.ConvertChecked))
            {
                node = ((UnaryExpression)node).Operand;
            }

            return node;
        }

        /// <summary>Determines whether an expression evaluates to null.</summary>
        /// <param name="node">The expression to check.</param>
        /// <returns><c>true</c> when the expression is a null constant or evaluates to null; otherwise <c>false</c>.</returns>
        private bool IsNullValue(Expression node)
        {
            node = StripConvert(node);

            var constant = node as ConstantExpression;
            if (constant != null)
            {
                return constant.Value == null;
            }

            return !_dependent.Contains(node) && Evaluate(node) == null;
        }

        /// <summary>Evaluates a parameter-independent expression; results are cached per call.</summary>
        private object Evaluate(Expression node)
        {
            object value;
            if (_evalCache.TryGetValue(node, out value))
            {
                return value;
            }

            if (!TryEvaluateFast(node, out value))
            {
                // Slow path: compiling a delegate costs far more than the reflection above.
                value = Expression.Lambda<Func<object>>(Expression.Convert(node, typeof(object))).Compile()();
            }

            _evalCache[node] = value;
            return value;
        }

        /// <summary>Handles constants, closure fields and trivial conversions without compiling.</summary>
        private static bool TryEvaluateFast(Expression node, out object value)
        {
            value = null;

            switch (node.NodeType)
            {
                case ExpressionType.Constant:
                    value = ((ConstantExpression)node).Value;
                    return true;

                case ExpressionType.MemberAccess:
                    var member = (MemberExpression)node;
                    var field = member.Member as FieldInfo;
                    if (field == null)
                    {
                        return false;
                    }

                    if (field.IsStatic)
                    {
                        value = field.GetValue(null);
                        return true;
                    }

                    object target;
                    if (member.Expression == null || !TryEvaluateFast(member.Expression, out target) || target == null)
                    {
                        return false; // let the compiled path raise the proper NullReferenceException
                    }

                    value = field.GetValue(target);
                    return true;

                case ExpressionType.Convert:
                case ExpressionType.ConvertChecked:
                    var unary = (UnaryExpression)node;
                    object operand;
                    if (unary.Method != null || !TryEvaluateFast(unary.Operand, out operand))
                    {
                        return false;
                    }

                    // Only conversions that leave the boxed value unchanged (e.g. int -> int?).
                    Type target2 = Nullable.GetUnderlyingType(unary.Type) ?? unary.Type;
                    if (operand == null || target2 == typeof(object) || target2 == operand.GetType())
                    {
                        value = operand;
                        return true;
                    }

                    return false;

                default:
                    return false;
            }
        }

        /// <summary>Escapes LIKE wildcards ([, %, _) using SQL Server bracket escaping.</summary>
        /// <param name="value">The pattern to escape.</param>
        /// <returns>The escaped pattern.</returns>
        private static string EscapeLike(string value)
        {
            if (value.IndexOfAny(new[] { '[', '%', '_' }) < 0)
            {
                return value;
            }

            // Bracket-escape LIKE wildcards; '[' must be replaced first.
            return value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        /// <summary>Adds a bound parameter and returns its placeholder in the SQL text.</summary>
        /// <param name="value">The value to bind.</param>
        /// <returns>The parameter placeholder (symbol plus name).</returns>
        private string AddParameter(object value)
        {
            string name = "para_" + _seq.ToString(CultureInfo.InvariantCulture)
                          + "_" + _parameters.Count.ToString(CultureInfo.InvariantCulture);
            _parameters.Add(new Parameter(name, value));
            return _paraSymbol + name;
        }

        /// <summary>Returns SQL text for a value: NULL / 1 / 0 / GUID inline, everything else as a bound parameter.</summary>
        private string FormatValue(object value)
        {
            if (value == null)
            {
                return "NULL";
            }

            Type type = value.GetType();

            if (type == typeof(bool))
            {
                return (bool)value ? "1" : "0";
            }

            if (type == typeof(Guid))
            {
                return "'" + ((Guid)value).ToString("D") + "'";
            }

            if (type.IsEnum)
            {
                return FormatValue(Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture));
            }

            if (ParameterizedTypes.Contains(type))
            {
                return AddParameter(value);
            }

            throw new NotSupportedException("Constant of type '" + type.FullName + "' is not supported.");
        }

        /// <summary>
        /// Single bottom-up pass that records every node containing a lambda parameter.
        /// Replaces the per-node ParameterFinder walk (which made translation O(n²)).
        /// </summary>
        private sealed class DependencyAnalyzer : ExpressionVisitor
        {
            /// <summary>The set that receives the nodes depending on the lambda parameter.</summary>
            private readonly HashSet<Expression> _result;
            /// <summary>Whether a lambda parameter was found in the current subtree.</summary>
            private bool _found;

            /// <summary>Initializes a new instance of the <see cref="DependencyAnalyzer" /> class.</summary>
            /// <param name="result">The set that will receive the dependent nodes.</param>
            public DependencyAnalyzer(HashSet<Expression> result)
            {
                _result = result;
            }

            /// <summary>Analyzes the expression tree and records every node that depends on the lambda parameter.</summary>
            /// <param name="body">The lambda body to analyze.</param>
            public void Analyze(Expression body)
            {
                _found = false;
                Visit(body);
            }

            /// <summary>Visits a node and records it when its subtree contains a lambda parameter.</summary>
            /// <param name="node">The node to visit.</param>
            /// <returns>The input node, unchanged.</returns>
            public override Expression Visit(Expression node)
            {
                if (node == null)
                {
                    return null;
                }

                bool outer = _found;
                _found = false;

                base.Visit(node);

                if (_found)
                {
                    _result.Add(node);
                }

                _found |= outer;
                return node;
            }

            /// <summary>Marks that a lambda parameter was found.</summary>
            /// <param name="node">The parameter expression.</param>
            /// <returns>The input node, unchanged.</returns>
            protected override Expression VisitParameter(ParameterExpression node)
            {
                _found = true;
                return node;
            }
        }

        #endregion
    }
}