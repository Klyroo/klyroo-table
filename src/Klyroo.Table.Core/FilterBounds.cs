using Klyroo.Query;

namespace Klyroo.Table;

// Editors use scalar controls for both ends of a typed query range.
internal readonly record struct FilterBounds(FilterValue? From, FilterValue? To)
{
    internal static FilterBounds? Read(FilterValue? value) => value switch
    {
        FilterValue.NumberRange n => new(n.From is { } a ? new FilterValue.Number(a) : null, n.To is { } b ? new FilterValue.Number(b) : null),
        FilterValue.DateRange d => new(d.From is { } a ? new FilterValue.Date(a) : null, d.To is { } b ? new FilterValue.Date(b) : null),
        FilterValue.MomentRange m => new(m.From is { } a ? new FilterValue.Moment(a) : null, m.To is { } b ? new FilterValue.Moment(b) : null),
        _ => null,
    };

    internal static FilterValue Create(FilterValue? from, FilterValue? to) => (from, to) switch
    {
        (FilterValue.Number or null, FilterValue.Number or null) => new FilterValue.NumberRange((from as FilterValue.Number)?.Value, (to as FilterValue.Number)?.Value),
        (FilterValue.Date or null, FilterValue.Date or null) => new FilterValue.DateRange((from as FilterValue.Date)?.Value, (to as FilterValue.Date)?.Value),
        (FilterValue.Moment or null, FilterValue.Moment or null) => new FilterValue.MomentRange((from as FilterValue.Moment)?.Value, (to as FilterValue.Moment)?.Value),
        _ => throw new ArgumentException("Range bounds must have the same scalar type."),
    };
}
