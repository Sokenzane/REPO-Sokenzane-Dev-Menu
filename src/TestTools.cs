using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace DevHub
{
    /// <summary>
    /// Player test tools for the local player: god mode, can't die, fast regen, untargetable,
    /// infinite stamina, full heal and a damage meter. Nothing is saved: everything is off after a restart.
    /// </summary>
    internal sealed class TestTools : MonoBehaviour
    {
        public static bool God, CantDie, Untargetable, Stamina, Meter;
        static readonly int[] RegenRates = { 0, 5, 10, 25, 50, 100 };
        static int _regenIndex;
        /// <summary>HP per second, 0 when off.</summary>
        public static int RegenRate => RegenRates[_regenIndex];
        public static void StepRegen(int step) => _regenIndex = Mathf.Clamp(_regenIndex + step, 0, RegenRates.Length - 1);

        // Damage meter (local player only).
        struct Hit { public float Time; public int Damage; public string Source; public bool Absorbed; }
        static readonly List<Hit> Hits = new List<Hit>();
        static int _total, _absorbed, _biggest, _count, _savedDeaths;
        static float _peakDps, _since = -1f;
        const float DpsWindow = 5f;

        float _regenAcc;
        static GUIStyle _text, _title, _small;
        static Texture2D _bg;
        static int _builtFor = -1;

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

        public static void ResetMeter()
        {
            Hits.Clear();
            _total = _absorbed = _biggest = _count = _savedDeaths = 0;
            _peakDps = 0f;
            _since = -1f;
        }

        // =====================================================================

        void Update()
        {
            try { ApplyEffects(); }
            catch (Exception e) { Plugin.Log.LogWarning("Test tools: " + e.Message); }
        }

        public static void ToggleUntargetable()
        {
            Untargetable = !Untargetable;
            if (Untargetable) Unseen.Patch();
            SetNoVision(Untargetable);
        }

        void ApplyEffects()
        {
            var me = PlayerAvatar.instance;
            if (!me) return;
            if (RegenRate > 0 && me.playerHealth && !me.deadSet && me.playerHealth.health < me.playerHealth.maxHealth)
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

        // =====================================================================

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !ModConfig.Enabled.Value) return;
            if (!Meter) return;
            BuildStyles();
            DrawMeter(Screen.height / 1080f);
        }

        static readonly Color Accent = new Color(.55f, .85f, 1f);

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

        internal static void FlightPanel(GUIContent content)
        {
            BuildStyles();
            float s = Screen.height / 1080f;
            float width = Mathf.Min(Screen.width, _text.CalcSize(content).x + 24f * s);
            var panel = new Rect((Screen.width - width) / 2f, 10f * s, width, 36f * s);
            GUI.DrawTexture(panel, _bg);
            panel.x += 12f * s;
            panel.y += 6f * s;
            GUI.Label(panel, content, _text);
        }

        static void BuildStyles()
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
