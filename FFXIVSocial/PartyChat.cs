using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVSocial.Core;

namespace FFXIVSocial;

internal static class PartyChat
{
    // Called on the framework thread only, after an explicit user command.
    internal static unsafe void Send(string message)
    {
        var error = MessageRules.Validate(message);
        if (error is not null)
            throw new ArgumentException(error, nameof(message));

        var module = UIModule.Instance();
        if (module == null)
            throw new InvalidOperationException("O chat do jogo não está disponível.");

        var text = Utf8String.FromString("/p " + message.Trim());
        try
        {
            var original = text->ToString();
            text->SanitizeString((AllowedEntities)0x27F);
            if (!string.Equals(original, text->ToString(), StringComparison.Ordinal))
                throw new ArgumentException("A frase contém caracteres que o chat do jogo não aceita.");
            module->ProcessChatBoxEntry(text);
        }
        finally
        {
            text->Dtor(true);
        }
    }
}
