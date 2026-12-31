using System.Globalization;
using Klyroo.Query;

namespace Klyroo.Table;

/// <summary>What a cell of an export holds, which decides how a spreadsheet stores it.</summary>
public enum DataListCellKind
{
    /// <summary>No value: an empty cell.</summary>
    Empty,

    /// <summary>Text, stored as typed (a spreadsheet never runs it as a formula).</summary>
    Text,

    /// <summary>A number, stored as a number so that a spreadsheet adds it up.</summary>
    Number,

    /// <summary>A boolean.</summary>
    Boolean,

    /// <summary>A calendar day (<see cref="DateOnly"/>).</summary>
    Date,

    /// <summary>A date and a time of day (<see cref="System.DateTime"/>, or the local time of a <see cref="DateTimeOffset"/>).</summary>
    DateTime,

    /// <summary>A time of day (<see cref="TimeOnly"/>) or a duration (<see cref="TimeSpan"/>).</summary>
    Time,
}

/// <summary>
/// The typed value of a cell of an export: a number stays a number, a date a date, so that a spreadsheet (<see cref="DataListXlsx"/>) sorts and adds them up, while
/// a CSV file writes the text the table shows. Build one with <see cref="From{T}"/> or the factory of its kind.
/// </summary>
public readonly record struct DataListCellValue
{
    private DataListCellValue(DataListCellKind kind, string? text = null, double number = 0, DateTime moment = default, TimeSpan time = default, bool flag = false)
    {
        Kind = kind;
        Text = text;
        Number = number;
        DateTime = moment;
        Time = time;
        Boolean = flag;
    }

    /// <summary>What the cell holds.</summary>
    public DataListCellKind Kind { get; }

    /// <summary>The text of a <see cref="DataListCellKind.Text"/> cell; <see langword="null"/> for the other kinds.</summary>
    public string? Text { get; }

    /// <summary>The number of a <see cref="DataListCellKind.Number"/> cell.</summary>
    public double Number { get; }

    /// <summary>The flag of a <see cref="DataListCellKind.Boolean"/> cell.</summary>
    public bool Boolean { get; }

    /// <summary>The day of a <see cref="DataListCellKind.Date"/> cell (at midnight), or the date and time of a <see cref="DataListCellKind.DateTime"/> cell.</summary>
    public DateTime DateTime { get; }

    /// <summary>The time of a <see cref="DataListCellKind.Time"/> cell: a time of day, or a duration.</summary>
    public TimeSpan Time { get; }

    /// <summary>An empty cell.</summary>
    public static DataListCellValue Empty => default;

    /// <summary>A text cell; an empty cell for <see langword="null"/>.</summary>
    /// <param name="text">The text.</param>
    public static DataListCellValue FromText(string? text) => text is null ? default : new(DataListCellKind.Text, text);

    /// <summary>A number cell. A number that is not finite is written as its text.</summary>
    /// <param name="number">The number.</param>
    public static DataListCellValue FromNumber(double number) =>
        double.IsFinite(number) ? new(DataListCellKind.Number, number: number) : new(DataListCellKind.Text, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>A boolean cell.</summary>
    /// <param name="value">The flag.</param>
    public static DataListCellValue FromBoolean(bool value) => new(DataListCellKind.Boolean, flag: value);

    /// <summary>A calendar day.</summary>
    /// <param name="date">The day.</param>
    public static DataListCellValue FromDate(DateOnly date) => new(DataListCellKind.Date, moment: date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified));

    /// <summary>A date and a time of day, written as the clock shows it (its <see cref="System.DateTime.Kind"/> is not converted).</summary>
    /// <param name="value">The date and time.</param>
    public static DataListCellValue FromDateTime(DateTime value) => new(DataListCellKind.DateTime, moment: value);

    /// <summary>A time of day or a duration. A negative duration is written as its text.</summary>
    /// <param name="time">The time.</param>
    public static DataListCellValue FromTime(TimeSpan time) =>
        time < TimeSpan.Zero ? new(DataListCellKind.Text, time.ToString("c", CultureInfo.InvariantCulture)) : new(DataListCellKind.Time, time: time);

    /// <summary>
    /// The cell of a typed value: numbers, booleans, dates (<see cref="System.DateTime"/>, <see cref="DateTimeOffset"/> at its own offset, <see cref="DateOnly"/>) and times
    /// (<see cref="TimeOnly"/>, <see cref="TimeSpan"/>) keep their kind; anything else (text, enums, GUIDs, objects) becomes the text <paramref name="format"/> gives it,
    /// as a table cell shows it.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="format">The format of the text of a value that is not a number, a boolean, a date or a time.</param>
    /// <param name="provider">The culture of that text.</param>
    public static DataListCellValue From<T>(T value, string? format = null, IFormatProvider? provider = null) => value switch
    {
        null => default,
        string text => FromText(text),
        bool flag => FromBoolean(flag),
        byte n => FromNumber(n),
        sbyte n => FromNumber(n),
        short n => FromNumber(n),
        ushort n => FromNumber(n),
        int n => FromNumber(n),
        uint n => FromNumber(n),
        long n => FromNumber(n),
        ulong n => FromNumber(n),
        float n => FromNumber(n),
        double n => FromNumber(n),
        decimal n => FromNumber((double)n),
        Half n => FromNumber((double)n),
        DateTime moment => FromDateTime(moment),
        DateTimeOffset moment => FromDateTime(moment.DateTime),
        DateOnly day => FromDate(day),
        TimeOnly time => FromTime(time.ToTimeSpan()),
        TimeSpan time => FromTime(time),
        _ => FromText(FormatText(value, format, provider)),
    };

    // An enum or a GUID formatted with a number format ("N2") throws: the column format is meant for its numbers, so the default text of the value is written instead.
    private static string? FormatText(object value, string? format, IFormatProvider? provider)
    {
        if (value is not IFormattable formattable) return value.ToString();
        try
        {
            return formattable.ToString(string.IsNullOrEmpty(format) ? null : format, provider);
        }
        catch (FormatException)
        {
            return formattable.ToString(null, provider);
        }
    }
}

/// <summary>Reads the typed value of a field of a schema for an export, which a schema only gives as text and as a number.</summary>
internal sealed class DataListFieldValueReader<T>(DataListSchema<T> schema, string key, string? format)
{
    // How the values of the field are read once the first one told: they are all of the field's type.
    private enum Mode { Unknown, Number, Boolean, Date, DateTime, Time, Text }

    private Mode _mode;

    public DataListCellValue Read(T item, CultureInfo culture)
    {
        if (_mode == Mode.Unknown) _mode = Detect(item);
        switch (_mode)
        {
            case Mode.Number:
                if (schema.Rows.TryReadNumber(item, key, out var number)) return DataListCellValue.FromNumber((double)number);
                return Text(item, culture);
            case Mode.Boolean:
                return schema.Rows.FormatField(item, key, null, CultureInfo.InvariantCulture) is { } flag && bool.TryParse(flag, out var b) ? DataListCellValue.FromBoolean(b) : Text(item, culture);
            case Mode.Date or Mode.DateTime or Mode.Time:
                return RoundTrip(item) ?? Text(item, culture);
            default:
                return Text(item, culture);
        }
    }

    private DataListCellValue Text(T item, CultureInfo culture) => DataListCellValue.FromText(schema.Rows.FormatField(item, key, format, culture));

    private Mode Detect(T item)
    {
        if (schema.Rows.FormatField(item, key, null, CultureInfo.InvariantCulture) is not { } plain) return Mode.Unknown;
        if (schema.Rows.TryReadNumber(item, key, out _)) return Mode.Number;
        if (!schema.Rows.HasStructuredValueFor(item, key)) return Mode.Text;
        if (bool.TryParse(plain, out _)) return Mode.Boolean;
        return RoundTrip(item) is { } value ? value.Kind switch
        {
            DataListCellKind.Date => Mode.Date,
            DataListCellKind.Time => Mode.Time,
            _ => Mode.DateTime,
        } : Mode.Text;
    }

    // Dates and times write their round-trip text ("o") in the invariant culture, which says which type they are; a GUID or a duration refuses that format.
    private DataListCellValue? RoundTrip(T item)
    {
        string? text;
        try
        {
            text = schema.Rows.FormatField(item, key, "o", CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return null;
        }
        if (text is null) return DataListCellValue.Empty;
        var invariant = CultureInfo.InvariantCulture;
        if (text.Length == 10 && DateOnly.TryParseExact(text, "yyyy-MM-dd", invariant, DateTimeStyles.None, out var day)) return DataListCellValue.FromDate(day);
        if (!text.Contains('-', StringComparison.Ordinal) && TimeOnly.TryParseExact(text, "O", invariant, DateTimeStyles.None, out var time)) return DataListCellValue.FromTime(time.ToTimeSpan());
        if (DateTimeOffset.TryParseExact(text, "O", invariant, DateTimeStyles.None, out var moment) && text.Length > 27) return DataListCellValue.FromDateTime(moment.DateTime);
        if (DateTime.TryParseExact(text, "O", invariant, DateTimeStyles.RoundtripKind, out var local)) return DataListCellValue.FromDateTime(local);
        return null;
    }
}
