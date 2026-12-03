#!/usr/bin/env python3
"""Asset fixes for Unity 2022, applied to the AssetRipper export. Changes references only; no asset
content is added. usage: fix_assets.py <project>

1. Built-in references: Unity 2022 serves the Sprites-Default material (10754) and Sprites/Default shader
   (10753) from builtin file ...f000..., not ...e000... as in Unity 4. Old references load nothing, so
   sprites using them don't draw.
2. Sprites: AssetRipper exports Unity 4 Sprites as standalone .asset files whose old-format render data
   Unity 5+ ignores, so they draw nothing. Each such Sprite has a texture of its own (spriteMode Single,
   same pixels-per-unit) whose importer makes an equivalent modern Sprite (fileID 21300000). References
   are pointed at that, and the texture's pivot is set to the original sprite's pivot where it differs.
"""
import re, struct, sys, pathlib
root = pathlib.Path(sys.argv[1]) / 'Assets'
EXTS = ('.unity', '.prefab', '.asset', '.anim', '.controller', '.mat')
assets = [f for f in root.rglob('*') if f.suffix in EXTS and f.is_file()]

guid_meta = {}
for m in root.rglob('*.meta'):
    g = re.search(r'^guid: (\w+)', m.read_text(errors='ignore'), re.M)
    if g: guid_meta[g.group(1)] = m

remap, pivots = {}, 0
for f in assets:
    if f.suffix != '.asset': continue
    s = f.read_text(errors='ignore')
    if '\nSprite:' not in s: continue
    own = re.search(r'^guid: (\w+)', (f.parent / (f.name + '.meta')).read_text(), re.M).group(1)
    tex = re.search(r'texture: \{fileID: \d+, guid: (\w+)', s).group(1)
    remap[own] = tex
    meta = guid_meta[tex]; ms = meta.read_text()
    tw, th = struct.unpack('>II', open(str(meta)[:-5], 'rb').read(24)[16:24])   # PNG size
    u = re.search(r'uvTransform: \{x: [-\d.e]+, y: ([-\d.e]+), z: [-\d.e]+, w: ([-\d.e]+)\}', s)
    px, py = float(u.group(1)) / tw, float(u.group(2)) / th
    mp = re.search(r'spritePivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}', ms)
    if abs(float(mp.group(1)) - px) > 1e-3 or abs(float(mp.group(2)) - py) > 1e-3:
        ms = ms.replace(mp.group(0), 'spritePivot: {x: %.6g, y: %.6g}' % (px, py))
        ms = re.sub(r'alignment: \d+', 'alignment: 9', ms, count=1)
        meta.write_text(ms); pivots += 1

builtin = re.compile(r'\{fileID: (1075[34]), guid: 0000000000000000e000000000000000, type: 0\}')
sprite = re.compile(r'\{fileID: 21300000, guid: (\w+), type: 2\}')
nb = ns = nf = 0
for f in assets:
    s = f.read_text(errors='ignore')
    s2, a = builtin.subn(r'{fileID: \1, guid: 0000000000000000f000000000000000, type: 0}', s)
    s2, b = sprite.subn(lambda m: '{fileID: 21300000, guid: %s, type: 3}' % remap[m.group(1)] if m.group(1) in remap else m.group(0), s2)
    if s2 != s:
        f.write_text(s2); nf += 1; nb += a; ns += sum(1 for m in sprite.finditer(s) if m.group(1) in remap)
print('    built-in refs: %d, sprite refs: %d (in %d files), pivots fixed: %d' % (nb, ns, nf, pivots))
