using System.Globalization;

namespace EquipmentInventory.Utilities;

internal static class InputValidator
{
    private static string ReadInput()
    {
        return Console.ReadLine()
            ?? throw new EndOfStreamException(
                "Console input has ended.");
    }

    public static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);

            string input = ReadInput().Trim();

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input;
            }

            ShowError("This field is required.");
        }
    }

    public static string ReadOptionalString(string prompt)
    {
        Console.Write(prompt);

        return ReadInput().Trim();
    }

    public static int ReadInt(
        string prompt,
        int minimum = int.MinValue,
        int maximum = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);

            if (int.TryParse(ReadInput(), out int value)
                && value >= minimum
                && value <= maximum)
            {
                return value;
            }

            ShowError(
                $"Enter a whole number between " +
                $"{minimum} and {maximum}.");
        }
    }

    public static decimal ReadDecimal(
        string prompt,
        decimal minimum = 0m)
    {
        while (true)
        {
            Console.Write(prompt);

            if (decimal.TryParse(
                    ReadInput(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal value)
                && value >= minimum)
            {
                return value;
            }

            ShowError(
                $"Enter a valid amount greater than " +
                $"or equal to {minimum}.");
        }
    }

    public static double ReadDouble(
        string prompt,
        double minimum = 0)
    {
        while (true)
        {
            Console.Write(prompt);

            if (double.TryParse(
                    ReadInput(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double value)
                && double.IsFinite(value)
                && value >= minimum)
            {
                return value;
            }

            ShowError(
                $"Enter a valid number greater than " +
                $"or equal to {minimum}.");
        }
    }

    public static bool ReadConfirmation(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (y/n): ");

            string input = ReadInput()
                .Trim()
                .ToLowerInvariant();

            if (input is "y" or "yes")
            {
                return true;
            }

            if (input is "n" or "no")
            {
                return false;
            }

            ShowError("Please enter y or n.");
        }
    }

    public static void ShowError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;

        Console.WriteLine($"[ERROR] {message}");

        Console.ResetColor();
    }

    public static void ShowSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;

        Console.WriteLine($"[SUCCESS] {message}");

        Console.ResetColor();
    }
}