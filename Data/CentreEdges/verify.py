"""Read the deployed ZCK1 meshes with no Unity, Blender, or Python dependencies."""
from hashlib import sha256
from math import isfinite, sqrt
from pathlib import Path
from struct import iter_unpack, unpack_from

RES = Path(__file__).resolve().parents[2] / "District" / "Assets" / "Resources"
# Half-width, half-length, sill, top, corner chamfer of each collision profile.
profiles = {
    "EdgeBinPark": (.214, .214, .064, .794, .107),
    "EdgeBinSlate": (.215, .177, .071, .779, .012),
    "EdgeCrate": (.175, .287, .074, .306, 0),
    "EdgeCarton": (.212, .148, .079, .339, .009),
}

total, size = 0, 0
for name, (half_w, half_d, sill, top, clip) in profiles.items():
    data = (RES / (name + ".bytes")).read_bytes()
    magic, count, corners = unpack_from("<4sii", data)
    assert magic == b"ZCK1" and 3 <= count <= 1500 and 3 <= corners <= 1500
    assert len(data) == 12 + count * 32 + 4 * corners and corners % 3 == 0
    raw = list(iter_unpack("<6fBBBBf", data[12 : 12 + 32 * count]))
    faces = list(iter_unpack("<3i", data[12 + 32 * count :]))
    for x, y, z, nx, ny, nz, r, g, b, kind, glow in raw:
        assert all(map(isfinite, (x, y, z, nx, ny, nz, glow))), name
        assert abs(x) <= half_w + 1e-5 and abs(z) <= half_d + 1e-5, (name, x, z)
        assert abs(x) + abs(z) <= half_w + half_d - clip + 1e-5, (name, x, z, clip)
        assert sill - 1e-5 <= y <= top + 1e-5, (name, y, sill, top)
        assert .98 <= nx * nx + ny * ny + nz * nz <= 1.02, (name, nx, ny, nz)
        assert kind in (0, 8) and glow == 0, (name, kind, glow)
    for indices in faces:
        assert len(set(indices)) == 3 and all(0 <= j < count for j in indices), (name, indices)
        a, b, c = (raw[j] for j in indices)
        u, v = ([p[i] - a[i] for i in range(3)] for p in (b, c))
        cross = [u[(i+1) % 3]*v[(i+2) % 3]-u[(i+2) % 3]*v[(i+1) % 3] for i in range(3)]
        length = sqrt(sum(x*x for x in cross))
        assert length > 2e-10, (name, indices, "collapsed")
        assert all(sum(x * n for x, n in zip(cross, raw[j][3:6])) / length > .97 for j in indices), (name, indices, "winding")
    total += len(faces)
    size += len(data)
    print(f"{name}: {count} vertices, {len(faces)} triangles, sha256 {sha256(data).hexdigest()}")
assert total <= 1300 and size <= 130_000, (total, size)
print(f"PASS: {total} triangles / {size:,} bytes contained by the upright profiles")
