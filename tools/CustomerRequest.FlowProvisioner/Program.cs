using Microsoft.Crm.Sdk.Messages;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

const string flowName = "CustomerRequest - Notify Owner on Status Change";
const string solutionUniqueName = "StavTest";
const int cloudFlowComponentType = 29;
const string serviceTeamEmail = "admin@stavsdevoutlook.onmicrosoft.com";

var connectionString =
    args.FirstOrDefault()
    ?? Environment.GetEnvironmentVariable("DATAVERSE_CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Missing Dataverse connection string. Pass it as arg[0] or DATAVERSE_CONNECTION_STRING.");
    return 2;
}

using var service = new ServiceClient(connectionString);
if (!service.IsReady)
{
    Console.Error.WriteLine($"Dataverse connection failed: {service.LastError}");
    return 3;
}

var workflowId = UpsertFlow(service);
AddFlowToSolution(service, workflowId);

Console.WriteLine($"FLOW_ID={workflowId}");
Console.WriteLine("STATE=Draft/Off");
Console.WriteLine("NOTE=The flow now uses only the Dataverse connector. Turn it on after verifying the Dataverse mailbox can send email.");
return 0;

static Guid UpsertFlow(ServiceClient service)
{
    var query = new QueryExpression("workflow")
    {
        ColumnSet = new ColumnSet("workflowid", "name", "category", "statecode")
    };
    query.Criteria.AddCondition("category", ConditionOperator.Equal, 5);
    query.Criteria.AddCondition("name", ConditionOperator.Equal, flowName);

    var existing = service.RetrieveMultiple(query);
    var clientData = BuildClientData(serviceTeamEmail);

    if (existing.Entities.Count > 0)
    {
        var workflowId = existing.Entities[0].Id;
        var update = new Entity("workflow", workflowId)
        {
            ["description"] = "Creates and sends a Dataverse email activity from the record owner to the service team when st_status changes on a CustomerRequest row.",
            ["primaryentity"] = "none",
            ["clientdata"] = clientData
        };

        service.Update(update);
        Console.WriteLine($"UPDATED={workflowId}");
        return workflowId;
    }

    var workflow = new Entity("workflow")
    {
        ["category"] = new OptionSetValue(5),
        ["name"] = flowName,
        ["type"] = new OptionSetValue(1),
        ["description"] = "Creates and sends a Dataverse email activity from the record owner to the service team when st_status changes on a CustomerRequest row.",
        ["primaryentity"] = "none",
        ["clientdata"] = clientData
    };

    var createdId = service.Create(workflow);
    Console.WriteLine($"CREATED={createdId}");
    return createdId;
}

static void AddFlowToSolution(ServiceClient service, Guid workflowId)
{
    try
    {
        var request = new AddSolutionComponentRequest
        {
            ComponentId = workflowId,
            ComponentType = cloudFlowComponentType,
            SolutionUniqueName = solutionUniqueName,
            AddRequiredComponents = false
        };

        service.Execute(request);
        Console.WriteLine($"ADDED_TO_SOLUTION={solutionUniqueName}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"ADD_TO_SOLUTION_SKIPPED={ex.Message}");
    }
}

static string BuildClientData(string serviceTeamEmail)
{
    var triggerMetadataId = Guid.NewGuid();

    return $$"""
    {
      "properties": {
        "connectionReferences": {
          "shared_commondataserviceforapps": {
            "runtimeSource": "embedded",
            "connection": {
              "connectionReferenceLogicalName": "msdyn_Dataverse"
            },
            "api": {
              "name": "shared_commondataserviceforapps"
            }
          }
        },
        "definition": {
          "$schema": "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#",
          "contentVersion": "1.0.0.0",
          "parameters": {
            "$connections": {
              "defaultValue": {},
              "type": "Object"
            },
            "$authentication": {
              "defaultValue": {},
              "type": "SecureObject"
            }
          },
          "triggers": {
            "When_status_is_updated": {
              "type": "OpenApiConnectionWebhook",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "SubscribeWebhookTrigger"
                },
                "parameters": {
                  "subscriptionRequest/message": 3,
                  "subscriptionRequest/entityname": "st_request_to_customer",
                  "subscriptionRequest/scope": 4,
                  "subscriptionRequest/filteringattributes": "st_status",
                  "subscriptionRequest/name": "{{triggerMetadataId}}"
                },
                "authentication": "@parameters('$authentication')"
              },
              "metadata": {
                "operationMetadataId": "{{triggerMetadataId}}"
              }
            }
          },
          "actions": {
            "Get_owner": {
              "runAfter": {},
              "type": "OpenApiConnection",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "GetItem"
                },
                "parameters": {
                  "entityName": "systemusers",
                  "recordId": "@triggerOutputs()?['body/_ownerid_value']"
                },
                "authentication": "@parameters('$authentication')"
              }
            },
            "Compose_status_label": {
              "runAfter": {
                "Get_owner": [
                  "Succeeded"
                ]
              },
              "type": "Compose",
              "inputs": "@coalesce(triggerOutputs()?['body/st_status@OData.Community.Display.V1.FormattedValue'], if(equals(triggerOutputs()?['body/st_status'], 2), 'סגור', if(equals(triggerOutputs()?['body/st_status'], 1), 'פתוח', 'לא ידוע')))"
            },
            "Compose_subject": {
              "runAfter": {
                "Compose_status_label": [
                  "Succeeded"
                ]
              },
              "type": "Compose",
              "inputs": "@concat('סטטוס פניה ללקוח השתנה ל-', outputs('Compose_status_label'))"
            },
            "Compose_body": {
              "runAfter": {
                "Compose_subject": [
                  "Succeeded"
                ]
              },
              "type": "Compose",
              "inputs": "<p>שלום,</p><p>סטטוס פניה ללקוח השתנה ל-<strong>@{outputs('Compose_status_label')}</strong>.</p><p>המייל נשלח מתוך Dataverse בעקבות שינוי בשדה הסטטוס ברשומת CustomerRequest.</p><ul><li><strong>שם לקוח:</strong> @{coalesce(triggerOutputs()?['body/st_name'], '')}</li><li><strong>דואר אלקטרוני:</strong> @{coalesce(triggerOutputs()?['body/st_email_address'], '')}</li><li><strong>טלפון:</strong> @{coalesce(triggerOutputs()?['body/st_phone_number'], '')}</li><li><strong>פרטי הפניה:</strong> @{coalesce(triggerOutputs()?['body/st_description'], '')}</li><li><strong>בעל הרשומה:</strong> @{coalesce(outputs('Get_owner')?['body/fullname'], '')} (@{coalesce(outputs('Get_owner')?['body/internalemailaddress'], '')})</li></ul>"
            },
            "Create_dataverse_email": {
              "runAfter": {
                "Compose_body": [
                  "Succeeded"
                ]
              },
              "type": "OpenApiConnection",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "CreateRecord"
                },
                "parameters": {
                  "entityName": "emails",
                  "item": {
                    "subject": "@outputs('Compose_subject')",
                    "description": "@outputs('Compose_body')",
                    "directioncode": true
                  }
                },
                "authentication": "@parameters('$authentication')"
              }
            },
            "Create_email_sender_party": {
              "runAfter": {
                "Create_dataverse_email": [
                  "Succeeded"
                ]
              },
              "type": "OpenApiConnection",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "CreateRecord"
                },
                "parameters": {
                  "entityName": "activityparties",
                  "item": {
                    "activityid_email@odata.bind": "@concat('/emails(', outputs('Create_dataverse_email')?['body/activityid'], ')')",
                    "partyid_systemuser@odata.bind": "@concat('/systemusers(', triggerOutputs()?['body/_ownerid_value'], ')')",
                    "addressused": "@outputs('Get_owner')?['body/internalemailaddress']",
                    "participationtypemask": 1
                  }
                },
                "authentication": "@parameters('$authentication')"
              }
            },
            "Create_email_recipient_party": {
              "runAfter": {
                "Create_dataverse_email": [
                  "Succeeded"
                ]
              },
              "type": "OpenApiConnection",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "CreateRecord"
                },
                "parameters": {
                  "entityName": "activityparties",
                  "item": {
                    "activityid_email@odata.bind": "@concat('/emails(', outputs('Create_dataverse_email')?['body/activityid'], ')')",
                    "addressused": "{{serviceTeamEmail}}",
                    "participationtypemask": 2
                  }
                },
                "authentication": "@parameters('$authentication')"
              }
            },
            "Send_dataverse_email": {
              "runAfter": {
                "Create_email_sender_party": [
                  "Succeeded"
                ],
                "Create_email_recipient_party": [
                  "Succeeded"
                ]
              },
              "type": "OpenApiConnection",
              "inputs": {
                "host": {
                  "apiId": "/providers/Microsoft.PowerApps/apis/shared_commondataserviceforapps",
                  "connectionName": "shared_commondataserviceforapps",
                  "operationId": "PerformBoundAction"
                },
                "parameters": {
                  "entityName": "emails",
                  "actionName": "SendEmail",
                  "recordId": "@outputs('Create_dataverse_email')?['body/activityid']",
                  "item": {
                    "IssueSend": true,
                    "TrackingToken": ""
                  }
                },
                "authentication": "@parameters('$authentication')"
              }
            }
          },
          "outputs": {}
        }
      },
      "schemaVersion": "1.0.0.0"
    }
    """;
}
