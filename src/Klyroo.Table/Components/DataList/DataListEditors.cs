using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Table;

/// <summary>The editors a typed column draws without an <c>EditTemplate</c>, chosen by the type of its value.</summary>
internal static class DataListEditors
{
    private enum Kind { None, Text, Number, Boolean, Date, DateTime, Enum }

    private static Kind KindOf(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(string)) return Kind.Text;
        if (t == typeof(bool)) return Kind.Boolean;
        if (t == typeof(DateOnly)) return Kind.Date;
        if (t == typeof(DateTime)) return Kind.DateTime;
        if (t.IsEnum) return Kind.Enum;
        return Type.GetTypeCode(t) is TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64
            or TypeCode.Single or TypeCode.Double or TypeCode.Decimal ? Kind.Number : Kind.None;
    }

    public static bool HasDefault(Type type) => KindOf(type) != Kind.None;

    public static RenderFragment? Default<TItem>(Type type, DataListEditCell<TItem> cell, KlyTableMessages messages, CultureInfo culture)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        var nullable = !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
        return KindOf(type) switch
        {
            Kind.Text => builder =>
            {
                builder.OpenComponent<KlyInput>(0);
                builder.AddComponentParameter(1, nameof(KlyInput.Value), cell.Draft as string);
                builder.AddComponentParameter(2, nameof(KlyInput.ValueChanged), EventCallback.Factory.Create<string?>(cell.Host, value => cell.SetDraft(value)));
                builder.AddComponentParameter(3, nameof(KlyInput.Size), KlySize.Sm);
                builder.AddAttribute(4, "autocomplete", "off");
                builder.AddMultipleAttributes(5, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            Kind.Number => builder =>
            {
                builder.OpenComponent<KlyInput>(0);
                builder.AddComponentParameter(1, nameof(KlyInput.Value), cell.Unreadable ?? (cell.Draft as IFormattable)?.ToString(null, culture));
                builder.AddComponentParameter(2, nameof(KlyInput.ValueChanged), EventCallback.Factory.Create<string?>(cell.Host, text => SetNumber(cell, text, underlying, nullable, culture)));
                builder.AddComponentParameter(3, nameof(KlyInput.Size), KlySize.Sm);
                builder.AddAttribute(4, "inputmode", "decimal");
                builder.AddAttribute(5, "autocomplete", "off");
                builder.AddMultipleAttributes(6, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            Kind.Boolean => builder =>
            {
                builder.OpenComponent<KlyCheckbox>(0);
                builder.AddComponentParameter(1, nameof(KlyCheckbox.Value), cell.Draft is true);
                builder.AddComponentParameter(2, nameof(KlyCheckbox.ValueChanged), EventCallback.Factory.Create<bool>(cell.Host, value => cell.SetDraft(value)));
                builder.AddMultipleAttributes(3, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            Kind.Date => builder =>
            {
                builder.OpenComponent<KlyInputDate<DateOnly?>>(0);
                builder.AddComponentParameter(1, nameof(KlyInputDate<DateOnly?>.Value), cell.Draft as DateOnly?);
                builder.AddComponentParameter(2, nameof(KlyInputDate<DateOnly?>.ValueChanged), EventCallback.Factory.Create<DateOnly?>(cell.Host, value =>
                {
                    if (value is null && !nullable) cell.SetUnreadable("");
                    else cell.SetDraft(value);
                }));
                builder.AddComponentParameter(3, nameof(KlyInputDate<DateOnly?>.Size), KlySize.Sm);
                builder.AddMultipleAttributes(4, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            Kind.DateTime => builder =>
            {
                builder.OpenComponent<KlyInputDate<DateTime?>>(0);
                builder.AddComponentParameter(1, nameof(KlyInputDate<DateTime?>.Value), cell.Draft as DateTime?);
                builder.AddComponentParameter(2, nameof(KlyInputDate<DateTime?>.ValueChanged), EventCallback.Factory.Create<DateTime?>(cell.Host, value =>
                {
                    if (value is null && !nullable) { cell.SetUnreadable(""); return; }
                    // The day changes, the time of the value stays.
                    cell.SetDraft(value is { } day && cell.Draft is DateTime old ? day.Date + old.TimeOfDay : value);
                }));
                builder.AddComponentParameter(3, nameof(KlyInputDate<DateTime?>.Size), KlySize.Sm);
                builder.AddMultipleAttributes(4, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            Kind.Enum => builder =>
            {
                var items = new List<IKlySelectItem<string>>();
                if (nullable) items.Add(new KlySelectItem("", ""));
                foreach (var name in Enum.GetNames(underlying)) items.Add(new KlySelectItem(name, DataListText.Humanize(name)));
                builder.OpenComponent<KlySelect<string>>(0);
                builder.AddComponentParameter(1, nameof(KlySelect<string>.Items), items);
                builder.AddComponentParameter(2, nameof(KlySelect<string>.Value), cell.Draft?.ToString() ?? "");
                builder.AddComponentParameter(3, nameof(KlySelect<string>.ValueChanged), EventCallback.Factory.Create<string?>(cell.Host, name =>
                    cell.SetDraft(string.IsNullOrEmpty(name) ? null : Enum.Parse(underlying, name))));
                builder.AddComponentParameter(4, nameof(KlySelect<string>.Size), KlySize.Sm);
                builder.AddMultipleAttributes(5, cell.FieldAttributes);
                builder.CloseComponent();
            }
            ,
            _ => null,
        };
    }

    // The text of a number field read in the culture of the page and converted to the type of the column; a text that is not a number of that type stays in the field and refuses to commit.
    private static void SetNumber<TItem>(DataListEditCell<TItem> cell, string? text, Type type, bool nullable, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            if (nullable) cell.SetDraft(null);
            else cell.SetUnreadable("");
            return;
        }
        if (decimal.TryParse(text, NumberStyles.Number, culture, out var number) || double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out var d) && Try(() => number = (decimal)d))
        {
            try
            {
                if (Type.GetTypeCode(type) is not (TypeCode.Single or TypeCode.Double or TypeCode.Decimal) && number != decimal.Truncate(number)) throw new FormatException();
                cell.SetDraft(Convert.ChangeType(number, type, culture));
                return;
            }
            catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
            {
            }
        }
        cell.SetUnreadable(text);

        static bool Try(Action action)
        {
            try { action(); return true; }
            catch (OverflowException) { return false; }
        }
    }
}
