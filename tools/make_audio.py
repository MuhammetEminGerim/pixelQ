# -*- coding: utf-8 -*-
"""Filiz oyunu icin prosedurel muzik ve ses efektleri uretir.
Kullanim: python tools/make_audio.py
Cikti: Assets/Resources/Audio/*.wav
"""
import math
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)
RNG = np.random.default_rng(20261217)


def midi(m):
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


def write_wav(name, data, stereo=True):
    data = np.asarray(data, dtype=np.float64)
    data = np.clip(data, -1.0, 1.0)
    if stereo and data.ndim == 1:
        data = np.stack([data, data], axis=1)
    if not stereo and data.ndim == 2:
        data = data.mean(axis=1)
    pcm = (data * 32767.0).astype(np.int16)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("yazildi:", path, "%.1fs" % (len(pcm) / SR))


# --------------------------------------------------------------------------- temel sentez
def env_ar(n, attack, release):
    env = np.ones(n)
    a = min(n, max(1, int(attack * SR)))
    r = min(n, max(1, int(release * SR)))
    env[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    env[-r:] *= np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return env


def pluck(freq, dur=1.2, amp=0.25, decay=4.5, bright=0.35):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * decay)
    w = np.sin(2 * np.pi * freq * t)
    w += bright * 0.55 * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t * decay * 1.6)
    w += bright * 0.25 * np.sin(2 * np.pi * freq * 3.01 * t) * np.exp(-t * decay * 2.4)
    return amp * env * w


def bell(freq, dur=2.6, amp=0.2, decay=1.5):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.minimum(1.0, t / 0.003) * np.exp(-t * decay)
    w = np.sin(2 * np.pi * freq * t)
    w += 0.32 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t * decay * 2.2)
    w += 0.18 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t * decay * 3.8)
    return amp * env * w


def pad(freq, dur, amp=0.1, attack=0.7, release=1.2, trem=0.08, spread=0.5):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = np.zeros(n)
    harm = (1.0, 0.32, 0.13, 0.05)
    for k, h in enumerate(harm, start=1):
        w += h * (np.sin(2 * np.pi * freq * k * t)
                  + spread * np.sin(2 * np.pi * freq * k * 1.004 * t + 0.7 * k)
                  + spread * 0.8 * np.sin(2 * np.pi * freq * k * 0.997 * t + 1.3 * k))
    w *= 1.0 + trem * np.sin(2 * np.pi * 0.21 * t)
    return amp * 0.2 * env_ar(n, attack, release) * w


def bass(freq, dur, amp=0.3, attack=0.012, release=0.2, decay=1.0):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = np.sin(2 * np.pi * freq * t) + 0.32 * np.sin(2 * np.pi * 2 * freq * t) + 0.1 * np.sin(2 * np.pi * 3 * freq * t)
    env = np.minimum(1.0, t / attack) * np.exp(-t * decay)
    r = min(n, int(release * SR))
    env[-r:] *= np.linspace(1, 0, r)
    return amp * env * w


def kick(amp=0.4, f0=110.0, f1=42.0, dur=0.35, decay=9.0):
    n = int(dur * SR)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t * 28.0)
    ph = 2 * np.pi * np.cumsum(f) / SR
    env = np.minimum(1.0, t / 0.002) * np.exp(-t * decay)
    return amp * env * np.sin(ph)


def noise_burst(amp=0.1, dur=0.08, decay=30.0, lowpass=0.0, hp=False, attack=0.002):
    n = int(dur * SR)
    t = np.arange(n) / SR
    w = RNG.standard_normal(n)
    if lowpass > 0:
        k = max(1, int(lowpass))
        w = np.convolve(w, np.ones(k) / k, mode="same")
    if hp:
        w = np.diff(w, prepend=0.0)
    env = np.minimum(1.0, t / attack) * np.exp(-t * decay)
    return amp * env * w


class Mix:
    """Dongusel (wrapping) stereo mikser."""

    def __init__(self, length):
        self.L = int(length)
        self.buf = np.zeros((2, self.L))

    def add(self, mono, start_sec, gain=1.0, pan=0.0):
        mono = np.asarray(mono, dtype=np.float64)
        gl = gain * math.cos((pan + 1.0) * math.pi / 4.0)
        gr = gain * math.sin((pan + 1.0) * math.pi / 4.0)
        pos = int(round(start_sec * SR)) % self.L
        off = 0
        n = len(mono)
        while off < n:
            chunk = min(n - off, self.L - pos)
            self.buf[0, pos:pos + chunk] += mono[off:off + chunk] * gl
            self.buf[1, pos:pos + chunk] += mono[off:off + chunk] * gr
            off += chunk
            pos = 0

    def add_stereo(self, stereo, start_sec, gain=1.0):
        pos = int(round(start_sec * SR)) % self.L
        n = stereo.shape[1]
        off = 0
        while off < n:
            chunk = min(n - off, self.L - pos)
            self.buf[:, pos:pos + chunk] += stereo[:, off:off + chunk] * gain
            off += chunk
            pos = 0

    def echo(self, delay_sec, gain=0.32, repeats=3, cross=False):
        d = int(round(delay_sec * SR))
        dry = self.buf.copy()
        for r in range(1, repeats + 1):
            g = gain ** r
            rolled = np.roll(dry, d * r, axis=1)
            if cross and r % 2 == 1:
                rolled = rolled[::-1]
            self.buf += rolled * g


def make_ir(seconds=2.2, decay=3.0, seed=1, smooth=18):
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    w = rng.standard_normal(n) * np.exp(-t * decay)
    w = np.convolve(w, np.ones(smooth) / smooth, mode="same")
    a = int(0.014 * SR)
    w[:a] *= np.linspace(0, 1, a)
    return w / np.sqrt(np.sum(w ** 2))


def reverb(mix, amount=0.3, seconds=2.2, decay=3.0, seed=5):
    L = mix.L
    out = np.zeros_like(mix.buf)
    for ch in range(2):
        ir = make_ir(seconds, decay, seed + ch * 17)
        H = np.fft.rfft(ir, n=L)
        out[ch] = np.fft.irfft(np.fft.rfft(mix.buf[ch]) * H, n=L)
    mix.buf += out * amount


def master(mix, peak=0.86, drive=1.1):
    x = mix.buf
    x = np.tanh(x * drive) / drive
    m = np.max(np.abs(x))
    if m > 0:
        x = x * (peak / m)
    return x.T  # (L, 2)


# --------------------------------------------------------------------------- parçalar
def make_day():
    bpm = 84.0
    beat = 60.0 / bpm
    bars = 16
    length = bars * 4 * beat
    L = int(round(length * SR))
    mx = Mix(L)
    mel = Mix(L)
    drm = Mix(L)

    chords_a = [
        (36, [60, 64, 67, 71]),   # Cmaj7
        (45, [57, 60, 64, 67]),   # Am7
        (41, [53, 57, 60, 64]),   # Fmaj7
        (43, [55, 59, 62, 64]),   # G6
    ]
    chords_b = [
        (36, [60, 64, 67, 71]),   # Cmaj7
        (40, [52, 55, 59, 62]),   # Em7
        (41, [53, 57, 60, 64]),   # Fmaj7
        (43, [55, 59, 62, 64]),   # G6
    ]

    for bar in range(bars):
        t0 = bar * 4 * beat
        chord = (chords_a if bar < 8 or bar >= 12 else chords_b)[bar % 4]
        root, notes = chord
        # pad
        pans = [-0.35, -0.12, 0.12, 0.35]
        for i, m in enumerate(notes):
            mx.add(pad(midi(m), 4 * beat + 0.7, amp=0.115, attack=0.55, release=1.1), t0, 1.0, pans[i])
        # bass
        mx.add(bass(midi(root + 12), 1.9 * beat, amp=0.3, decay=0.8), t0, 1.0, 0.0)
        mx.add(bass(midi(root + 19), 1.3 * beat, amp=0.2, decay=1.0), t0 + 2.5 * beat, 1.0, 0.0)
        # davul
        drm.add(kick(0.3, 105, 44, 0.32, 10), t0, 1.0, 0.0)
        drm.add(kick(0.2, 95, 44, 0.28, 12), t0 + 2.5 * beat, 1.0, 0.0)
        for e in range(8):
            acc = 1.0 if e % 2 == 1 else 0.55
            drm.add(noise_burst(0.055 * acc, 0.05, 42, hp=True), t0 + e * 0.5 * beat, 1.0, 0.25 if e % 2 == 0 else -0.2)
        drm.add(noise_burst(0.035, 0.12, 26, lowpass=3, hp=True), t0 + 1.0 * beat, 1.0, -0.15)
        drm.add(noise_burst(0.035, 0.12, 26, lowpass=3, hp=True), t0 + 3.0 * beat, 1.0, 0.15)

    # melodiler (kalimba): her bar kendi not grubuna sahip
    groups_a = [
        [(0.0, 76), (0.5, 79), (1.5, 76), (2.0, 74), (3.0, 72)],
        [(0.0, 69), (0.5, 72), (1.5, 76), (2.5, 74)],
        [(0.0, 72), (0.5, 76), (1.0, 79), (2.0, 76), (3.0, 72)],
        [(0.0, 74), (0.5, 76), (1.5, 74), (2.0, 72), (3.0, 67)],
    ]
    groups_b = [
        [(0.5, 79), (1.0, 76), (1.5, 72), (2.5, 74), (3.0, 76)],
        [(0.0, 74), (0.5, 71), (1.5, 67), (2.5, 71), (3.0, 74)],
        [(0.0, 76), (0.5, 72), (1.0, 69), (2.0, 72), (3.0, 76)],
        [(0.0, 79), (1.0, 76), (1.5, 74), (2.0, 72), (3.5, 67)],
    ]
    blocks = [(0, groups_a, 1.0), (4, groups_a, 0.82), (8, groups_b, 1.0), (12, groups_a, 0.95)]
    for start_bar, groups, vel in blocks:
        for bi, group in enumerate(groups):
            for k, (b, m) in enumerate(group):
                pan = 0.28 if (k + bi) % 2 == 0 else -0.28
                mel.add(pluck(midi(m), 1.25, amp=0.24 * vel, decay=4.4), (start_bar + bi) * 4 * beat + b * beat, 1.0, pan)

    mel.echo(0.75 * beat, gain=0.3, repeats=3, cross=True)
    mx.buf += mel.buf
    mx.buf += drm.buf
    reverb(mx, amount=0.26, seconds=2.4, decay=2.6, seed=11)
    return master(mx, peak=0.86, drive=1.05)


def make_night():
    bpm = 60.0
    beat = 60.0 / bpm
    bars = 12
    L = int(round(bars * 4 * beat * SR))
    mx = Mix(L)
    bel = Mix(L)
    low = Mix(L)

    prog = [
        (45, [57, 60, 64, 67, 71]),  # Am9
        (41, [53, 57, 60, 64]),      # Fmaj7
        (38, [50, 53, 57, 60, 64]),  # Dm9
        (40, [52, 55, 59, 62]),      # Em7
    ]
    for bar in range(bars):
        t0 = bar * 4 * beat
        root, notes = prog[bar % 4]
        n = len(notes)
        for i, m in enumerate(notes):
            pan = -0.4 + 0.8 * i / max(1, n - 1)
            mx.add(pad(midi(m), 4 * beat + 1.4, amp=0.13, attack=1.3, release=2.2, trem=0.12), t0, 1.0, pan)
        mx.add(bass(midi(root), 4 * beat, amp=0.3, attack=0.5, release=1.0, decay=0.25), t0, 1.0, 0.0)
        # yumusak kalp atisi
        low.add(kick(0.2, 78, 40, 0.4, 9), t0, 1.0, 0.0)
        low.add(kick(0.13, 70, 40, 0.35, 10), t0 + 2 * beat, 1.0, 0.0)

    bells = [
        (0.0, 81), (1.5, 76), (3.0, 79),
        (0.5, 72), (2.0, 76), (3.5, 74),
        (0.0, 77), (1.0, 76), (2.5, 72),
        (0.5, 74), (1.5, 79), (3.0, 76),
        (0.0, 84), (1.5, 81), (2.5, 79),
        (1.0, 76), (2.0, 72), (3.5, 69),
        (0.0, 81), (1.0, 76), (2.5, 74),
        (0.5, 72), (1.5, 77), (3.0, 79),
        (0.0, 76), (1.5, 72), (2.5, 69),
        (1.0, 74), (2.0, 79), (3.5, 83),
        (0.0, 81), (1.5, 76), (2.5, 72),
        (0.5, 69), (2.0, 74), (3.0, 72),
    ]
    idx = 0
    for bar in range(bars):
        t0 = bar * 4 * beat
        count = 3
        for k in range(count):
            b, m = bells[idx % len(bells)]
            idx += 1
            pan = 0.35 if k % 2 == 0 else -0.35
            bel.add(bell(midi(m), 2.8, amp=0.17, decay=1.3), t0 + b * beat, 1.0, pan)

    bel.echo(0.75 * beat, gain=0.38, repeats=4, cross=True)
    mx.buf += bel.buf
    mx.buf += low.buf
    reverb(mx, amount=0.42, seconds=3.2, decay=2.0, seed=23)
    return master(mx, peak=0.84, drive=1.0)


def make_night_rot():
    bpm = 58.0
    beat = 60.0 / bpm
    bars = 12
    L = int(round(bars * 4 * beat * SR))
    mx = Mix(L)
    bel = Mix(L)

    for bar in range(bars):
        t0 = bar * 4 * beat
        # düşük, hafif akordu bozuk drone
        mx.add(pad(midi(38), 4 * beat + 1.5, amp=0.2, attack=1.0, release=2.0, trem=0.25, spread=0.9), t0, 1.0, 0.0)   # D2
        mx.add(pad(midi(39), 4 * beat + 1.5, amp=0.1, attack=1.6, release=2.2, trem=0.3, spread=0.9), t0, 1.0, 0.2)   # Eb2 (küçük ikili)
        if bar % 2 == 0:
            mx.add(pad(midi(50), 4 * beat + 0.5, amp=0.07, attack=1.5, release=2.0, trem=0.2), t0, 1.0, -0.3)         # D3
        if bar % 4 == 2:
            mx.add(pad(midi(51), 4 * beat, amp=0.06, attack=1.8, release=2.0, trem=0.2), t0, 1.0, 0.3)               # Eb3
        # kalp atisi: cift vurus
        mx.add(kick(0.46, 80, 38, 0.42, 11), t0, 1.0, 0.0)
        mx.add(kick(0.3, 72, 38, 0.36, 12), t0 + 0.34 * beat, 1.0, 0.0)
        mx.add(kick(0.34, 76, 38, 0.4, 11), t0 + 2 * beat, 1.0, 0.0)
        mx.add(kick(0.22, 70, 38, 0.34, 12), t0 + 2.34 * beat, 1.0, 0.0)
        # rüzgar / nefes gibi gürültü
        if bar % 4 == 0:
            n = int(4 * 4 * beat * SR)
            t = np.arange(n) / SR
            w = RNG.standard_normal(n)
            w = np.convolve(w, np.ones(60) / 60, mode="same")
            env = (np.sin(np.pi * t / (4 * 4 * beat)) ** 2) * 0.16
            mx.add(w * env, t0, 1.0, -0.25)
            mx.add(np.roll(w, 9000) * env, t0, 1.0, 0.25)

    dis = [
        (0.0, 74), (1.5, 75), (3.0, 69),
        (0.5, 75), (2.0, 74), (3.0, 80),
        (0.0, 69), (1.0, 74), (2.5, 81),
        (0.5, 80), (1.5, 75), (3.0, 74),
    ]
    for bar in range(0, bars, 1):
        t0 = bar * 4 * beat
        if bar % 2 == 1:
            for k in range(2):
                b, m = dis[(bar * 2 + k) % len(dis)]
                bel.add(bell(midi(m), 3.2, amp=0.11, decay=1.1), t0 + b * beat, 1.0, 0.35 if k == 0 else -0.35)
    bel.echo(1.5 * beat, gain=0.42, repeats=4, cross=True)
    mx.buf += bel.buf
    reverb(mx, amount=0.45, seconds=3.4, decay=1.9, seed=37)
    return master(mx, peak=0.82, drive=1.15)


# --------------------------------------------------------------------------- ses efektleri
def sfx_click():
    n = int(0.07 * SR)
    t = np.arange(n) / SR
    f = 900 + 420 * (t / 0.07)
    return 0.45 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 55) * np.minimum(1, t / 0.002)


def sfx_chop():
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    body = noise_burst(0.55, 0.18, 34, lowpass=10)
    th = 0.5 * np.sin(2 * np.pi * np.cumsum(160 + 90 * np.exp(-t * 40)) / SR) * np.exp(-t * 26)
    return body + th * 0.8


def sfx_till():
    return noise_burst(0.5, 0.24, 16, lowpass=28) + noise_burst(0.28, 0.24, 22, lowpass=8)


def sfx_plant():
    n = int(0.2 * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    f1 = 520 + 300 * (t / 0.06)
    out += 0.4 * np.sin(2 * np.pi * np.cumsum(np.clip(f1, 0, 900)) / SR) * np.exp(-t * 30)
    t2 = np.clip(t - 0.07, 0, None)
    out += 0.35 * np.sin(2 * np.pi * (780 * t2 + 500 * t2 * t2 / 0.1)) * np.exp(-t2 * 34) * (t > 0.07)
    return out


def sfx_water():
    n = int(0.38 * SR)
    t = np.arange(n) / SR
    w = RNG.standard_normal(n)
    w = np.diff(w, prepend=0.0)
    w = np.convolve(w, np.ones(4) / 4, mode="same")
    env = np.minimum(1, t / 0.02) * np.exp(-t * 8)
    bub = 0.25 * np.sin(2 * np.pi * (320 + 260 * np.sin(2 * np.pi * 11 * t)) * t) * env
    return 0.34 * w * env + bub


def sfx_harvest():
    n = int(0.55 * SR)
    out = np.zeros(n)
    for k, m in enumerate((72, 76, 79, 84)):
        p = pluck(midi(m), 0.5, amp=0.3, decay=7.5, bright=0.5)
        s = int(k * 0.065 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_place():
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    th = 0.55 * np.sin(2 * np.pi * np.cumsum(150 + 80 * np.exp(-t * 45)) / SR) * np.exp(-t * 22)
    return th + noise_burst(0.25, 0.24, 40, lowpass=6)


def sfx_hit():
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    th = 0.6 * np.sin(2 * np.pi * np.cumsum(230 + 150 * np.exp(-t * 35)) / SR) * np.exp(-t * 24)
    return th + noise_burst(0.4, 0.18, 36, lowpass=8)


def sfx_sleep():
    n = int(1.6 * SR)
    out = np.zeros(n)
    for k, m in enumerate((67, 62, 59, 55)):
        p = pluck(midi(m), 1.4, amp=0.26, decay=3.2, bright=0.25)
        s = int(k * 0.16 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_grow():
    n = int(1.1 * SR)
    out = np.zeros(n)
    for k, m in enumerate((76, 83, 88)):
        p = bell(midi(m), 1.0, amp=0.28, decay=4.0)
        s = int(k * 0.08 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_hurt():
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    f = 170 * np.exp(-t * 4.0) + 70
    saw = 2 * ((np.cumsum(f) / SR) % 1.0) - 1
    env = np.minimum(1, t / 0.004) * np.exp(-t * 16)
    return (0.32 * saw + 0.3 * noise_burst(1.0, 0.24, 30, lowpass=10)) * env


def sfx_xp_gem():
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    f = 880.0 + 360.0 * (1.0 - np.exp(-t * 26.0))
    ph = 2 * np.pi * np.cumsum(f) / SR
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * 24.0)
    return (0.65 * np.sin(ph) + 0.25 * np.sin(ph * 2.0)) * env


def sfx_levelup():
    n = int(1.05 * SR)
    out = np.zeros(n)
    for k, m in enumerate((72, 76, 79, 84, 88)):
        p = bell(midi(m), 0.72, amp=0.32, decay=4.2)
        s = int(k * 0.075 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_lightning():
    n = int(0.24 * SR)
    t = np.arange(n) / SR
    zap = noise_burst(0.65, 0.24, 18.0, lowpass=3, hp=True)
    chirp = 0.45 * np.sin(2 * np.pi * np.cumsum(1400.0 * np.exp(-t * 16.0) + 180.0) / SR) * np.exp(-t * 14.0)
    return zap + chirp


def sfx_fireball():
    n = int(0.32 * SR)
    t = np.arange(n) / SR
    boom = kick(0.75, 165.0, 38.0, 0.32, 10.5)
    whoosh = noise_burst(0.45, 0.32, 11.0, lowpass=14)
    return boom + whoosh


def sfx_chest():
    n = int(0.95 * SR)
    out = np.zeros(n)
    for k, m in enumerate((69, 73, 76, 81, 85, 88)):
        p = pluck(midi(m), 0.65, amp=0.28, decay=4.5, bright=0.55)
        s = int(k * 0.065 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_boss_roar():
    n = int(0.85 * SR)
    t = np.arange(n) / SR
    f = 92.0 - 38.0 * (t / 0.85) + 8.0 * np.sin(2 * np.pi * 19.0 * t)
    saw = 2.0 * ((np.cumsum(f) / SR) % 1.0) - 1.0
    sub = np.sin(2 * np.pi * np.cumsum(f * 0.5) / SR)
    env = np.minimum(1.0, t / 0.06) * np.exp(-t * 2.6)
    return (0.45 * saw + 0.55 * sub + noise_burst(0.32, 0.85, 3.2, lowpass=18)) * env


def make_battle_theme():
    """Driving 134 BPM pixel-synth dark-forest roguelite action soundtrack."""
    bpm = 134.0
    beat = 60.0 / bpm
    bars = 16
    length = bars * 4 * beat
    L = int(round(length * SR))
    mx = Mix(L)
    lead = Mix(L)
    drm = Mix(L)

    prog = [
        (45, [57, 60, 64, 69]),  # Am
        (41, [53, 57, 60, 65]),  # F
        (48, [60, 64, 67, 72]),  # C
        (43, [55, 59, 62, 67]),  # G
    ]
    mel_bars = [
        [(0.0, 76), (0.5, 79), (1.0, 81), (1.5, 79), (2.0, 76), (2.5, 72), (3.0, 74), (3.5, 76)],
        [(0.0, 77), (0.5, 76), (1.0, 72), (1.5, 69), (2.0, 72), (2.5, 76), (3.0, 77), (3.5, 81)],
        [(0.0, 84), (0.5, 81), (1.0, 79), (1.5, 76), (2.0, 79), (2.5, 81), (3.0, 79), (3.5, 76)],
        [(0.0, 74), (0.5, 76), (1.0, 79), (1.5, 76), (2.0, 74), (2.5, 71), (3.0, 72), (3.5, 74)],
    ]

    for bar in range(bars):
        t0 = bar * 4 * beat
        root, notes = prog[bar % 4]
        # Driving 8th-note synth bass
        for e in range(8):
            octv = 12 if e % 2 == 1 else 0
            mx.add(bass(midi(root + octv), 0.44 * beat, amp=0.28 if e % 2 == 0 else 0.18, decay=3.6), t0 + e * 0.5 * beat, 1.0, 0.0)
        # 16th-note chiptune arpeggio bed
        for s in range(16):
            n_m = notes[s % len(notes)]
            pan = -0.32 if s % 2 == 0 else 0.32
            mx.add(pluck(midi(n_m), 0.24 * beat, amp=0.11, decay=9.0, bright=0.65), t0 + s * 0.25 * beat, 1.0, pan)
        # Punchy drums (four-on-the-floor kick + crisp snare + driving hats)
        for b in range(4):
            drm.add(kick(0.55, 138, 42, 0.26, 12.5), t0 + b * beat, 1.0, 0.0)
        drm.add(noise_burst(0.24, 0.14, 18.0, lowpass=6, hp=True), t0 + 1.0 * beat, 1.0, -0.06)
        drm.add(noise_burst(0.26, 0.15, 18.0, lowpass=6, hp=True), t0 + 3.0 * beat, 1.0, 0.06)
        for e in range(8):
            drm.add(noise_burst(0.08 if e % 2 == 1 else 0.045, 0.045, 45.0, hp=True), t0 + e * 0.5 * beat, 1.0, 0.22 if e % 2 == 0 else -0.22)
        # Heroic melody (plays bars 4..15)
        if bar >= 4:
            for pos_b, m_note in mel_bars[bar % 4]:
                shift = 12 if bar >= 12 else 0
                lead.add(pluck(midi(m_note + shift), 0.48 * beat, amp=0.22, decay=5.5, bright=0.75), t0 + pos_b * beat, 1.0, 0.12 if bar % 2 == 0 else -0.12)

    lead.echo(0.5 * beat, gain=0.26, repeats=2, cross=True)
    mx.buf += lead.buf + drm.buf
    reverb(mx, amount=0.18, seconds=1.6, decay=3.2, seed=23)
    return master(mx, peak=0.88, drive=1.18)


def make_boss_theme():
    """Urgent 152 BPM intense Boss Battle theme with double-kick drums & aggressive minor riff."""
    bpm = 152.0
    beat = 60.0 / bpm
    bars = 16
    length = bars * 4 * beat
    L = int(round(length * SR))
    mx = Mix(L)
    lead = Mix(L)
    drm = Mix(L)

    roots = [40, 40, 41, 43, 40, 40, 46, 45]  # E Phrygian dramatic minor progression
    riff = [(0.0, 64), (0.5, 65), (1.0, 67), (1.5, 64), (2.0, 71), (2.5, 69), (3.0, 67), (3.5, 65)]
    for bar in range(bars):
        t0 = bar * 4 * beat
        r = roots[bar % len(roots)]
        for e in range(8):
            mx.add(bass(midi(r + (12 if e in (3, 7) else 0)), 0.42 * beat, amp=0.34, decay=4.2), t0 + e * 0.5 * beat, 1.0, 0.0)
        # Intense power chord stabs
        mx.add(pad(midi(r + 12), 1.8 * beat, amp=0.14, attack=0.05, release=0.25), t0, 1.0, -0.3)
        mx.add(pad(midi(r + 19), 1.8 * beat, amp=0.14, attack=0.05, release=0.25), t0, 1.0, 0.3)
        # Double-kick boss drums
        for k in (0.0, 0.5, 1.5, 2.0, 2.5, 3.5):
            drm.add(kick(0.62, 152, 40, 0.22, 14.0), t0 + k * beat, 1.0, 0.0)
        drm.add(noise_burst(0.32, 0.16, 16.0, lowpass=5, hp=True), t0 + 1.0 * beat, 1.0, 0.0)
        drm.add(noise_burst(0.34, 0.16, 16.0, lowpass=5, hp=True), t0 + 3.0 * beat, 1.0, 0.0)
        for pos_b, mn in riff:
            tr = (r - 40) + (12 if bar >= 8 else 0)
            lead.add(pluck(midi(mn + tr), 0.38 * beat, amp=0.24, decay=6.0, bright=0.88), t0 + pos_b * beat, 1.0, 0.16 if int(pos_b * 2) % 2 == 0 else -0.16)

    lead.echo(0.5 * beat, gain=0.24, repeats=2, cross=True)
    mx.buf += lead.buf + drm.buf
    reverb(mx, amount=0.16, seconds=1.4, decay=3.6, seed=37)
    return master(mx, peak=0.90, drive=1.24)


def sfx_evolution():
    n = int(1.35 * SR)
    out = np.zeros(n)
    for k, m in enumerate((64, 68, 71, 76, 80, 83, 88)):
        p = bell(midi(m), 0.95, amp=0.34, decay=3.4)
        s = int(k * 0.07 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    out[:int(0.35 * SR)] += kick(0.45, 140, 44, 0.35, 9.0)
    return out


def sfx_achievement():
    n = int(0.75 * SR)
    out = np.zeros(n)
    for k, m in enumerate((76, 83, 88)):
        p = bell(midi(m), 0.55, amp=0.34, decay=5.2)
        s = int(k * 0.085 * SR)
        out[s:s + len(p)] += p[:max(0, min(len(p), n - s))]
    return out


def sfx_dash_whoosh():
    n = int(0.18 * SR)
    t = np.arange(n) / SR
    whoosh = noise_burst(0.68, 0.18, 16.0, lowpass=8, hp=True)
    sweep = 0.25 * np.sin(2 * np.pi * np.cumsum(420.0 * np.exp(-t * 14.0) + 120.0) / SR) * np.exp(-t * 16.0)
    return whoosh + sweep


def sfx_crit_hit():
    n = int(0.22 * SR)
    t = np.arange(n) / SR
    punch = kick(0.72, 220.0, 58.0, 0.22, 18.0)
    ring = bell(midi(84), 0.22, amp=0.32, decay=16.0)
    crack = noise_burst(0.42, 0.22, 24.0, lowpass=5, hp=True)
    return punch + ring + crack


def main():
    write_wav("day", make_day())
    write_wav("night", make_night())
    write_wav("night_rot", make_night_rot())
    write_wav("battle_theme", make_battle_theme())
    write_wav("boss_theme", make_boss_theme())
    sfx = {
        "click": sfx_click, "chop": sfx_chop, "till": sfx_till, "plant": sfx_plant, "water": sfx_water,
        "harvest": sfx_harvest, "place": sfx_place, "hit": sfx_hit, "sleep": sfx_sleep, "grow": sfx_grow, "hurt": sfx_hurt,
        "xp_gem": sfx_xp_gem, "levelup": sfx_levelup, "lightning": sfx_lightning, "fireball": sfx_fireball, "chest": sfx_chest, "boss_roar": sfx_boss_roar,
        "evolution": sfx_evolution, "achievement": sfx_achievement, "dash_whoosh": sfx_dash_whoosh, "crit_hit": sfx_crit_hit,
    }
    for name, fn in sfx.items():
        d = np.asarray(fn(), dtype=np.float64)
        m = np.max(np.abs(d))
        if m > 0:
            d = d / m * 0.8
        write_wav(name, d, stereo=False)


if __name__ == "__main__":
    main()
