using System.Security.Cryptography;

namespace WiNGaT.Core;

public static class SecurityTools
{
    public const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    public const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    public const string Digits = "23456789";
    public const string Symbols = "!@#$%^&*()-_=+[]{};:,.?";

    public static string GeneratePassword(
        int length,
        bool useLower = true,
        bool useUpper = true,
        bool useDigits = true,
        bool useSymbols = true)
    {
        if (length < 4)
            throw new ArgumentOutOfRangeException(nameof(length), "Длина пароля должна быть не меньше 4.");

        var pools = new List<string>();
        if (useLower) pools.Add(Lowercase);
        if (useUpper) pools.Add(Uppercase);
        if (useDigits) pools.Add(Digits);
        if (useSymbols) pools.Add(Symbols);

        if (pools.Count == 0)
            throw new InvalidOperationException("Выберите хотя бы один набор символов.");

        var all = string.Concat(pools);
        var result = new char[length];

        for (var i = 0; i < pools.Count && i < length; i++)
            result[i] = pools[i][RandomNumberGenerator.GetInt32(pools[i].Length)];

        for (var i = pools.Count; i < length; i++)
            result[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

        for (var i = length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        return new string(result);
    }
}
