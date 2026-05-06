# Customer Request Demo

Customer Request Demo is a .NET 9 and Microsoft Dataverse sample that captures customer request details through a small web form, exposes an ASP.NET Core API, and includes Dynamics 365/Dataverse supporting assets.

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![C%23](https://img.shields.io/badge/C%23-application-239120)
![Dataverse](https://img.shields.io/badge/Microsoft-Dataverse-0078D4)

## Project Preview

- Live demo: _Coming soon_
- Local preview: run `dotnet run --project src/CustomerRequest.WebApi` and open `https://localhost:5001` or the URL printed by the app.
- Suggested deployment: Azure App Service or another .NET-compatible host. Dataverse credentials should be configured with environment variables or a secure secret store.

## Screenshots

> TODO: add screenshots or a short GIF of the customer request form and successful submission flow.

| Customer Request Form | Dataverse Result |
| --- | --- |
| `screenshots/form.png` | `screenshots/dataverse-result.png` |

## Features

- ASP.NET Core Web API for submitting customer request records.
- Static web form served from `wwwroot`.
- Dataverse integration using `Microsoft.PowerPlatform.Dataverse.Client`.
- Dynamics 365/Dataverse plugin project for customer request automation.
- JavaScript web resource for model-driven form behavior.
- Flow provisioner console project for Dataverse flow-related setup.

## Tech Stack

- C# and .NET 9
- ASP.NET Core
- Microsoft Dataverse Client
- Dynamics 365/Dataverse plugin tooling
- JavaScript web resources

## Getting Started

### Prerequisites

- .NET 9 SDK
- Access to a Dataverse environment
- Dataverse application registration details for client secret authentication

### Installation

```powershell
dotnet restore Stav.CustomerRequest.Demo.sln
```

### Configuration

Copy the example settings file and fill in your own Dataverse values:

```powershell
Copy-Item src/CustomerRequest.WebApi/appsettings.example.json src/CustomerRequest.WebApi/appsettings.json
```

Do not commit real client secrets. For local development, prefer user secrets or a local-only `appsettings.json`.

### Usage

```powershell
dotnet run --project src/CustomerRequest.WebApi
```

Open the local URL printed by the application and submit the customer request form.

## Folder Structure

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

## Environment Variables

The Web API reads the `Dataverse:ConnectionString` configuration key.

| Variable | Description | Required |
| --- | --- | --- |
| `Dataverse__ConnectionString` | Dataverse connection string for the Web API. | Yes |

Example:

```powershell
$env:Dataverse__ConnectionString = "AuthType=ClientSecret;Url=https://your-org.crm4.dynamics.com;ClientId=YOUR_CLIENT_ID;ClientSecret=YOUR_CLIENT_SECRET"
```

## Deployment

Deploy the Web API to Azure App Service or another .NET-compatible host. Configure `Dataverse__ConnectionString` in the hosting platform's secret or application settings, not in source control.

## Roadmap

- [ ] Add screenshots or a demo GIF.
- [ ] Add automated tests for request validation and Dataverse service behavior.
- [ ] Add deployment notes for the selected hosting platform.
- [ ] Add a license file if this repository should be shared publicly.

## Author

Created by Stav.

## License

No license file is currently included.
