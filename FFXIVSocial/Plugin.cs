using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVSocial.Core;

namespace FFXIVSocial;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPartyList Party { get; private set; } = null!;
    [PluginService] internal static ICondition Conditions { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly WindowSystem windows = new("FFXIVSocial");
    private readonly ConfigWindow window;
    private readonly ShuffleBag greetings = new();
    private readonly ShuffleBag farewells = new();
    private readonly ShuffleBag greetingPreviews = new();
    private readonly ShuffleBag farewellPreviews = new();
    private readonly SendCooldown cooldown = new();
    private readonly List<string> registeredCommands = [];
    private bool disposed;

    internal Configuration Config { get; }

    public Plugin()
    {
        Config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Config.Normalize();
        window = new ConfigWindow(this);
        windows.AddWindow(window);

        try
        {
            Register("/social", "Abre as opções. Use: /social hey, bye, preview hey ou preview bye.");
            Register("/socialhey", "Envia uma saudação aleatória no grupo.");
            Register("/socialbye", "Envia uma despedida aleatória no grupo.");
            PluginInterface.UiBuilder.Draw += windows.Draw;
            PluginInterface.UiBuilder.OpenConfigUi += Open;
            PluginInterface.UiBuilder.OpenMainUi += Open;
        }
        catch
        {
            foreach (var command in registeredCommands)
                Commands.RemoveHandler(command);
            windows.RemoveAllWindows();
            window.Dispose();
            throw;
        }
    }

    private void Register(string command, string help)
    {
        if (!Commands.AddHandler(command, new CommandInfo(OnCommand) { HelpMessage = help }))
            throw new InvalidOperationException($"O comando {command} já está sendo usado por outro plugin.");
        registeredCommands.Add(command);
    }

    private void OnCommand(string command, string args)
    {
        // No background tasks, duty hooks, timers or delayed outgoing messages.
        Framework.RunOnFrameworkThread(() =>
        {
            if (disposed) return;
            var action = command switch
            {
                "/socialhey" => "hey",
                "/socialbye" => "bye",
                _ => args.Trim().ToLowerInvariant(),
            };
            switch (action)
            {
                case "": case "config": Open(); break;
                case "hey": Send(true); break;
                case "bye": Send(false); break;
                case "preview hey": Preview(true); break;
                case "preview bye": Preview(false); break;
                default: Print("Use /social hey, /social bye, /social preview hey ou /social preview bye."); break;
            }
        });
    }

    private void Send(bool greeting)
    {
        if (!ClientState.IsLoggedIn)
        {
            Print("Entre no jogo antes de enviar uma frase.");
            return;
        }
        if (Conditions[ConditionFlag.BetweenAreas] || Conditions[ConditionFlag.BetweenAreas51]
            || Conditions[ConditionFlag.WatchingCutscene] || Conditions[ConditionFlag.WatchingCutscene78]
            || Conditions[ConditionFlag.OccupiedInCutSceneEvent])
        {
            Print("Espere terminar o carregamento ou a cutscene e use o comando novamente.");
            return;
        }
        if (Party.Length < 2)
        {
            Print("Você precisa estar em um grupo. Para testar sem enviar, use /social preview hey ou bye.");
            return;
        }
        var wait = cooldown.SecondsRemaining(Config.CooldownSeconds);
        if (wait > 0)
        {
            Print($"Aguarde {Math.Ceiling(wait):0}s antes de enviar outra frase.");
            return;
        }
        var message = (greeting ? greetings : farewells).Next(greeting ? Config.Greetings : Config.Farewells);
        if (message is null)
        {
            Print("Essa lista não tem frases válidas. Abra /social para editá-la.");
            return;
        }
        try
        {
            PartyChat.Send(message);
            cooldown.MarkSent();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Não foi possível enviar a frase.");
            Print("Não foi possível enviar: " + ex.Message);
        }
    }

    internal void Preview(bool greeting)
    {
        var message = (greeting ? greetingPreviews : farewellPreviews)
            .Next(greeting ? Config.Greetings : Config.Farewells);
        Print(message is null ? "Essa lista não tem frases válidas."
            : $"Prévia local ({(greeting ? "oi" : "tchau")}): {message}");
    }

    internal static void Print(string text) => Chat.Print("[FFXIV Social] " + text);
    internal void Save() => PluginInterface.SavePluginConfig(Config);
    private void Open() => window.IsOpen = true;

    public void Dispose()
    {
        disposed = true;
        PluginInterface.UiBuilder.Draw -= windows.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= Open;
        PluginInterface.UiBuilder.OpenMainUi -= Open;
        foreach (var command in registeredCommands)
            Commands.RemoveHandler(command);
        windows.RemoveAllWindows();
        window.Dispose();
    }
}
