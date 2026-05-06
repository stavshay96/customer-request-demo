# Customer Request Dataverse Demo

Customer Request Dataverse Demo is a .NET solution that demonstrates how to collect customer request data from a web form and create matching records in Microsoft Dataverse.

The solution includes an ASP.NET Core Web API, a simple browser-based request form, a Dataverse plugin project, and supporting Dynamics web resource code.

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![C%23](https://img.shields.io/badge/C%23-application-239120)
![Dataverse](https://img.shields.io/badge/Microsoft-Dataverse-0078D4)

## Overview

The Web API exposes a customer request endpoint and serves a static form from `wwwroot`. Submitted requests are validated, converted into Dataverse entity records, and written to the configured Dataverse environment.

The repository also contains a Dynamics plugin project and a JavaScript web resource that can be used as part of a broader model-driven app implementation.

## Features

- Customer request submission through a lightweight web form.
- ASP.NET Core endpoint for creating customer request records.
- Server-side validation for required email and allowed section values.
- Dataverse integration through `Microsoft.PowerPlatform.Dataverse.Client`.
- Dataverse plugin project for server-side Dynamics customizations.
- JavaScript web resource for model-driven form behavior.
- Console-based tooling project for Dataverse flow provisioning support.

## Tech Stack

- C# / .NET 9
- ASP.NET Core
- Microsoft Dataverse
- Dynamics 365 / Power Platform plugin tooling
- JavaScript

## Repository Structure

```text
.
|-- src/
|   |-- CustomerRequest.Plugin/
|   `-- CustomerRequest.WebApi/
|-- tools/
|   `-- CustomerRequest.FlowProvisioner/
|-- webresources/
|   `-- CustomerRequestForm.js
|-- Stav.CustomerRequest.Demo.sln
`-- README.md
```

## Getting Started

### Prerequisites

- .NET 9 SDK
- Access to a Microsoft Dataverse environment
- Dataverse application registration configured for client secret authentication

### Restore

```powershell
dotnet restore Stav.CustomerRequest.Demo.sln
```

### Configure Dataverse

Create a local `appsettings.json` file from the included example:

```powershell
Copy-Item src/CustomerRequest.WebApi/appsettings.example.json src/CustomerRequest.WebApi/appsettings.json
```

Update the copied file with your Dataverse URL, client ID, and client secret.

The project also supports standard ASP.NET Core configuration binding, so the connection string can be supplied through an environment variable:

```powershell
$env:Dataverse__ConnectionString = "AuthType=ClientSecret;Url=https://your-org.crm4.dynamics.com;ClientId=YOUR_CLIENT_ID;ClientSecret=YOUR_CLIENT_SECRET"
```

Real secrets should stay outside source control.

### Run

```powershell
dotnet run --project src/CustomerRequest.WebApi
```

Open the local URL printed by the application and submit the customer request form.

## API

### Create Customer Request

```http
POST /api/customer-requests
Content-Type: application/json
```

Example payload:

```json
{
  "firstName": "Dana",
  "lastName": "Levi",
  "emailAddress": "dana@example.com",
  "companyName": "Contoso",
  "section": 1,
  "phoneNumber": "050-1234567",
  "description": "Interested in more information."
}
```

Successful requests return `201 Created` with the created Dataverse record ID.

## Security Notes

The repository includes `appsettings.example.json` for documentation only. Local `appsettings.json` files are ignored by Git so Dataverse credentials are not committed.

For hosted environments, configure `Dataverse__ConnectionString` through the platform's secret or application settings mechanism.

## Author

Stav Shay

## License

No license has been selected for this project.
