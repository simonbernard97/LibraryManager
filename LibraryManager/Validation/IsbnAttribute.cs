using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace LibraryManager.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class IsbnAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        var s = Regex.Replace(value.ToString()!, "[- ]", "");
        if (s.Length == 10) return IsIsbn10(s);
        if (s.Length == 13) return IsIsbn13(s);
        return false;
    }
    private static bool IsIsbn10(string s)
    {
        if (!Regex.IsMatch(s, @"^[0-9]{9}[0-9Xx]$")) return false;
        int sum = 0;
        for (int i = 0; i < 9; i++) sum += (s[i] - '0') * (10 - i);
        int check = s[9] == 'X' || s[9] == 'x' ? 10 : s[9] - '0';
        sum += check;
        return sum % 11 == 0;
    }
    private static bool IsIsbn13(string s)
    {
        if (!Regex.IsMatch(s, @"^[0-9]{13}$")) return false;
        int sum = 0;
        for (int i = 0; i < 12; i++)
        {
            int d = s[i] - '0';
            sum += (i % 2 == 0) ? d : 3 * d;
        }
        int check = (10 - (sum % 10)) % 10;
        return check == (s[12] - '0');
    }
    public override string FormatErrorMessage(string name) => $"{name} není platné ISBN-10/13.";
}
