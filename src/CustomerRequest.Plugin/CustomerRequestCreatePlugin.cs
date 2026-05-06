using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace CustomerRequest.Plugin
{
    /// <summary>
    /// Links a newly created customer request to an existing or newly created contact by email address.
    /// </summary>
    public class CustomerRequestCreatePlugin : PluginBase
    {
        private const string RequestEntityName = "st_request_to_customer";
        private const string ContactEntityName = "contact";
        private const string RequestEmailField = "st_email_address";
        private const string RequestFirstNameField = "st_first_name";
        private const string RequestLastNameField = "st_last_name";
        private const string RequestCustomerField = "st_customerid";
        private const string ContactEmailField = "emailaddress1";
        private const string ContactFirstNameField = "firstname";
        private const string ContactLastNameField = "lastname";

        public CustomerRequestCreatePlugin(string unsecureConfiguration, string secureConfiguration)
            : base(typeof(CustomerRequestCreatePlugin))
        {
        }

        protected override void ExecuteDataversePlugin(ILocalPluginContext localPluginContext)
        {
            if (localPluginContext == null)
            {
                throw new ArgumentNullException(nameof(localPluginContext));
            }

            var context = localPluginContext.PluginExecutionContext;
            localPluginContext.Trace(
                $"Context: Message='{context.MessageName}', PrimaryEntity='{context.PrimaryEntityName}', " +
                $"Stage={context.Stage}, Mode={context.Mode}, Depth={context.Depth}, " +
                $"UserId='{context.UserId}', InitiatingUserId='{context.InitiatingUserId}', " +
                $"PrimaryEntityId='{context.PrimaryEntityId}', CorrelationId='{context.CorrelationId}'.");

            if (!string.Equals(context.MessageName, "Create", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(context.PrimaryEntityName, RequestEntityName, StringComparison.OrdinalIgnoreCase))
            {
                localPluginContext.Trace($"Skipping execution for message '{context.MessageName}' on '{context.PrimaryEntityName}'.");
                return;
            }

            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity target))
            {
                localPluginContext.Trace($"Skipping execution because Target entity is missing. Input parameter count: {context.InputParameters.Count}.");
                return;
            }

            localPluginContext.Trace(
                $"Target logical name='{target.LogicalName}', Id='{target.Id}', " +
                $"attribute count={target.Attributes.Count}, attributes='{string.Join(",", target.Attributes.Keys)}'.");

            if (!string.Equals(target.LogicalName, RequestEntityName, StringComparison.OrdinalIgnoreCase))
            {
                localPluginContext.Trace($"Skipping execution because Target logical name is '{target.LogicalName}'.");
                return;
            }

            var requestId = target.Id != Guid.Empty ? target.Id : context.PrimaryEntityId;
            if (requestId == Guid.Empty)
            {
                localPluginContext.Trace("Skipping execution because the created request id is missing.");
                return;
            }

            var service = localPluginContext.PluginUserService;
            localPluginContext.Trace($"Retrieving created request '{requestId}'.");

            var request = service.Retrieve(
                RequestEntityName,
                requestId,
                new ColumnSet(
                    RequestEmailField,
                    RequestFirstNameField,
                    RequestLastNameField));

            localPluginContext.Trace(
                $"Retrieved request '{requestId}' with attribute count={request.Attributes.Count}, " +
                $"attributes='{string.Join(",", request.Attributes.Keys)}'.");

            var emailAddress = request.GetAttributeValue<string>(RequestEmailField);
            if (string.IsNullOrWhiteSpace(emailAddress))
            {
                localPluginContext.Trace($"Skipping execution because '{RequestEmailField}' is missing or empty.");
                return;
            }

            emailAddress = emailAddress.Trim();
            localPluginContext.Trace($"Processing customer request '{requestId}' for email '{emailAddress}'.");

            var firstName = request.GetAttributeValue<string>(RequestFirstNameField);
            var lastName = request.GetAttributeValue<string>(RequestLastNameField);
            var contact = FindContactByEmail(service, emailAddress, localPluginContext);
            var contactId = contact != null ? contact.Id : Guid.Empty;

            if (contactId == Guid.Empty)
            {
                localPluginContext.Trace($"Creating contact because no existing contact was found for '{emailAddress}'.");
                contactId = CreateContact(service, firstName, lastName, emailAddress, localPluginContext);
            }
            else
            {
                localPluginContext.Trace(
                    $"Using existing contact '{contactId}' for '{emailAddress}'. " +
                    "Existing contact names are not updated by this plugin.");
            }

            var requestUpdate = new Entity(RequestEntityName, requestId)
            {
                [RequestCustomerField] = new EntityReference(ContactEntityName, contactId)
            };

            service.Update(requestUpdate);
            localPluginContext.Trace($"Updated '{RequestCustomerField}' on request '{requestId}' with contact '{contactId}'.");
        }

        private static Entity FindContactByEmail(IOrganizationService service, string emailAddress, ILocalPluginContext localPluginContext)
        {
            var query = new QueryExpression(ContactEntityName)
            {
                ColumnSet = new ColumnSet(ContactFirstNameField, ContactLastNameField),
                TopCount = 1
            };
            query.Criteria.AddCondition(ContactEmailField, ConditionOperator.Equal, emailAddress);

            localPluginContext.Trace($"Searching contact by '{ContactEmailField}' = '{emailAddress}'.");
            var contacts = service.RetrieveMultiple(query);
            localPluginContext.Trace($"Contact query returned {contacts.Entities.Count} row(s).");

            if (contacts.Entities.Count == 0)
            {
                localPluginContext.Trace($"No contact found for email '{emailAddress}'.");
                return null;
            }

            var contact = contacts.Entities[0];
            localPluginContext.Trace($"Found contact '{contact.Id}' for email '{emailAddress}'.");
            return contact;
        }

        private static Guid CreateContact(
            IOrganizationService service,
            string firstName,
            string lastName,
            string emailAddress,
            ILocalPluginContext localPluginContext)
        {
            var contact = new Entity(ContactEntityName)
            {
                [ContactEmailField] = emailAddress
            };

            localPluginContext.Trace(
                $"Preparing contact create for email='{emailAddress}', " +
                $"firstname='{firstName ?? string.Empty}', lastname='{lastName ?? string.Empty}'.");

            if (!string.IsNullOrWhiteSpace(firstName))
            {
                contact[ContactFirstNameField] = firstName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(lastName))
            {
                contact[ContactLastNameField] = lastName.Trim();
            }
            else
            {
                localPluginContext.Trace(
                    $"'{RequestLastNameField}' is empty. Contact '{ContactLastNameField}' will not be populated by fallback value.");
            }

            var contactId = service.Create(contact);
            localPluginContext.Trace($"Created contact '{contactId}' for email '{emailAddress}'.");
            return contactId;
        }
    }
}
