using Server.Marking;
using Xunit;

public sealed class CodeGeneratorTests
{
    [Fact]
    public void GeneratesGs1CodeWithValidGtinAndSerial()
    {
        var code = new CodeGenerator().Generate();
        Assert.Matches(@"^\(01\)[0-9]{14}\(21\)[0-9A-Z]{16}$", code);
        var gtin = code.Substring(4, 14);
        var sum = 0;
        for (var i = 0; i < 13; i++)
            sum += (gtin[12 - i] - '0') * (i % 2 == 0 ? 3 : 1);
        Assert.Equal((10 - sum % 10) % 10, gtin[13] - '0');
    }
}
