using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SwiftlyS2.Shared;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.Plugins;
using System.Text;

namespace ChatRelay;

[PluginMetadata(Id = "ChatRelay", Version = "1.0.0", Name = "ChatRelay", Author = "verneri", Description = "Chatlogging to discord")]
public partial class ChatRelay(ISwiftlyCore core) : BasePlugin(core) {

    private PluginConfig _config = null!;

    public override void Load(bool hotReload)
    {

        // Config
        const string ConfigFileName = "config.jsonc";
        const string ConfigSection = "ChatRelay";
        Core.Configuration
            .InitializeJsonWithModel<PluginConfig>(ConfigFileName, ConfigSection)
            .Configure(cfg => cfg.AddJsonFile(
                Core.Configuration.GetConfigPath(ConfigFileName),
                optional: false,
                reloadOnChange: true));

        ServiceCollection services = new();
        services.AddSwiftly(Core)
            .AddOptionsWithValidateOnStart<PluginConfig>()
            .BindConfiguration(ConfigSection);
        var provider = services.BuildServiceProvider();
        _config = provider.GetRequiredService<IOptions<PluginConfig>>().Value;

        // Event hooks
        Core.GameEvent.HookPost<EventPlayerChat>(OnPlayerChat);

        Core.Logger.LogInformation("Loaded");
    }

    public override void Unload() {

        
    }

    private HookResult OnPlayerChat(EventPlayerChat @event)
    {
        if (@event == null)
            return HookResult.Continue;
        var player = @event.Accessor.GetPlayer("userid");
        if (player == null || !player.IsValid || @event.Text == null)
            return HookResult.Continue;
        var playername = player.Controller.PlayerName;

        if (_config.IgnoreCommands)
        {
            if (@event.Text.Contains('!') || @event.Text.Contains('/'))
                return HookResult.Continue;
        }

        if (_config.OnlyShowCommands)
        {
            if (!@event.Text.Contains('!') && !@event.Text.Contains('/'))
                return HookResult.Continue;
        }

        string playerteam = "[ALL]";
        if (@event.TeamOnly)
        {
            switch ((Team)player.Controller.TeamNum)
            {
                case Team.T:
                    playerteam = "[T]";
                    break;
                case Team.CT:
                    playerteam = "[CT]";
                    break;
                case Team.Spectator:
                    playerteam = "[SPEC]";
                    break;
                case Team.None:
                    playerteam = "[NONE]";
                    break;
            }
        }

        _ = SendWebhookMessageAsEmbed(playername, @event.Text, playerteam, player.SteamID);

        return HookResult.Continue;
    }

    public async Task SendWebhookMessageAsEmbed(string playerName, string msg, string playerteam, ulong steamID)
    {
        using var httpClient = new HttpClient();
        var embed = new
        {
            title = playerName,
            url = $"https://steamcommunity.com/profiles/{steamID}",
            description = $"{playerteam}: {msg}",
            color = 16760667,
            footer = new
            {
                text = $"{_config.EmbedFooter}"
            }
        };

        var payload = new
        {
            embeds = new[] { embed }
        };

        var jsonPayload = Newtonsoft.Json.JsonConvert.SerializeObject(payload);
        var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        var response = await httpClient.PostAsync(_config.DiscordWebhook, content);

        if (!response.IsSuccessStatusCode)
        {
            Core.Logger.LogInformation($"Error while sending message to Discord! code: {response.StatusCode}");
        }
    }
} 