using System.Globalization;
using System.Text;

namespace Klyroo.Table;

/// <summary>
/// The number format of a spreadsheet cell (the codes of SpreadsheetML: <c>#,##0.00</c>, <c>dd/mm/yyyy</c>) for the .NET format string a column shows its values with, so that an
/// .xlsx export reads like the table: <c>N2</c> becomes <c>#,##0.00</c>, <c>C2</c> the currency of the culture, <c>d</c> the short date of the culture. A custom numeric format
/// passes as it is (the two syntaxes agree on <c>0</c>, <c>#</c>, <c>,</c>, <c>.</c> and <c>%</c>); a format with no counterpart (<c>X</c>) leaves the cell in the general format.
/// </summary>
internal static class DataListExcelFormats
{
    /// <summary>The number format for a value of <paramref name="kind"/> shown with <paramref name="format"/> in <paramref name="culture"/>; <see langword="null"/> for the general format.</summary>
    public static string? For(string? format, DataListCellKind kind, CultureInfo culture) => kind switch
    {
        DataListCellKind.Number => Number(format, culture.NumberFormat),
        DataListCellKind.Date => Date(string.IsNullOrEmpty(format) ? "d" : format, culture.DateTimeFormat),
        DataListCellKind.DateTime => Date(string.IsNullOrEmpty(format) ? "G" : format, culture.DateTimeFormat),
        DataListCellKind.Time => string.IsNullOrEmpty(format) || format is "c" or "g" or "G" ? "[h]:mm:ss" : Date(format, culture.DateTimeFormat),
        _ => null,
    };

    private static string? Number(string? format, NumberFormatInfo info)
    {
        if (string.IsNullOrWhiteSpace(format)) return null;
        if (char.IsAsciiLetter(format[0]) && (format.Length == 1 || int.TryParse(format.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out _)))
        {
            int? digits = format.Length > 1 ? int.Parse(format.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture) : null;
            switch (char.ToUpperInvariant(format[0]))
            {
                case 'N':
                    return "#,##0" + Decimals(digits ?? info.NumberDecimalDigits);
                case 'F':
                    return "0" + Decimals(digits ?? info.NumberDecimalDigits);
                case 'P':
                    return "#,##0" + Decimals(digits ?? info.PercentDecimalDigits) + "%";
                case 'D':
                    return digits is > 1 ? new string('0', Math.Min(digits.Value, 30)) : "0";
                case 'E':
                    return "0" + Decimals(digits ?? 6) + "E+00";
                case 'C':
                    var amount = "#,##0" + Decimals(digits ?? info.CurrencyDecimalDigits);
                    var symbol = Quote(info.CurrencySymbol);
                    var positive = info.CurrencyPositivePattern switch
                    {
                        0 => symbol + amount,
                        1 => amount + symbol,
                        2 => symbol + " " + amount,
                        _ => amount + " " + symbol,
                    };
                    return positive + ";-" + positive;
                default:
                    // G and R are the general format; X (hexadecimal) has no counterpart.
                    return null;
            }
        }
        // A custom format: the same characters mean the same in both, except an escape that a spreadsheet would not read.
        return format.Length > 255 ? null : format;
    }

    private static string Decimals(int digits) => digits <= 0 ? "" : "." + new string('0', Math.Min(digits, 30));

    private static string Quote(string text) => text.Length == 0 ? "" : "\"" + text.Replace("\"", "", StringComparison.Ordinal) + "\"";

    private static string Date(string format, DateTimeFormatInfo info)
    {
        var pattern = format.Length == 1 ? format[0] switch
        {
            'd' => info.ShortDatePattern,
            'D' => info.LongDatePattern,
            'f' => info.LongDatePattern + " " + info.ShortTimePattern,
            'F' => info.FullDateTimePattern,
            'g' => info.ShortDatePattern + " " + info.ShortTimePattern,
            'G' => info.ShortDatePattern + " " + info.LongTimePattern,
            'M' or 'm' => info.MonthDayPattern,
            'Y' or 'y' => info.YearMonthPattern,
            't' => info.ShortTimePattern,
            'T' => info.LongTimePattern,
            's' => "yyyy'-'MM'-'dd'T'HH':'mm':'ss",
            'u' or 'U' or 'o' or 'O' or 'r' or 'R' => "yyyy'-'MM'-'dd HH':'mm':'ss",
            _ => info.ShortDatePattern,
        } : format;
        return Convert(pattern, info);
    }

    // A .NET custom date and time pattern written in the codes of a spreadsheet: y, m (month), d, h, m (minute), s, AM/PM; what is not a field is written as a literal.
    internal static string Convert(string pattern, DateTimeFormatInfo info)
    {
        var output = new StringBuilder(pattern.Length + 8);
        var twelveHour = false;
        var meridiem = false;
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            var run = 1;
            while (i + run < pattern.Length && pattern[i + run] == c && c is 'y' or 'M' or 'd' or 'H' or 'h' or 'm' or 's' or 'f' or 'F' or 't' or 'z' or 'K' or 'g') run++;
            switch (c)
            {
                case 'y':
                    output.Append(run <= 2 ? "yy" : "yyyy");
                    break;
                case 'M':
                    output.Append(run switch { 1 => "m", 2 => "mm", 3 => "mmm", _ => "mmmm" });
                    break;
                case 'd':
                    output.Append(run switch { 1 => "d", 2 => "dd", 3 => "ddd", _ => "dddd" });
                    break;
                case 'H':
                    output.Append(run == 1 ? "h" : "hh");
                    break;
                case 'h':
                    twelveHour = true;
                    output.Append(run == 1 ? "h" : "hh");
                    break;
                case 'm':
                    output.Append(run == 1 ? "m" : "mm");
                    break;
                case 's':
                    output.Append(run == 1 ? "s" : "ss");
                    break;
                case 'f' or 'F':
                    output.Append(new string('0', Math.Min(run, 3)));
                    break;
                case 't':
                    meridiem = true;
                    output.Append("AM/PM");
                    break;
                case 'z' or 'K' or 'g':
                    // Time zones and eras have no counterpart.
                    break;
                case '%':
                    run = 1;
                    break;
                case '\\':
                    if (i + 1 < pattern.Length) Literal(output, pattern[++i].ToString());
                    break;
                case '\'' or '"':
                    var end = pattern.IndexOf(c, i + 1);
                    if (end < 0) end = pattern.Length;
                    Literal(output, pattern[(i + 1)..end]);
                    i = end;
                    run = 1;
                    break;
                case '/':
                    Literal(output, info.DateSeparator);
                    break;
                case ':':
                    Literal(output, info.TimeSeparator);
                    break;
                case '.' when i + 1 < pattern.Length && pattern[i + 1] is 'f' or 'F':
                    // The decimal point of the fractions of a second.
                    output.Append('.');
                    break;
                default:
                    Literal(output, c.ToString());
                    break;
            }
            i += run - 1;
        }
        if (twelveHour && !meridiem) output.Append(" AM/PM");
        return output.ToString();
    }

    // Separators a spreadsheet shows as they are; anything else is escaped so that it is never read as a code.
    private static void Literal(StringBuilder output, string text)
    {
        foreach (var ch in text)
        {
            // A culture may separate with a no-break space (the U+202F before AM in en-US): a plain space reads the same in a spreadsheet.
            if (char.IsWhiteSpace(ch)) output.Append(' ');
            else if (ch is '-' or '/' or ':' or ',' or '.' or '(' or ')') output.Append(ch);
            else if (ch != '"') output.Append('\\').Append(ch);
        }
    }
}
