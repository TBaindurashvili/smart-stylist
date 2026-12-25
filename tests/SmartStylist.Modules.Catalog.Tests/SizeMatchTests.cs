using SmartStylist.Modules.Catalog.Reporting;
using Xunit;

namespace SmartStylist.Modules.Catalog.Tests;

public sealed class SizeMatchTests
{
    [Theory]
    [InlineData("M", "M", SizeFit.Available)]
    [InlineData("M", "Medium", SizeFit.Available)]
    [InlineData("XL", "Extra Large", SizeFit.Available)]
    [InlineData("XXL", "2XL", SizeFit.Available)]
    [InlineData("M", "M - 40", SizeFit.Available)]
    [InlineData("XS", "XS - 36", SizeFit.Available)]
    [InlineData("M", "L", SizeFit.NotAvailable)]
    [InlineData("XS", "M - 40", SizeFit.NotAvailable)]
    public void Letter_sizes_match_by_meaning(string mine, string label, SizeFit expected) =>
        Assert.Equal(expected, SizeMatch.Fit(mine, label));

    [Theory]
    [InlineData("W36 L34", "W36 L34", SizeFit.Available)]
    [InlineData("W36 L34", "36x34", SizeFit.Available)]
    [InlineData("W36 L34", "36/34", SizeFit.Available)]
    [InlineData("36x34", "36/34", SizeFit.Available)]
    [InlineData("W36 L34", "36x32", SizeFit.NotAvailable)]
    [InlineData("W36 L34", "W38 L34", SizeFit.NotAvailable)]
    public void Waist_and_length_match_in_any_written_form(string mine, string label, SizeFit expected) =>
        Assert.Equal(expected, SizeMatch.Fit(mine, label));

    [Theory]
    [InlineData("EU 44", "EU 44", SizeFit.Available)]
    [InlineData("EU 44-45", "EU 44", SizeFit.Available)]
    [InlineData("EU 44", "EU 44-45", SizeFit.Available)]
    [InlineData("EU 44-45", "EU 46", SizeFit.NotAvailable)]
    [InlineData("EU 44-45", "EU 43", SizeFit.NotAvailable)]
    public void Shoe_ranges_match_within_the_eu_system(string mine, string label, SizeFit expected) =>
        Assert.Equal(expected, SizeMatch.Fit(mine, label));

    [Theory]
    [InlineData("EU 44-45", "US 6")]
    [InlineData("EU 44-45", "6")]
    [InlineData("EU 44-45", "UK 9.5")]
    [InlineData("EU 44-45", "W5")]
    [InlineData("EU 44-45", "")]
    [InlineData("EU 44-45", null)]
    [InlineData("M", "17.5")]
    [InlineData("M", "17.5 / 34")]
    [InlineData("M", "W32 L32")]
    [InlineData("W32 L32", "M")]
    [InlineData(null, "M")]
    [InlineData("", "M")]
    public void Different_or_unclear_systems_are_unknown_never_converted(string? mine, string? label) =>
        Assert.Equal(SizeFit.Unknown, SizeMatch.Fit(mine, label));

    [Theory]
    [InlineData("One Size")]
    [InlineData("One size")]
    [InlineData("OS")]
    [InlineData("OSFA")]
    public void One_size_accessories_are_available(string label)
    {
        Assert.Equal(SizeFit.Available, SizeMatch.Fit("M", label));
        Assert.Equal(SizeFit.Available, SizeMatch.Fit(null, label));
    }
}
