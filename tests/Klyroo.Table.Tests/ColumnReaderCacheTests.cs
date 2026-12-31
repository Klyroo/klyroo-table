using System.Linq.Expressions;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The reader of a column's Property is compiled once per chain of members, not once per expression object (a lambda in markup is a new one at every render of the parent).</summary>
public sealed class ColumnReaderCacheTests
{
    public sealed record Department(string Name, Person? Manager);
    public sealed record Person(string Name, Department? Department, int Age, int? Rank);

    private static Func<Expression<Func<Person, T>>, Func<Person, bool>?> NoCheck<T>() => _ => null;

    private static Expression<Func<Person, string>> DepartmentName() => p => p.Department!.Name;

    [Fact]
    public void Two_expressions_of_the_same_chain_share_one_reader()
    {
        var first = ColumnReaders<Person, string>.For(DepartmentName(), NoCheck<string>());
        var second = ColumnReaders<Person, string>.For(DepartmentName(), NoCheck<string>());

        Assert.NotSame(DepartmentName(), DepartmentName());
        Assert.Same(first.Read, second.Read);
        Assert.Equal("Sales", second.Read(new Person("Ann", new Department("Sales", null), 30, null)));
    }

    [Fact]
    public void Different_chains_and_conversions_are_different_readers()
    {
        var name = ColumnReaders<Person, string>.For(p => p.Name, NoCheck<string>());
        var managerName = ColumnReaders<Person, string>.For(p => p.Department!.Manager!.Name, NoCheck<string>());
        var age = ColumnReaders<Person, object>.For(p => p.Age, NoCheck<object>());
        var rank = ColumnReaders<Person, object>.For(p => p.Rank!, NoCheck<object>());
        var ann = new Person("Ann", new Department("Sales", new Person("Bob", null, 50, null)), 30, 2);

        Assert.NotSame(name.Read, managerName.Read);
        Assert.Equal("Ann", name.Read(ann));
        Assert.Equal("Bob", managerName.Read(ann));
        Assert.NotSame(age.Read, rank.Read);
        Assert.Equal(30, age.Read(ann));
        Assert.Equal(2, rank.Read(ann));
    }

    [Fact]
    public void An_expression_that_is_not_a_chain_of_members_is_compiled_as_written()
    {
        // A captured value is part of what the expression reads: two of them must not share a reader.
        Expression<Func<Person, string>> Suffixed(string suffix) => p => p.Name + suffix;
        var a = ColumnReaders<Person, string>.For(Suffixed("!"), NoCheck<string>());
        var b = ColumnReaders<Person, string>.For(Suffixed("?"), NoCheck<string>());
        var ann = new Person("Ann", null, 30, null);

        Assert.Equal("Ann!", a.Read(ann));
        Assert.Equal("Ann?", b.Read(ann));
        Assert.Null(MemberChain.Of(Suffixed("!")));
        var captured = new Person("Zed", null, 1, null);
        Assert.Null(MemberChain.Of((Expression<Func<Person, string>>)(p => captured.Name)));
        Assert.Null(MemberChain.Of((Expression<Func<Person, Person>>)(p => p)));
        Assert.Null(MemberChain.Of((Expression<Func<Person, string>>)(p => p.Name.ToUpperInvariant())));
    }

    [Fact]
    public void The_null_check_is_kept_with_the_reader()
    {
        var calls = 0;
        Func<Person, bool>? Check(Expression<Func<Person, string>> e)
        {
            calls++;
            return p => p.Department is null;
        }
        Expression<Func<Person, string>> ManagerPath() => p => p.Department!.Manager!.Department!.Name;
        var first = ColumnReaders<Person, string>.For(ManagerPath(), Check);
        var second = ColumnReaders<Person, string>.For(ManagerPath(), Check);

        Assert.Equal(1, calls);
        Assert.Same(first.HasNull, second.HasNull);
        Assert.True(second.HasNull!(new Person("Ann", null, 30, null)));
    }

    private struct Point
    {
        public int X { get; set; }
    }

    private class Animal
    {
        public virtual string Sound => "...";
        public string? Tag = "t";
    }

    private sealed class Dog : Animal
    {
        public override string Sound => "Woof";
    }

    [Fact]
    public void A_property_of_the_row_is_read_through_its_getter_without_compiling()
    {
        var getter = ColumnReaders<Person, string>.Getter(p => p.Name);
        Assert.NotNull(getter);
        Assert.Equal(typeof(Person).GetProperty(nameof(Person.Name))!.GetMethod, getter.Method);
        Assert.Equal(getter.Method, ColumnReaders<Person, string>.For(p => p.Name, ColumnReaders<Person, string>.NullCheck).Read.Method);
        // An overridden property answers for the type of the row, as the expression does.
        Assert.Equal("Woof", ColumnReaders<Animal, string>.Getter(a => a.Sound)!(new Dog()));

        // A path, a conversion, a field and a struct are compiled.
        Assert.Null(ColumnReaders<Person, string>.Getter(p => p.Department!.Name));
        Assert.Null(ColumnReaders<Person, object>.Getter(p => p.Age));
        Assert.Null(ColumnReaders<Animal, string?>.Getter(a => a.Tag));
        Assert.Null(ColumnReaders<Point, int>.Getter(p => p.X));
        Assert.Equal(3, ColumnReaders<Point, int>.For(p => p.X, ColumnReaders<Point, int>.NullCheck).Read(new Point { X = 3 }));
    }

    [Fact]
    public void A_null_row_has_no_value_for_a_property_of_the_row()
    {
        Assert.True(ColumnReaders<Person, string>.NullCheck(p => p.Name)!(null!));
        Assert.False(ColumnReaders<Person, string>.NullCheck(p => p.Name)!(new Person("Ann", null, 30, null)));
        Assert.Null(ColumnReaders<Point, int>.NullCheck(p => p.X));
    }
}
