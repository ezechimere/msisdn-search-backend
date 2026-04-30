using System.Text.RegularExpressions;

namespace MsisdnSearchApi.Helpers;

public static class MsisdnParser
{
    /// <summary>
    /// Parses MSISDN text that can be separated by comma, space, or new line
    /// </summary>
    public static List<string> ParseMsisdnText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<string>();

        // Split by comma, space, newline, tab, or semicolon
        var separators = new[] { ',', ' ', '\n', '\r', '\t', ';' };
        var msisdns = text.Split(separators, StringSplitOptions.RemoveEmptyEntries)
            .Select(m => m.Trim())
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();

        return msisdns;
    }

    /// <summary>
    /// Validates if an MSISDN is in correct format (11 digits starting with 0)
    /// </summary>
    public static bool IsValidMsisdn(string msisdn)
    {
        if (string.IsNullOrWhiteSpace(msisdn))
            return false;

        // Remove any whitespace
        msisdn = msisdn.Trim();

        // Must be exactly 11 digits
        if (msisdn.Length != 11)
            return false;

        // Must start with 0
        if (!msisdn.StartsWith("0"))
            return false;

        // Must be all digits
        return msisdn.All(char.IsDigit);
    }

    /// <summary>
    /// Filters and returns only valid MSISDNs
    /// </summary>
    public static (List<string> valid, List<string> invalid) ValidateMsisdns(List<string> msisdns)
    {
        var valid = new List<string>();
        var invalid = new List<string>();

        foreach (var msisdn in msisdns)
        {
            if (IsValidMsisdn(msisdn))
                valid.Add(msisdn);
            else
                invalid.Add(msisdn);
        }

        return (valid, invalid);
    }
}
