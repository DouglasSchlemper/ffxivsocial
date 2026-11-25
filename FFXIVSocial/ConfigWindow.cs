using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using FFXIVSocial.Core;

namespace FFXIVSocial;

internal sealed class ConfigWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private string greetingsText;
    private string farewellsText;
    private string status = "";
    private bool error;

    internal ConfigWindow(Plugin plugin) : base("FFXIV Social###FFXIVSocialConfig")
    {
        this.plugin = plugin;
        greetingsText = string.Join('\n', plugin.Config.Greetings);
        farewellsText = string.Join('\n', plugin.Config.Farewells);
        Size = new Vector2(650, 570);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(480, 420),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void Draw()
    {
        ImGui.TextWrapped("Um oi e um tchau diferentes, quando você quiser. Nada é enviado automaticamente.");
        ImGui.Spacing();
        ImGui.TextWrapped("Macros: /social hey e /social bye (ou /socialhey e /socialbye). O canal é sempre o grupo /p.");
        ImGui.Separator();

        var seconds = plugin.Config.CooldownSeconds;
        if (ImGui.SliderInt("Intervalo entre envios (s)", ref seconds, 2, 30))
        {
            plugin.Config.CooldownSeconds = seconds;
            plugin.Save();
        }

        if (ImGui.BeginTabBar("lists"))
        {
            if (ImGui.BeginTabItem("Oi"))
            {
                DrawList(true, ref greetingsText);
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Tchau"))
            {
                DrawList(false, ref farewellsText);
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
        }
        if (status.Length > 0)
            ImGui.TextColored(error ? new Vector4(1, .5f, .4f, 1) : new Vector4(.5f, 1, .65f, 1), status);
    }

    private void DrawList(bool greeting, ref string text)
    {
        ImGui.PushID(greeting ? "hey" : "bye");
        ImGui.TextWrapped("Uma frase por linha, em qualquer idioma. Sem /p. Linhas vazias e duplicadas são ignoradas.");
        var lines = MessageRules.ParseLines(text);
        ImGui.TextDisabled($"{lines.Count} frases · sorteio sem repetição · máximo de {MessageRules.MaxMessageBytes} bytes por frase");
        ImGui.InputTextMultiline("##phrases", ref text, 65536,
            new Vector2(-1, Math.Max(100, ImGui.GetContentRegionAvail().Y - 105)));

        if (ImGui.Button("Salvar lista"))
        {
            lines = MessageRules.ParseLines(text);
            var invalid = lines.Select((line, index) => (Index: index + 1, Error: MessageRules.Validate(line)))
                .FirstOrDefault(item => item.Error is not null);
            if (invalid.Error is not null)
            {
                error = true;
                status = $"Frase {invalid.Index}: {invalid.Error}";
            }
            else
            {
                // Persist first, then replace the editor text. Runtime lists only change on Save.
                var previous = greeting ? plugin.Config.Greetings : plugin.Config.Farewells;
                if (greeting) plugin.Config.Greetings = lines;
                else plugin.Config.Farewells = lines;
                try
                {
                    plugin.Save();
                    text = string.Join('\n', lines);
                    error = false;
                    status = lines.Count == 0 ? "Lista vazia salva. Nenhuma frase será enviada." : "Lista salva!";
                }
                catch (Exception ex)
                {
                    if (greeting) plugin.Config.Greetings = previous;
                    else plugin.Config.Farewells = previous;
                    Plugin.Log.Error(ex, "Falha ao salvar a lista.");
                    error = true;
                    status = "Não foi possível salvar. Suas alterações continuam no editor.";
                }
            }
        }
        ImGui.SameLine();
        if (ImGui.Button("Prévia local"))
            plugin.Preview(greeting);

        if (ImGui.Button("Colocar frases padrão no editor"))
        {
            text = string.Join('\n', greeting ? DefaultPhrases.Greetings() : DefaultPhrases.Farewells());
            error = false;
            status = "Padrões no editor. Clique em Salvar lista para aplicar.";
        }
        ImGui.TextDisabled("A prévia usa a lista salva e não altera o sorteio dos envios ao grupo.");
        ImGui.PopID();
    }

    public void Dispose() { }
}
