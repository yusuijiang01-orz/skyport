#!/usr/bin/env python3
"""Regenerate the Unity UI font using the original licensed Noto source.
Usage: python3 tools/ui-font/subset_font.py /path/to/NotoSansCJK-Regular.ttc [--font-number 2]
Requires fonttools. CI uses verify_font.py instead (no extra install).
"""
import argparse
from fontTools import subset
from fontTools.ttLib import TTFont
from verify_font import FONT, required, cmap
p=argparse.ArgumentParser()
p.add_argument('source'); p.add_argument('--font-number',type=int,default=2)
a=p.parse_args()
font=TTFont(a.source,fontNumber=a.font_number)
assert font['name'].getDebugName(1)=='Noto Sans CJK SC', 'Select the Simplified Chinese face of original Noto Sans CJK.'
need=required() | cmap(FONT)
missing=need-set(font.getBestCmap())
assert not missing, f'Source missing glyphs: {sorted(missing)}'
options=subset.Options();options.name_IDs=['*'];options.name_legacy=True
subsetter=subset.Subsetter(options=options);subsetter.populate(unicodes=need);subsetter.subset(font)
# A distinct family name avoids confusing the subset with the complete upstream font.
for rec in font['name'].names:
    name={1:'Skyport UI SC',3:'Skyport UI SC Regular',4:'Skyport UI SC Regular',6:'SkyportUI-SC-Regular',16:'Skyport UI SC'}.get(rec.nameID)
    if name:rec.string=name.encode(rec.getEncoding(),errors='strict')
if 'CFF ' in font:
    cff=font['CFF '].cff;cff.fontNames=['SkyportUI-SC-Regular'];top=cff.topDictIndex[0];top.FamilyName='Skyport UI SC';top.FullName='Skyport UI SC Regular'
font.save(FONT)
assert need<=cmap(FONT)
print(f'Saved {FONT.name}: {len(cmap(FONT))} glyphs; {FONT.stat().st_size:,} bytes')
