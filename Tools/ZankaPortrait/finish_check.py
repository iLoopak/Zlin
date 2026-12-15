"""Restrict the finish patch to Žanka's groom and soft finger closure."""
import argparse
from pathlib import Path
import struct
import numpy as np


vertex = np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('rgb', 'u1', 3), ('tag', 'u1'), ('w', 'u1')])


def read(path):
    data = path.read_bytes()
    magic, hv, hi, av, ai = struct.unpack('<4sIIII', data[:20])
    assert magic == b'ZP02'
    at = 20
    parts = []
    for v, i in ((hv, hi), (av, ai)):
        body = np.frombuffer(data, dtype=vertex, offset=at, count=v)
        at += v*vertex.itemsize
        ix = np.frombuffer(data, dtype='<u2', offset=at, count=i).reshape(-1, 3)
        at += 2*i
        parts.append((body, ix))
    assert at == len(data), path
    return parts


def area_vectors(part, triangles):
    t = part['p'].astype(float)[triangles]
    return np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0])


def verify(original, current):
    (head, tris), (arm, arm_tris) = read(original)
    (new, hit), (hand, new_arm_tris) = read(current)
    # The approved head, silhouette/strands, pencil and skin shape remain
    # a byte-level exact match, including skin weights. The only materials
    # remapped are the chosen groom vertices. Eyebrows and lashes stay cloth.
    assert np.array_equal(tris, hit) and np.array_equal(arm_tris, new_arm_tris)
    assert all(np.array_equal(head[k], new[k]) for k in ('p', 'n', 'w'))
    groom = new['tag'] == 23
    assert (head['tag'][groom] == 15).all()
    assert np.array_equal(head[~groom], new[~groom])
    assert not np.any(groom[tris].any(axis=1) != groom[tris].all(axis=1))
    # Keep unmistakable warm copper rather than trading a knocked-down
    # studio specular for a completely dark brown or grey style.
    pigment0 = head['rgb'][groom].mean(axis=0)
    pigment1 = new['rgb'][groom].mean(axis=0)
    assert .89 < (pigment1[0]/pigment0[0]) < 1.15
    assert pigment1[0] > 1.9*pigment1[1]
    # The original forearm and wrist remain exact; this is only a close
    # of the distal hand fan, not rotating the rig or scaling the arm.
    rest = arm['p'][:,1] > -.253
    assert np.array_equal(arm[rest], hand[rest])
    # Normals can blend into one extra adjacent coarse triangle near the
    # palm, but no rest vertex even there may be displaced.
    fixed = arm['p'][:,1] > -.264
    assert np.array_equal(arm['p'][fixed], hand['p'][fixed])
    assert np.array_equal(arm['w'], hand['w']) and np.array_equal(arm['tag'], hand['tag'])
    distance = np.linalg.norm(arm['p']-hand['p'], axis=1)
    assert 0.006 < distance.max() < .020
    axis0, axis1 = area_vectors(arm, arm_tris), area_vectors(hand, new_arm_tris)
    a0, a1 = np.linalg.norm(axis0,axis=1), np.linalg.norm(axis1,axis=1)
    good = a0 > 1e-8
    ratio = a1[good]/a0[good]
    orientation = np.sum(axis0[good]*axis1[good], axis=1)/(a0[good]*a1[good])
    assert ratio.min()>.44 and ratio.max()<1.72 and orientation.min()>.65
    print(f'{current.name}: {groom.sum():,} copper vertices, unchanged head topology and face. '
          f'RGB mean {pigment0.round(1)} → {pigment1.round(1)}.')
    print(f'  Hand max: {1000*distance.max():.2f} mm, unchanged wrist. Triangle area '
          f'{ratio.min():.2f}–{ratio.max():.2f} of original; alignment {orientation.min():.2f} min.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path, default=Path('District/Assets/Resources'), nargs='?')
    a = parser.parse_args()
    for name in ('ZankaPortrait.bytes', 'ZankaPortraitStreet.bytes'):
        verify(a.before/name, a.after/name)
