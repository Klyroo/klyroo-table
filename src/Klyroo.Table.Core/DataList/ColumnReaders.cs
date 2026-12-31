using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Klyroo.Table;

/// <summary>
/// The compiled readers of the <c>Property</c> expressions that are a chain of members from the row (<c>e =&gt; e.Department.Name</c>), shared by every column with the same chain.
/// A lambda in markup is a new expression object at every render of the parent, so each render compiled the reader and the null check of every column again (a few hundred
/// microseconds each). A chain of members reads the same thing whatever object holds it; any other expression (a call, a captured variable, arithmetic) may not, and is compiled as
/// before. The cache holds one entry per distinct chain the app uses. A single property of the row (<c>e =&gt; e.Name</c>) is read through a delegate over its getter, which compiles nothing.
/// </summary>
internal static class ColumnReaders<TItem, TValue>
{
    private static readonly ConcurrentDictionary<MemberChain, (Func<TItem, TValue> Read, Func<TItem, bool>? HasNull)> Cache = new();

    public static (Func<TItem, TValue> Read, Func<TItem, bool>? HasNull) For(Expression<Func<TItem, TValue>> property, Func<Expression<Func<TItem, TValue>>, Func<TItem, bool>?> nullCheck)
    {
        if (MemberChain.Of(property) is not { } chain) return (property.Compile(), nullCheck(property));
        return Cache.GetOrAdd(chain, static (_, state) => (Getter(state.Property) ?? state.Property.Compile(), state.NullCheck(state.Property)), (Property: property, NullCheck: nullCheck));
    }

    /// <summary>
    /// The getter of a property the lambda reads straight from the row, as a delegate. Null for anything else: a longer path, a field, a conversion, a row that is a struct (its getter takes a reference).
    /// </summary>
    internal static Func<TItem, TValue>? Getter(Expression<Func<TItem, TValue>> property) =>
        typeof(TItem).IsClass && property.Body is MemberExpression { Member: PropertyInfo { GetMethod: { IsStatic: false } get } info } member
        && member.Expression == property.Parameters[0] && info.PropertyType == typeof(TValue)
            ? get.CreateDelegate<Func<TItem, TValue>>()
            : null;

    /// <summary>For a chain of members from the row (<c>e =&gt; e.Department.Manager.Name</c>): whether the row or a link before the last member is null. Null for any other expression.</summary>
    public static Func<TItem, bool>? NullCheck(Expression<Func<TItem, TValue>> property)
    {
        var body = property.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert) body = convert.Operand;
        var links = new List<Expression>();
        while (body is MemberExpression { Expression: { } owner })
        {
            links.Add(owner);
            body = owner;
        }
        if (links.Count == 0 || body != property.Parameters[0]) return null;
        // A member of the row itself: only the row can be null.
        if (links.Count == 1) return default(TItem) is null ? static item => item is null : null;
        Expression? test = null;
        // From the row outwards, so that each link is read only once the one before it is known not to be null.
        for (var i = links.Count - 1; i >= 0; i--)
        {
            var link = links[i];
            Expression? isNull = !link.Type.IsValueType
                ? Expression.ReferenceEqual(link, Expression.Constant(null, link.Type))
                : Nullable.GetUnderlyingType(link.Type) is not null ? Expression.Equal(link, Expression.Constant(null, link.Type)) : null;
            if (isNull is not null) test = test is null ? isNull : Expression.OrElse(test, isNull);
        }
        return test is null ? null : Expression.Lambda<Func<TItem, bool>>(test, property.Parameters).Compile();
    }

    /// <summary>An expression that calls <paramref name="read"/>, for the field a column without a <c>Property</c> describes.</summary>
    public static Expression<Func<TItem, TValue>> Calling(Func<TItem, TValue> read)
    {
        var item = Expression.Parameter(typeof(TItem), "item");
        return Expression.Lambda<Func<TItem, TValue>>(Expression.Invoke(Expression.Constant(read), item), item);
    }

    internal static int Count => Cache.Count;
}

/// <summary>
/// The setters of the <c>Property</c> expressions that end with a writable member (a property with a public <c>set</c>, not <c>init</c>, or a field that is not read-only) on a chain of members from the row
/// (<c>e =&gt; e.Address.City</c>): what an edited cell writes. Null for any other expression, or a row type that is a struct (a copy would be written).
/// </summary>
internal static class ColumnWriters<TItem, TValue>
{
    private static readonly ConcurrentDictionary<MemberChain, Action<TItem, TValue>?> Cache = new();

    public static Action<TItem, TValue>? For(Expression<Func<TItem, TValue>> property)
    {
        if (typeof(TItem).IsValueType || MemberChain.Of(property) is not { } chain) return null;
        return Cache.GetOrAdd(chain, static (_, p) => Compile(p), property);
    }

    private static Action<TItem, TValue>? Compile(Expression<Func<TItem, TValue>> property)
    {
        if (property.Body is not MemberExpression { Expression: { } owner } member || owner.Type.IsValueType && owner != property.Parameters[0]) return null;
        var writable = member.Member switch
        {
            PropertyInfo p => p.SetMethod is { IsPublic: true } set
                && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)),
            FieldInfo f => !f.IsInitOnly && !f.IsLiteral,
            _ => false,
        };
        if (!writable) return null;
        // The setter of a property of the row itself needs no compiled expression.
        if (owner == property.Parameters[0] && member.Member is PropertyInfo { SetMethod: { IsStatic: false } setter } own && own.PropertyType == typeof(TValue))
        {
            return setter.CreateDelegate<Action<TItem, TValue>>();
        }
        var value = Expression.Parameter(typeof(TValue), "value");
        return Expression.Lambda<Action<TItem, TValue>>(Expression.Assign(member, value), property.Parameters[0], value).Compile();
    }
}

/// <summary>The members (and plain conversions) an expression reads from its parameter, from the outside in; equal for two expressions that read the same chain.</summary>
internal sealed class MemberChain : IEquatable<MemberChain>
{
    private readonly object[] _links;
    private readonly int _hash;

    private MemberChain(object[] links)
    {
        _links = links;
        var hash = new HashCode();
        foreach (var link in links) hash.Add(link);
        _hash = hash.ToHashCode();
    }

    /// <summary>The chain of <paramref name="lambda"/>, or null when its body is not members of its only parameter (with conversions that call no operator).</summary>
    public static MemberChain? Of(LambdaExpression lambda)
    {
        if (lambda.Parameters.Count != 1) return null;
        var links = new List<object> { lambda.Parameters[0].Type, lambda.ReturnType };
        var body = lambda.Body;
        while (true)
        {
            switch (body)
            {
                case MemberExpression { Expression: { } owner } member:
                    links.Add(member.Member);
                    body = owner;
                    continue;
                case UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Method: null } convert:
                    links.Add(convert.NodeType);
                    links.Add(convert.Type);
                    body = convert.Operand;
                    continue;
            }
            break;
        }
        return body == lambda.Parameters[0] && links.Count > 2 ? new MemberChain([.. links]) : null;
    }

    public bool Equals(MemberChain? other) => other is not null && _hash == other._hash && _links.AsSpan().SequenceEqual(other._links);

    public override bool Equals(object? obj) => Equals(obj as MemberChain);

    public override int GetHashCode() => _hash;
}
