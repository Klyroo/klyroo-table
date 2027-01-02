using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.UI;
using Xunit;

namespace Klyroo.Table.Tests;

public sealed partial class LocalizationTests
{
    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderPattern();

    private static string[] Placeholders(string text) =>
        PlaceholderPattern()
            .Matches(text)
            .Select(m => m.Value)
            .Order(StringComparer.Ordinal)
            .ToArray();

    [Fact]
    public void Every_locale_of_Klyroo_UI_has_a_complete_message_table()
    {
        Assert.Equal(
            KlyLocales.All.Select(l => l.Code).Order(StringComparer.OrdinalIgnoreCase),
            KlyTableLocales.Tables.Keys.Order(StringComparer.OrdinalIgnoreCase));

        var properties = typeof(KlyTableMessages).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        Assert.NotEmpty(properties);

        var english = KlyTableLocales.Tables["en"];
        var expectedPlaceholders = new Dictionary<string, string[]>(properties.Length, StringComparer.Ordinal);
        foreach (var property in properties)
        {
            Assert.Equal(typeof(string), property.PropertyType);
            var enValue = (string?)property.GetValue(english);
            Assert.False(string.IsNullOrWhiteSpace(enValue), $"en.{property.Name}");
            expectedPlaceholders[property.Name] = Placeholders(enValue!);
        }

        foreach (var (code, messages) in KlyTableLocales.Tables)
        {
            foreach (var property in properties)
            {
                var value = (string?)property.GetValue(messages);
                Assert.False(string.IsNullOrWhiteSpace(value), $"{code}.{property.Name}");

                var expected = expectedPlaceholders[property.Name];
                var actual = Placeholders(value!);
                Assert.True(
                    expected.SequenceEqual(actual),
                    $"{code}.{property.Name}: expected placeholders [{string.Join(", ", expected)}] but got [{string.Join(", ", actual)}] in \"{value}\"");

                if (expected.Length > 0)
                {
                    var maxIndex = expected.Select(p => int.Parse(p.AsSpan(1, p.Length - 2), CultureInfo.InvariantCulture)).Max();
                    var args = Enumerable.Range(0, maxIndex + 1).Select(i => (object)$"v{i}").ToArray();
                    var formatted = string.Format(CultureInfo.InvariantCulture, value!, args);
                    Assert.False(string.IsNullOrWhiteSpace(formatted), $"{code}.{property.Name}");
                }
            }
        }
    }

    [Fact]
    public void Every_non_English_table_translates_core_messages()
    {
        var english = KlyTableLocales.En;
        foreach (var (code, messages) in KlyTableLocales.Tables)
        {
            if (string.Equals(code, "en", StringComparison.OrdinalIgnoreCase))
                continue;

            Assert.NotEqual(english.NoResults, messages.NoResults);
            Assert.NotEqual(english.NoResultsDescription, messages.NoResultsDescription);
            Assert.NotEqual(english.Loading, messages.Loading);
            Assert.NotEqual(english.ClearSearch, messages.ClearSearch);
        }
    }

    [Fact]
    public void No_message_of_any_locale_holds_a_literal_unicode_escape()
    {
        var properties = typeof(KlyTableMessages).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var (code, messages) in KlyTableLocales.Tables)
        {
            foreach (var property in properties)
            {
                var value = (string?)property.GetValue(messages);
                Assert.DoesNotContain("\\u", value ?? string.Empty);
            }
        }
    }

    [Fact]
    public void Reviewed_codes_are_in_the_tables_and_include_English_French_and_German()
    {
        Assert.Contains("en", KlyTableLocales.ReviewedCodes);
        Assert.Contains("fr", KlyTableLocales.ReviewedCodes);
        Assert.Contains("de", KlyTableLocales.ReviewedCodes);
        Assert.All(KlyTableLocales.ReviewedCodes, code => Assert.True(KlyTableLocales.Tables.ContainsKey(code), code));
    }
}
