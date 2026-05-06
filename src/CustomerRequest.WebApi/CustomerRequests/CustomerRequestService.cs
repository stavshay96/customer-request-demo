using Microsoft.Extensions.Options;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;

namespace CustomerRequest.WebApi.CustomerRequests;

public sealed class DataverseOptions
{
    public const string SectionName = "Dataverse";

    public string? ConnectionString { get; set; }
}

public interface ICustomerRequestService
{
    Task<CreateCustomerRequestResult> CreateAsync(
        CreateCustomerRequestRequest request,
        CancellationToken cancellationToken);
}

public sealed record CreateCustomerRequestResult(
    bool Success,
    string Message,
    Guid? RequestId = null)
{
    public static CreateCustomerRequestResult Created(Guid requestId) =>
        new(true, "Customer request created successfully.", requestId);

    public static CreateCustomerRequestResult Failed(string message) =>
        new(false, message);
}

public sealed class DataverseCustomerRequestService(
    IOptions<DataverseOptions> options,
    ILogger<DataverseCustomerRequestService> logger) : ICustomerRequestService
{
    private const string TableName = "st_request_to_customer";
    private const int OpenStatus = 1;

    private readonly DataverseOptions _options = options.Value;

    public async Task<CreateCustomerRequestResult> CreateAsync(
        CreateCustomerRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            logger.LogError("Dataverse connection string is not configured.");
            return CreateCustomerRequestResult.Failed("Dataverse connection is not configured.");
        }

        try
        {
            logger.LogInformation("Attempting to connect to Dataverse...");
            using var serviceClient = new ServiceClient(_options.ConnectionString);
            
            if (!serviceClient.IsReady)
            {
                logger.LogError(
                    "Dataverse ServiceClient is not ready. LastError: {LastError}",
                    serviceClient.LastError);

                return CreateCustomerRequestResult.Failed($"Could not connect to Dataverse: {serviceClient.LastError}");
            }

            logger.LogInformation("Connected to Dataverse successfully. Creating entity...");

            var customerName = BuildCustomerName(request);

            var entity = new Entity(TableName)
            {
                ["st_name"] = customerName,
                ["st_email_address"] = request.EmailAddress!.Trim(),
                ["st_status"] = new OptionSetValue(OpenStatus),
                ["st_creation_date"] = DateTime.UtcNow
            };

            if (!string.IsNullOrWhiteSpace(request.FirstName))
            {
                entity["st_first_name"] = request.FirstName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.LastName))
            {
                entity["st_last_name"] = request.LastName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.CompanyName))
            {
                entity["st_company_name"] = request.CompanyName.Trim();
            }

            if (request.Section is >= 1 and <= 3)
            {
                entity["st_section"] = new OptionSetValue(request.Section.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                entity["st_phone_number"] = request.PhoneNumber.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.Description))
            {
                entity["st_description"] = request.Description.Trim();
            }

            var requestId = await serviceClient.CreateAsync(entity, cancellationToken);
            logger.LogInformation("Customer request created successfully with ID: {RequestId}", requestId);
            return CreateCustomerRequestResult.Created(requestId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create customer request in Dataverse. Error: {ErrorMessage}", ex.Message);
            return CreateCustomerRequestResult.Failed($"Failed to create customer request: {ex.Message}");
        }
    }

    private static string BuildCustomerName(CreateCustomerRequestRequest request)
    {
        var fullName = string.Join(
            " ",
            new[] { request.FirstName, request.LastName }
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!.Trim()));

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName;
        }

        if (!string.IsNullOrWhiteSpace(request.CompanyName))
        {
            return request.CompanyName.Trim();
        }

        return request.EmailAddress!.Trim();
    }
}
