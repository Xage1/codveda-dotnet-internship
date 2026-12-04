using System.Globalization;

namespace TransactionProcessor.Utilities;

internal static class InputValidator
{
    public static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = ReadLine().Trim();

            if (!string.IsNullOrWhiteSpace(input))
                return input;

            WriteError("This field is required.");
        }
    }

    public static string ReadOptionalString(string prompt)
    {
        Console.Write(prompt);
        return ReadLine().Trim();
    }

    public static int ReadInteger(
        string prompt, int minimum, int maximum)
    {
        while (true)
        {
            Console.Write(prompt);

            if (int.TryParse(ReadLine().Trim(), out int value)
                && value >= minimum && value <= maximum)
                return value;

            WriteError(
                $"Enter a whole number between {minimum} and {maximum}.");
        }
    }

    public static decimal ReadAmount(
        string prompt, bool allowZero = false)
    {
        while (true)
        {
            Console.Write(prompt);

            bool parsed = decimal.TryParse(
                ReadLine().Trim(),
                NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal amount);

            bool validRange = allowZero
                ? amount >= 0m
                : amount > 0m;

            if (parsed && validRange &&
                decimal.Round(amount, 2) == amount)
                return amount;

            WriteError(
                allowZero
                    ? "Enter a non-negative amount with up to two decimal places."
                    : "Enter a positive amount with up to two decimal places.");
        }
    }

    public static bool ReadConfirmation(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (y/n): ");

            string input = ReadLine().Trim().ToLowerInvariant();

            if (input is "y" or "yes")
                return true;

            if (input is "n" or "no")
                return false;

            WriteError("Enter y or n.");
        }
    }

    public static void WriteSuccess(string message)
        => WriteColored(message, ConsoleColor.Green);

    public static void WriteError(string message)
        => WriteColored(message, ConsoleColor.Red);

    public static void WriteWarning(string message)
        => WriteColored(message, ConsoleColor.Yellow);

    public static void WriteInformation(string message)
        => WriteColored(message, ConsoleColor.Cyan);

    private static string ReadLine()
        => Console.ReadLine()
            ?? throw new EndOfStreamException(
                "Console input stream was closed.");

    private static void WriteColored(
        string message, ConsoleColor color)
    {
        try
        {
            Console.ForegroundColor = color;
            Console.WriteLine(message);
        }
        finally
        {
            Console.ResetColor();
        }
    }
}
