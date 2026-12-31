using YukkuriMovieMaker.Generator;
using YukkuriMovieMaker.Plugin;

namespace YMMTextJustification;

[AutoGenLocalizer]
partial class Texts : IPlugin
{
    // The generator supplies a fixed Japanese name. Hosts list plugins via IPlugin.
    string IPlugin.Name => LocalizerName;
}
