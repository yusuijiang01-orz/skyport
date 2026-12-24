#!/usr/bin/env python3
"""Verify every printable character in native game source and venue data is in the shipped OTF.
No third-party dependencies for CI; the optional generator uses fonttools.
"""
import pathlib, struct, unicodedata
ROOT = pathlib.Path(__file__).resolve().parents[2]
FONT = ROOT/'SkyportUnity/Assets/Resources/NotoSansCJKsc.otf'
def required():
    root = ROOT/'SkyportUnity/Assets'
    files = sorted((root/'Scripts').rglob('*.cs')) + sorted((root/'Resources').glob('*.json')) + [ROOT/'server/town.json']
    chars = set(range(32, 127))
    for f in files:
        chars.update(ord(c) for c in f.read_text(encoding='utf-8-sig') if ord(c)>127 and unicodedata.category(c)[0] != 'C')
    return chars

def cmap(path):
    data = path.read_bytes()
    u16 = lambda p: struct.unpack_from('>H', data, p)[0]
    u32 = lambda p: struct.unpack_from('>I', data, p)[0]
    base = next(u32(p+8) for p in range(12,12+16*u16(4),16) if data[p:p+4]==b'cmap')
    tables = set()
    for p in range(base+4,base+4+8*u16(base+2),8):
        platform, encoding = u16(p), u16(p+2)
        if platform == 0 or (platform == 3 and encoding in (1,10)):
            tables.add(base+u32(p+4))
    glyphs = set()
    for p in tables:
        fmt = u16(p)
        if fmt == 4:
            n = u16(p+6)//2
            ends, starts, deltas, ranges = p+14,p+16+2*n,p+16+4*n,p+16+6*n
            for i in range(n):
                delta, off = u16(deltas+2*i),u16(ranges+2*i)
                for c in range(u16(starts+2*i),u16(ends+2*i)+1):
                    if off:
                        g = u16(ranges+2*i+off+2*(c-u16(starts+2*i)))
                        if g: g=(g+delta)&65535
                    else: g=(c+delta)&65535
                    if g: glyphs.add(c)
        elif fmt == 12:
            for i in range(u32(p+12)):
                start,end,gid=struct.unpack_from('>III',data,p+16+i*12)
                glyphs.update(range(start+(gid==0),end+1))
    return glyphs

if __name__ == '__main__':
    need, actual = required(), cmap(FONT)
    missing = sorted(need-actual)
    if missing:
        raise SystemExit(f'Missing {len(missing)} Unicode glyphs: '+''.join(map(chr,missing)))
    print(f'PASS native UI text coverage: {len(need)} required, {len(actual)} mapped glyphs; {FONT.stat().st_size:,} bytes')
