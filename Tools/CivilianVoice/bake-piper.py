#!/usr/bin/env python3
"""Offline Czech guide takes, not a Unity or production service dependency."""
import argparse
import array
import math
import shutil
import subprocess
import sys
import tempfile
import wave
from pathlib import Path

from piper.config import SynthesisConfig
from piper.voice import PiperVoice

ROOT = Path(__file__).resolve().parents[2]
SHEET = ROOT / "District/Assets/Resources/CivilianVoice/Lines.txt"


def edit_take(src, dest):
    # Street voice is dry and mono. No spatial effect baked in; source and
    # listener orientation in game place the walker. Keep room for FX.
    filt = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(src), "-af", "highpass=f=90,lowpass=f=9400",
         "-ar", "22050", "-ac", "1", "-f", "s16le", "-"], check=True, stdout=subprocess.PIPE,
    ).stdout
    speech = array.array("h")
    speech.frombytes(filt)
    if sys.byteorder != "little":
        speech.byteswap()
    active = [i for i, x in enumerate(speech) if abs(x) > 64]
    if not active:
        raise ValueError(f"{dest}: no speech")
    speech = speech[max(0, active[0] - 620):active[-1] + 1150]
    rms = math.sqrt(sum(x * x for x in speech) / len(speech))
    gain = min(9690 / max(map(abs, speech)), 1810 / rms)
    fade = 128
    speech = array.array("h", (
        round(x * gain * min(1., i / fade, (len(speech) - 1 - i) / fade))
        for i, x in enumerate(speech)
    ))
    if sys.byteorder != "little":
        speech.byteswap()
    with wave.open(str(dest), "wb") as w:
        w.setparams((1, 2, 22050, 0, "NONE", "not compressed"))
        w.writeframes(speech.tobytes())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("model", type=Path)
    parser.add_argument("out", type=Path)
    options = parser.parse_args()
    if not shutil.which("ffmpeg"):
        parser.error("ffmpeg is required for filtering")
    options.out.mkdir(parents=True, exist_ok=True)
    voice = PiperVoice.load(options.model)
    with tempfile.TemporaryDirectory(prefix="voice-edit-", dir=str(options.out)) as folder:
        raw = Path(folder) / "raw.wav"
        lines = [row for row in SHEET.read_text(encoding="utf-8").splitlines() if row and not row.startswith("#")]
        for n, row in enumerate(lines):
            key, energy, text = row.split("\t")
            speed = (.94 if energy == "close" else 1.01) + (n % 3 - 1) * .034
            render = SynthesisConfig(length_scale=speed, noise_scale=0,
                                     noise_w_scale=0, normalize_audio=False)
            with wave.open(str(raw), "wb") as w:
                voice.synthesize_wav(text, w, render)
            target = options.out / (key + ".wav")
            edit_take(raw, target)
            with wave.open(str(target), "rb") as w:
                print(f"{key:5s} {energy:5s} {w.getnframes()/w.getframerate():.2f}s  {text}")


if __name__ == "__main__":
    main()
