#!/usr/bin/env python3
"""Original procedural SVG controls. Rasterize for Unity with Inkscape; no reference pixels used."""
from pathlib import Path
import subprocess
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'Art/UI/TouchControls/TouchActionAtlas.svg'
DST=ROOT/'SkyportUnity/Assets/Resources/TouchActionAtlas.png'
# At 128 px design scale, the three symbols use expansive, legible single-color
# silhouettes and deliberate negative space. The sword, vault and wind-step are
# unique paths of our own, never traced from other game art.
attack='''<path d="M30 95 23 102 16 95 38 73 44 78 96 26 112 16 101 34 49 84 54 90 47 97 38 89 29 98Z"/>
<path d="M52 70 56 54 84 26 112 16 95 47 66 76Z"/>
<path d="M21 76 C23 55 39 36 62 30 C46 42 37 56 33 70 L22 82Z M59 104 C82 99 100 81 104 59 C108 79 95 101 73 109Z" opacity=".76"/>'''
jump='''<path d="M24 61 12 61 29 27 47 60 36 60 35 83 24 91Z" opacity=".84"/>
<circle cx="79" cy="34" r="11"/>
<path d="M66 47 Q73 42 81 48 L91 58 106 46 112 49 99 69 Q95 73 89 70 L80 61 70 76 85 86 Q91 91 87 97 L68 112 60 104 72 92 58 83 47 95 29 100 29 91 41 86 57 63 45 69 35 64 39 57 47 59 66 47Z"/>
<path d="M45 111 24 111 34 106 51 105Z" opacity=".65"/>'''
# Low tuck-roll silhouette, with a sweeping tail and a clearly curled posture.
roll='''<path d="M20 85 C32 108 63 115 88 100 C104 91 114 74 111 57 C120 78 108 103 89 113 C61 128 29 114 15 91Z" opacity=".73"/>
<circle cx="86" cy="72" r="11"/>
<path d="M52 39 Q64 33 75 41 L94 50 107 46 112 53 97 64 Q93 67 89 63 L74 54 66 62 Q78 70 75 81 L62 95 45 98 32 90 36 82 50 85 58 77 45 68 Q34 62 34 51 L22 42 26 34 43 44 52 39Z"/>
<path d="M18 59 37 59 32 66 11 66Z M10 73 32 73 27 80 4 80Z" opacity=".70"/>'''
skill='''<path d="M18 86 C27 47 66 19 110 18 C88 26 60 49 48 68 C38 84 37 100 50 111 C26 107 14 98 18 86Z"/>
<path d="M49 101 C60 76 84 54 112 44 C94 60 86 74 81 89 L118 80 C98 103 72 116 49 101Z" opacity=".88"/>
<path d="M22 49 L35 31 48 49 35 45 24 63Z M83 17 L98 7 103 20 94 16Z" opacity=".70"/>'''
icons=[attack,jump,roll]
defs='''<defs>
<radialGradient id="lens" cx="44%" cy="34%" r="74%"><stop stop-color="#364b51" stop-opacity=".26"/><stop offset=".68" stop-color="#17262c" stop-opacity=".34"/><stop offset="1" stop-color="#111d22" stop-opacity=".50"/></radialGradient>
<radialGradient id="pressed" cx="49%" cy="43%" r="70%"><stop stop-color="#b0bdb6" stop-opacity=".28"/><stop offset=".63" stop-color="#506f70" stop-opacity=".5"/><stop offset="1" stop-color="#223d43" stop-opacity=".58"/></radialGradient>
<radialGradient id="muted" cx="46%" cy="35%" r="75%"><stop stop-color="#132329" stop-opacity=".48"/><stop offset="1" stop-color="#0d171c" stop-opacity=".58"/></radialGradient>
<linearGradient id="rim" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#e8f6ec" stop-opacity=".30"/><stop offset=".6" stop-color="#d6e4df" stop-opacity=".08"/><stop offset="1" stop-color="#182b2d" stop-opacity=".19"/></linearGradient>
<linearGradient id="rimLit" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#f4fff7" stop-opacity=".82"/><stop offset=".65" stop-color="#b8e4d6" stop-opacity=".30"/><stop offset="1" stop-color="#216368" stop-opacity=".40"/></linearGradient>
<radialGradient id="thumb" cx="42%" cy="35%" r="71%"><stop stop-color="#f3f7eb" stop-opacity=".72"/><stop offset=".74" stop-color="#dbe6dc" stop-opacity=".54"/><stop offset="1" stop-color="#94b4ae" stop-opacity=".45"/></radialGradient>
</defs>'''
parts=[f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 512 512">{defs}']
for row in range(3):
 for col,icon in enumerate(icons):
  base=['lens','pressed','muted'][row]; rim='rimLit' if row==1 else 'rim'; a=[.94,1,.30][row]; sz=[.74,.69,.71][row]
  # Full circular button; only a quiet peripheral rim. Press translates to a
  # higher-contrast edge and a subtly compressed silhouette, not a layout change.
  parts.append(f'<g transform="translate({col*128} {row*128})"><circle cx="64" cy="64" r="61" fill="#081316" opacity=".12"/><circle cx="64" cy="63" r="59" fill="url(#{base})"/><circle cx="64" cy="63" r="59" stroke="url(#{rim})" stroke-width="1.5" fill="none"/><g transform="translate(64 63) scale({sz}) translate(-64 -64)"><g fill="#051419" opacity=".24" transform="translate(0 2)">{icon}</g><g fill="#f4f8ee" opacity="{a}">{icon}</g></g></g>')
# Joystick has a soft hollow pad and floating, low-opacity thumb disc. No gold ring.
parts.append('''<g transform="translate(384 0)"><circle cx="64" cy="64" r="60" fill="url(#lens)"/><circle cx="64" cy="64" r="59" stroke="url(#rim)" stroke-width="1.5" fill="none"/><circle cx="64" cy="64" r="32" stroke="#edf8ed" stroke-opacity=".14" stroke-width="1" fill="none"/></g>
<g transform="translate(384 128)"><circle cx="64" cy="64" r="59" fill="#09181b" opacity=".18"/><circle cx="64" cy="63" r="56" fill="url(#thumb)"/><circle cx="64" cy="63" r="55" fill="none" stroke="#f1fff8" stroke-opacity=".35" stroke-width="1.5"/></g>
<g transform="translate(384 256)"><circle cx="64" cy="64" r="59" fill="#0b4446" opacity=".24"/><circle cx="64" cy="63" r="56" fill="url(#thumb)"/><circle cx="64" cy="63" r="55" fill="none" stroke="#e5fff3" stroke-opacity=".78" stroke-width="1.8"/></g>''')
# The fourth row uses previously empty cells for the actual tide blade skill:
# ready, pressed, cooldown; the fourth cell stays transparent.
for col in range(3):
 base=['lens','pressed','muted'][col];rim='rimLit' if col==1 else 'rim';a=[.94,1,.30][col];sz=[.74,.69,.71][col]
 parts.append(f'<g transform="translate({col*128} 384)"><circle cx="64" cy="64" r="61" fill="#081316" opacity=".12"/><circle cx="64" cy="63" r="59" fill="url(#{base})"/><circle cx="64" cy="63" r="59" stroke="url(#{rim})" stroke-width="1.5" fill="none"/><g transform="translate(64 63) scale({sz}) translate(-64 -64)"><g fill="#051419" opacity=".24" transform="translate(0 2)">{skill}</g><g fill="#f4f8ee" opacity="{a}">{skill}</g></g></g>')
parts.append('</svg>');SRC.parent.mkdir(parents=True,exist_ok=True);SRC.write_text('\n'.join(parts)+'\n',encoding='utf8')
subprocess.run(['inkscape',str(SRC),'--export-type=png','--export-filename='+str(DST),'--export-width=1024','--export-height=1024'],check=True)
print(DST)
