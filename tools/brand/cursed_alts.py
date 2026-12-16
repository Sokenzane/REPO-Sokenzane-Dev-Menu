"""Alternative pictograms for Cursed Valuables (sticker style). Run: python3 cursed_alts.py <icons_dir> <outdir>"""
import sys, os
sys.path.insert(0, sys.argv[1])
import cairosvg
from icons import frame, MODS, INK, CREAM, OUT

a, d = MODS["CursedValuables"]
L = "#cfaaff"


def gem():
    # A cut diamond with an eye inside, bound by a chain and padlock.
    return f'''
<g fill="none" stroke="{a}" stroke-width="6" opacity="0.7">
  <path d="M84 60 Q74 50 82 42 Q90 34 82 26"/><path d="M172 60 Q182 50 174 42 Q166 34 174 26"/>
</g>
<path d="M88 64 H168 L200 102 L128 204 L56 102 Z" fill="{a}" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M168 64 L200 102 L128 204 L150 102 Z" fill="{d}"/>
<path d="M56 102 H200 M88 64 L106 102 L128 64 L150 102 L168 64 M106 102 L128 204 L150 102"
      fill="none" stroke="{INK}" stroke-width="4"/>
<path d="M88 64 H168 L200 102 L128 204 L56 102 Z" fill="none" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M72 98 L90 72" stroke="{CREAM}" stroke-width="6" opacity="0.85"/>
<path d="M100 128 Q128 106 156 128 Q128 150 100 128 Z" fill="{CREAM}" stroke="{INK}" stroke-width="6"/>
<circle cx="128" cy="128" r="10" fill="{INK}"/><circle cx="131" cy="125" r="3" fill="{CREAM}"/>
<g fill="none" stroke="#8e8796" stroke-width="7">
  <path d="M62 182 L198 150" stroke="{INK}" stroke-width="13"/>
  <path d="M62 182 L198 150" stroke-dasharray="14 6"/>
</g>
<rect x="114" y="164" width="30" height="26" rx="4" fill="#b9b2c2" stroke="{INK}" stroke-width="6"/>
<path d="M120 164 V156 Q129 144 138 156 V164" fill="none" stroke="{INK}" stroke-width="6"/>
<circle cx="129" cy="175" r="3.5" fill="{INK}"/>
'''


def vase():
    # An antique valuable vase, split by glowing purple cracks, an eye peeking through.
    return f'''
<path d="M104 46 H152 V58 Q150 66 144 70 Q196 92 192 146 Q188 196 150 210 H106 Q68 196 64 146 Q60 92 112 70 Q106 66 104 58 Z"
      fill="#3b3144" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M150 210 Q188 196 192 146 Q194 110 172 88 Q182 140 160 176 Q146 200 122 210 Z" fill="#2a2230"/>
<path d="M72 120 H184" stroke="{a}" stroke-width="6" opacity="0.55"/>
<path d="M68 166 H188" stroke="{a}" stroke-width="6" opacity="0.55"/>
<path d="M128 70 L118 96 L136 112 L112 136 L132 158 L120 186 L128 210" fill="none" stroke="{INK}" stroke-width="15"/>
<path d="M128 70 L118 96 L136 112 L112 136 L132 158 L120 186 L128 210" fill="none" stroke="{a}" stroke-width="7"/>
<path d="M136 112 L164 104 M132 158 L160 170 M118 96 L92 90" fill="none" stroke="{INK}" stroke-width="11"/>
<path d="M136 112 L164 104 M132 158 L160 170 M118 96 L92 90" fill="none" stroke="{a}" stroke-width="4"/>
<path d="M100 136 Q124 116 148 136 Q124 156 100 136 Z" fill="{CREAM}" stroke="{INK}" stroke-width="6"/>
<circle cx="124" cy="136" r="9" fill="{a}" stroke="{INK}" stroke-width="3"/><circle cx="124" cy="136" r="3.5" fill="{INK}"/>
<path d="M84 100 Q78 120 80 140" fill="none" stroke="#6b5f78" stroke-width="7"/>
'''


def crown():
    # A gold-trimmed crown swallowed by purple cursed flames.
    return f'''
<path d="M128 26 Q146 56 140 70 Q160 52 156 30 Q186 64 178 104 H78 Q70 64 100 30 Q96 52 116 70 Q110 56 128 26 Z"
      fill="{a}" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M128 56 Q136 74 130 88 Q148 80 150 66 Q162 88 156 104 H100 Q94 88 106 66 Q108 80 126 88 Q120 74 128 56 Z" fill="{L}"/>
<path d="M66 102 L84 176 H172 L190 102 L156 132 L128 92 L100 132 Z" fill="#d7a63a" stroke="{INK}" stroke-width="{OUT}"/>
<path d="M190 102 L172 176 H140 L156 132 Z" fill="#9b7226"/>
<path d="M66 102 L84 176 H172 L190 102 L156 132 L128 92 L100 132 Z" fill="none" stroke="{INK}" stroke-width="{OUT}"/>
<rect x="80" y="176" width="96" height="22" rx="4" fill="#9b7226" stroke="{INK}" stroke-width="{OUT}"/>
<circle cx="128" cy="150" r="13" fill="{a}" stroke="{INK}" stroke-width="6"/>
<circle cx="132" cy="146" r="4" fill="{CREAM}"/>
<circle cx="100" cy="158" r="7" fill="{a}" stroke="{INK}" stroke-width="5"/>
<circle cx="156" cy="158" r="7" fill="{a}" stroke="{INK}" stroke-width="5"/>
<path d="M82 116 L92 158" stroke="#f6d985" stroke-width="5" opacity="0.9"/>
'''


if __name__ == "__main__":
    out = sys.argv[2]
    os.makedirs(out, exist_ok=True)
    for name, fn in (("A-gem", gem), ("B-vase", vase), ("C-crown", crown)):
        svg = frame(a, d, fn())
        open(os.path.join(out, f"Cursed-{name}.svg"), "w").write(svg)
        cairosvg.svg2png(bytestring=svg.encode(), write_to=os.path.join(out, f"Cursed-{name}.png"),
                         output_width=256, output_height=256)
