using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("+34 600 123 456", "+34600123456")]
    [InlineData("600-123-456", "600123456")]
    [InlineData("(600) 123.456", "600123456")]
    [InlineData("+1 415 555 0100", "+14155550100")]
    public void Create_normalizes(string input, string expected)
    {
        var phone = PhoneNumber.Create(input);

        Assert.Equal(expected, phone.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_empty(string? value)
    {
        Assert.Throws<ArgumentException>(() => PhoneNumber.Create(value!));
    }

    [Theory]
    [InlineData("123456")]         // demasiado corto
    [InlineData("12345678901234567890")] // demasiado largo
    [InlineData("abc1234567")]     // letras
    [InlineData("600123456x")]     // carácter no permitido
    [InlineData("++600123456")]    // + no inicial
    public void Create_rejects_invalid(string value)
    {
        Assert.Throws<ArgumentException>(() => PhoneNumber.Create(value));
    }
}
