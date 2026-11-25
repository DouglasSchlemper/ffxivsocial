using System.Globalization;
using System.Text;

namespace FFXIVSocial.Core;

public static class MessageRules
{
    // The client accepts 500 UTF-8 bytes; leave room for the channel prefix.
    public const int MaxMessageBytes = 480;

    public static string? Validate(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "A frase não pode ficar vazia.";
        if (message.TrimStart().StartsWith('/'))
            return "Escreva apenas a frase, sem /p ou outros comandos.";
        foreach (var rune in message.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                or UnicodeCategory.Surrogate || rune.Value is 0xFFFE or 0xFFFF)
                return "A frase contém quebra de linha ou caracteres de controle.";
        }
        // Reject malformed UTF-16 instead of sending replacement characters.
        try
        {
            if (new UTF8Encoding(false, true).GetByteCount(message) > MaxMessageBytes)
                return $"A frase deve ter no máximo {MaxMessageBytes} bytes em UTF-8.";
        }
        catch (EncoderFallbackException)
        {
            return "A frase contém um caractere inválido.";
        }
        return null;
    }

    public static List<string> ParseLines(string text) => text
        .Split('\n')
        .Select(line => line.Trim().TrimEnd('\r'))
        .Where(line => line.Length > 0)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}
