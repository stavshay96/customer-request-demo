(function (CustomerRequest) {
    "use strict";

    var fields = {
        phoneNumber: "st_phone_number"
    };

    var notificationId = "CustomerRequest.PhoneNumber.Required";
    var warningText = "יש להזין מספר טלפון לפני שמירת הפניה.";

    function getFormContext(executionContext) {
        return executionContext && executionContext.getFormContext
            ? executionContext.getFormContext()
            : null;
    }

    function getAttributeValue(formContext, fieldName) {
        var attribute = formContext.getAttribute(fieldName);
        return attribute ? attribute.getValue() : null;
    }

    function clearPhoneWarning(formContext) {
        formContext.ui.clearFormNotification(notificationId);

        clearPhoneControlNotification(formContext);
    }

    function clearPhoneControlNotification(formContext) {
        var control = formContext.getControl(fields.phoneNumber);
        if (control && control.clearNotification) {
            control.clearNotification(notificationId);
        }
    }

    function showPhoneWarning(formContext) {
        clearPhoneControlNotification(formContext);
        formContext.ui.setFormNotification(warningText, "WARNING", notificationId);
    }

    function isPhoneEmpty(formContext) {
        var value = getAttributeValue(formContext, fields.phoneNumber);
        return value === null || value === undefined || String(value).trim() === "";
    }

    function validatePhoneNumber(formContext) {
        if (isPhoneEmpty(formContext)) {
            showPhoneWarning(formContext);
            return true;
        }

        clearPhoneWarning(formContext);
        return true;
    }

    CustomerRequest.Form = {
        onLoad: function (executionContext) {
            var formContext = getFormContext(executionContext);
            if (!formContext) {
                return;
            }

            validatePhoneNumber(formContext);
        },

        onPhoneChange: function (executionContext) {
            var formContext = getFormContext(executionContext);
            if (!formContext) {
                return;
            }

            validatePhoneNumber(formContext);
        },

        onSave: function (executionContext) {
            var formContext = getFormContext(executionContext);
            if (!formContext) {
                return;
            }

            validatePhoneNumber(formContext);
        }
    };
})(window.CustomerRequest = window.CustomerRequest || {});
