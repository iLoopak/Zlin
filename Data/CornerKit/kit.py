"""Small Blender mesh tools. Blender X,Y,Z = Unity X,Z,Y. One unit = one metre."""
from math import hypot, sin, cos, pi
from pathlib import Path
from struct import Struct

ROOT = Path(__file__).resolve().parents[2]
RESOURCES = ROOT / 'District' / 'Assets' / 'Resources'
HEADER = Struct('<4sii')
VERTEX = Struct('<6fBBBBf')
INDEX = Struct('<i')
ROAD, BRICK, STONE, ROOF, GLASS, METAL, PAINT = 1, 2, 3, 4, 5, 8, 11


class Site:
    """Read the exact baked parcel and DEM rather than reprojecting survey data."""
    def __init__(self):
        with (RESOURCES / 'Site.bytes').open('rb') as f:
            def read(fmt):
                s = Struct('<' + fmt)
                return s.unpack(f.read(s.size))

            def points():
                return list(Struct('<ff').iter_unpack(f.read(8 * read('i')[0])))

            self.grid = [read('129f') for _ in range(90)]
            self.parcels = []
            for _ in range(read('i')[0]):
                key, top = read('if')
                self.parcels.append((key, top, points(), points()))
            self.ground = [points() for _ in range(6)]
            line = points()
            self.curbs = list(zip(line[::2], line[1::2]))

    def parcel(self, way):
        return next((h, ring) for key, h, ring, roof in self.parcels if key == way)

    def grade(self, x, y):
        # Same two triangles per 4m cell as Survey.Grade.
        u, v = (x + 144) / 4, (y + 176) / 4
        u, v = min(127.999, max(u, 0)), min(88.999, max(v, 0))
        i, j = int(u), int(v)
        u -= i
        v -= j
        a, b = self.grid[j][i+1], self.grid[j+1][i]
        if u + v <= 1:
            return self.grid[j][i]*(1-u-v) + a*u + b*v
        return self.grid[j+1][i+1]*(u+v-1) + a*(1-v) + b*(1-u)


def mix(a, b, t):
    return tuple(p + t*(q-p) for p, q in zip(a, b))


def rgb(color):
    return (color >> 16, (color >> 8) & 255, color & 255)


def material(ink):
    import bpy
    color, kind, glow = ink
    name = f'{kind:02d}/{color:06x}/{glow:.4f}'
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*(x / 255 for x in rgb(color)), 1)
        mat.roughness = .33 if kind == METAL else .75
        mat['kind'], mat['glow'], mat['color'] = kind, glow, color
    return mat


class Part:
    """A named Blender mesh. Common profiles are authored in an oriented XY frame."""
    def __init__(self, name, origin=(0, 0), direction=(1, 0)):
        self.name = name
        self.x, self.y = origin
        length = hypot(*direction)
        self.c, self.s = (d / length for d in direction)
        self.points, self.faces, self.inks = {}, [], []

    def at(self, x, y, z):
        return self.x + x*self.c - y*self.s, self.y + x*self.s + y*self.c, z

    def face(self, ink, *points):
        self.faces.append([self.points.setdefault(self.at(*point), len(self.points)) for point in points])
        self.inks.append((ink, 0, 0.) if isinstance(ink, int) else ink)

    def profile(self, ink, x0, x1, yz, caps="LR"):
        """Extrude a CCW profile in the YZ plane along +X."""
        start = [(x0, y, z) for y, z in yz]
        end = [(x1, y, z) for y, z in yz]
        if "L" in caps:
            self.face(ink, *reversed(start))
        if "R" in caps:
            self.face(ink, *end)
        for i in range(len(yz)):
            self.face(ink, start[i-1], start[i], end[i], end[i-1])

    def box(self, ink, x0, x1, y0, y1, z0, z1):
        assert x0 < x1 and y0 < y1 and z0 < z1
        self.profile(ink, x0, x1, ((y0, z0), (y1, z0), (y1, z1), (y0, z1)))

    def lathe(self, ink, x, y, levels, sides=10):
        """Vertical cylinder with radius changes, e.g. flashing and downpipes."""
        ring = [(cos(2*pi*i/sides), sin(2*pi*i/sides)) for i in range(sides)]
        previous = []
        for z, r in levels:
            row = [(x + a*r, y + b*r, z) for a, b in ring]
            if previous:
                for i in range(sides):
                    self.face(ink, previous[i-1], previous[i], row[i], row[i-1])
            else:
                self.face(ink, *reversed(row))
            previous = row
        self.face(ink, *previous)

    def finish(self):
        import bpy
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(list(self.points), [], self.faces)
        slot = {ink: i for i, ink in enumerate(dict.fromkeys(self.inks))}
        for ink in slot:
            mesh.materials.append(material(ink))
        mesh.polygons.foreach_set('material_index', [slot[ink] for ink in self.inks])
        mesh.update()
        if mesh.validate(verbose=True):
            raise ValueError(f'Blender had to repair {self.name}')
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def export(name, parts):
    """Emit the triangulated Blender meshes, not a second approximation for the game."""
    vertices, indices = {}, []
    for obj in parts:
        mesh = obj.data
        mesh.calc_loop_triangles()
        inks = [(*rgb(m['color']), m['kind'], m['glow']) for m in mesh.materials]
        for tri in mesh.loop_triangles:
            nx, ny, nz = tri.normal
            if tri.area < 1e-10:
                raise ValueError(f'Degenerate face: {obj.name} {tri.vertices[:]}')
            # Swapping Y and Z changes handedness: reverse winding too.
            for index in reversed(tri.vertices[:]):
                x, y, z = mesh.vertices[index].co
                packed = VERTEX.pack(x, z, y, nx, nz, ny, *inks[tri.material_index])
                indices.append(vertices.setdefault(packed, len(vertices)))
    path = RESOURCES / (name + '.bytes')
    with path.open('wb') as f:
        f.write(HEADER.pack(b'ZCK1', len(vertices), len(indices)))
        f.writelines(vertices)
        f.writelines(INDEX.pack(i) for i in indices)
    print(f'{name}: {len(parts)} meshes, {len(vertices)} vertices, {len(indices)//3} triangles, {path.stat().st_size} bytes')
