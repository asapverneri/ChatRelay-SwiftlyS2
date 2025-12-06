using System;
using System.Collections.Generic;
using System.Text;

namespace ChatRelay;
public class PluginConfig
{
    public bool IgnoreCommands { get; set; } = true;

    public bool OnlyShowCommands { get; set; } = true;

    public string DiscordWebhook { get; set; } = "";

    public string EmbedFooter { get; set; } = "ChatRelay (1.0.0) by verneri";
}
