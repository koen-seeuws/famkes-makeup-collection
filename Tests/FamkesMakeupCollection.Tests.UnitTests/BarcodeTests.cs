using System.ComponentModel.DataAnnotations;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>What counts as a barcode. The browser app checks it too, and has to come to the same answer.</summary>
public class BarcodeTests
{
    [Theory]
    [InlineData("3614273955539", "3614273955539")]
    [InlineData(" 3 614273-95553 9 ", "3614273955539")]
    [InlineData("0012345678905", "0012345678905")] // Zeros at the start belong to it.
    [InlineData("12345678", "12345678")]
    [InlineData("12345678901234", "12345678901234")]
    public void A_barcode_is_read_ignoring_spaces_and_dashes(string text, string expected)
    {
        Barcode.TryParse(text, out var barcode).Should().BeTrue();
        barcode!.Value.Value.Should().Be(expected);
        Barcode.Parse(text).ToString().Should().Be(expected);

        BarcodeInput.TryNormalize(text, out var digits).Should().BeTrue();
        digits.Should().Be(expected);
        IsValidInForm(text).Should().BeTrue();
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789012345")]
    [InlineData("Velvet Lipstick")]
    [InlineData("12345678a")]
    [InlineData("12.345.678")]
    [InlineData("١٢٣٤٥٦٧٨")] // Digits, but not those of a barcode.
    public void Anything_else_is_not_a_barcode(string text)
    {
        Barcode.TryParse(text, out _).Should().BeFalse();
        FluentActions.Invoking(() => Barcode.Parse(text)).Should().Throw<ArgumentException>().WithMessage($"'{text}' is not a barcode.*");

        BarcodeInput.TryNormalize(text, out _).Should().BeFalse();
        IsValidInForm(text).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Nothing_is_not_a_barcode_either(string? text)
    {
        Barcode.TryParse(text, out _).Should().BeFalse();
        FluentActions.Invoking(() => Barcode.Parse(text)).Should().Throw<ArgumentException>();
        BarcodeInput.TryNormalize(text, out _).Should().BeFalse();
    }

    private static bool IsValidInForm(string text) => Validator.TryValidateProperty(text,
        new ValidationContext(new ProductFormModel()) { MemberName = nameof(ProductFormModel.Barcode) }, null);
}
