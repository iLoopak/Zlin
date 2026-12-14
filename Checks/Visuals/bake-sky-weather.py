"""Generate the seamless linear RGB density data for the Zlín sky study.
Run from the repo root: python3 Checks/Visuals/bake-sky-weather.py
Dependencies: NumPy and Pillow. No photo assets or model weights are used.
"""
from pathlib import Path
import numpy as np
from PIL import Image

N = 256
rng = np.random.Generator(np.random.PCG64(301296))
x, y = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N)

def noise(u, v, w, h):
    # Periodic grid and C1-smooth joints; texel centres make the repeated
    # last-to-first step part of the continuous texture, not a copied border.
    grid = rng.random((h, w))
    iu, iv = np.floor(u * w).astype(int), np.floor(v * h).astype(int)
    a, b = u * w - iu, v * h - iv
    a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
    def row(j):
        return grid[j % h, iu % w] * (1 - a) + grid[j % h, (iu + 1) % w] * a
    return row(iv) * (1 - b) + row(iv + 1) * b

u = x + (noise(x, y, 4, 5) - .5) * .091
v = y + (noise(x, y, 5, 5) - .5) * .091
r = (.501 * noise(u, v, 9, 6) + .246 * noise(u, v, 18, 12) +
     .15 * noise(u, v, 34, 24) + .073 * noise(u, v, 58, 52) +
     .030 * noise(u, v, 73, 71))
g = (.57 * noise(u, v, 3, 7) + .27 * noise(u, v, 8, 24) +
     .118 * noise(u, v, 19, 53) + .042 * noise(u, v, 28, 89))
b = .72 * noise(u, v, 4, 7) + .28 * noise(u, v, 8, 15)
def density(f, contrast):
    return np.clip(.5 + contrast * (f - float(f.mean())), 0, 1)
pixels = np.stack((density(r, 1.53), density(g, 1.4), density(b, 1.18)), axis=-1)
file = (Path(__file__).resolve().parents[2] /
        'District/Assets/Atmosphere/Resources/Atmosphere/SkyWeatherField.png')
Image.fromarray(np.round(255 * pixels).astype('uint8'), 'RGB').save(file, compress_level=9)
