using System;
using System.Collections.Generic;
using System.Text;
using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Update;
namespace YMMTextJustification
{
    [PluginDetails(AuthorName = "はじめよう", ContentId = "nc518379")]
    public class YMMTextJustificationPlugin : IPlugin
    {
        public string Name => "YMMTextJustification";
        IPluginUpdater IPlugin.Updater { get; } =
            new GitHubReleasesPluginUpdater<YMMTextJustificationPlugin>(
                "hazimeyou", "YMMTextJustification");
    }
}
