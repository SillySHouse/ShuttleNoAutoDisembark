"""把还原后的 DDS 转成 PNG，并按 UI 子文件夹各拼一张总览图。

用法: python topng.py <dds 根目录(内含 <包名>/.../Textures/UI/...)> <输出目录>
输出: <输出目录>/<UI子文件夹>/<包名>/<相对路径>.png，以及 <输出目录>/_总览_<UI子文件夹>.png
"""
import os
import re
import sys
from PIL import Image, ImageDraw, ImageFont

src, out = sys.argv[1], sys.argv[2]
ORDER = ['Core', 'Royalty', 'Ideology', 'Biotech', 'Anomaly', 'Odyssey']
items = []  # (top, pack, relname, image)
for root, _, files in os.walk(src):
    for f in files:
        if not f.endswith('.dds'):
            continue
        rel = os.path.relpath(os.path.join(root, f), src).replace(os.sep, '/')
        pack = rel.split('/')[0]
        m = re.search(r'Textures/UI/(.+)$', rel)
        if not m:
            continue
        sub = m.group(1)
        parts = sub.split('/')
        top = parts[0] if len(parts) > 1 else '_根目录'
        inner = '/'.join(parts[1:]) if len(parts) > 1 else parts[0]
        name = re.sub(r'(-premul)?\.dds$', '', inner)
        name = re.sub(r'\.(png|psd|tga|jpg)$', '', name)
        im = Image.open(os.path.join(root, f))
        im.load()
        im = im.convert('RGBA')
        if '-premul' in f:
            px = im.load()
            for y in range(im.height):
                for x in range(im.width):
                    r, g, b, a = px[x, y]
                    if a:
                        px[x, y] = (min(255, r * 255 // a), min(255, g * 255 // a), min(255, b * 255 // a), a)
        dst = os.path.join(out, top, pack, name + '.png')
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        im.save(dst)
        items.append((top, pack, name, im))

font = ImageFont.load_default(size=12)
hfont = ImageFont.load_default(size=20)
cols, cw, ch, icon = 10, 150, 96, 64
for top in sorted({t[0] for t in items}):
    rows = []
    for p in ORDER:
        group = sorted([t for t in items if t[0] == top and t[1] == p], key=lambda t: t[2].lower())
        if not group:
            continue
        rows.append(('header', f'{top} / {p}  ({len(group)})'))
        for i in range(0, len(group), cols):
            rows.append(('icons', group[i:i + cols]))
    H = sum(36 if r[0] == 'header' else ch for r in rows) + 10
    sheet = Image.new('RGBA', (cols * cw, H), (42, 46, 52, 255))
    dr = ImageDraw.Draw(sheet)
    y = 5
    for kind, data in rows:
        if kind == 'header':
            dr.text((10, y + 8), data, fill=(255, 220, 120, 255), font=hfont)
            y += 36
            continue
        for i, (_, _, name, im) in enumerate(data):
            x = i * cw
            th = im.copy()
            th.thumbnail((icon, icon), Image.LANCZOS)
            sheet.alpha_composite(th, (x + (cw - th.width) // 2, y + 4 + (icon - th.height) // 2))
            label = name.split('/')[-1]
            if dr.textlength(label, font=font) > cw - 6:
                while dr.textlength(label + '…', font=font) > cw - 6:
                    label = label[:-1]
                label += '…'
            dr.text((x + (cw - dr.textlength(label, font=font)) / 2, y + 72), label, fill=(230, 230, 230, 255), font=font)
        y += ch
    sheet.convert('RGB').save(os.path.join(out, f'_总览_{top}.png'))

print(len(items), 'icons,', len({t[0] for t in items}), 'folders')
