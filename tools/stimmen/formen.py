"""Macht aus den gesprochenen Lauten (sprich.ps1) die Errling-Stimmen: python formen.py <roh> <ziel>."""
import wave, struct, math, sys
R = 44100
raw, out = sys.argv[1], sys.argv[2]

def read(p):
    w = wave.open(p); d = w.readframes(w.getnframes()); w.close()
    return [v / 32768 for v in struct.unpack('<%dh' % (len(d) // 2), d)]

def trim(x):
    idx = [i for i, v in enumerate(x) if abs(v) > 0.02]
    return x[idx[0]:idx[-1] + 1] if idx else x

def squeeze(x, keep=0.06):
    """Lange Pausen zwischen den Silben kürzen."""
    out, quiet = [], 0
    for i in range(0, len(x), 441):
        block = x[i:i + 441]
        quiet = quiet + 1 if max(abs(v) for v in block) < 0.02 else 0
        if quiet <= keep * 100: out += block
    return out

def stretch(x, factor):
    """Dauer ändern ohne Tonhöhe: überlappende Körner, an die beste Phase geschoben (WSOLA)."""
    n, hop, seek = 1764, 882, 400
    win = [0.5 - 0.5 * math.cos(2 * math.pi * i / n) for i in range(n)]
    total = int(len(x) * factor)
    y, norm = [0.0] * (total + n), [0.0] * (total + n)
    prev = 0
    for o in range(0, total, hop):
        p = int(o / factor)
        if o:
            want = x[prev + hop:prev + hop + n]
            best, bs = p, -1e18
            for c in range(max(0, p - seek), min(len(x) - n, p + seek), 4):
                s = sum(a * b for a, b in zip(want[::8], x[c:c + n:8]))
                if s > bs: best, bs = c, s
            p = best
        p = max(0, min(p, len(x) - n))
        for i in range(n):
            y[o + i] += x[p + i] * win[i]; norm[o + i] += win[i]
        prev = p
    return [a / b if b > 1e-3 else 0.0 for a, b in zip(y[:total], norm[:total])]

def bend(x, rate):
    """Mit veränderlicher Geschwindigkeit abspielen: Tonhöhe und Klangfarbe folgen rate(u, t)."""
    y, pos, i = [], 0.0, 0
    while pos < len(x) - 2:
        k = int(pos); f = pos - k
        y.append(x[k] * (1 - f) + x[k + 1] * f)
        pos += rate(pos / len(x), i / R); i += 1
    return y

def finish(x):
    peak = max(abs(v) for v in x) or 1
    fade = 1200
    return [v * 0.7 / peak * min(1, i / fade, (len(x) - i) / fade) for i, v in enumerate(x)]

def write(p, x):
    w = wave.open(p, 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
    w.writeframes(struct.pack('<%dh' % len(x), *[int(v * 32767) for v in x])); w.close()

shapes = {
    'oooo': (0.95, lambda u, t: 1 + 0.22 * u + (0.02 + 0.10 * u) * math.sin(2 * math.pi * 5.5 * t)),
    'aaaa': (0.80, lambda u, t: 1.28 - 0.55 * u ** 1.5 + 0.02 * math.sin(2 * math.pi * 9 * t)),
    'gaehnen': (1.5, lambda u, t: 0.62 + 0.42 * math.sin(math.pi * min(1, u * 1.4)) - 0.16 * u),
    'meckern': (1.15, lambda u, t: 1.05 - 0.12 * u + 0.03 * math.sin(2 * math.pi * 28 * t)),
}
for name, (seconds, shape) in shapes.items():
    src = squeeze(trim(read(f'{raw}/roh-{name}.wav')))
    pitch = 1.45 if name == 'gaehnen' else 1.7
    # erst auf die Länge dehnen, die nach dem Höherstimmen die Wunschdauer ergibt
    long = stretch(src, seconds * pitch / (len(src) / R))
    for number, voice in enumerate((0.92, 1.0, 1.12)):
        write(f'{out}/{name}{number}.wav', finish(bend(long, lambda u, t: pitch * voice * shape(u, t))))
    print(name, f'roh {len(src)/R:.2f}s')
