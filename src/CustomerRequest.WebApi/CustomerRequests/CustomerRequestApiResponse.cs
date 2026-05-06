namespace CustomerRequest.WebApi.CustomerRequests;

public sealed record CustomerRequestApiResponse(
    bool Success,
    string Message,
    Guid? RequestId = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);
