#!/usr/bin/env python3
"""Original arcade-strategy sound effects, synthesised from scratch (needs ffmpeg)."""
import math, os, random, struct, subprocess, tempfile, wave

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/Resources/Sounds")
random.seed(7)

def silence(d): return [0.0] * int(SR * d)

def tone(freq, d, amp=0.5, end=None, harmonics=(1.0,), decay=5.0, attack=0.004):
    n = int(SR * d); out = []; ph = 0.0
    for i in range(n):
        t = i / n
        f = freq + ((end or freq) - freq) * t
        ph += 2 * math.pi * f / SR
        env = min(1.0, i / (SR * attack)) * math.exp(-decay * t) * min(1.0, (n - i) / 400)
        out.append(amp * env * sum(h * math.sin(ph * (k + 1)) for k, h in enumerate(harmonics)) / sum(harmonics))
    return out

def noise(d, amp=0.5, decay=6.0, smooth=0.5):
    n = int(SR * d); out = []; last = 0.0
    for i in range(n):
        last = last * smooth + random.uniform(-1, 1) * (1 - smooth)
        out.append(amp * last * math.exp(-decay * i / n) * min(1.0, i / 80) * min(1.0, (n - i) / 400))
    return out

def mix(*parts):
    """parts: (start_seconds, samples)"""
    n = max(int(s * SR) + len(p) for s, p in parts); out = [0.0] * n
    for s, p in parts:
        o = int(s * SR)
        for i, v in enumerate(p): out[o + i] += v
    return out

def brass(f, d, amp=0.5): return tone(f, d, amp, harmonics=(1, .6, .45, .3, .2), decay=1.8, attack=0.02)
def bell(f, d, amp=0.5): return tone(f, d, amp, harmonics=(1, .1, .35), decay=6.0)
def drum(amp=0.9): return mix((0, tone(150, 0.28, amp, end=45, decay=5)), (0, noise(0.08, amp * 0.5, 7, 0.7)))

def save(name, samples, ext="ogg"):
    peak = max(1.0, max(abs(v) for v in samples) / 0.95)
    tmp = os.path.join(tempfile.mkdtemp(), name + ".wav")
    with wave.open(tmp, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(v / peak * 32000)) for v in samples))
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", tmp, os.path.join(OUT, name + "." + ext)], check=True)
    print("ok", name)

C5, E5, G5, A5, C6, E6, G4, C4 = 523.25, 659.25, 783.99, 880.0, 1046.5, 1318.5, 392.0, 261.63

save("click", mix((0, tone(620, 0.09, 0.7, end=320, decay=4)), (0, noise(0.025, 0.35, 5, 0.2))))
save("ui_tab", mix((0, noise(0.14, 0.7, 3, 0.85)), (0.02, tone(380, 0.1, 0.35, end=760, decay=3))))
save("ui_popup", mix((0, tone(300, 0.16, 0.6, end=900, decay=3)), (0.06, bell(E6, 0.2, 0.25))))
save("card_select", mix((0, bell(A5, 0.18, 0.6)), (0, noise(0.04, 0.4, 5, 0.3))))
save("card_play", mix((0, noise(0.18, 0.8, 4, 0.9)), (0.09, drum(0.8)), (0.1, bell(C6, 0.22, 0.25))))
save("search_tick", mix((0, bell(G5, 0.12, 0.35)), (0, noise(0.02, 0.25, 4, 0.1))))
save("match_found", mix((0, drum()), (0, brass(G4, .18)), (.17, brass(C5, .18)), (.34, brass(E5, .18)), (.51, brass(G5, .7)), (.51, brass(C5, .7, .35)), (.51, drum())))
save("match_start", mix((0, drum()), (0.18, drum(0.7)), (0.36, drum()), (0.36, brass(C4, .8, .6)), (0.36, brass(G4, .8, .5))))
save("victory", mix((0, brass(C5, .2)), (.2, brass(E5, .2)), (.4, brass(G5, .2)), (.6, brass(C6, 1.1, .6)), (.6, brass(E5, 1.1, .35)), (.6, brass(G5, 1.1, .35)), (0, drum()), (.6, drum()), (.75, bell(E6, .8, .25))))
save("defeat", mix((0, brass(G4, .4)), (.4, brass(349.23, .4)), (.8, brass(311.13, .4)), (1.2, brass(C4, 1.1, .6)), (1.2, drum())))
save("attack_swing", noise(0.16, 0.8, 4, 0.75))
save("tower_shoot", mix((0, tone(900, 0.12, 0.45, end=180, decay=4)), (0, noise(0.07, 0.45, 5, 0.5))))
save("tower_destroyed", mix((0, drum()), (0, noise(1.1, 1.0, 4, 0.92)), (0.12, drum(0.8)), (0.3, noise(0.7, 0.6, 4, 0.6))))
