using System.Net.Mail;
using AssetManagement.Exceptions;

namespace AssetManagement.Validation;

public static class BusinessGuard
{
    public static Guid RequiredId(Guid value, string field)
    {
        if (value == Guid.Empty)
            throw new BusinessValidationException(
                field, $"{field} is required.");

        return value;
    }

    public static string RequiredText(
        string? value,
        string field,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new BusinessValidationException(
                field, $"{field} is required.");

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
            throw new BusinessValidationException(
                field,
                $"{field} cannot exceed {maximumLength} characters.");

        return normalized;
    }

    public static string? OptionalText(
        string? value,
        string field,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return RequiredText(value, field, maximumLength);
    }

    public static decimal NonNegative(
        decimal value,
        string field)
    {
        if (value < 0)
            throw new BusinessValidationException(
                field, $"{field} cannot be negative.");

        return value;
    }

    public static decimal Money(decimal value, string field)
    {
        NonNegative(value, field);

        if (value > 9999999999999999.99m)
            throw new BusinessValidationException(
                field, $"{field} exceeds the supported monetary range.");

        if (decimal.Round(value, 2) != value)
            throw new BusinessValidationException(
                field, $"{field} supports at most two decimal places.");

        return value;
    }

    public static string Email(string? value, string field)
    {
        var normalized = RequiredText(value, field, 254);

        if (!MailAddress.TryCreate(normalized, out var address) ||
            !string.Equals(
                address.Address,
                normalized,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessValidationException(
                field, "A valid email address is required.");
        }

        return normalized.ToLowerInvariant();
    }

    public static string Currency(string? value)
    {
        var normalized = RequiredText(
            value, "Currency", 3).ToUpperInvariant();

        if (normalized.Length != 3 ||
            normalized.Any(c => c < 'A' || c > 'Z'))
        {
            throw new BusinessValidationException(
                "Currency",
                "Currency must be a three-letter currency code.");
        }

        return normalized;
    }

    public static TEnum DefinedEnum<TEnum>(
        TEnum value,
        string field)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new BusinessValidationException(
                field, $"{field} contains an unsupported value.");

        return value;
    }

    public static DateTime UtcDateTime(
        DateTime value,
        string field)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new BusinessValidationException(
                field, $"{field} must be a UTC timestamp.");

        return value;
    }

    public static void DateOrder(
        DateTime earlier,
        DateTime later,
        string field)
    {
        if (later < earlier)
            throw new BusinessValidationException(
                field,
                $"{field} cannot precede the starting timestamp.");
    }

    public static void DateOrder(
        DateOnly earlier,
        DateOnly later,
        string field)
    {
        if (later < earlier)
            throw new BusinessValidationException(
                field,
                $"{field} cannot precede the starting date.");
    }

    public static void ValueRange(
        decimal? minimum,
        decimal? maximum)
    {
        if (minimum.HasValue)
            NonNegative(minimum.Value, "MinimumValue");

        if (maximum.HasValue)
            NonNegative(maximum.Value, "MaximumValue");

        if (minimum.HasValue &&
            maximum.HasValue &&
            minimum.Value > maximum.Value)
        {
            throw new BusinessValidationException(
                "MaximumValue",
                "Maximum value cannot be less than minimum value.");
        }
    }

    public static T Found<T>(
        T? entity,
        string entityName,
        Guid id)
        where T : class
    {
        return entity ??
            throw new EntityNotFoundException(entityName, id);
    }

    public static void Require(
        bool condition,
        string field,
        string message)
    {
        if (!condition)
            throw new BusinessValidationException(field, message);
    }

    public static void RequireState(
        bool condition,
        string message)
    {
        if (!condition)
            throw new BusinessConflictException(message);
    }
}
