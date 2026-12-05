using System.Globalization;

namespace Iodine.Validation.Benchmarks.Scenarios;

public sealed record HandWrittenError(string Path, string Code);

public readonly struct HandWrittenResult(List<HandWrittenError>? errors)
{
    public bool IsValid => errors is null;

    public int ErrorCount => errors?.Count ?? 0;
}

public static class HandWritten
{
    public static bool IsValid(CreateUser user) =>
        !string.IsNullOrWhiteSpace(user.Name) && user.Name.Length <= 50
        && !string.IsNullOrWhiteSpace(user.Email) && IsEmail(user.Email)
        && !string.IsNullOrWhiteSpace(user.Password) && user.Password.Length >= 8
        && user.Age is >= 18 and <= 120;

    public static HandWrittenResult Validate(CreateUser user)
    {
        List<HandWrittenError>? errors = null;

        if (string.IsNullOrWhiteSpace(user.Name))
        {
            Add(ref errors, "Name", "NotEmpty");
        }
        else if (user.Name.Length > 50)
        {
            Add(ref errors, "Name", "MaximumLength");
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            Add(ref errors, "Email", "NotEmpty");
        }
        else if (!IsEmail(user.Email))
        {
            Add(ref errors, "Email", "EmailAddress");
        }

        if (string.IsNullOrWhiteSpace(user.Password))
        {
            Add(ref errors, "Password", "NotEmpty");
        }
        else if (user.Password.Length < 8)
        {
            Add(ref errors, "Password", "MinimumLength");
        }

        if (user.Age is < 18 or > 120)
        {
            Add(ref errors, "Age", "InclusiveBetween");
        }

        return new HandWrittenResult(errors);
    }

    public static bool IsValid(Order order)
    {
        if (string.IsNullOrWhiteSpace(order.Customer)
            || (order.Email is not null && !IsEmail(order.Email))
            || order.Total is < 0 or > 10_000
            || order.Shipping is null
            || string.IsNullOrWhiteSpace(order.Shipping.City)
            || order.Shipping.City.Length > 50
            || (order.Shipping.PostCode is not null && !Patterns.PostCode().IsMatch(order.Shipping.PostCode))
            || order.Lines.Count < 1)
        {
            return false;
        }

        foreach (OrderLine line in order.Lines)
        {
            if (string.IsNullOrWhiteSpace(line.Sku) || line.Sku.Length is < 3 or > 8 || line.Quantity <= 0)
            {
                return false;
            }
        }

        return true;
    }

    public static HandWrittenResult Validate(Order order)
    {
        List<HandWrittenError>? errors = null;

        if (string.IsNullOrWhiteSpace(order.Customer))
        {
            Add(ref errors, "Customer", "NotEmpty");
        }

        if (order.Email is not null && !IsEmail(order.Email))
        {
            Add(ref errors, "Email", "EmailAddress");
        }

        if (order.Total is < 0 or > 10_000)
        {
            Add(ref errors, "Total", "InclusiveBetween");
        }

        if (order.Shipping is null)
        {
            Add(ref errors, "Shipping", "NotNull");
        }
        else
        {
            Address shipping = order.Shipping;
            if (string.IsNullOrWhiteSpace(shipping.City))
            {
                Add(ref errors, "Shipping.City", "NotEmpty");
            }
            else if (shipping.City.Length > 50)
            {
                Add(ref errors, "Shipping.City", "MaximumLength");
            }

            if (shipping.PostCode is not null && !Patterns.PostCode().IsMatch(shipping.PostCode))
            {
                Add(ref errors, "Shipping.PostCode", "Matches");
            }
        }

        if (order.Lines.Count < 1)
        {
            Add(ref errors, "Lines", "MinCount");
        }

        for (int i = 0; i < order.Lines.Count; i++)
        {
            OrderLine line = order.Lines[i];
            if (string.IsNullOrWhiteSpace(line.Sku))
            {
                Add(ref errors, LinePath(i, "Sku"), "NotEmpty");
            }
            else if (line.Sku.Length is < 3 or > 8)
            {
                Add(ref errors, LinePath(i, "Sku"), "Length");
            }

            if (line.Quantity <= 0)
            {
                Add(ref errors, LinePath(i, "Quantity"), "GreaterThan");
            }
        }

        return new HandWrittenResult(errors);
    }

    private static bool IsEmail(string value)
    {
        int index = value.IndexOf('@', StringComparison.Ordinal);
        return index > 0 && index != value.Length - 1 && index == value.LastIndexOf('@');
    }

    private static string LinePath(int index, string property) =>
        string.Concat("Lines[", index.ToString(CultureInfo.InvariantCulture), "].", property);

    private static void Add(ref List<HandWrittenError>? errors, string path, string code) =>
        (errors ??= []).Add(new HandWrittenError(path, code));
}
