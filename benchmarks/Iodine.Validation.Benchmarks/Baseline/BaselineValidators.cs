using System.Text.RegularExpressions;
using Iodine.Validation.Benchmarks.Scenarios;

namespace Iodine.Validation.Benchmarks.Baseline;

public sealed class BaselineCustomerAccountValidator
{
    [Flags]
    public enum Sets
    {
        Default = 1,
    }

    public static BaselineCustomerAccountValidator Instance { get; } = new();

    private static readonly string[] __arg0 = ["US", "GB", "CA", "DE", "FR", "AU"];
    private static readonly Regex __arg1 = Patterns.PostCode();
    private static readonly BaselineRuleDescriptor __rule0 = new("NotEmpty", "FirstName", "FirstName", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_FirstName_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule1 = new("MaximumLength", "FirstName", "FirstName", "{DisplayName} must be {MaxLength} characters or fewer.", BaselineSeverity.Error, ["CustomerAccount_FirstName_MaximumLength_Error", "CustomerAccount_MaximumLength_Error", "MaximumLength_Error"], [new BaselineRuleArg("MaxLength", 50)], null);
    private static readonly BaselineRuleDescriptor __rule2 = new("NotEmpty", "LastName", "LastName", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_LastName_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule3 = new("MaximumLength", "LastName", "LastName", "{DisplayName} must be {MaxLength} characters or fewer.", BaselineSeverity.Error, ["CustomerAccount_LastName_MaximumLength_Error", "CustomerAccount_MaximumLength_Error", "MaximumLength_Error"], [new BaselineRuleArg("MaxLength", 50)], null);
    private static readonly BaselineRuleDescriptor __rule4 = new("NotEmpty", "Email", "Email", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_Email_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule5 = new("EmailAddress", "Email", "Email", "{DisplayName} is not a valid email address.", BaselineSeverity.Error, ["CustomerAccount_Email_EmailAddress_Error", "CustomerAccount_EmailAddress_Error", "EmailAddress_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule6 = new("NotEmpty", "Phone", "Phone", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_Phone_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule7 = new("Phone", "Phone", "Phone", "{DisplayName} is not a valid phone number.", BaselineSeverity.Error, ["CustomerAccount_Phone_Phone_Error", "CustomerAccount_Phone_Error", "Phone_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule8 = new("NotEmpty", "Password", "Password", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_Password_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule9 = new("MinimumLength", "Password", "Password", "{DisplayName} must be at least {MinLength} characters.", BaselineSeverity.Error, ["CustomerAccount_Password_MinimumLength_Error", "CustomerAccount_MinimumLength_Error", "MinimumLength_Error"], [new BaselineRuleArg("MinLength", 8)], null);
    private static readonly BaselineRuleDescriptor __rule10 = new("NotEmpty", "CountryCode", "CountryCode", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_CountryCode_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule11 = new("In", "CountryCode", "CountryCode", "{DisplayName} must be one of the allowed values.", BaselineSeverity.Error, ["CustomerAccount_CountryCode_In_Error", "CustomerAccount_In_Error", "In_Error"], [new BaselineRuleArg("Values", __arg0)], null);
    private static readonly BaselineRuleDescriptor __rule12 = new("NotEmpty", "PostalCode", "PostalCode", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_PostalCode_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule13 = new("Matches", "PostalCode", "PostalCode", "{DisplayName} is not in the correct format.", BaselineSeverity.Error, ["CustomerAccount_PostalCode_Matches_Error", "CustomerAccount_Matches_Error", "Matches_Error"], [new BaselineRuleArg("Regex", __arg1)], null);
    private static readonly BaselineRuleDescriptor __rule14 = new("InclusiveBetween", "Age", "Age", "{DisplayName} must be between {From} and {To}.", BaselineSeverity.Error, ["CustomerAccount_Age_InclusiveBetween_Error", "CustomerAccount_InclusiveBetween_Error", "InclusiveBetween_Error"], [new BaselineRuleArg("From", 18), new BaselineRuleArg("To", 120)], null);
    private static readonly BaselineRuleDescriptor __rule15 = new("NotEmpty", "CardNumber", "CardNumber", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["CustomerAccount_CardNumber_NotEmpty_Error", "CustomerAccount_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule16 = new("CreditCard", "CardNumber", "CardNumber", "{DisplayName} is not a valid credit card number.", BaselineSeverity.Error, ["CustomerAccount_CardNumber_CreditCard_Error", "CustomerAccount_CreditCard_Error", "CreditCard_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule17 = new("GreaterThan", "CreditLimit", "CreditLimit", "{DisplayName} must be greater than {ComparisonValue}.", BaselineSeverity.Error, ["CustomerAccount_CreditLimit_GreaterThan_Error", "CustomerAccount_GreaterThan_Error", "GreaterThan_Error"], [new BaselineRuleArg("ComparisonValue", 0M)], null);
    private static readonly BaselineRuleDescriptor __rule18 = new("PrecisionScale", "CreditLimit", "CreditLimit", "{DisplayName} must not have more than {Precision} digits in total, with at most {Scale} decimals.", BaselineSeverity.Error, ["CustomerAccount_CreditLimit_PrecisionScale_Error", "CustomerAccount_PrecisionScale_Error", "PrecisionScale_Error"], [new BaselineRuleArg("Precision", 10), new BaselineRuleArg("Scale", 2), new BaselineRuleArg("IgnoreTrailingZeros", false)], null);

    public BaselineValidationResult Validate(in CustomerAccount value, Sets sets = Sets.Default)
    {
        ArgumentNullException.ThrowIfNull(value);
        var __collector = new BaselineErrorCollector();
        ValidateInto(in value, ref __collector, null, sets);
        return __collector.ToResult();
    }

    public void ValidateInto(in CustomerAccount __instance, ref BaselineErrorCollector __collector, string? __pathPrefix, Sets __sets = Sets.Default)
    {
        int __start = __collector.Count;
        ValidateCore(in __instance, ref __collector, __sets);
        if (__pathPrefix is not null && __collector.Count != __start)
        {
            __collector.PrefixPaths(__start, __pathPrefix);
        }
    }

    private void ValidateCore(in CustomerAccount __instance, ref BaselineErrorCollector __collector, Sets __sets)
    {
        if ((__sets & Sets.Default) != 0)
        {
            {
                var __value = __instance.FirstName;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("FirstName", __rule0);
                }
                else if (!BaselineStringRules.MaximumLength(__value, 50))
                {
                    __collector.Add("FirstName", __rule1);
                }
            }
            {
                var __value = __instance.LastName;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("LastName", __rule2);
                }
                else if (!BaselineStringRules.MaximumLength(__value, 50))
                {
                    __collector.Add("LastName", __rule3);
                }
            }
            {
                var __value = __instance.Email;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("Email", __rule4);
                }
                else if (!BaselineStringRules.EmailAddress(__value))
                {
                    __collector.Add("Email", __rule5);
                }
            }
            {
                var __value = __instance.Phone;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("Phone", __rule6);
                }
                else if (!BaselineStringRules.Phone(__value))
                {
                    __collector.Add("Phone", __rule7);
                }
            }
            {
                var __value = __instance.Password;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("Password", __rule8);
                }
                else if (!BaselineStringRules.MinimumLength(__value, 8))
                {
                    __collector.Add("Password", __rule9);
                }
            }
            {
                var __value = __instance.CountryCode;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("CountryCode", __rule10);
                }
                else if (!BaselineSetRules.In(__value, __arg0))
                {
                    __collector.Add("CountryCode", __rule11);
                }
            }
            {
                var __value = __instance.PostalCode;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("PostalCode", __rule12);
                }
                else if (!BaselineStringRules.Matches(__value, __arg1))
                {
                    __collector.Add("PostalCode", __rule13);
                }
            }
            {
                var __value = __instance.Age;
                if (!BaselineComparisonRules.InclusiveBetween(__value, 18, 120))
                {
                    __collector.Add("Age", __rule14);
                }
            }
            {
                var __value = __instance.CardNumber;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("CardNumber", __rule15);
                }
                else if (!BaselineStringRules.CreditCard(__value))
                {
                    __collector.Add("CardNumber", __rule16);
                }
            }
            {
                var __value = __instance.CreditLimit;
                if (!BaselineComparisonRules.GreaterThan(__value, 0M))
                {
                    __collector.Add("CreditLimit", __rule17);
                }
                else if (!BaselineNumberRules.PrecisionScale(__value, 10, 2, false))
                {
                    __collector.Add("CreditLimit", __rule18);
                }
            }
        }
    }
}

public sealed class BaselineAddressValidator
{
    [Flags]
    public enum Sets
    {
        Default = 1,
    }

    public static BaselineAddressValidator Instance { get; } = new();

    private static readonly Regex __arg0 = Patterns.PostCode();
    private static readonly BaselineRuleDescriptor __rule0 = new("NotEmpty", "City", "City", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["Address_City_NotEmpty_Error", "Address_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule1 = new("MaximumLength", "City", "City", "{DisplayName} must be {MaxLength} characters or fewer.", BaselineSeverity.Error, ["Address_City_MaximumLength_Error", "Address_MaximumLength_Error", "MaximumLength_Error"], [new BaselineRuleArg("MaxLength", 50)], null);
    private static readonly BaselineRuleDescriptor __rule2 = new("Matches", "PostCode", "PostCode", "{DisplayName} is not in the correct format.", BaselineSeverity.Error, ["Address_PostCode_Matches_Error", "Address_Matches_Error", "Matches_Error"], [new BaselineRuleArg("Regex", __arg0)], null);

    public void ValidateInto(in Address __instance, ref BaselineErrorCollector __collector, string? __pathPrefix, Sets __sets = Sets.Default)
    {
        int __start = __collector.Count;
        ValidateCore(in __instance, ref __collector, __sets);
        if (__pathPrefix is not null && __collector.Count != __start)
        {
            __collector.PrefixPaths(__start, __pathPrefix);
        }
    }

    private void ValidateCore(in Address __instance, ref BaselineErrorCollector __collector, Sets __sets)
    {
        if ((__sets & Sets.Default) != 0)
        {
            {
                var __value = __instance.City;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("City", __rule0);
                }
                else if (!BaselineStringRules.MaximumLength(__value, 50))
                {
                    __collector.Add("City", __rule1);
                }
            }
            {
                var __value = __instance.PostCode;
                if (!BaselineStringRules.Matches(__value, __arg0))
                {
                    __collector.Add("PostCode", __rule2);
                }
            }
        }
    }
}

public sealed class BaselineOrderLineValidator
{
    [Flags]
    public enum Sets
    {
        Default = 1,
    }

    public static BaselineOrderLineValidator Instance { get; } = new();

    private static readonly BaselineRuleDescriptor __rule0 = new("NotEmpty", "Sku", "Sku", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["OrderLine_Sku_NotEmpty_Error", "OrderLine_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule1 = new("Length", "Sku", "Sku", "{DisplayName} must be between {Min} and {Max} characters.", BaselineSeverity.Error, ["OrderLine_Sku_Length_Error", "OrderLine_Length_Error", "Length_Error"], [new BaselineRuleArg("Min", 3), new BaselineRuleArg("Max", 8)], null);
    private static readonly BaselineRuleDescriptor __rule2 = new("GreaterThan", "Quantity", "Quantity", "{DisplayName} must be greater than {ComparisonValue}.", BaselineSeverity.Error, ["OrderLine_Quantity_GreaterThan_Error", "OrderLine_GreaterThan_Error", "GreaterThan_Error"], [new BaselineRuleArg("ComparisonValue", 0)], null);

    public void ValidateInto(in OrderLine __instance, ref BaselineErrorCollector __collector, string? __pathPrefix, Sets __sets = Sets.Default)
    {
        int __start = __collector.Count;
        ValidateCore(in __instance, ref __collector, __sets);
        if (__pathPrefix is not null && __collector.Count != __start)
        {
            __collector.PrefixPaths(__start, __pathPrefix);
        }
    }

    private void ValidateCore(in OrderLine __instance, ref BaselineErrorCollector __collector, Sets __sets)
    {
        if ((__sets & Sets.Default) != 0)
        {
            {
                var __value = __instance.Sku;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("Sku", __rule0);
                }
                else if (!BaselineStringRules.Length(__value, 3, 8))
                {
                    __collector.Add("Sku", __rule1);
                }
            }
            {
                var __value = __instance.Quantity;
                if (!BaselineComparisonRules.GreaterThan(__value, 0))
                {
                    __collector.Add("Quantity", __rule2);
                }
            }
        }
    }
}

public sealed class BaselineOrderValidator
{
    [Flags]
    public enum Sets
    {
        Default = 1,
    }

    public static BaselineOrderValidator Instance { get; } = new();

    private static readonly BaselineRuleDescriptor __rule0 = new("NotEmpty", "Customer", "Customer", "{DisplayName} must not be empty.", BaselineSeverity.Error, ["Order_Customer_NotEmpty_Error", "Order_NotEmpty_Error", "NotEmpty_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule1 = new("EmailAddress", "Email", "Email", "{DisplayName} is not a valid email address.", BaselineSeverity.Error, ["Order_Email_EmailAddress_Error", "Order_EmailAddress_Error", "EmailAddress_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule2 = new("InclusiveBetween", "Total", "Total", "{DisplayName} must be between {From} and {To}.", BaselineSeverity.Error, ["Order_Total_InclusiveBetween_Error", "Order_InclusiveBetween_Error", "InclusiveBetween_Error"], [new BaselineRuleArg("From", 0), new BaselineRuleArg("To", 10000)], null);
    private static readonly BaselineRuleDescriptor __rule3 = new("NotNull", "Shipping", "Shipping", "{DisplayName} must not be null.", BaselineSeverity.Error, ["Order_Shipping_NotNull_Error", "Order_NotNull_Error", "NotNull_Error"], [], null);
    private static readonly BaselineRuleDescriptor __rule4 = new("MinCount", "Lines", "Lines", "{DisplayName} must contain at least {Min} items.", BaselineSeverity.Error, ["Order_Lines_MinCount_Error", "Order_MinCount_Error", "MinCount_Error"], [new BaselineRuleArg("Min", 1)], null);

    public BaselineValidationResult Validate(in Order value, Sets sets = Sets.Default)
    {
        ArgumentNullException.ThrowIfNull(value);
        var __collector = new BaselineErrorCollector();
        ValidateInto(in value, ref __collector, null, sets);
        return __collector.ToResult();
    }

    public void ValidateInto(in Order __instance, ref BaselineErrorCollector __collector, string? __pathPrefix, Sets __sets = Sets.Default)
    {
        int __start = __collector.Count;
        ValidateCore(in __instance, ref __collector, __sets);
        if (__pathPrefix is not null && __collector.Count != __start)
        {
            __collector.PrefixPaths(__start, __pathPrefix);
        }
    }

    private void ValidateCore(in Order __instance, ref BaselineErrorCollector __collector, Sets __sets)
    {
        if ((__sets & Sets.Default) != 0)
        {
            {
                var __value = __instance.Customer;
                if (!BaselinePresenceRules.NotEmpty(__value))
                {
                    __collector.Add("Customer", __rule0);
                }
            }
            {
                var __value = __instance.Email;
                if (!BaselineStringRules.EmailAddress(__value))
                {
                    __collector.Add("Email", __rule1);
                }
            }
            {
                var __value = __instance.Total;
                if (!BaselineComparisonRules.InclusiveBetween(__value, 0, 10000))
                {
                    __collector.Add("Total", __rule2);
                }
            }
            {
                var __value = __instance.Shipping;
                if (!BaselinePresenceRules.NotNull(__value))
                {
                    __collector.Add("Shipping", __rule3);
                }
                else
                {
                    int __start0 = __collector.Count;
                    if (__value is { } __child0)
                    {
                        BaselineAddressValidator.Instance.ValidateInto(__child0, ref __collector, null, BaselineAddressValidator.Sets.Default);
                        __collector.PrefixPaths(__start0, "Shipping");
                    }
                }
            }
            {
                var __value = __instance.Lines;
                if (!BaselineCollectionRules.MinCount(__value, 1))
                {
                    __collector.Add("Lines", __rule4);
                }
            }
            if (__instance.Lines is { } __items1)
            {
                int __i = 0;
                foreach (var __value in __items1)
                {
                    int __start2 = __collector.Count;
                    if (__value is { } __child2)
                    {
                        BaselineOrderLineValidator.Instance.ValidateInto(__child2, ref __collector, null, BaselineOrderLineValidator.Sets.Default);
                        __collector.PrefixPaths(__start2, "Lines", __i);
                    }
                    __i++;
                }
            }
        }
    }
}
