using Dalamud.Configuration;
using FFXIVSocial.Core;

namespace FFXIVSocial;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public int CooldownSeconds { get; set; } = 3;
    public List<string> Greetings { get; set; } = DefaultPhrases.Greetings();
    public List<string> Farewells { get; set; } = DefaultPhrases.Farewells();

    public void Normalize()
    {
        CooldownSeconds = Math.Clamp(CooldownSeconds, 2, 30);
        // Preserve intentionally empty lists: an empty list must never send a fallback.
        Greetings ??= DefaultPhrases.Greetings();
        Farewells ??= DefaultPhrases.Farewells();
    }
}
