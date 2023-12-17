namespace MarketplaceAnalytics
{
    internal interface ICommand
    {
        Task Execute();
        string GetGroup() => Guid.NewGuid().ToString();
    }
}
