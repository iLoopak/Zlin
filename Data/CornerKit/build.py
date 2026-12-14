"""Run in Blender's Python process; no pip packages or network needed."""
from argparse import ArgumentParser
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Site, export
from atlas import atlas
from crossings import approaches
from cycle_lanes import cycle_treatments
from roofs import roofs


def save_source(path):
    """Keep the saved model editable by district and open on Atlas, not empty space."""
    from math import radians
    from mathutils import Euler
    root = bpy.context.scene.collection
    groups = {}
    for obj in list(root.objects):
        zone = obj.name.split(' | ',1)[0]
        if zone not in groups:
            groups[zone] = bpy.data.collections.new(zone)
            root.children.link(groups[zone])
        groups[zone].objects.link(obj)
        root.objects.unlink(obj)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.shading.color_type = 'MATERIAL'
                view.region_3d.view_location = (-97.4,45,8.5)
                view.region_3d.view_rotation = Euler((radians(70),0,radians(-17))).to_quaternion()
                view.region_3d.view_distance = 42
    path.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path.resolve()),compress=True)


def main():
    parser = ArgumentParser()
    parser.add_argument('--blend',type=Path,help='Save the native editable scene')
    parser.add_argument('--preview',type=Path,help='Directory for clay proofs')
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    site = Site()
    export('CornerKit', [*atlas(site), *approaches(site,True), *roofs(site,True)])
    export('DistrictKit', [*approaches(site,False), *cycle_treatments(site), *roofs(site,False)])
    if args.blend:
        save_source(args.blend)
    if args.preview:
        from preview import render
        render(site,args.preview.resolve())


if __name__ == '__main__':
    main()
