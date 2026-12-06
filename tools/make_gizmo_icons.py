"""生成自动卸载相关按钮的图标（输出到 Textures/ShuttleNoAutoDisembark/）。

- 殖民地内／外按钮：HomeAreaOn／HomeAreaOff；展开时叠加 SelectionBracketWhole 边框，收起时无框。
- 展开后的自动卸人／自动卸货开关：ForColonists 的人物居中（或 Open 的箱子，改成装载按钮的灰色）铺满按钮，
  LoadTransporter 的蓝色下箭头缩到 80% 叠在左下角；自动开关垫一层半透明的 HomeAreaOn／HomeAreaOff 当背景表示归属；手动「卸载所有乘客／货物」按钮用不带角标的同一张图；右下角角标表示状态：开启＝蓝色循环箭头（从 AutoBuildTransportPod 抠出），关闭＝Cancel。
素材是从游戏解出的原版贴图（见 icon-extract/），放在 icon-src/。
用法: python make_gizmo_icons.py
"""
import os
from PIL import Image, ImageChops, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'icon-src')
OUT = os.path.join(HERE, '..', 'Textures', 'ShuttleNoAutoDisembark')
SIZE = 128


def load(name):
    return Image.open(os.path.join(SRC, name)).convert('RGBA')


def centered(body, inner, bbox=None):
    """裁掉透明边（或按给定 bbox 裁）后缩到 inner 以内，居中放进 SIZE×SIZE 画布。"""
    body = body.crop(bbox or body.getbbox())
    body.thumbnail((inner, inner), Image.LANCZOS)
    base = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
    base.alpha_composite(body, ((SIZE - body.width) // 2, (SIZE - body.height) // 2))
    return base


OUTLINE = 3  # 抠出的蓝色图案外重新描的黑边宽度（像素，原图 128 尺度）


def cut_blue(name):
    """从原版图标里抠出蓝色部分，再按它的轮廓重新描一圈黑边。

    不直接取原图里蓝色旁边的黑色：那样会把相邻的舱体、箱子的描边也带进来，缩小后边缘出现黑丝。
    返回与原图同尺寸的图（坐标不变）。
    """
    im = load(name)
    px = im.load()
    blue = Image.new('L', im.size, 0)
    bp = blue.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a > 40 and b > r + 40 and b > g - 10:
                bp[x, y] = 255
    # 补上蓝色内部的小洞（描边线条处的零星像素），避免描边时在内部留下黑点
    blue = blue.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    outline = blue.filter(ImageFilter.MaxFilter(OUTLINE * 2 + 1)).filter(ImageFilter.GaussianBlur(0.6))
    out = Image.new('RGBA', im.size, (0, 0, 0, 0))
    out.paste((0, 0, 0, 255), (0, 0), outline)
    color = Image.new('RGBA', im.size, (0, 0, 0, 0))
    color.paste(im, (0, 0), blue)
    out.alpha_composite(color)
    return out


def crop(im):
    return im.crop(im.getbbox())


def gray_box():
    """Open 的箱子按亮度重映射成 LoadTransporter 箱子的灰色（两者是同一个箱子的两种配色）。"""
    im = load('Open.png')
    px = im.load()
    # Open 主要色调的亮度 → LoadTransporter 对应部位的灰度：暗部 43→40、阴影 66→56、正面 106→96、高光 148→120
    xs, ys = (0, 43, 66, 106, 148, 255), (0, 40, 56, 96, 120, 200)

    def remap(v):
        for i in range(1, len(xs)):
            if v <= xs[i]:
                t = (v - xs[i - 1]) / (xs[i] - xs[i - 1])
                return round(ys[i - 1] + t * (ys[i] - ys[i - 1]))
        return ys[-1]

    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            v = remap(0.299 * r + 0.587 * g + 0.114 * b)
            px[x, y] = (v, v, v, a)
    return im


def compose(content, content_xy, arrow, arrow_xy):
    """内容铺满按钮（与装载按钮同尺寸），卸下箭头叠在内容上：尾端压在内容里，箭头朝左下伸出。"""
    im = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
    im.alpha_composite(content, content_xy)
    im.alpha_composite(arrow, arrow_xy)
    return im


os.makedirs(OUT, exist_ok=True)

# 殖民地内／外：展开带框，收起无框。主体缩到 96，给边框四角留位置。
bracket = load('SelectionBracketWhole.png').resize((SIZE, SIZE), Image.LANCZOS)
for src, key in (('HomeAreaOn.png', 'Home'), ('HomeAreaOff.png', 'Away')):
    base = centered(load(src), 96)
    base.save(os.path.join(OUT, f'AutoUnload{key}_Collapsed.png'))
    framed = base.copy()
    framed.alpha_composite(bracket)
    framed.save(os.path.join(OUT, f'AutoUnload{key}_Expanded.png'))

# 自动卸人／卸货与手动卸载：内容放到和装载按钮一样大、居中，箭头叠在内容左下；
# 自动开关的右下角角标表示状态（开启＝蓝色循环箭头，关闭＝Cancel），
# 归属垫在内容后面当背景（殖民地内＝HomeAreaOn，殖民地外＝HomeAreaOff，调暗以免抢内容），手动按钮都不带。
BADGE = 56
SCOPE_BG = 124       # 背景房子的大小（与殖民地内／外主按钮里的房子同为铺满）
SCOPE_BG_ALPHA = 0.5 # 背景不透明度


def faded(im, k):
    r, g, b, a = im.split()
    return Image.merge('RGBA', (r, g, b, a.point(lambda v: round(v * k))))


auto_badge = crop(cut_blue('AutoBuildTransportPod.png'))
auto_badge.thumbnail((BADGE, BADGE), Image.LANCZOS)
cancel = crop(load('Cancel.png')).resize((BADGE, BADGE), Image.LANCZOS)
scope_badges = {}
for src, scope in (('HomeAreaOn.png', 'Home'), ('HomeAreaOff.png', 'Away')):
    scope_badges[scope] = faded(centered(load(src), SCOPE_BG), SCOPE_BG_ALPHA)
ARROW_SCALE = 0.8    # 箭头相对原版装载按钮里的大小
arrow = crop(cut_blue('LoadTransporter.png'))
arrow = arrow.resize((round(arrow.width * ARROW_SCALE), round(arrow.height * ARROW_SCALE)), Image.LANCZOS)

box = crop(gray_box())
pawn = crop(load('ForColonists.png'))
ARROW_XY = (2, SIZE - 1 - arrow.height)  # 两张图的箭头位置相同：贴左下角，箭头尖碰到底边


def center_xy(im):
    return (SIZE - im.width) // 2, (SIZE - im.height) // 2


bodies = (
    (compose(box, center_xy(box), arrow, ARROW_XY), 'Cargo'),
    (compose(pawn, center_xy(pawn), arrow, ARROW_XY), 'Pawns'),
)
for plain, key in bodies:
    plain.save(os.path.join(OUT, f'ManualUnload{key}.png'))
    for scope, sb in scope_badges.items():
        for state, badge in (('On', auto_badge), ('Off', cancel)):
            icon = sb.copy()
            icon.alpha_composite(plain)
            icon.alpha_composite(badge, (SIZE - badge.width, SIZE - badge.height))
            icon.save(os.path.join(OUT, f'AutoUnload{key}_{scope}_{state}.png'))

print(sorted(os.listdir(OUT)))
