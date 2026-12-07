using System.Security.Cryptography;

namespace Server.Marking;

public sealed class CodeGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    // Пример GTIN-14 с контрольной цифрой. Код предназначен для демонстрации.
    private const string Gtin = "04601234567893";

    public string Generate()
    {
        var serial = new char[16];
        for (var i = 0; i < serial.Length; i++)
            serial[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return $"(01){Gtin}(21){new string(serial)}";
    }
}
