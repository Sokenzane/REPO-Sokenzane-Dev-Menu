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
            ["HubKey"] = "Touche du menu",
            ["OneMenuAtATime"] = "Un seul menu à la fois",
            ["ShowHint"] = "Afficher le rappel",
            ["GhostKey"] = "Touche du mode fantôme",
            ["ToolsKey"] = "Touche des outils généraux",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["2. Test tools|GhostKey"] = "Touche qui active ou coupe le vol en mode fantôme sans ouvrir le menu.",
            ["1. General|Enabled"] = "Active ou coupe le menu.",
            ["1. General|HubKey"] = "Touche qui ouvre et ferme le menu.",
            ["1. General|OneMenuAtATime"] = "Seulement pour les mods qui ont leur propre menu : quand l'un s'ouvre, ferme les autres pour qu'ils ne se superposent jamais.",
            ["1. General|ShowHint"] = "Seulement pour les mods qui ont leur propre menu : affiche au-dessus un petit rappel de la touche F9.",
            ["2. Test tools|ToolsKey"] = "Touche qui ouvre le menu sur la page des outils généraux (god mode, monstres, argent, compteur de dégâts...).",
        };
    }
}
