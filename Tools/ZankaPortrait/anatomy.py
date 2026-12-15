"""Blender 4.3 offline. Extract only the CC0 female face, ears, upper neck and right forearm."""
from pathlib import Path
import bpy
import sys
import hashlib
import numpy as np

source, dest = map(Path, sys.argv[sys.argv.index('--')+1:])
assert hashlib.sha256(source.read_bytes()).hexdigest() == '3c121505651140ceb4d69fd1d8923f7788ffadd81672f5be14845a5f2c75c137', 'expected Blender Human Base Meshes 1.4.1'
dest.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(str(source.resolve()),link=False) as (available,take):
    take.objects=['GEO-body_female_realistic']
src=take.objects[0]
src.modifiers[0].levels=0
bpy.context.scene.collection.objects.link(src)
for level in (0,1):
    src.modifiers[0].levels=level
    bpy.context.view_layer.update()
    o=src.evaluated_get(bpy.context.evaluated_depsgraph_get()); d=o.to_mesh()
    vs=np.empty(3*len(d.vertices),dtype='f')
    d.vertices.foreach_get('co',vs)
    vs=vs.reshape(-1,3).astype(float)*1000
    f=np.empty(3*len(d.loop_triangles),dtype='i')
    d.loop_triangles.foreach_get('vertices',f)
    f=f.reshape(-1,3)
    used, remapped=np.unique(f[np.all(vs[f,2]>1380,axis=1)],return_inverse=True)
    # mm; X = screen right in a front view, Y = up, Z = toward the viewer.
    local=(vs[used][:,[0,2,1]]-[0,1421,-43])*[1,1,-1]
    print(level,len(local),len(remapped.ravel())//3,local.min(axis=0),local.max(axis=0))
    # Use one forearm for both sides. A plane above the elbow leaves the
    # edge inside the turned sleeve, never visible outside the garment.
    xyz=vs[:,[0,2,1]]*[1,1,-1]
    d=np.array([.44,-.778,.38]);d=d/np.linalg.norm(d)
    u=np.cross([0,0,1],d);u/=np.linalg.norm(u)
    axis=(xyz-[278,1000,-24])@np.stack((u,-d,np.cross(d,u))).T
    keep=(xyz[:,0]>174)&(xyz[:,1]>625)&(axis[:,1]<119)&(abs(axis[:,0])<76)
    aid,faces=np.unique(f[np.all(keep[f],axis=1)],return_inverse=True)
    np.savez(dest/('source-%d.npz'%level),v=local,f=remapped.reshape(-1,3),
             arm=axis[aid],arm_faces=faces.reshape(-1,3))
    o.to_mesh_clear()
