"""Run in Blender's Python process; no pip packages or network needed."""
from argparse import ArgumentParser
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Site, export
from atlas import atlas
from crossings import approaches
from roofs import roofs


def main():
    parser = ArgumentParser()
    parser.add_argument('--blend',type=Path,help='Save the native editable scene')
    parser.add_argument('--preview',type=Path,help='Directory for clay proofs')
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    site = Site()
    export('CornerKit', [*atlas(site), *approaches(site,True), *roofs(site,True)])
    export('DistrictKit', [*approaches(site,False), *roofs(site,False)])
    if args.blend:
        args.blend.parent.mkdir(parents=True,exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()),compress=True)
    if args.preview:
        from preview import render
        render(site,args.preview.resolve())


if __name__ == '__main__':
    main()
