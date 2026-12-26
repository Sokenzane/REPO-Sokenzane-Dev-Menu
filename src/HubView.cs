using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DevHub
{
    /// <summary>Draws the F9 window. Its size never changes, so nothing jumps from one page to the next. Scales with the screen height.</summary>
    internal sealed class HubView
    {
        internal sealed class Group
        {
            public string Title;
            public List<Command> Commands;
        }

        internal sealed class Content
        {
            public bool ByMod, Editing;
            public string Title, Previous, Next, Warning, Status, Keys;
            public Color Accent;
            public List<Group> Groups = new List<Group>();
            public Command Selected;
            public List<string> Info = new List<string>();
        }

        static readonly Color Back = new Color(.055f, .06f, .075f, .95f);
        static readonly Color Band = new Color(.11f, .12f, .145f, 1f);
        static readonly Color Rule = new Color(1f, 1f, 1f, .10f);
        static readonly Color Ink = new Color(.07f, .07f, .085f);
        static readonly Color Body = new Color(.94f, .94f, .92f);
        static readonly Color Soft = new Color(.70f, .72f, .76f);
        static readonly Color Faint = new Color(.56f, .58f, .63f);
        static readonly Color Off = new Color(.45f, .47f, .50f);
        static readonly Color Good = new Color(.49f, 1f, .54f);
        static readonly Color Warn = new Color(1f, .61f, .54f);

        // At 1080p. The list and the facts under it share what is left of the height.
        const float Left = 20f, Top = .1556f, Width = 620f, Height = 772f, Pad = 14f;
        const float SortH = 36f, PageH = 46f, RowH = 28f, GroupH = 30f, LineH = 18f, Gap = 9f, MinInfo = 3 * LineH;

        GUIStyle _title, _row, _value, _small, _side, _tab, _wrap;
        Texture2D _pin;
        int _builtFor = -1;
        float _s;

        internal static string State(bool on) => on ? Lang.T("ON", "OUI") : Lang.T("OFF", "NON");

        internal void DrawHint()
        {
            Build();
            // Small tab above an older mod's own menu (they all start at 18% of the screen height).
            var tab = new Rect(Left * _s, Screen.height * .18f - 26f * _s, 260f * _s, 24f * _s);
            Fill(tab, Back);
            string key = ModConfig.HubKey.Value;
            Put(_small, new Rect(tab.x + 10f * _s, tab.y + 3f * _s, tab.width - 20f * _s, tab.height), Lang.T($"{key}: Sokenzane dev menu", $"{key} : menu dev Sokenzane"), Soft);
        }

        internal void Draw(Content c)
        {
            Build();
            float s = _s, x = Left * s, w = Mathf.Min(Width * s, Screen.width - x * 2f), pad = Pad * s, inner = w - pad * 2f;
            float y = Screen.height * Top, bottom = y + Height * s;
            Fill(new Rect(x, y, w, Height * s), Back);

            // Sorting
            float tabX = x + pad;
            foreach (bool byMod in new[] { true, false })
            {
                string text = byMod ? Lang.T("By mod", "Par mod") : Lang.T("By category", "Par catégorie");
                float tw = Wide(_tab, text);
                Put(_tab, new Rect(tabX, y, tw + 4f, SortH * s), text, c.ByMod == byMod ? Body : Faint);
                if (c.ByMod == byMod) Fill(new Rect(tabX, y + (SortH - 2f) * s, tw, 2f * s), c.Accent);
                tabX += tw + 22f * s;
            }
            Put(_value, new Rect(x + pad, y, inner, SortH * s), Lang.T("Backspace: change", "Retour arrière : changer le tri"), Faint, _small);
            y += SortH * s;

            // Page
            Fill(new Rect(x, y, w, PageH * s), Band);
            float titleW = Wide(_title, c.Title), sideW = (inner - titleW) / 2f - 12f * s;
            Put(_side, new Rect(x + pad, y, sideW, PageH * s), "<  " + c.Previous, Faint);
            Put(_side, new Rect(x + w - pad - sideW, y, sideW, PageH * s), c.Next + "  >", Faint, null, TextAnchor.MiddleRight);
            Put(_title, new Rect(x + pad, y, inner, PageH * s), c.Title, c.Accent);
            y += PageH * s + 6f * s;

            // From the bottom: keys, last commands, facts
            float line = LineH * s, gap = Gap * s;
            float at = bottom - gap - line;
            Put(_small, new Rect(x + pad, at, inner, line), c.Keys, Soft);
            at -= gap;
            Line(x + pad, at, inner);
            var past = History.All;
            at -= gap + line * 2f;
            for (int i = 0; i < 2 && i < past.Count; i++)
            {
                var e = past[past.Count - 1 - i];
                Put(_small, new Rect(x + pad, at + i * line, inner, line), $"{e[0]}   {e[1]}   {e[2]}{(e[3] == "1" ? "" : "  x" + e[3])}", Faint);
            }
            at -= gap;
            Line(x + pad, at, inner);

            float listH = 0f;
            foreach (var g in c.Groups) listH += (GroupH + g.Commands.Count * RowH) * s;
            float infoMax = Mathf.Max(MinInfo * s, at - gap * 2f - y - listH);
            var info = new List<(string text, Color color, float height)>();
            float infoH = 0f;
            void Note(string text, Color color)
            {
                if (string.IsNullOrEmpty(text)) return;
                float h = Mathf.Max(line, _wrap.CalcHeight(new GUIContent(text), inner));
                if (infoH + h > infoMax + 1f) return;
                info.Add((text, color, h));
                infoH += h;
            }
            Note(c.Warning, Warn);
            Note(c.Status, Good);
            foreach (var text in c.Info) Note(text, Soft);
            at -= gap + Mathf.Max(MinInfo * s, infoH);
            float infoY = at;
            foreach (var (text, color, h) in info) { Put(_wrap, new Rect(x + pad, infoY, inner, h), text, color); infoY += h; }
            at -= gap;
            Line(x + pad, at, inner);

            DrawList(c, new Rect(x, y, w, at - y), listH, pad);
        }

        /// <summary>Whole lines only. A long page scrolls to keep the chosen line near the middle.</summary>
        void DrawList(Content c, Rect area, float total, float pad)
        {
            float s = _s, offset = 0f;
            var rows = new List<(float y, float h, string group, Command command)>();
            float y = 0f, chosen = 0f;
            foreach (var g in c.Groups)
            {
                rows.Add((y, GroupH * s, g.Title, null));
                y += GroupH * s;
                foreach (var command in g.Commands)
                {
                    if (command == c.Selected) chosen = y;
                    rows.Add((y, RowH * s, null, command));
                    y += RowH * s;
                }
            }
            bool scrolls = total > area.height + 1f;
            if (scrolls)
            {
                float wanted = Mathf.Clamp(chosen - area.height / 2f, 0f, total - area.height);
                offset = rows.First(r => r.y >= wanted - .5f).y;
            }
            foreach (var r in rows)
            {
                if (r.y < offset - .5f || r.y + r.h > offset + area.height + .5f) continue;
                var at = new Rect(area.x, area.y + r.y - offset, area.width, r.h);
                if (r.command == null) Put(_small, new Rect(at.x + pad, at.y + 10f * s, at.width - pad * 2f, at.height - 10f * s), r.group, c.Accent);
                else DrawRow(r.command, at, pad, c);
            }
            if (!scrolls) return;
            Fill(new Rect(area.xMax - 6f * s, area.y + area.height * offset / total, 3f * s, area.height * area.height / total), Off);
        }

        void DrawRow(Command r, Rect at, float pad, Content c)
        {
            float s = _s;
            bool chosen = r == c.Selected, blocked = r.Blocked != null;
            if (chosen) Fill(at, c.Accent);
            var inside = new Rect(at.x + pad, at.y, at.width - pad * 2f, at.height);
            string value = r.HasSwitch ? State(r.On) : r.HasValue ? "<  " + r.Value + "  >" : null;
            float valueW = value == null ? 0f : Wide(_value, value) + 14f * s;
            float labelW = Mathf.Min(Wide(_row, r.Label) + 2f, inside.width - valueW - (Pins.Has(r) ? 20f * s : 0f));
            Put(_row, new Rect(inside.x, inside.y, labelW, inside.height), r.Label, chosen ? Ink : blocked ? Off : Body);
            if (Pins.Has(r)) Pin(new Rect(inside.x + labelW + 7f * s, at.y + (at.height - 11f * s) / 2f, 11f * s, 11f * s), chosen ? Ink : c.Accent);
            if (value == null) return;
            bool editing = chosen && c.Editing;
            if (editing) Fill(new Rect(inside.xMax - Wide(_value, value) - 8f * s, at.y + 2f * s, Wide(_value, value) + 16f * s, at.height - 4f * s), Ink);
            Put(_value, inside, value, editing ? c.Accent : chosen ? Ink : blocked ? Off : r.HasSwitch ? r.On ? Good : Soft : Body);
        }

        static float Wide(GUIStyle style, string text) => style.CalcSize(new GUIContent(text)).x;

        /// <summary>Text at a place. "like" borrows another style's font size, "anchor" replaces the style's own.</summary>
        static void Put(GUIStyle style, Rect at, string text, Color color, GUIStyle like = null, TextAnchor? anchor = null)
        {
            int size = style.fontSize;
            var weight = style.fontStyle;
            var align = style.alignment;
            if (like != null) { style.fontSize = like.fontSize; style.fontStyle = like.fontStyle; }
            if (anchor.HasValue) style.alignment = anchor.Value;
            style.normal.textColor = color;
            GUI.Label(at, text, style);
            style.fontSize = size;
            style.fontStyle = weight;
            style.alignment = align;
        }

        void Line(float x, float y, float width) => Fill(new Rect(x, y, width, Mathf.Max(1f, _s)), Rule);

        static void Fill(Rect at, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(at, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Pin(Rect at, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(at, _pin);
            GUI.color = old;
        }

        void Build()
        {
            if (_row != null && _builtFor == Screen.height) return;
            _builtFor = Screen.height;
            float s = _s = Screen.height / 1080f;
            GUIStyle Make(float size, FontStyle weight, TextAnchor anchor, bool wrap = false) => new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(size * s), fontStyle = weight, alignment = anchor, richText = false, wordWrap = wrap,
                clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
            };
            _title = Make(20f, FontStyle.Bold, TextAnchor.MiddleCenter);
            _row = Make(16f, FontStyle.Normal, TextAnchor.MiddleLeft);
            _value = Make(16f, FontStyle.Bold, TextAnchor.MiddleRight);
            _side = Make(14f, FontStyle.Normal, TextAnchor.MiddleLeft);
            _tab = Make(14f, FontStyle.Normal, TextAnchor.MiddleLeft);
            _small = Make(14f, FontStyle.Normal, TextAnchor.UpperLeft);
            _wrap = Make(14f, FontStyle.Normal, TextAnchor.UpperLeft, true);
            if (_pin) return;
            // A small diamond, soft on its edges.
            const int size = 32;
            _pin = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int px = 0; px < size; px++)
                for (int py = 0; py < size; py++)
                    _pin.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - Mathf.Abs(px + .5f - size / 2f) - Mathf.Abs(py + .5f - size / 2f))));
            _pin.Apply();
        }
    }
}
