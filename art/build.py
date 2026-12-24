"""Vẽ sprite màn 1 bằng SVG rồi xuất PNG qua Chrome vào Assets/Resources/Toon.
Chạy: python art/build.py [tên sprite...]   (100 px trong SVG = 1 đơn vị Unity)"""
from concurrent.futures import ThreadPoolExecutor
import math, os, random, subprocess, sys, tempfile
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Toon')
CHROME = r'C:\Program Files\Google\Chrome\Application\chrome.exe'
FONT = 'file:///' + os.path.join(ROOT, 'art', 'fonts', 'Nunito.ttf').replace('\\', '/')
INK = '#2b1a3d'
S = f'stroke="{INK}" stroke-width="5" stroke-linejoin="round" stroke-linecap="round"'
T = f'stroke="{INK}" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"'

def rect(x, y, w, h, fill, r=3, s=S): return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" {s}/>'
def circ(x, y, r, fill, s=S): return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}" {s}/>'
def ell(x, y, a, b, fill, s=S, t=''): return f'<ellipse cx="{x}" cy="{y}" rx="{a}" ry="{b}" fill="{fill}" {s} {t}/>'
def path(d, fill='none', s=S): return f'<path d="{d}" fill="{fill}" {s}/>'
def g(inner, t): return f'<g transform="{t}">{inner}</g>'
def line(d, color, w): return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
def text(x, y, size, s, fill, extra=''): return f'<text x="{x}" y="{y}" font-size="{size}" text-anchor="middle" fill="{fill}" {extra}>{s}</text>'

# ---------- cây cối, nhà cửa: chân ở (0,0), mọc lên trên ----------
def bush(c='#3fa368', hi='#7bd183', k=1):
    d = 'M-34 6 C-50 4 -50 -22 -32 -24 C-30 -46 -2 -50 4 -34 C22 -46 44 -30 36 -14 C48 -6 42 6 34 6 Z'
    return g(path(d, c) + line('M-26 -20 C-24 -32 -14 -36 -8 -34', hi, 6) + line('M12 -28 C18 -30 24 -27 26 -22', hi, 5), f'scale({k})')
def tree(k=1, c='#2f9468', hi='#6ccb82'):
    return g(path('M-7 6 L-5 -34 L-16 -46 M-5 -34 L5 -34 L7 6 Z', '#9a5b3a') +
        path('M-32 -34 C-52 -40 -48 -68 -30 -70 C-30 -96 6 -104 16 -84 C40 -90 52 -62 38 -50 C40 -32 14 -26 4 -34 C-8 -26 -24 -26 -32 -34 Z', c) +
        line('M-28 -62 C-24 -78 -12 -86 0 -84', hi, 7) + line('M20 -72 C28 -72 32 -66 32 -60', hi, 6) + circ(-8, -52, 5, '#ff7a59', T) + circ(16, -50, 5, '#ff7a59', T), f'scale({k})')
def palm(k=1, lean=10):
    leaf = lambda a, l: g(path(f'M0 0 C{l*.3} -20 {l*.8} -16 {l} 10 C{l*.7} 0 {l*.4} 2 0 8 Z', '#37a06a', T), f'translate({lean},-104) rotate({a})')
    return g(path(f'M-6 6 C-8 -40 {lean-10} -70 {lean-4} -104 L{lean+5} -104 C{lean} -70 6 -40 8 6 Z', '#b9774a') +
        ''.join(line(f'M{-5+i*2} {-14-i*20} l10 -2', INK, 2.5) for i in range(4)) +
        leaf(-10, 50) + leaf(-55, 46) + leaf(35, 42) + g(leaf(-10, 50), f'translate({2*lean},0) scale(-1,1)') + g(leaf(35, 42), f'translate({2*lean},0) scale(-1,1)') +
        circ(lean - 5, -96, 6, '#8a5a34', T) + circ(lean + 7, -95, 6, '#8a5a34', T), f'scale({k})')
def banana(k=1):
    lf = lambda a, l: g(path(f'M0 0 C-14 -{l*.4} -10 -{l*.9} 0 -{l} C12 -{l*.9} 14 -{l*.4} 0 0 Z', '#6cc05a', T) + line(f'M0 -4 L0 -{l*.85}', '#3f8f47', 3), f'translate(0,-42) rotate({a})')
    return g(path('M-7 6 L-5 -46 L5 -46 L7 6 Z', '#a9c96a') + lf(-70, 48) + lf(70, 48) + lf(-34, 60) + lf(36, 58) + lf(0, 62), f'scale({k})')
def lamp(k=1):
    return g('<radialGradient id="lg"><stop offset="0" stop-color="#ffd34d" stop-opacity=".75"/><stop offset="1" stop-color="#ff9d4d" stop-opacity="0"/></radialGradient><circle cx="24" cy="-72" r="42" fill="url(#lg)"/>' + line('M0 4 L0 -82 C0 -96 24 -96 24 -84', INK, 9) + line('M0 4 L0 -82 C0 -96 24 -96 24 -84', '#59658f', 3.5) + path('M12 -84 L36 -84 L32 -70 L16 -70 Z', '#ffe27a', T), f'scale({k})')
def flower(x, y, c): return f'<g transform="translate({x},{y})">' + ''.join(f'<circle cx="{5*math.cos(a*1.2566)}" cy="{5*math.sin(a*1.2566)}" r="4" fill="{c}"/>' for a in range(5)) + '<circle r="3" fill="#fff3b0"/></g>'
def window(x, y, w=16, h=20, shut='#2f8f7a', lit='#ffe27a'):
    return rect(x, y, w, h, lit, 2, T) + line(f'M{x+w/2} {y+2} V{y+h-2}', INK, 2) + rect(x - 8, y, 7, h, shut, 1, T) + rect(x + w + 1, y, 7, h, shut, 1, T)
def pot(x, y, c='#ff6b7d'): return path(f'M{x-6} {y-9} h12 l-2 9 h-8 Z', '#d9693f', T) + circ(x - 4, y - 13, 5, '#4bab62', 'stroke="none"') + circ(x + 4, y - 14, 5, '#4bab62', 'stroke="none"') + circ(x, y - 18, 4, c, 'stroke="none"')

def tube(wall, dark, shut, w=58, floors=3, roof='tank'):
    h = floors * 40 + 6; o = ''
    if roof == 'tank': o += line(f'M{-w/2+12} {-h} v-12 M{-w/2+32} {-h} v-12', INK, 4) + rect(-w/2 + 6, -h - 30, 32, 19, '#cfd9e6', 8, T) + line(f'M{-w/2+12} {-h-24} h12', '#fff', 3)
    if roof == 'gable': o += path(f'M{-w/2-7} {-h+2} L0 {-h-32} L{w/2+7} {-h+2} Z', '#e2563f') + circ(0, -h - 11, 5, '#ffe27a', T)
    o += rect(-w/2, -h, w, h + 8, wall, 2) + f'<rect x="{w/2-13}" y="{-h+3}" width="10" height="{h}" fill="{dark}"/>' + rect(-w/2 - 4, -h - 4, w + 8, 9, '#fff1d8', 2, T)
    for f in range(1, floors):
        y = -h + 14 + (f - 1) * 40
        o += window(-8, y, 16, 20, shut) + rect(-w/2 - 5, y + 23, w + 10, 6, '#fff1d8', 2, T)
        if f == 1: o += pot(-w/2 + 8, y + 23) + pot(w/2 - 8, y + 23, '#ffd34d')
    aw = ''.join(f'<rect x="{-w/2-4+i*(w+8)/6}" y="-38" width="{(w+8)/6}" height="13" fill="{"#fff6e2" if i%2 else "#e2563f"}"/>' for i in range(6))
    return o + rect(-13, -26, 26, 32, '#7b4630', 2, T) + circ(8, -9, 2, '#ffd34d', 'stroke="none"') + aw + rect(-w/2 - 4, -38, w + 8, 13, 'none', 3, T)

def post_office():
    o = line('M44 -98 V-150', INK, 7) + line('M44 -98 V-148', '#e8e2f5', 3) + path('M46 -148 C58 -156 66 -140 80 -148 V-124 C66 -116 58 -132 46 -124 Z', '#e2413f', T) + path('M62 -145 l2.6 5.4 6 .8 -4.4 4 1.2 6 -5.4 -3 -5.4 3 1.2 -6 -4.4 -4 6 -.8 Z', '#ffd84d', 'stroke="none"')
    o += path('M-76 -84 L-58 -118 H58 L76 -84 Z', '#e2563f')
    for i in range(-3, 4): o += line(f'M{i*17} -114 L{i*20} -88', '#a93a37', 3)
    o += rect(-64, -86, 128, 94, '#ffcb52', 2) + '<rect x="46" y="-83" width="15" height="88" fill="#eda73a"/>'
    o += rect(-58, -80, 116, 25, '#2766b0', 5, T) + text(0, -61, 19, 'BƯU ĐIỆN', '#fff')
    o += path('M-20 8 V-30 A20 20 0 0 1 20 -30 V8 Z', '#7b4630', T) + line('M0 -48 V6', INK, 2.5) + circ(-5, -18, 2, '#ffd34d', 'stroke="none"') + circ(5, -18, 2, '#ffd34d', 'stroke="none"')
    return o + window(-49, -42, 16, 22, '#2f8f7a') + window(33, -42, 16, 22, '#2f8f7a') + rect(-70, 1, 140, 9, '#f7ead2', 3, T)

def granny_house():
    o = rect(-62, -56, 124, 64, '#fff0cf', 2) + '<rect x="42" y="-53" width="17" height="58" fill="#edd3a2"/>'
    o += rect(-22, -46, 44, 52, '#3b7fb8', 2, T) + line('M0 -46 V6 M-11 -40 V0 M11 -40 V0', INK, 2.5) + window(-50, -40, 14, 20, '#c85a3d') + window(36, -40, 14, 20, '#c85a3d')
    o += path('M-88 -50 C-74 -58 -62 -74 -54 -98 H54 C62 -74 74 -58 88 -50 C60 -56 -60 -56 -88 -50 Z', '#d9573c')
    for i in range(-3, 4): o += line(f'M{i*14} -94 C{i*16} -78 {i*18} -68 {i*20} -59', '#a63c33', 3)
    o += path('M-60 -98 C-66 -106 -74 -106 -76 -112 C-64 -112 -58 -108 -52 -104 H52 C58 -108 64 -112 76 -112 C74 -106 66 -106 60 -98 Z', '#f0a04b', T)
    for x in (-34, 34): o += line(f'M{x} -56 v8', INK, 2.5) + ell(x, -41, 8, 8, '#ff5a4d', T) + line(f'M{x} -32 v7', '#ffd34d', 3)
    return o + rect(-68, 2, 136, 8, '#d8a874', 3, T)

def mailbox():
    return line('M0 6 V-34', INK, 11) + line('M0 6 V-34', '#9a5b3a', 4) + path('M-22 -32 V-52 A16 16 0 0 1 -6 -68 H18 A14 16 0 0 1 30 -52 V-32 Z', '#e2413f') + path('M-22 -32 V-52 A14 16 0 0 1 6 -52 V-32 Z', '#b52f3a', T) + rect(-15, -50, 14, 5, INK, 2, 'stroke="none"') + line('M20 -56 V-80', INK, 5) + path('M20 -82 h16 v11 h-16 Z', '#ffd34d', T)
def fence(n=3): return ''.join(path(f'M{i*16-n*8} 5 V-20 l5 -6 l5 6 V5 Z', '#fff1d8', T) for i in range(n)) + line(f'M{-n*8-3} -10 H{n*8+1}', INK, 6) + line(f'M{-n*8-3} -10 H{n*8+1}', '#fff1d8', 2)
def rock(): return path('M-20 6 C-24 -12 -8 -20 2 -16 C16 -20 26 -4 20 6 Z', '#a9a4c9', T) + line('M-10 -6 C-8 -11 -2 -12 2 -10', '#d9d5ee', 4)
def cat(): return path('M-16 5 C-20 -14 -10 -22 -4 -22 L-6 -36 L2 -31 L10 -31 L18 -36 L17 -20 C18 -12 12 -12 12 5 Z', '#ff9d4d', T) + line('M-16 2 C-32 2 -30 -18 -24 -20', INK, 8) + line('M-16 2 C-32 2 -30 -18 -24 -20', '#ff9d4d', 3) + circ(2, -23, 2, INK, 'stroke="none"') + circ(11, -23, 2, INK, 'stroke="none"')

def globe(r, base, dark, light, detail, rim):
    return f'<clipPath id="c"><circle r="{r}"/></clipPath>' + circ(0, 0, r, base, f'stroke="{INK}" stroke-width="7"') + f'<g clip-path="url(#c)">{detail}' \
        f'<path d="M{-r*1.1} {r*.55} C{-r*.3} {r*1.0} {r*.75} {r*.7} {r*.78} {-r*.75} L{r*1.3} {-r} V{r*1.3} H{-r*1.1} Z" fill="{dark}" opacity=".38"/>' \
        f'<circle r="{r-7}" fill="none" stroke="{rim}" stroke-width="9"/></g>' + line(f'M{-r*.8} {-r*.2} A{r*.83} {r*.83} 0 0 1 {-r*.42} {-r*.71}', light, 10) + line(f'M{-r*.27} {-r*.785} l8 -2.5', light, 10) + circ(0, 0, r, 'none', f'stroke="{INK}" stroke-width="6"')
def around(r, items): return ''.join(g(s, f'rotate({a}) translate(0,{-r+3})') for a, s in items)

def planet_home():
    r = 160
    d = '<path d="M-170 30 C-110 -20 -60 60 0 20 S90 -50 180 0 V-34 C100 -84 40 -26 -6 -12 S-110 -56 -170 -6 Z" fill="#f4dca4"/>' + line('M-170 30 C-110 -20 -60 60 0 20 S90 -50 180 0', '#d2ae6c', 4) + line('M-170 -6 C-110 -56 -60 10 -6 -12 S100 -84 180 -34', '#d2ae6c', 4) + line('M-130 6 C-100 -18 -70 22 -30 12 M10 0 C40 -14 70 -46 110 -34', '#fff6dc', 4)
    d += path('M-92 78 C-80 50 -20 56 -12 80 C-4 112 -56 124 -78 110 C-92 104 -98 92 -92 78 Z', '#58bde8', T) + line('M-70 82 h22 M-50 96 h18', '#d6f4ff', 4)
    d += '<ellipse cx="-60" cy="-86" rx="46" ry="24" fill="#a5e27c"/><ellipse cx="62" cy="-104" rx="40" ry="18" fill="#a5e27c"/><ellipse cx="66" cy="66" rx="48" ry="26" fill="#a5e27c"/>'
    d += g(bush(k=.7), 'translate(58,72)') + g(bush(k=.55), 'translate(-36,-66)') + g(rock(), 'translate(16,112) scale(.8)') + g(tree(.55), 'translate(-104,-34)') + g(fence(4), 'translate(62,-72)')
    d += ''.join(flower(x, y, c) for x, y, c in [(-70, -100, '#ff8fb0'), (-10, 48, '#fff'), (30, 40, '#ffd34d'), (96, 84, '#ff8fb0'), (92, 40, '#fff'), (-120, 60, '#ffd34d'), (-10, -94, '#fff'), (20, -118, '#ff8fb0')])
    things = [(-98, bush()), (-76, tube('#f58ba0', '#d96b86', '#3b7fb8', 58, 3)), (110, tree(.8)), (128, rock()), (142, bush(k=.9)), (163, palm(.8)), (188, bush('#56b45f', '#a5e27c', .9)), (212, tree(.85, '#e8874a', '#ffc07a')), (236, bush(k=.8)),
              (12, tube('#5cc7bd', '#3fa39d', '#ff9d4d', 56, 3, 'gable')), (-34, post_office()), (36, lamp()), (54, cat())]
    return around(r, things) + globe(r, '#74cb68', '#1f7f73', '#e9ffc4', d, '#5bb45c')

def planet_target():
    r = 140; d = ''
    cols = ['#d8e067', '#a5d256', '#7dc051', '#efd658', '#a5d256', '#d8e067', '#7dc051', '#a5d256']
    for i, c in enumerate(cols):
        y = -104 + i * 32
        d += f'<path d="M-160 {y+14} C-110 {y-22} -60 {y+22} 0 {y} S100 {y-26} 160 {y+8} V200 H-160 Z" fill="{c}"/>' + line(f'M-160 {y+14} C-110 {y-22} -60 {y+22} 0 {y} S100 {y-26} 160 {y+8}', '#5d9c3f', 4)
        for k in range(-3, 4): d += line(f'M{k*42+i%2*20} {y+22} l-4 -8 M{k*42+i%2*20} {y+22} l0 -10 M{k*42+i%2*20} {y+22} l4 -8', '#5d9c3f', 2.5)
    d += path('M-58 12 C-40 -8 26 -6 36 12 C44 34 -40 42 -58 12 Z', '#58bde8', T) + line('M-30 12 h24 M-6 22 h20', '#d6f4ff', 4)
    d += g(ell(0, -14, 26, 15, '#8b7a86', T) + circ(26, -24, 10, '#8b7a86', T) + line('M20 -32 C14 -44 26 -46 30 -42 M32 -32 C40 -42 44 -34 40 -30', INK, 4) + line('M-16 -4 V6 M-6 -2 V8 M8 -2 V8 M16 -4 V6', INK, 6), 'translate(56,64) scale(.9)')
    things = [(-62, banana(.95)), (-84, bush(k=.8)), (52, palm(.85)), (80, bush('#56b45f', '#a5e27c')), (108, fence(3)), (136, tree(.75)), (165, bush(k=.8)), (195, banana(.75)), (225, rock()), (250, bush(k=.8)), (-6, granny_house()), (-42, mailbox())]
    return around(r, things) + globe(r, '#a5d256', '#2f7f5a', '#fbffc9', d, '#86bd4a')

# ---------- nhân vật ----------
def rider(mood):
    wheel = lambda x: circ(x, 44, 19, '#4a4160') + circ(x, 44, 9, '#e8e2f5', T)
    o = path('M-42 -34 C-62 -44 -76 -30 -96 -42 C-92 -28 -100 -22 -104 -16 C-84 -10 -66 -20 -42 -20 Z', '#ff5a4d')  # khăn quàng
    o += path('M-46 24 L-92 16 V40 L-46 36 Z', '#8d93b5') + line('M-80 21 V37', INK, 3)  # ống phụt
    o += wheel(-44) + wheel(56)
    o += path('M-66 30 C-64 8 -44 2 -20 8 L10 24 C22 26 28 18 30 4 L36 -24 L50 -26 L62 22 C64 32 54 34 46 34 L-20 40 C-40 42 -62 42 -66 30 Z', '#2f9fd0') + path('M-60 26 C-54 14 -40 12 -24 16 L-2 28 C-20 34 -50 36 -60 26 Z', '#fff1d8', T)
    o += line('M34 -26 L24 -34', INK, 9) + circ(52, -16, 9, '#ffe27a')
    o += rect(-84, -28, 42, 36, '#d9914c', 4) + path('M-84 -14 H-42', 'none', T) + rect(-72, -24, 18, 13, '#fff6e2', 2, T) + line('M-72 -24 l9 7 l9 -7', INK, 2.5) # thùng thư
    o += path('M-44 2 C-46 -8 -8 -10 -6 2 Z', '#7b4630')
    o += path('M-22 -4 C-6 -8 12 -2 14 10 L14 26 H0 L-2 12 L-24 10 Z', '#3d4a86') + path('M-4 26 H22 C22 34 16 36 -4 35 Z', '#7b4630', T)
    o += path('M-34 2 C-38 -26 -28 -38 -12 -38 C4 -38 6 -20 2 2 Z', '#4bab62') + circ(-6, -14, 2.5, '#ffd34d', 'stroke="none"')
    o += line('M-34 -24 L-24 2', '#9a5b3a', 6)
    arm = 'M-16 -26 C-6 -16 8 -20 24 -34' if mood != 'happy' else 'M-10 -26 C12 -22 38 -34 46 -58'
    o += line(arm, INK, 19) + line(arm, '#4bab62', 10) + (circ(26, -35, 7, '#ffd2a8', T) if mood != 'happy' else circ(47, -62, 8, '#ffd2a8', T))
    # đầu
    o += circ(-10, -66, 33, '#ffd2a8') + ell(-38, -60, 6, 8, '#ffd2a8', T)
    o += path('M-46 -70 C-48 -112 26 -114 26 -72 C10 -80 -22 -80 -46 -70 Z', '#ffc93f') + line('M-34 -84 C-30 -96 -18 -102 -8 -102', '#fff2b8', 6) + path('M16 -80 C30 -80 40 -74 42 -68 C32 -68 22 -68 14 -72 Z', '#f0a02f', T)
    o += line('M-45 -76 C-20 -88 8 -86 26 -76', INK, 12) + line('M-43 -77 C-20 -87 8 -86 24 -77', '#7b4630', 5) + ell(-8, -90, 11, 8, '#bdeaf7', T) + ell(12, -88, 9, 8, '#bdeaf7', T)
    if mood == 'normal':
        o += ell(-2, -62, 4.5, 6.5, INK, '') + ell(15, -62, 4.5, 6.5, INK, '') + circ(-.5, -65, 1.8, '#fff', '') + circ(16.5, -65, 1.8, '#fff', '') + line('M2 -49 C6 -45 11 -45 14 -49', INK, 3.5)
    if mood == 'happy':
        o += line('M-8 -60 C-5 -68 1 -68 4 -60 M10 -60 C13 -68 18 -68 21 -60', INK, 4) + path('M-1 -53 H17 C16 -39 1 -39 -1 -53 Z', '#c8323f', T)
    if mood == 'scared':
        o += circ(-3, -62, 9, '#fff', T) + circ(15, -62, 8, '#fff', T) + circ(-1, -62, 2.8, INK, '') + circ(16, -62, 2.8, INK, '') + ell(6, -45, 5, 6, '#7a2140', T) + path('M-32 -72 C-40 -60 -28 -56 -28 -64 Z', '#8fdcff', T)
    return o + ell(-13, -51, 6, 4, '#ff8f7f', '', 'opacity=".75"') + ell(22, -51, 4, 4, '#ff8f7f', '', 'opacity=".75"')

def granny():
    o = path('M-20 4 C-24 -20 -18 -36 0 -36 C18 -36 24 -20 20 4 Z', '#9b5fc0') + line('M0 -34 V2', INK, 2.5) + ''.join(circ(0, y, 2, '#ffd34d', '') for y in (-26, -16, -6))
    o += line('M14 -28 C30 -30 42 -40 46 -54', INK, 15) + line('M14 -28 C30 -30 42 -40 46 -54', '#9b5fc0', 7) + circ(47, -58, 6, '#ffd2a8', T) + line('M-15 -26 C-24 -20 -22 -8 -10 -10', INK, 12) + line('M-15 -26 C-24 -20 -22 -8 -10 -10', '#9b5fc0', 5)
    o += circ(0, -54, 21, '#ffd2a8') + path('M-20 -56 C-20 -76 20 -76 20 -56 C10 -66 -10 -66 -20 -56 Z', '#e8e2f5', T)
    o += path('M-40 -62 L0 -96 L40 -62 C20 -54 -20 -54 -40 -62 Z', '#f6dd9b') + line('M-24 -66 C-8 -61 8 -61 24 -66 M-14 -76 C-4 -73 4 -73 14 -76', '#c99a4e', 3)
    return o + line('M-11 -50 C-9 -55 -5 -55 -3 -50 M4 -50 C6 -55 10 -55 12 -50', INK, 3) + path('M-5 -44 H7 C6 -36 -4 -36 -5 -44 Z', '#c8323f', T) + ell(-13, -44, 4, 3, '#ff8f7f', '') + ell(14, -44, 4, 3, '#ff8f7f', '')

def parcel():
    wing = path('M34 -6 C50 -34 74 -30 76 -18 C80 -10 74 -6 70 -4 C74 4 64 8 60 6 C58 14 44 12 34 8 Z', '#fff') + line('M46 -8 C54 -18 62 -20 68 -17 M46 0 C52 -4 58 -5 62 -4', '#b9c6ea', 3)
    o = wing + g(wing, 'scale(-1,1)') + rect(-36, -30, 72, 64, '#e2a05a', 6) + '<path d="M-33 8 H33 V28 Q33 31 30 31 H-30 Q-33 31 -33 28 Z" fill="#c67f41"/>' + rect(-40, -38, 80, 22, '#f0b872', 5)
    o += '<rect x="-8" y="-36" width="16" height="67" fill="#e2413f"/>' + line('M-8 -16 V31 M8 -16 V31', INK, 2.5) + rect(-40, -38, 80, 22, 'none', 5) + rect(16, -8, 14, 16, '#fff6e2', 1, T) + circ(23, 0, 3, '#2f9fd0', '')
    return o + path('M0 -38 C-26 -66 -34 -40 0 -38 C26 -66 34 -40 0 -38 Z', '#ff5a4d') + circ(0, -40, 5, '#ff5a4d', T)

def pin():
    return path('M0 58 L-16 30 C-46 24 -52 -6 -46 -24 C-38 -50 38 -50 46 -24 C52 -6 46 24 16 30 Z', '#fff6e2') + rect(-28, -26, 56, 38, '#ffc93f', 5) + line('M-26 -22 L0 -2 L26 -22', INK, 4) + circ(0, -1, 7, '#e2413f', T)

def star(fill, hi):
    p = ' '.join(f'{"L" if i else "M"}{(46 if i%2==0 else 22)*math.sin(i*math.pi/5):.1f} {-(46 if i%2==0 else 22)*math.cos(i*math.pi/5):.1f}' for i in range(10)) + ' Z'
    return f'<path d="{p}" fill="{INK}" stroke="{INK}" stroke-width="20" stroke-linejoin="round"/><path d="{p}" fill="{fill}" stroke="{fill}" stroke-width="8" stroke-linejoin="round"/>' + line('M-26 -9 L-9 -12 L-3 -26', hi, 7)

def puff(): return path('M-26 14 C-42 10 -38 -14 -22 -14 C-18 -34 12 -34 16 -18 C36 -20 40 10 24 14 Z', '#fff', 'stroke="#c9b9ea" stroke-width="4"')
def flame(): return path('M44 -15 C20 -24 -6 -14 -46 2 C-8 12 22 22 44 15 Z', '#ff7a3d') + path('M44 -8 C26 -12 10 -6 -12 1 C10 7 26 11 44 8 Z', '#ffe45c', 'stroke="none"')
def lantern():
    return '<radialGradient id="l"><stop offset="0" stop-color="#ffc46b" stop-opacity=".55"/><stop offset="1" stop-color="#ffb05a" stop-opacity="0"/></radialGradient><circle r="58" fill="url(#l)"/>' \
        '<path d="M-14 22 C-24 6 -26 -20 -16 -30 C-6 -36 6 -36 16 -30 C26 -20 24 6 14 22 Z" fill="#ff9f4d"/><path d="M-6 22 C-12 2 -12 -20 -6 -33 H6 C12 -20 12 2 6 22 Z" fill="#ffd27a"/><rect x="-14" y="20" width="28" height="5" rx="2" fill="#c9603f"/>'

# ---------- nền ----------
def swirl(x, y, r, color, w, flip=1):
    p = [(x + flip * r * (1 - t / 104) * math.cos(t * .105), y - r * (1 - t / 104) * math.sin(t * .105)) for t in range(94)]
    return line('M' + ' L'.join(f'{a:.1f} {b:.1f}' for a, b in p), color, w)
def bank(y, seed, fill, rim, lo, hi, W=2600, H=1400):
    rnd = random.Random(seed); x = -80; d = f'M-80 {H} V{y}'; o = ''; sw = ''
    while x < W + 80:
        r = rnd.uniform(lo, hi); ny = y + rnd.uniform(-lo * .4, lo * .4)
        d += f' A{r} {r} 0 0 1 {x+r*1.55:.0f} {ny:.0f}'
        if rnd.random() < .6: sw += swirl(x + r * .78, ny + r * .28, r * .42, rim, max(3, r * .05), rnd.choice((1, -1)))
        x += r * 1.55
    return f'<path d="{d} V{H} Z" fill="{fill}" stroke="{rim}" stroke-width="5"/>' + sw

def sky():
    rnd = random.Random(5); W, H = 2600, 1400
    o = '<defs><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1b2160"/><stop offset=".45" stop-color="#3b3a94"/><stop offset=".72" stop-color="#7a4fa8"/><stop offset=".9" stop-color="#e0799c"/><stop offset="1" stop-color="#ffb184"/></linearGradient><radialGradient id="m"><stop offset=".55" stop-color="#f08fd0" stop-opacity=".5"/><stop offset="1" stop-color="#b070f0" stop-opacity="0"/></radialGradient><clipPath id="mc"><circle cx="1330" cy="560" r="235"/></clipPath></defs>'
    o += f'<rect width="{W}" height="{H}" fill="url(#s)"/>'
    for _ in range(190): o += f'<circle cx="{rnd.uniform(0,W):.0f}" cy="{rnd.uniform(0,900):.0f}" r="{rnd.uniform(1.2,3.4):.1f}" fill="#fff" opacity="{rnd.uniform(.35,.95):.2f}"/>'
    for _ in range(26):
        x, y, r = rnd.uniform(40, W), rnd.uniform(40, 820), rnd.uniform(8, 17)
        o += f'<path d="M{x} {y-r} Q{x} {y} {x+r} {y} Q{x} {y} {x} {y+r} Q{x} {y} {x-r} {y} Q{x} {y} {x} {y-r} Z" fill="#fff0b8"/>'
    # trăng có cây đa, chú Cuội
    o += '<circle cx="1330" cy="560" r="400" fill="url(#m)"/><circle cx="1330" cy="560" r="235" fill="#f6d6a4"/><g clip-path="url(#mc)"><g fill="#e0a98f" opacity=".6"><circle cx="1220" cy="450" r="38"/><circle cx="1290" cy="395" r="17"/><circle cx="1165" cy="560" r="22"/><circle cx="1265" cy="660" r="16"/></g>'
    o += '<g fill="#c08aa6"><path d="M1080 740 C1200 690 1400 700 1580 720 V820 H1080 Z"/><path d="M1408 716 C1420 660 1404 620 1390 590 L1412 600 L1424 570 L1438 604 L1464 584 C1446 624 1444 670 1462 718 Z"/><path d="M1320 590 C1290 560 1320 520 1350 524 C1356 478 1420 470 1440 500 C1480 478 1530 510 1520 546 C1550 570 1526 612 1490 606 C1460 628 1420 610 1406 612 C1376 628 1330 620 1320 590 Z"/><path d="M1350 712 C1346 690 1352 676 1364 674 C1356 662 1366 650 1376 652 C1388 654 1390 668 1382 674 C1394 680 1396 698 1394 714 Z"/></g></g>'
    o += line('M1560 190 L1740 262', '#fff', 4).replace('/>', ' opacity=".55"/>') + '<circle cx="1741" cy="262" r="7" fill="#fff"/>'
    for x, y, k, c in [(560, 420, 1, '#5a51a8'), (1960, 330, 1.15, '#5a51a8'), (900, 760, .8, '#8a63b5'), (1850, 800, 1.0, '#8a63b5')]:
        o += g(f'<path d="M-170 20 C-200 20 -200 -14 -168 -14 C-160 -50 -100 -58 -80 -30 C-60 -74 20 -74 30 -28 C60 -50 110 -38 110 -8 C160 -14 170 20 140 20 Z" fill="{c}"/>' + swirl(-120, -8, 20, '#8f83d6', 4) + swirl(-24, -18, 28, '#8f83d6', 4, -1) + swirl(76, -4, 18, '#8f83d6', 4), f'translate({x},{y}) scale({k})')
    # núi đá vôi và chùa ở xa nhô lên khỏi mây
    karst = lambda x, y, k, c, hi: g(f'<path d="M-150 260 C-140 120 -120 40 -84 20 C-60 4 -40 40 -30 90 C-16 -40 10 -110 48 -106 C90 -100 96 20 112 110 C124 80 150 84 160 120 C176 170 180 220 184 260 Z" fill="{c}"/><path d="M18 -40 C26 -70 38 -84 50 -82 M-98 60 C-92 48 -84 42 -76 44" fill="none" stroke="{hi}" stroke-width="7" stroke-linecap="round"/>', f'translate({x},{y}) scale({k})')
    o += karst(1720, 985, .8, '#80509f', '#a873bd') + karst(2130, 960, 1.05, '#74489a', '#9c68b8') + karst(1930, 1040, .7, '#8d5aa8', '#b581c4') + karst(960, 1040, .62, '#80509f', '#a873bd') + karst(330, 1000, .9, '#74489a', '#9c68b8')
    roof = lambda y, w: f'<path d="M{-w-18} {y-6} C{-w} {y-2} {-w+14} {y-18} {-w+20} {y-30} H{w-20} C{w-14} {y-18} {w} {y-2} {w+18} {y-6} L{w-4} {y+8} H{-w+4} Z"/>'
    o += g('<g fill="#5f3a8c">' + ''.join(roof(-i * 52, 62 - i * 9) + f'<rect x="{-36+i*6}" y="{-i*52+4}" width="{72-i*12}" height="34"/>' for i in range(4)) + '<path d="M-5 -184 L0 -226 L5 -184 Z"/></g>' + ''.join(f'<rect x="{x}" y="{-i*52+12}" width="9" height="15" rx="3" fill="#ffc46b"/>' for i in range(4) for x in (-18, 9)), 'translate(1560,1090) scale(.95)')
    return o + bank(1130, 3, '#7e57ad', '#a57fca', 70, 130)
def clouds_mid(): return bank(150, 8, '#a868b4', '#d29ad0', 70, 120, 2600, 420)
def clouds_front(): return bank(140, 21, '#e58aa8', '#ffc0c0', 60, 115, 2600, 360)

# ---------- giao diện ----------
def logo():
    letters = ''; x = 0
    top = [('B', 0, 8), ('Ư', 0, -4), ('U', 0, 3), (' ', 0, 0), ('T', 0, -3), ('Á', 0, 5)]
    adv = {'B': 128, 'Ư': 146, 'U': 138, ' ': 52, 'T': 116, 'Á': 138}
    for i, (ch, _, dy) in enumerate(top):
        if ch != ' ': letters += f'<text transform="translate({x-330+adv[ch]/2},{dy}) rotate({(-6,4,-3,0,-4,5)[i]})" text-anchor="middle" font-size="196">{ch}</text>'
        x += adv[ch]
    both = lambda extra: f'<g {extra}>{letters}</g>'
    o = both(f'transform="translate(0,16)" fill="{INK}" stroke="{INK}" stroke-width="44" stroke-linejoin="round"') + both(f'fill="{INK}" stroke="{INK}" stroke-width="44" stroke-linejoin="round"') + both('fill="#e0682f" stroke="#e0682f" stroke-width="12" stroke-linejoin="round" transform="translate(0,9)"') + both('fill="#ffc93f" stroke="#ffc93f" stroke-width="10" stroke-linejoin="round"')
    o += path('M-420 74 L-318 60 V136 L-420 150 L-392 112 Z', '#b52f3a', S.replace('"5"', '"8"')) + path('M420 74 L318 60 V136 L420 150 L392 112 Z', '#b52f3a', S.replace('"5"', '"8"'))
    o += path('M-350 44 Q0 18 350 44 V132 Q0 106 -350 132 Z', '#e2413f', S.replace('"5"', '"8"'))
    return o + text(0, 98, 74, 'TRỌNG LỰC', '#fff6e2', f'letter-spacing="8" stroke="{INK}" stroke-width="10" paint-order="stroke" stroke-linejoin="round"')
def icon_replay(): return line('M22 -14 A26 26 0 1 0 26 8', '#fff', 11) + path('M30 -30 V-6 H6 Z', '#fff', 'stroke="#fff" stroke-width="3" stroke-linejoin="round"')  # trắng để UI tự đổi màu
def icon_pause(): return line('M-11 -18 V18 M11 -18 V18', '#fff', 13)
def icon_lock(): return line('M-15 -4 V-16 A15 15 0 0 1 15 -16 V-4', INK, 9) + rect(-25, -6, 50, 38, '#ffc93f', 7) + circ(0, 10, 5, INK, '') + line('M0 12 V20', INK, 5)

def centered(fn, w, h, cx=.5, cy=.5): return lambda: (w, h, f'<g transform="translate({w*cx},{h*cy})">{fn()}</g>')
SPRITES = {  # tên: (hàm, tỉ lệ xuất)
    'sky': (lambda: (2600, 1400, sky()), 1.5), 'clouds_mid': (lambda: (2600, 420, clouds_mid()), 1.2), 'clouds_front': (lambda: (2600, 360, clouds_front()), 1.2),
    'planet_home': (centered(planet_home, 680, 680), 2), 'planet_target': (centered(planet_target, 600, 600), 2),
    'rider_normal': (centered(lambda: rider('normal'), 260, 220, .55, .58), 3), 'rider_happy': (centered(lambda: rider('happy'), 260, 220, .55, .58), 3), 'rider_scared': (centered(lambda: rider('scared'), 260, 220, .55, .58), 3),
    'granny': (centered(granny, 130, 220), 3), 'parcel': (centered(parcel, 170, 140, .5, .55), 3), 'pin': (centered(pin, 120, 130), 3),
    'star': (centered(lambda: star('#ffc93f', '#fff2b8'), 130, 130), 2), 'star_empty': (centered(lambda: star('#cbbfd6', '#e6dded'), 130, 130), 2),
    'dot': (lambda: (30, 30, circ(15, 15, 10, '#fff6e2', T)), 3), 'puff': (centered(puff, 100, 70), 2), 'flame': (centered(flame, 110, 60), 3), 'lantern': (centered(lantern, 120, 120), 2),
    'logo': (centered(logo, 960, 420, .5, .56), 1.5), 'icon_replay': (centered(icon_replay, 80, 80), 2), 'icon_pause': (centered(icon_pause, 80, 80), 2), 'icon_lock': (centered(icon_lock, 80, 100), 2),
}

def render(name):
    fn, scale = SPRITES[name]; w, h, body = fn()
    html = f'''<meta charset="utf-8"><style>@font-face{{font-family:N;src:url("{FONT}");font-weight:200 1000}}body{{margin:0;background:transparent}}svg{{display:block}}text{{font-family:N;font-weight:1000}}</style>
<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>'''
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        page = os.path.join(tmp, 'a.html'); open(page, 'w', encoding='utf-8').write(html)
        out = os.path.join(OUT, name + '.png')
        subprocess.run([CHROME, '--headless=new', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', '--default-background-color=00000000', f'--user-data-dir={tmp}/p', f'--force-device-scale-factor={scale}', f'--window-size={w},{h}', '--virtual-time-budget=1500', f'--screenshot={out}', 'file:///' + page.replace('\\', '/')], check=True, capture_output=True, timeout=60)
    print(name, os.path.getsize(out) // 1024, 'KB')

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    with ThreadPoolExecutor(4) as pool: list(pool.map(render, sys.argv[1:] or SPRITES))
