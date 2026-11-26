namespace MagicEastern.ADOExt
{
    /// <summary>
    /// A delegate that opens and returns a new <see cref="DBConnectionWrapper" />.
    /// </summary>
    /// <returns>A new connection wrapper with an open connection.</returns>
    public delegate DBConnectionWrapper ConnectionFactory();
}
