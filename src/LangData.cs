using System.Collections.Generic;

namespace DevHub
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue",
            ["1. General"] = "1. Général",
            ["General"] = "Général",
            ["Enabled"] = "Activé",
            ["RewardK"] = "Récompense (K)",
            ["DevMenuEnabled"] = "Menu de test activé",
            ["DevMenuKey"] = "Touche du menu de test",
            ["Volume"] = "Volume",
            ["2. Test tools"] = "2. Outils de test",
            ["HubKey"] = "Touche du hub",
            ["OneMenuAtATime"] = "Un seul menu à la fois",
            ["ShowHint"] = "Afficher le rappel",
            ["ToolsKey"] = "Touche des outils de test",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Active ou coupe le hub.",
            ["1. General|HubKey"] = "Touche qui ouvre le hub. Appuyée dans un menu de dev, elle revient au hub.",
            ["1. General|OneMenuAtATime"] = "Quand un menu de dev s'ouvre (depuis le hub ou sa propre touche), ferme les autres pour qu'ils ne se superposent jamais.",
            ["1. General|ShowHint"] = "Quand un menu de dev est ouvert, affiche au-dessus un petit rappel de la touche du hub.",
            ["2. Test tools|ToolsKey"] = "Touche qui ouvre les outils de test (god mode, régén, compteur de dégâts...). Ils sont aussi listés dans le hub.",
        };
    }
}
