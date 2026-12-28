using System;
using System.Collections.Generic;
using UnityEngine;

namespace DevHub
{
    /// <summary>The first page of the menu: tools that belong to no mod. Same shape as a mod's DevHubEntry.</summary>
    public static class TestToolsEntry
    {
        public static string Title => Lang.T("General tools", "Outils généraux");
        public static string Key => ModConfig.ToolsKey.Value;
        public static Color Accent => new Color(.55f, .85f, 1f);

        static readonly int[] Amounts = { 1, 10, 50, 100 }; // thousands
        static int _amount = 1;

        public static IEnumerable<Dictionary<string, object>> Commands
        {
            get
            {
                string Host() => SemiFunc.IsMasterClientOrSingleplayer() ? null : Lang.T("Host only.", "Hôte seulement.");

                yield return Switch("god", "players", "God mode: no damage at all", "God mode : aucun dégât", () => TestTools.God, () => TestTools.God = !TestTools.God);
                yield return Switch("cant-die", "players", "Can't die: never below 1 HP", "Immortel : jamais sous 1 PV", () => TestTools.CantDie, () => TestTools.CantDie = !TestTools.CantDie);
                yield return Switch("untargetable", "players", "Untargetable: monsters don't see you", "Inciblable : les monstres ne te voient pas", () => TestTools.Untargetable, TestTools.ToggleUntargetable, Host);
                yield return Switch("stamina", "players", "Infinite stamina", "Endurance infinie", () => TestTools.Stamina, () => TestTools.Stamina = !TestTools.Stamina);
                yield return Make("regen", "players", "Regeneration", "Régénération", null,
                    () => TestTools.RegenRate == 0 ? Lang.T("off", "non") : TestTools.RegenRate + Lang.T(" HP/s", " PV/s"), TestTools.StepRegen);
                yield return Make("heal", "players", "Heal to full", "Soin complet", Heal);
                yield return Make("dummies", "players", "Dummies (fake players)", "Mannequins (faux joueurs)", null,
                    () => Dummies.Count.ToString(), step => Dummies.SetCount(Dummies.Count + step), null, Dummies.Blocked);
                yield return Make("dummies-here", "players", "Bring the dummies here", "Ramener les mannequins ici",
                    () => Done(Dummies.Gather() > 0, "No living dummy.", "Aucun mannequin en vie."), blocked: AnyDummy);
                yield return Make("dummy-kill", "players", "Kill the nearest dummy", "Tuer le mannequin le plus proche",
                    () => Done(Dummies.KillNearest(), "No living dummy.", "Aucun mannequin en vie."), blocked: AnyDummy);
                yield return Make("dummies-revive", "players", "Revive the dead dummies", "Réanimer les mannequins morts",
                    () => Done(Dummies.ReviveAll() > 0, "No dead dummy.", "Aucun mannequin mort."), blocked: AnyDummy);

                yield return Make("monster", "monsters", "Call a test monster (harmless)", "Faire venir un monstre de test (inoffensif)",
                    () => Done(TestMonster.Call(), "It could not come.", "Il n'a pas pu venir."), () => TestMonster.Picked, TestMonster.Pick, null, TestMonster.Blocked);
                yield return Make("monster-remove", "monsters", "Remove the test monster", "Retirer le monstre de test",
                    () => Done(TestMonster.Remove(), "No test monster here.", "Pas de monstre de test ici."), blocked: TestMonster.Blocked);
                yield return Make("kill-nearest", "monsters", "Kill the nearest monster", "Tuer le monstre le plus proche",
                    () => LevelMonsters.KillNearest() ?? Lang.T("No monster is out.", "Aucun monstre n'est de sortie."), blocked: LevelMonsters.KillBlocked);
                yield return Make("empty-level", "monsters", "Empty the level of its monsters", "Vider le niveau de ses monstres",
                    () => Done(LevelMonsters.Clear(), "Not possible right now.", "Impossible pour le moment."), blocked: LevelMonsters.Blocked);
                yield return Make("fill-level", "monsters", "Fill the level again (new draw)", "Repeupler le niveau (nouveau tirage)",
                    () => Done(LevelMonsters.Fill(), "Not possible right now.", "Impossible pour le moment."), blocked: LevelMonsters.Blocked);

                yield return Make("shop-reroll", "items", "Reroll the shop items", "Retirer au sort les objets du magasin",
                    () => Done(ShopItems.Reroll(), "Not possible right now.", "Impossible pour le moment."), blocked: ShopItems.Blocked);

                yield return Make("money", "money", "Give the team money", "Donner de l'argent à l'équipe", GiveMoney,
                    () => Lang.T($"${Amounts[_amount]}K", $"{Amounts[_amount]}K $"), step => _amount = (_amount + step + Amounts.Length) % Amounts.Length, null, NoRun);
                yield return Switch("ghost", "moves", "Ghost: fly through walls", "Fantôme : voler à travers les murs",
                    () => Ghost.Flying, () => Ghost.Toggle(false), () => Ghost.Blocked(false));
                yield return Make("ghost-speed", "moves", "Flying speed", "Vitesse de vol", null,
                    () => Ghost.Speed, Ghost.Step);
                yield return Switch("freecam", "moves", "Free camera: the body stays here", "Caméra libre : le corps reste sur place",
                    () => Ghost.Detached, () => Ghost.Toggle(true), () => Ghost.Blocked(true));
                yield return Make("win", "moves", "Win the level, go to the shop", "Gagner le niveau, aller au magasin", GoToShop,
                    blocked: () => NoRun() ?? (SemiFunc.RunIsShop() ? Lang.T("Already in the shop.", "Déjà au magasin.")
                        : SemiFunc.RunIsLevel() || SemiFunc.RunIsLobby() ? null : Lang.T("Only from a level or the truck.", "Seulement depuis un niveau ou le camion.")));

                yield return Switch("meter", "display", "Damage meter on screen", "Compteur de dégâts à l'écran", () => TestTools.Meter, () => TestTools.Meter = !TestTools.Meter);
                yield return Make("meter-reset", "display", "Reset the damage meter", "Remettre le compteur à zéro", () => { TestTools.ResetMeter(); return Lang.T("Done.", "Fait."); });
            }
        }

        public static IEnumerable<string> Info
        {
            get
            {
                int dummies = Dummies.Count, alive = Dummies.Alive;
                if (dummies > 0) yield return Lang.T($"Dummies: {alive} alive, {dummies - alive} dead. They go away at the end of the level.",
                    $"Mannequins : {alive} en vie, {dummies - alive} mort(s). Ils partent à la fin du niveau.");
                yield return TestMonster.Status();
                yield return LevelMonsters.Status();
                yield return ShopItems.Status();
                yield return Lang.T("Switches are for you only, and off again after a restart.", "Les options sont pour toi seulement, et se coupent au redémarrage du jeu.");
            }
        }

        static Dictionary<string, object> Make(string id, string category, string en, string fr, Func<string> run,
            Func<string> value = null, Action<int> change = null, Func<bool> on = null, Func<string> blocked = null) =>
            new Dictionary<string, object>
            {
                ["id"] = id, ["category"] = category, ["label"] = (Func<string>)(() => Lang.T(en, fr)), ["run"] = run,
                ["value"] = value, ["change"] = change, ["on"] = on, ["blocked"] = blocked,
            };

        static Dictionary<string, object> Switch(string id, string category, string en, string fr, Func<bool> on, Action flip, Func<string> blocked = null) =>
            Make(id, category, en, fr, () => { flip(); return on() ? Lang.T("On.", "Activé.") : Lang.T("Off.", "Désactivé."); }, on: on, blocked: blocked);

        static string Done(bool ok, string en, string fr) => ok ? Lang.T("Done.", "Fait.") : Lang.T(en, fr);

        static string AnyDummy() => Dummies.Blocked() ?? (Dummies.Count == 0 ? Lang.T("No dummy yet: add some first.", "Pas encore de mannequin : ajoutes-en d'abord.") : null);

        static string Heal()
        {
            var h = PlayerAvatar.instance ? PlayerAvatar.instance.playerHealth : null;
            if (!h) return Lang.T("No player.", "Pas de joueur.");
            h.Heal(h.maxHealth, true);
            return Lang.T("Done.", "Fait.");
        }

        /// <summary>Why the run itself can't be changed right now, or null.</summary>
        static string NoRun() =>
            !RunManager.instance || !GameManager.instance || !StatsManager.instance || !PunManager.instance || SemiFunc.MenuLevel()
                ? Lang.T("Start a run first.", "Lance d'abord une partie.")
                : !SemiFunc.IsMasterClientOrSingleplayer() ? Lang.T("Host only.", "Hôte seulement.") : null;

        static string GiveMoney()
        {
            int k = Amounts[_amount];
            // A mod that keeps the team's money for a while (the casino table) takes it itself.
            if (!HubMenu.OfferMoney(k))
            {
                SemiFunc.StatSetRunCurrency(SemiFunc.StatGetRunCurrency() + k);
                if (CurrencyUI.instance) CurrencyUI.instance.FetchCurrency();
            }
            int now = SemiFunc.StatGetRunCurrency();
            return Lang.T($"The team has ${now}K.", $"L'équipe a {now}K $.");
        }

        /// <summary>Ends the level as a success and loads the shop, the same way as a finished level.</summary>
        static string GoToShop()
        {
            if (SemiFunc.RunIsLevel()) RunManager.instance.ChangeLevel(true, false);
            else RunManager.instance.ChangeLevel(false, false, RunManager.ChangeLevelType.Shop);
            return Lang.T("Loading the shop...", "Chargement du magasin...");
        }
    }
}
