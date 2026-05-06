namespace CustomerRequest.WebApi.CustomerRequests;

public sealed record CreateCustomerRequestRequest(
    string? FirstName,
    string? LastName,
    string? EmailAddress,
    string? CompanyName,
    int? Section,
    string? PhoneNumber,
    string? Description);
