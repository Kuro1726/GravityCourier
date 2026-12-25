"""Tổng hợp nhạc nền và hiệu ứng vào Assets/Resources/Sound. Cần numpy, scipy, ffmpeg.
Chạy: python art/sound.py [tên...]"""
import os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets', 'Resources', 'Sound')
TAU = 2 * np.pi
def t_(sec): return np.arange(int(sec * SR)) / SR
def hz(midi): return 440 * 2 ** ((midi - 69) / 12)
def fade(x, a=.004, r=.02):
    a, r = int(a * SR), int(r * SR); x = x.copy(); x[:a] *= np.linspace(0, 1, a); x[-r:] *= np.linspace(1, 0, r); return x
def band(x, lo, hi): return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), x)
def low(x, f): return sosfilt(butter(2, f, 'low', fs=SR, output='sos'), x)
def noise(sec, seed=1): return np.random.default_rng(seed).standard_normal(int(sec * SR))
def glide(freqs): return np.sin(TAU * np.cumsum(freqs) / SR)

# ---------- nhạc cụ ----------
def tranh(m, dur):          # đàn tranh: dây gảy, hơi rung ở đuôi
    t = t_(max(1.6, dur + 1)); f = hz(m); bend = .012 * np.exp(-t * 28) + .0025 * np.sin(TAU * 5.2 * t) * np.clip(t * 2.5, 0, 1)
    ph = TAU * f * np.cumsum(1 + bend) / SR
    return fade(sum(np.sin(k * ph) * abs(np.sin(np.pi * k * .19)) / k ** .95 * np.exp(-t * (1.7 + .85 * k)) for k in range(1, 12) if k * f < 15000), .002, .3)
def sao(m, dur):            # sáo trúc: hơi thở và rung nhẹ
    t = t_(dur + .12); f = hz(m); ph = TAU * f * np.cumsum(1 - .02 * np.exp(-t * 30) + .005 * np.sin(TAU * 5.4 * t) * np.clip(t * 2 - .4, 0, 1)) / SR
    x = np.sin(ph) + .28 * np.sin(2 * ph) + .1 * np.sin(3 * ph) + .09 * band(noise(len(t) / SR + .001, int(m))[:len(t)], f * .9, min(f * 2.4, 15000))
    return fade(x * .55, .05, .12)
def trung(m, dur):          # đàn t'rưng: ống tre gõ
    t = t_(.9); f = hz(m); return fade(np.sin(TAU * f * t) * np.exp(-t * 8) + .35 * np.sin(TAU * f * 3.93 * t) * np.exp(-t * 26) + .12 * noise(.9, 3) * np.exp(-t * 160), .001, .1)
def bass(m, dur):
    t = t_(dur + .1); f = hz(m); return fade((np.sin(TAU * f * t) + .35 * np.sin(TAU * 2 * f * t)) * np.exp(-t * 1.6), .01, .1)
def pad(m, dur):
    t = t_(dur + .8); f = hz(m); return fade(sum(np.sin(TAU * f * d * t + p) for d, p in ((.997, 0), (1.003, 1), (2.002, 2))) * .3, .7, .8)
def drum(m, dur): t = t_(.35); return fade(glide(62 + 70 * np.exp(-t * 32)) * np.exp(-t * 13), .001, .05)
def shaker(m, dur): t = t_(.09); return fade(band(noise(.09, 7), 5000, 11000) * np.exp(-t * 55), .002, .02) * .5
def block(m, dur): t = t_(.12); return fade(np.sin(TAU * hz(m) * t) * np.exp(-t * 55), .001, .02)

class Song:
    """Bộ đệm vòng: nốt và vang tràn qua cuối thì quấn về đầu, nên lặp không bị khựng."""
    def __init__(s, bpm, beats): s.b = 60 / bpm; s.n = int(round(beats * s.b * SR)); s.mix = np.zeros((s.n, 2))
    def add(s, ins, m, beat, dur, vol, pan=0.):
        x = ins(m, dur * s.b) * vol; i = (int(beat * s.b * SR) + np.arange(len(x))) % s.n
        np.add.at(s.mix, (i, 0), x * np.sqrt((1 - pan) / 2)); np.add.at(s.mix, (i, 1), x * np.sqrt((1 + pan) / 2))
    def tune(s, ins, notes, start, vol, pan=0., up=0):
        b = start
        for tok in notes.split():
            m, d = tok.split(':'); d = float(d)
            if m != '-': s.add(ins, int(m) + up, b, d * .96, vol, pan)
            b += d
        return b
    def done(s, wet=.28, tail=1.9):
        t = t_(tail); out = np.zeros_like(s.mix)
        for c in (0, 1):
            ir = low(noise(tail, 40 + c), 5200) * np.exp(-t * 3.4); ir /= np.sqrt((ir ** 2).sum())
            out[:, c] = s.mix[:, c] + wet * np.fft.irfft(np.fft.rfft(s.mix[:, c]) * np.fft.rfft(np.pad(ir, (0, s.n - len(ir)))), s.n)
        return np.tanh(out / np.sqrt((out ** 2).mean()) * .13) * .95

def music_lantern():        # màn 1 và menu: đêm trung thu, vui mà êm. Sol ngũ cung
    s = Song(98, 64)
    a = '67:1 69:.5 71:.5 74:1 71:1 69:1 71:.5 69:.5 67:2 64:1 67:.5 69:.5 71:1 69:1 67:.5 69:.5 64:1 62:2 '
    b = '74:1.5 76:.5 74:1 71:1 69:.5 71:.5 74:1 69:2 76:1 74:.5 71:.5 69:1 71:1 67:1 69:1 67:2 '
    s.tune(tranh, a, 0, .5, -.15); s.tune(sao, a, 16, .2, .2, 12); s.tune(tranh, a, 16, .32, -.2); s.tune(sao, b, 32, .24, .2, 12); s.tune(tranh, a, 48, .5, -.15)
    s.tune(sao, '79:3 76:1 74:4 71:3 74:1 79:4', 48, .1, .3)
    for bar, r in enumerate([43, 43, 40, 38, 43, 40, 45, 38] + [43, 40, 45, 38, 40, 45, 38, 43]):
        ch = {43: (55, 59, 62, 67), 40: (52, 55, 59, 64), 45: (57, 60, 64, 69), 38: (50, 57, 62, 66)}[r]; q = bar * 4
        s.add(bass, r, q, 1.8, .34); s.add(bass, r + 7, q + 2, 1.5, .24)
        for k, i in enumerate((0, 1, 2, 3, 2, 1, 2, 1)): s.add(tranh, ch[i], q + k * .5, .5, .13, .35 if k % 2 else -.35)
        for m in ch[:3]: s.add(pad, m, q, 4, .045, .1)
        s.add(drum, 0, q, 1, .3); s.add(drum, 0, q + 2.5, 1, .18)
        for k in range(8): s.add(shaker, 0, q + k * .5, 1, .1 if k % 2 else .05, .4)
    return s.done()
def music_sea():            # màn 2: ru theo nhịp sóng 3/4. La thứ ngũ cung
    s = Song(92, 72)
    a = '69:2 72:1 76:2 74:1 72:1 74:1 72:1 69:3 67:2 69:1 72:2 69:1 67:1 64:1 67:1 69:3 '
    b = '76:2 79:1 81:2 79:1 76:1 74:1 72:1 74:3 72:2 74:1 76:2 72:1 69:1 72:1 67:1 69:3 '
    s.tune(sao, a, 0, .25, .15); s.tune(sao, b, 24, .24, .15); s.tune(sao, a, 48, .22, .15); s.tune(tranh, a, 48, .28, -.3, -12)
    for bar, r in enumerate([45, 41, 43, 45, 48, 43, 40, 45] + [45, 48, 41, 43, 41, 48, 43, 45] + [45, 41, 43, 45, 48, 43, 40, 45]):
        ch = {45: (57, 60, 64, 69), 41: (53, 57, 60, 65), 43: (55, 59, 62, 67), 48: (55, 60, 64, 67), 40: (52, 55, 59, 64)}[r]; q = bar * 3
        s.add(bass, r - (12 if r == 48 else 0), q, 2.6, .34)
        for k, i in enumerate((0, 1, 2, 3, 2, 1)): s.add(tranh, ch[i], q + k * .5, .5, .17, .4 if k % 2 else -.4)
        for m in ch[:3]: s.add(pad, m, q, 3, .06, -.1)
        if bar % 2 == 0: s.add(block, 81, q + 1, 1, .05, .5)
    n = s.n; w = np.random.default_rng(5).standard_normal(n); f = np.fft.rfftfreq(n, 1 / SR)   # sóng biển, lọc theo vòng
    w = np.fft.irfft(np.fft.rfft(w) * (f > 250) * np.exp(-f / 1100), n); w /= np.abs(w).max()
    s.mix += (w * (.5 - .5 * np.cos(TAU * 8 * np.arange(n) / n)) ** 2 * .22)[:, None]
    return s.done(.34)
def music_dusk():           # màn 3: t'rưng rộn ràng vùng cao. Fa ngũ cung
    s = Song(116, 64)
    a = '65:.5 67:.5 69:.5 72:.5 74:1 72:1 69:.5 72:.5 69:.5 67:.5 65:2 62:.5 65:.5 67:.5 69:.5 67:1 65:1 67:.5 69:.5 67:.5 62:.5 60:2 '
    b = '77:1 74:.5 72:.5 74:1 72:1 69:.5 72:.5 74:.5 72:.5 69:2 74:1 72:.5 69:.5 67:1 69:1 72:.5 69:.5 67:.5 69:.5 65:2 '
    s.tune(trung, a, 0, .55, -.2); s.tune(trung, a, 16, .55, -.2); s.tune(sao, a, 16, .14, .25, 12); s.tune(sao, b, 32, .25, .25); s.tune(trung, b, 32, .26, -.3, -12); s.tune(trung, b, 48, .5, -.2); s.tune(sao, '84:3 81:1 79:4 77:3 79:1 77:4', 48, .1, .3)
    for bar, r in enumerate([41, 46, 38, 36, 41, 46, 38, 36] + [41, 38, 46, 36, 38, 46, 36, 41]):
        ch = {41: (53, 57, 60), 46: (53, 58, 62), 38: (53, 57, 62), 36: (52, 55, 60)}[r]; q = bar * 4
        for o, d in ((0, 0), (1.5, 0), (2, 7), (3, 0)): s.add(bass, r + d, q + o, .9, .27)
        for k, i in enumerate((0, 2, 1, 2, 0, 2, 1, 2)): s.add(trung, ch[i] + 12 * (k in (3, 7)), q + k * .5, .5, .15, .35 if k % 2 else -.35)
        for m in ch: s.add(pad, m, q, 4, .04, .1)
        for o, v in ((0, .36), (1.5, .2), (2, .28), (3.5, .16)): s.add(drum, 0, q + o, 1, v)
        for k in range(8): s.add(shaker, 0, q + k * .5, 1, .13 if k % 2 else .06, .4)
        s.add(block, 86, q + 1, 1, .09, -.5); s.add(block, 81, q + 3, 1, .07, -.5)
    return s.done(.22)

# ---------- hiệu ứng ----------
def seq(parts, sec):
    out = np.zeros(int(sec * SR))
    for at, x in parts: i = int(at * SR); x = x[:len(out) - i]; out[i:i + len(x)] += x
    return out
def click(): t = t_(.09); return fade(glide(760 + 500 * np.exp(-t * 90)) * np.exp(-t * 60), .001, .02) * .8
def tick(): t = t_(.045); return fade(glide(np.full(len(t), 1250.)) * np.exp(-t * 110), .001, .01)
def launch():
    def horn(d): t = t_(d); return fade(low(np.sign(np.sin(TAU * 523 * t)) + np.sign(np.sin(TAU * 659 * t)), 2600) * .22, .006, .02)
    t = t_(.75); w = band(noise(.75, 9), 300, 3800) * np.sin(np.pi * np.clip(t / .75, 0, 1)) ** .6 * np.exp(-t * 2.4) * .55
    r = low(glide(70 + 170 * np.clip(t * 2.2, 0, 1)) * .6 + .4 * np.sign(glide(35 + 85 * np.clip(t * 2.2, 0, 1))), 900) * np.exp(-t * 3) * .6
    return seq([(0, horn(.07)), (.1, horn(.1)), (.16, fade(w + r, .02, .15))], .95)
def looped(fn, n):          # nhiễu lọc trong miền tần số, tự khép vòng
    f = np.fft.rfftfreq(n, 1 / SR); x = np.fft.irfft(np.fft.rfft(np.random.default_rng(11).standard_normal(n)) * fn(f), n); return x / np.abs(x).max()
def engine():               # xe máy: 16 nhịp nổ mỗi giây
    n = SR; t = np.arange(n) / SR; p = (t * 16) % 1; e = np.exp(-p * 5) * np.clip(p * 30, 0, 1)
    return e * (np.sin(TAU * 96 * t) * .7 + np.sin(TAU * 192 * t) * .25 + looped(lambda f: (f > 80) * np.exp(-f / 500), n) * .5) * .8
def boost(): n = SR; t = np.arange(n) / SR; return looped(lambda f: (f > 250) * np.exp(-f / 1500), n) * (.8 + .2 * np.sin(TAU * 11 * t))
def bell(m, sec, d=6): t = t_(sec); f = hz(m); return fade((np.sin(TAU * f * t) + .4 * np.sin(TAU * 2.76 * f * t) * np.exp(-t * 9) + .25 * np.sin(TAU * 2 * f * t)) * np.exp(-t * d), .002, .05)
def pickup(): return seq([(0, bell(79, .5, 9) * .6), (.07, bell(86, .5, 7) * .7)], .6)
def star(): return seq([(0, bell(84, .8, 5) * .7), (.03, bell(91, .7, 7) * .3)], .85)
def deliver():
    p = [(i * .1, tranh(m, .4) * .5) for i, m in enumerate((67, 71, 74, 79))]
    return seq(p + [(i * .1, bell(m, .8, 5) * .28) for i, m in enumerate((67, 71, 74, 79))] + [(.42, tranh(m, 1) * .32) for m in (67, 74, 79, 83)] + [(.42 + i * .05, bell(91 + (0, 3, 5, 8)[i % 4], .5, 9) * .1) for i in range(9)], 1.9)
def crash():
    t = t_(.4); thud = glide(48 + 130 * np.exp(-t * 22)) * np.exp(-t * 9); crunch = band(noise(.4, 4), 400, 5000) * np.exp(-t * 16) * .6
    u = t_(.7); boing = glide(210 + 90 * np.sin(TAU * (13 - 7 * u) * u)) * np.exp(-u * 5) * .4
    return seq([(0, fade(thud, .001)), (0, fade(crunch, .001)), (.1, fade(boing, .01, .1)), (.2, block(76, .1) * .3), (.31, block(72, .1) * .25), (.45, block(69, .1) * .2)], .95)
def grumble():
    t = t_(.75); f = 92 + 26 * np.sin(np.pi * np.clip(t / .5, 0, 1)) + 3 * np.sin(TAU * 27 * t); ph = np.cumsum(f) / SR; saw = 2 * (ph % 1) - 1
    return fade((band(saw, 330, 620) * 1.4 + band(saw, 850, 1250) * .6 + low(saw, 220) * .6) * np.sin(np.pi * np.clip(t / .75, 0, 1)) ** .5, .03, .12)
def lost():
    t = t_(1.2); f = 1050 * 2 ** (-t * 1.7) * (1 + .02 * np.sin(TAU * 7 * t)); return fade((glide(f) + .2 * glide(2 * f)) * np.linspace(1, .25, len(t)), .03, .25)

MUSIC = {f.__name__: f for f in (music_lantern, music_sea, music_dusk)}
EFFECTS = {f.__name__: f for f in (click, tick, launch, engine, boost, pickup, star, deliver, crash, grumble, lost)}
def render(name):
    x = (MUSIC.get(name) or EFFECTS[name])()
    if name in EFFECTS: x = x / np.abs(x).max() * .8; wavfile.write(os.path.join(OUT, name + '.wav'), SR, (x * 32767).astype('<i2'))
    else:
        with tempfile.TemporaryDirectory() as tmp:
            w = os.path.join(tmp, 'a.wav'); wavfile.write(w, SR, (x / max(1, np.abs(x).max() / .9) * 32767).astype('<i2'))
            subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', w, '-c:a', 'libvorbis', '-q:a', '5', os.path.join(OUT, name + '.ogg')], check=True)
    return name
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    with ThreadPoolExecutor(4) as pool: print(*pool.map(render, sys.argv[1:] or [*MUSIC, *EFFECTS]))
