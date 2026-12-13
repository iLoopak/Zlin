"""Verify what is cut into the packed survey; drive and foot checks are in Unity."""
from argparse import ArgumentParser
from pathlib import Path
from runpy import run_path
import numpy as np
from shapely import box, Polygon, LineString, union_all
ROOT = Path(__file__).resolve().parents[2]
read_pack = run_path(str(Path(__file__).with_name('check-pracegate.py')))
read, surface = read_pack['read'], read_pack['surface']


def axis(z):
    return 207.36 - .055 * z


def corridor(a, b, half):
    return Polygon([(axis(z) + x, z) for z, x in
                    [(a, -half), (a, half), (b, half), (b, -half)]])


def grade(grid, x, z):
    u, v = (x + 144) / 4, (z + 176) / 4
    i, j = int(u), int(v)
    u, v = u - i, v - j
    a, b = grid[j, i + 1], grid[j + 1, i]
    if u + v <= 1:
        return grid[j, i] * (1 - u - v) + a * u + b * v
    return grid[j + 1, i + 1] * (u + v - 1) + a * (1 - v) + b * (1 - u)


def main():
    parser = ArgumentParser()
    parser.add_argument('--base', type=Path, help='optional Site.bytes from the gate-only commit')
    args = parser.parse_args()
    ground, parcels, layers, fixtures, chart = read(ROOT / 'District/Assets/Resources/Site.bytes')
    dig = corridor(-45, -31, 1.845)
    # The upper deck is untouched, and each portal is cut to its retaining edge.
    for cut in (dig, corridor(-31, -11, 3), corridor(32, 41, 3)):
        for kind in range(6):
            assert surface(layers, kind, cut).area < .004, (kind, cut.bounds)
    for z in (-1, 0, 7, 18, 19, 20, 21, 22):
        crossing = LineString([(axis(z) - 3.1, z), (axis(z) + 3.1, z)]).buffer(.015)
        candidates = [surface(layers, k, crossing) for k in (0, 1, 2, 3, 5)]
        assert union_all(candidates).buffer(.003).covers(crossing), z
    clearance = min(grade(ground, axis(z) + x, z) - (-2.36 - .59 * (z + 11) / 43)
                    for z in np.linspace(-11, 32, 400) for x in (-1.69, 0, 1.69))
    assert clearance > 4.65, clearance
    assert 20 * .25 < grade(ground, axis(-31), -31) + 2.36
    print(f'Práce terrain: both old mouth cuts intact, one 14 m × 3.69 m added cut,'
          f' full upper crossing, ≥{clearance:.2f} m deck gap, no shortened stair alternative.')
    if args.base:
        original, old_parcels, before, previous, map_before = read(args.base)
        assert np.array_equal(ground, original)
        assert map_before.tobytes() == chart.tobytes()
        assert all(np.array_equal(a,b) for a,b in zip(fixtures, previous))
        assert parcels == old_parcels
        checked = box(191, -53, 223, 46)
        def distant_faces(layer):
            # Nearby four-metre cells may be re-triangulated by the cut;
            # exact sorted vertices elsewhere must still match.
            near = (layer[:, :, 0].min(axis=1) < 216) & (layer[:, :, 0].max(axis=1) > 203) & (
                    layer[:, :, 1].min(axis=1) < -28) & (layer[:, :, 1].max(axis=1) > -49)
            return sorted(tuple(sorted(map(tuple, face))) for face in layer[~near])
        for k in range(6):
            assert distant_faces(layers[k]) == distant_faces(before[k]), k
            a = surface(layers, k, checked)
            b = surface(before, k, checked).difference(dig)
            assert a.symmetric_difference(b).area < .014, (k, a.symmetric_difference(b).area)
        print('Baseline comparison: survey heights, props, parcels and chart retained; only the narrow southern slot opened.')

if __name__ == '__main__':
    main()
