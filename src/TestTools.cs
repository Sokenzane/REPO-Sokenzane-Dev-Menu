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

        enum Row { God, CantDie, Regen, Untargetable, Stamina, Heal, Meter, Reset, Count }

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
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Press((Row)_row);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Test tools: " + e.Message); }
        }

        void Press(Row r)
        {
            switch (r)
            {
                case Row.God: God = !God; break;
                case Row.CantDie: CantDie = !CantDie; break;
                case Row.Regen: Regen = !Regen; break;
                case Row.Untargetable: Untargetable = !Untargetable; SetNoVision(Untargetable); break;
                case Row.Stamina: Stamina = !Stamina; break;
                case Row.Heal:
                    var h = PlayerAvatar.instance ? PlayerAvatar.instance.playerHealth : null;
                    if (h) h.Heal(h.maxHealth, true);
                    break;
                case Row.Meter: Meter = !Meter; break;
                case Row.Reset: ResetMeter(); break;
            }
        }

        float _visionCheck;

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

            // The game rebuilds its list each level: put us back in it once a second.
            if (Untargetable && Time.unscaledTime >= _visionCheck)
            {
                _visionCheck = Time.unscaledTime + 1f;
                SetNoVision(true);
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

        static string OnOff(bool v) => v ? Lang.T("<color=#7CFF8A>ON</color>", "<color=#7CFF8A>OUI</color>") : Lang.T("<color=#9A9A9A>off</color>", "<color=#9A9A9A>non</color>");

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
                Lang.T("God mode: no damage at all", "God mode : aucun dégât") + "   " + OnOff(God),
                Lang.T("Can't die: take damage, never below 1 HP", "Immortel : prendre les dégâts, jamais sous 1 PV") + "   " + OnOff(CantDie),
                Lang.T($"Fast regen: +{RegenRate} HP/s  (Left/Right)", $"Régén rapide : +{RegenRate} PV/s  (Gauche/Droite)") + "   " + OnOff(Regen),
                Lang.T("Untargetable: monsters don't see you", "Inciblable : les monstres ne te voient pas") + "   " + OnOff(Untargetable)
                    + (host ? "" : Lang.T("  <color=#FF9C8A>host only</color>", "  <color=#FF9C8A>hôte seulement</color>")),
                Lang.T("Infinite stamina", "Endurance infinie") + "   " + OnOff(Stamina),
                Lang.T("Heal to full", "Soin complet"),
                Lang.T("Damage meter on screen", "Compteur de dégâts à l'écran") + "   " + OnOff(Meter),
                Lang.T("Reset the damage meter", "Remettre le compteur à zéro"),
            };
            var lines = new List<(string, GUIStyle)> { (Lang.T("TEST TOOLS", "OUTILS DE TEST"), _title) };
            lines.Add((Lang.T("<color=#C9C9C9>For you only. Everything is off again after a restart.</color>",
                "<color=#C9C9C9>Pour toi seulement. Tout se coupe au redémarrage du jeu.</color>"), _small));
            lines.Add(("", _text));
            for (int i = 0; i < rows.Length; i++)
                lines.Add((i == _row ? $"<color=#FFD24A>> </color>{rows[i]}" : "   " + rows[i], _text));
            lines.Add(("", _text));
            lines.Add((Lang.T($"<color=#9A9A9A>Up/Down: choose   Enter: switch   {ModConfig.ToolsKey.Value}: close</color>",
                $"<color=#9A9A9A>Haut/Bas : choisir   Entrée : changer   {ModConfig.ToolsKey.Value} : fermer</color>"), _small));
            Panel(new Rect(20f * s, Screen.height * 0.18f, 600f * s, 0f), lines, s);
        }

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
            _title.normal.textColor = new Color(0.55f, 0.85f, 1f);
            _small = new GUIStyle(_text) { fontSize = Mathf.RoundToInt(13 * s) };
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                _bg.SetPixel(0, 0, new Color(0.04f, 0.04f, 0.08f, 0.82f));
                _bg.Apply();
            }
        }
    }
}
