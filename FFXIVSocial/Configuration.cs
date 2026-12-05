using Dalamud.Configuration;
using FFXIVSocial.Core;
using Newtonsoft.Json;

namespace FFXIVSocial;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public int CooldownSeconds { get; set; } = 3;
    // Json.NET otherwise populates these initialized lists, resurrecting defaults
    // alongside the saved messages on every load. Empty saved lists must win too.
    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public List<string> Greetings { get; set; } = DefaultPhrases.Greetings();

    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public List<string> Farewells { get; set; } = DefaultPhrases.Farewells();

    public void Normalize()
    {
        CooldownSeconds = Math.Clamp(CooldownSeconds, 2, 30);
        // Preserve intentionally empty lists: an empty list must never send a fallback.
        Greetings ??= DefaultPhrases.Greetings();
        Farewells ??= DefaultPhrases.Farewells();
    }
}
