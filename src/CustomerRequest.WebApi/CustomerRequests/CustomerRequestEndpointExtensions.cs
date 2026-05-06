namespace CustomerRequest.WebApi.CustomerRequests;

public static class CustomerRequestEndpointExtensions
{
    public static RouteGroupBuilder MapCustomerRequestEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customer-requests");

        group.MapPost("", async (
            CreateCustomerRequestRequest request,
            ICustomerRequestService service,
            CancellationToken cancellationToken) =>
        {
            var errors = Validate(request);
            if (errors.Count > 0)
            {
                return Results.BadRequest(new CustomerRequestApiResponse(
                    Success: false,
                    Message: "Email address is required.",
                    Errors: errors));
            }

            var result = await service.CreateAsync(request, cancellationToken);
            if (!result.Success)
            {
                return Results.Json(
                    new CustomerRequestApiResponse(
                        Success: false,
                        Message: result.Message),
                    statusCode: StatusCodes.Status502BadGateway);
            }

            return Results.Created(
                $"/api/customer-requests/{result.RequestId}",
                new CustomerRequestApiResponse(
                    Success: true,
                    Message: "Customer request created successfully.",
                    RequestId: result.RequestId));
        });

        return group;
    }

    private static Dictionary<string, string[]> Validate(CreateCustomerRequestRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(request.EmailAddress))
        {
            errors["emailAddress"] = ["Email address is required."];
        }

        if (request.Section is < 1 or > 3)
        {
            errors["section"] = ["Section must be 1, 2, or 3."];
        }

        return errors;
    }
}
