"""An eastward visual apron at Slunečná. No extension to map or movement."""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image
from shapely import contains_xy,union_all
from slope import (base,prepare,read,write,bake,Point,box,
                   city_buildings,layers_for,gps,Transformer,SLOPE)

APRON=box(668,780,808,1196)
SOURCE=base/'slunecna.json.gz'
ORIGIN=(1964600,6315120)
def gather(folder):
    prepare(folder,'svah',ORIGIN,SOURCE,APRON)
    relief,ways,pts=read(SOURCE)
    dmr,dmp=[np.array(Image.open(folder/('svah-'+s+'.tif'))) for s in ('dmr5g','dmp')]
    proj=Transformer.from_crs(4326,3857,always_xy=True)
    exclusions=[g.buffer(3.9) for _,_,_,g in city_buildings(ways,APRON)]
    exclusions += [Point(p).buffer(4) for p in pts['tree']+pts['bench']]
    free=APRON.buffer(-5).difference(union_all(exclusions+[
        union_all(group).buffer(2.1)for group in layers_for(ways,APRON)]))
    xx,zz=np.meshgrid(np.arange(672,808,2),np.arange(784,1196,2))
    mask=contains_xy(free,xx,zz)
    xs,zs=xx[mask],zz[mask]
    e,n=proj.transform(*gps(xs,zs))
    k=(ORIGIN[1]-n).astype('int32'),(e-ORIGIN[0]).astype('int32')
    h=dmp[k]-dmr[k]
    crowns=[]
    for i in np.argsort(h)[::-1]:
        if h[i]<6 or len(crowns)>=50:break
        x,z=int(xs[i]),int(zs[i])
        if all((x-q)**2+(z-v)**2>213 for q,v in crowns):crowns.append([x,z])
    pts['canopy']=crowns
    write(SOURCE,[relief,ways,pts])

def generate():
    relief,ways,pts=read(SOURCE)
    slope,old,_=read(SLOPE)
    for j,row in enumerate(relief):
        row[0]=slope[j+(780-348)//4][-1]
    # Keep one rise estimate on both sides of any divided roof.
    for i,(tag,*_)in ways.items():
        if tag=='building' and i in old:
            ways[i][2:]=old[i][2:]
    buildings=city_buildings(ways,APRON)
    layers=[union_all(group).simplify(.056) for group in layers_for(ways,APRON)]
    curbs=layers[0].boundary.intersection(APRON)
    # No chart payload, not even a single pixel: this tile lies entirely
    # outside the X=646 limit. Sidewalks and grass are still actual meshes.
    bake('Slunecna',APRON,relief,buildings,layers,curbs,pts['tree']+pts['canopy'],
         pts['bench'],Image.new('L',(0,0)),(668,780))

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--source',type=Path)
    folder=p.parse_args().source
    if folder:gather(folder)
    generate()
