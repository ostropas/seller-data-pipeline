using System.Net;

namespace MarketplaceAnalytics.ApiClients;

internal sealed class ApiRequestException(string message, HttpStatusCode statusCode) : HttpRequestException(message, null, statusCode);
