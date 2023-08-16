namespace MarketplaceAnalytics
{
    public class RequestWrapper : ICommand, IDisposable
    {
        private BaseRequest _request;

        public RequestWrapper(BaseRequest request)
        {
            _request = request;
        }

        public void Dispose()
        {
            _request.Dispose();
        }

        public Task Execute()
        {
            return RequestHelper.TryRunRequest(_request);
        }
    }
}
