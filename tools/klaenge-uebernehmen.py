"""Übernimmt die ausgewählten Klänge aus audio-vergleich/neu ins Spiel (mono, 16 Bit, 44,1 kHz).

Die Lautstärke bleibt wie geliefert. Vorhandene .meta-Dateien bleiben erhalten.
"""
import array
import pathlib
import uuid
import wave

RATE = 44100
ROOT = pathlib.Path(__file__).resolve().parent.parent
SOURCE = ROOT / "audio-vergleich" / "neu"
TARGET = ROOT / "unity" / "Assets" / "Errlings" / "Resources" / "Klang"
TEMPLATE = ROOT / "unity" / "Assets" / "Errlings" / "Resources" / "Musik" / "startbild.wav.meta"


def read(path):
    with wave.open(str(path)) as w:
        assert w.getnchannels() == 1 and w.getsampwidth() == 2, f"{path.name}: mono 16 Bit erwartet"
        return w.getframerate(), array.array("h", w.readframes(w.getnframes()))


def resample(rate, data):
    if rate == RATE:
        return data
    step = rate / RATE
    out = array.array("h")
    for i in range(int((len(data) - 1) / step)):
        at = i * step
        n = int(at)
        out.append(round(data[n] + (data[n + 1] - data[n]) * (at - n)))
    return out


def main():
    TARGET.mkdir(parents=True, exist_ok=True)
    meta = TEMPLATE.read_text(encoding="utf-8")
    guid = next(line for line in meta.splitlines() if line.startswith("guid:"))
    for source in sorted(SOURCE.glob("*.wav")):
        target = TARGET / source.name
        with wave.open(str(target), "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(resample(*read(source)).tobytes())
        sidecar = TARGET / (source.name + ".meta")
        if not sidecar.exists():
            sidecar.write_text(meta.replace(guid, f"guid: {uuid.uuid4().hex}"), encoding="utf-8")
        print(source.name)


if __name__ == "__main__":
    main()
