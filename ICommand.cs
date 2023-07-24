namespace MarketplaceAnalytics
{
    internal interface ICommand : IDisposable
    {
        Task Execute();
    }
}
