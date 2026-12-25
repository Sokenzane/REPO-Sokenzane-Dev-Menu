using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DevHub
{
    /// <summary>Listed in the hub like a mod's dev menu (see HubMenu.Scan).</summary>
    public static class TestToolsEntry
    {
        public static string Title => Lang.T("Test tools (god mode, damage meter)", "Outils de test (god mode, compteur de dégâts)");
        public static string Key => ModConfig.ToolsKey.Value;
        public static bool Open { get => TestTools.MenuOpen; set => TestTools.MenuOpen = value; }
    }

    /// <summary>
    /// Player test tools for the local player: god mode, can't die, fast regen, untargetable,
    /// infinite stamina, full heal and a damage meter. Nothing is saved: everything is off after a restart.
    /// </summary>
    internal sealed class TestTools : MonoBehaviour
    {
        public static bool MenuOpen;
        public static bool God, CantDie, Regen, Untargetable, Stamina, Meter;
        static readonly int[] RegenRates = { 5, 10, 25, 50, 100 };
        static int _regenIndex = 2;
        static int RegenRate => RegenRates[_regenIndex];

        // Damage meter (local player only).
        struct Hit { public float Time; public int Damage; public string Source; public bool Absorbed; }
        static readonly List<Hit> Hits = new List<Hit>();
        static int _total, _absorbed, _biggest, _count, _savedDeaths;
        static float _peakDps, _since = -1f;
        const float DpsWindow = 5f;

        int _row;
        float _regenAcc;
        Key _key = Key.Insert;
        string _keyRaw;
        GUIStyle _text, _title, _small;
        Texture2D _bg;
        int _builtFor = -1;

        enum Row { God, CantDie, Regen, Untargetable, Stamina, Heal, Meter, Reset, Dummies, KillDummy, ReviveDummies, Monster, RemoveMonster, KillNearest, ClearLevel, FillLevel, Count }

        public static void Patch(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(PlayerHealth), nameof(PlayerHealth.Hurt)),
                prefix: new HarmonyMethod(typeof(TestTools), nameof(HurtPrefix)) { priority = Priority.First });
            h.Patch(AccessTools.Method(typeof(PlayerAvatar), nameof(PlayerAvatar.PlayerDeath)),
                prefix: new HarmonyMethod(typeof(TestTools), nameof(DeathPrefix)) { priority = Priority.First });
        }

        static bool IsLocal(PlayerAvatar a) => a != null && a == PlayerAvatar.instance;

        static bool HurtPrefix(PlayerHealth __instance, ref int damage, int enemyIndex)
        {
            try
            {
                if (!IsLocal(__instance.playerAvatar) || damage <= 0) return true;
                // Same early exits as the game: only count hits that would really land.
                if (__instance.invincibleTimer > 0f || __instance.godMode || __instance.playerAvatar.deadSet) return true;
                if (GameManager.Multiplayer() && !__instance.photonView.IsMine) return true;
                if (!GameDirector.instance || GameDirector.instance.currentState != GameDirector.gameState.Main) return true;

                bool absorbed = God;
                Record(damage, enemyIndex, absorbed);
                if (God) return false;
                if (CantDie && damage >= __instance.health)
                {
                    damage = __instance.health - 1;
                    _savedDeaths++;
                    if (damage <= 0) return false;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Test tools (hurt): " + e.Message); }
            return true;
        }

        static bool DeathPrefix(PlayerAvatar __instance)
        {
            // Deaths that skip Hurt (pits, instant kills): blocked too.
            if (!IsLocal(__instance) || !(God || CantDie)) return true;
            _savedDeaths++;
            try { if (__instance.playerHealth.health <= 0) __instance.playerHealth.health = 1; } catch { }
            return false;
        }

        static void Record(int damage, int enemyIndex, bool absorbed)
        {
            string source = Lang.T("other (fall, item, explosion...)", "autre (chute, objet, explosion...)");
            if (enemyIndex >= 0)
            {
                try
                {
                    var enemy = SemiFunc.EnemyGetFromIndex(enemyIndex);
                    var parent = enemy ? enemy.GetComponentInParent<EnemyParent>() : null;
                    source = parent ? parent.enemyName : Lang.T("monster", "monstre") + " #" + enemyIndex;
                }
                catch { source = Lang.T("monster", "monstre") + " #" + enemyIndex; }
            }
            float now = Time.time;
            if (_since < 0f) _since = now;
            Hits.Add(new Hit { Time = now, Damage = damage, Source = source, Absorbed = absorbed });
            if (Hits.Count > 200) Hits.RemoveAt(0);
            _total += damage;
            if (absorbed) _absorbed += damage;
            _count++;
            _biggest = Mathf.Max(_biggest, damage);
            _peakDps = Mathf.Max(_peakDps, Dps(now));
        }

        static float Dps(float now)
        {
            int sum = 0;
            for (int i = Hits.Count - 1; i >= 0 && now - Hits[i].Time <= DpsWindow; i--) sum += Hits[i].Damage;
            return sum / DpsWindow;
        }

        static void ResetMeter()
        {
            Hits.Clear();
            _total = _absorbed = _biggest = _count = _savedDeaths = 0;
            _peakDps = 0f;
            _since = -1f;
        }

        // =====================================================================

        void Update()
        {
            try
            {
                ApplyEffects();
                if (!ModConfig.Enabled.Value) { MenuOpen = false; return; }
                var kb = Keyboard.current;
                if (kb == null || !NoTextInput()) return;
                if (_keyRaw != ModConfig.ToolsKey.Value)
                {
                    _keyRaw = ModConfig.ToolsKey.Value;
                    _key = KeyChoices.Parse(_keyRaw, Key.Insert);
                }
                if (kb[_key].wasPressedThisFrame) MenuOpen = !MenuOpen;
                if (!MenuOpen) return;
                int n = (int)Row.Count;
                if (kb.upArrowKey.wasPressedThisFrame) _row = (_row + n - 1) % n;
                if (kb.downArrowKey.wasPressedThisFrame) _row = (_row + 1) % n;
                if ((Row)_row == Row.Regen)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame) _regenIndex = Mathf.Max(0, _regenIndex - 1);
                    if (kb.rightArrowKey.wasPressedThisFrame) _regenIndex = Mathf.Min(RegenRates.Length - 1, _regenIndex + 1);
                }
                if ((Row)_row == Row.Dummies && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
                {
                    int before = Dummies.Count;
                    Dummies.SetCount(before + (kb.rightArrowKey.wasPressedThisFrame ? 1 : -1));
                    if (Dummies.Count != before) DevPanel.Remember(Lang.T("Test tools", "Outils de test"), Lang.T("Dummies: ", "Mannequins : ") + Dummies.Count);
                }
                if ((Row)_row == Row.Monster)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame) TestMonster.Pick(-1);
                    if (kb.rightArrowKey.wasPressedThisFrame) TestMonster.Pick(1);
                }
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Press((Row)_row);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Test tools: " + e.Message); }
        }

        void Press(Row r)
        {
            string detail = null;
            switch (r)
            {
                case Row.God: God = !God; break;
                case Row.CantDie: CantDie = !CantDie; break;
                case Row.Regen: Regen = !Regen; break;
                case Row.Untargetable: Untargetable = !Untargetable; if (Untargetable) Unseen.Patch(); SetNoVision(Untargetable); break;
                case Row.Stamina: Stamina = !Stamina; break;
                case Row.Heal:
                    var h = PlayerAvatar.instance ? PlayerAvatar.instance.playerHealth : null;
                    if (h) h.Heal(h.maxHealth, true);
                    break;
                case Row.Meter: Meter = !Meter; break;
                case Row.Reset: ResetMeter(); break;
                case Row.Dummies: if (Dummies.Gather() == 0) return; break;
                case Row.KillDummy: if (!Dummies.KillNearest()) return; break;
                case Row.ReviveDummies: if (Dummies.ReviveAll() == 0) return; break;
                case Row.Monster: if (!TestMonster.Call()) return; break;
                case Row.RemoveMonster: if (!TestMonster.Remove()) return; break;
                case Row.KillNearest:
                    detail = LevelMonsters.KillNearest();
                    if (detail == null) return;
                    break;
                case Row.ClearLevel: if (!LevelMonsters.Clear()) return; break;
                case Row.FillLevel: if (!LevelMonsters.Fill()) return; break;
            }
            DevPanel.Remember(Lang.T("Test tools", "Outils de test"), Command(r) + (detail == null ? "" : " (" + detail + ")"));
        }

        void ApplyEffects()
        {
            var me = PlayerAvatar.instance;
            if (!me) return;
            if (Regen && me.playerHealth && !me.deadSet && me.playerHealth.health < me.playerHealth.maxHealth)
            {
                _regenAcc += RegenRate * Time.deltaTime;
                if (_regenAcc >= 5f || (_regenAcc >= 1f && me.playerHealth.health + (int)_regenAcc >= me.playerHealth.maxHealth))
                {
                    int amount = (int)_regenAcc;
                    _regenAcc -= amount;
                    me.playerHealth.Heal(amount, false);
                }
            }
            else _regenAcc = 0f;

            if (Stamina && PlayerController.instance) PlayerController.instance.EnergyCurrent = PlayerController.instance.EnergyStart;

            // The game rebuilds its list each level: make sure we are always in it.
            if (Untargetable)
            {
                SetNoVision(true);
                Unseen.Hush(me);
            }
        }

        static void SetNoVision(bool on)
        {
            try
            {
                var me = PlayerAvatar.instance;
                if (!me || !EnemyDirector.instance || string.IsNullOrEmpty(me.steamID)) return;
                var list = EnemyDirector.instance.debugNoVision;
                if (on && !list.Contains(me.steamID)) list.Add(me.steamID);
                if (!on) list.Remove(me.steamID);
            }
            catch { }
        }

        static bool NoTextInput()
        {
            try { return SemiFunc.NoTextInputsActive(); }
            catch { return true; }
        }

        // =====================================================================

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !ModConfig.Enabled.Value) return;
            if (!MenuOpen && !Meter) return;
            BuildStyles();
            float s = Screen.height / 1080f;
            if (MenuOpen) DrawMenu(s);
            if (Meter) DrawMeter(s);
        }

        void DrawMenu(float s)
        {
            bool host = SemiFunc.IsMasterClientOrSingleplayer();
            var rows = new[]
            {
                DevPanel.Row.Toggle(Lang.T("God mode: no damage at all", "God mode : aucun dégât"), God),
                DevPanel.Row.Toggle(Lang.T("Can't die: take damage, never below 1 HP", "Immortel : prendre les dégâts, jamais sous 1 PV"), CantDie),
                DevPanel.Row.Toggle(Lang.T($"Fast regen: +{RegenRate} HP/s  (Left/Right)", $"Régén rapide : +{RegenRate} PV/s  (Gauche/Droite)"), Regen),
                DevPanel.Row.Toggle(Lang.T("Untargetable: monsters don't see you", "Inciblable : les monstres ne te voient pas")
                    + (host ? "" : Lang.T("  (host only)", "  (hôte seulement)")), Untargetable),
                DevPanel.Row.Toggle(Lang.T("Infinite stamina", "Endurance infinie"), Stamina),
                Lang.T("Heal to full", "Soin complet"),
                DevPanel.Row.Toggle(Lang.T("Damage meter on screen", "Compteur de dégâts à l'écran"), Meter),
                Lang.T("Reset the damage meter", "Remettre le compteur à zéro"),
                DevPanel.Row.Choice(Lang.T("Dummies: fake players  (Enter: bring them here)", "Mannequins : faux joueurs  (Entrée : les ramener ici)"), Dummies.Count.ToString()),
                Lang.T("Kill the nearest dummy", "Tuer le mannequin le plus proche"),
                Lang.T("Revive the dead dummies", "Réanimer les mannequins morts"),
                DevPanel.Row.Choice(Lang.T("Test monster: harmless, stands still  (Enter: bring it here)", "Monstre de test : inoffensif, immobile  (Entrée : le faire venir)"), TestMonster.Picked),
                Lang.T("Remove the test monster", "Retirer le monstre de test"),
                Lang.T("Kill the nearest monster", "Tuer le monstre le plus proche"),
                Lang.T("Empty the level of its monsters", "Vider le niveau de ses monstres"),
                Lang.T("Fill the level again (new draw)", "Repeupler le niveau (nouveau tirage)"),
            };
            int dummies = Dummies.Count, alive = Dummies.Alive;
            string key = ModConfig.ToolsKey.Value;
            DevPanel.Draw(Lang.T("Test tools", "Outils de test"), Accent, null, rows, _row,
                Warning((Row)_row), null,
                new[] { dummies == 0 ? null : Lang.T($"Dummies: {alive} alive, {dummies - alive} dead. They go away at the end of the level.",
                        $"Mannequins : {alive} en vie, {dummies - alive} mort(s). Ils partent à la fin du niveau."),
                    TestMonster.Status(),
                    LevelMonsters.Status(),
                    Lang.T("For you only. Everything is off again after a restart.", "Pour toi seulement. Tout se coupe au redémarrage du jeu.") },
                Lang.T($"Up/Down: choose   Enter: switch   {key}: close", $"Haut/Bas : choisir   Entrée : changer   {key} : fermer"));
        }

        /// <summary>Why the chosen line can't work right now, or null.</summary>
        static string Warning(Row r)
        {
            if (r >= Row.ClearLevel) return LevelMonsters.Blocked();
            if (r == Row.KillNearest) return LevelMonsters.KillBlocked();
            if (r >= Row.Monster) return TestMonster.Blocked();
            return r >= Row.Dummies ? Dummies.Blocked() : null;
        }

        static readonly Color Accent = new Color(.55f, .85f, 1f);

        static string Command(Row r)
        {
            switch (r)
            {
                case Row.God: return "God mode" + State(God);
                case Row.CantDie: return Lang.T("Can't die", "Immortel") + State(CantDie);
                case Row.Regen: return Lang.T("Fast regen", "Régén rapide") + State(Regen);
                case Row.Untargetable: return Lang.T("Untargetable", "Inciblable") + State(Untargetable);
                case Row.Stamina: return Lang.T("Infinite stamina", "Endurance infinie") + State(Stamina);
                case Row.Heal: return Lang.T("Heal to full", "Soin complet");
                case Row.Meter: return Lang.T("Damage meter", "Compteur de dégâts") + State(Meter);
                case Row.Dummies: return Lang.T("Dummies brought here", "Mannequins ramenés ici");
                case Row.KillDummy: return Lang.T("Kill a dummy", "Tuer un mannequin");
                case Row.ReviveDummies: return Lang.T("Revive the dummies", "Réanimer les mannequins");
                case Row.Monster: return Lang.T("Test monster: ", "Monstre de test : ") + TestMonster.Picked;
                case Row.RemoveMonster: return Lang.T("Remove the test monster", "Retirer le monstre de test");
                case Row.KillNearest: return Lang.T("Kill the nearest monster", "Tuer le monstre le plus proche");
                case Row.ClearLevel: return Lang.T("Empty the level", "Vider le niveau");
                case Row.FillLevel: return Lang.T("Fill the level again", "Repeupler le niveau");
                default: return Lang.T("Reset the damage meter", "Remettre le compteur à zéro");
            }
        }

        static string State(bool on) => on ? Lang.T("  ON", "  OUI") : Lang.T("  OFF", "  NON");

        void DrawMeter(float s)
        {
            float now = Time.time;
            float dps = Dps(now);
            float span = _since < 0f ? 0f : Mathf.Max(1f, now - _since);
            var lines = new List<(string, GUIStyle)> { (Lang.T("DAMAGE TAKEN", "DÉGÂTS REÇUS"), _title) };
            var me = PlayerAvatar.instance;
            if (me && me.playerHealth) lines.Add((Lang.T("HP", "PV") + $"  <b>{me.playerHealth.health}</b> / {me.playerHealth.maxHealth}", _text));
            lines.Add((Lang.T($"DPS (last {DpsWindow:0} s)", $"DPS ({DpsWindow:0} dernières s)") + $"  <b>{dps:0.0}</b>   " + Lang.T("peak", "pic") + $" {_peakDps:0.0}", _text));
            lines.Add((Lang.T("Total", "Total") + $"  <b>{_total}</b>   " + Lang.T("hits", "coups") + $" {_count}   " + Lang.T("biggest", "max") + $" {_biggest}", _text));
            lines.Add((Lang.T("Average", "Moyenne") + $"  {(_count == 0 ? 0f : _total / (float)span):0.0} " + Lang.T("per second since the first hit", "par seconde depuis le 1er coup"), _small));
            if (_absorbed > 0) lines.Add((Lang.T($"Absorbed by god mode: {_absorbed}", $"Absorbés par le god mode : {_absorbed}"), _small));
            if (_savedDeaths > 0) lines.Add((Lang.T($"Deaths avoided: {_savedDeaths}", $"Morts évitées : {_savedDeaths}"), _small));
            if (Hits.Count > 0)
            {
                lines.Add(("", _small));
                foreach (var h in Hits.Skip(Math.Max(0, Hits.Count - 6)).Reverse())
                    lines.Add(($"<color=#FF9C8A>-{h.Damage}</color>  {h.Source}  <color=#9A9A9A>{now - h.Time:0.0} s{(h.Absorbed ? " (god)" : "")}</color>", _small));
            }
            float w = 340f * s;
            Panel(new Rect(Screen.width - w - 20f * s, Screen.height * 0.30f, w, 0f), lines, s);
        }

        void Panel(Rect r, List<(string text, GUIStyle style)> lines, float s)
        {
            float h = 20f * s;
            foreach (var (_, st) in lines) h += st.fontSize * 1.4f;
            r.height = h;
            GUI.DrawTexture(r, _bg);
            float y = r.y + 10f * s;
            foreach (var (text, st) in lines)
            {
                float lh = st.fontSize * 1.4f;
                GUI.Label(new Rect(r.x + 12f * s, y, r.width - 24f * s, lh * 1.2f), text, st);
                y += lh;
            }
        }

        void BuildStyles()
        {
            if (_text != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = Screen.height / 1080f;
            _text = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), richText = true, wordWrap = false, clipping = TextClipping.Clip };
            _text.normal.textColor = Color.white;
            _title = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold };
            _title.normal.textColor = Accent;
            _small = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(13 * s) };
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(.055f, .06f, .075f, .94f));
                _bg.Apply();
            }
        }
    }
}
