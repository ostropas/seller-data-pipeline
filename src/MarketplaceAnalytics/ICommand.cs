namespace MarketplaceAnalytics
{
    internal interface ICommand
    {
        Task Execute(CancellationToken cancellationToken);
        string GetGroup();
    }
}
