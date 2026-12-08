namespace DAABLike
{
    internal interface IDatabaseProviderFactory
    {
        Database CreateDefault();
        Database Create(string name);
    }
}
