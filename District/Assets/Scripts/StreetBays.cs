using UnityEngine;
using static UnityEngine.Mathf;
using static Forms;
using V=UnityEngine.Vector2;

public partial class District {
    // A few deep, readable shapes at pedestrian height. Stay on the parent wall
    // mesh and use the surveyed edge frame, including the angled náměstí frontages.
    readonly struct StreetBay {
        readonly Forms mesh;
        readonly V center,tangent,normal;
        readonly float angle;
        public StreetBay(Forms b,V point,V edge,float yaw){
            mesh=b;center=point;tangent=edge;normal=-Right(edge);angle=yaw;
        }
        void Plate(float x,float y,float projection,float width,float height,float depth,
                   int ink,int kind=0,float glow=0,float rake=0){
            V c=center+x*tangent+projection*normal;
            mesh.Box(c.x,y,c.y,width,height,depth,ink,kind,glow,angle,1,rake);
        }
        // The two lower courses of factory glazing share their original 3-light
        // mullions. Some rooms have a canvas blind, others a hinged fanlight.
        public void Office(int key,float y,float w,float h){
            if(w<3.6f || h<1.6f)return;
            float pane=w/3-.17f;
            float x=(key%3-1)*w/3;
            if(key%5==1){
                float drop=h*(.24f+.065f*(key%4));
                float rail=y+.145f*h;
                Plate(x,rail-drop*.5f,.081f,pane,drop,.026f,key%2==0?0xc0ad90:0x938e7c);
                Plate(x,rail-drop,.101f,pane+.024f,.062f,.068f,0x645c55,Metal);
            }else if(key%5==3){
                // The top hinge stays at the wall. The bottom rail tips out.
                float height=h*.305f-.10f,top=y+h*.5f-.05f;
                Plate(x,top-height*.5f,.088f,pane,height,.033f,0x27313a);
                Plate(x,top-height*.5f,.38f,pane,height,.048f,0x536d78,Window,.03f,-.2f);
                Plate(x,top-height,.38f,pane+.07f,.07f,.08f,silver,Metal);
                for(int s=-1;s<=1;s+=2)
                    Plate(x+pane*.5f*s,top-height*.5f,.38f,.067f,height,.08f,silver,Metal,0,-.2f);
            }
        }
        public void Shop(bool market,int bay,float bottom,float top,bool open){
            float height=Min(3.55f,top-bottom-.13f);
            if(height<2.6f)return;
            int trim=market?0x853c2c:0x29535b;
            float sill=bottom+.36f,lintel=bottom+height;
            Plate(0,sill,.197f,5.25f,.148f,.265f,0x8c8173,Stone);
            // Folded metal fascia with a contrasting drip edge and two suspended stays.
            Plate(0,lintel,.815f,5.48f,.132f,1.52f,0x627477,Metal);
            Plate(0,lintel-.034f,1.55f,5.54f,.218f,.131f,trim);
            Plate(0,lintel+.082f,1.55f,5.57f,.055f,.16f,silver,Metal);
            Plate(0,lintel-.115f,.45f,4.62f,.063f,.092f,lit,0,open?1.5f:.02f);
            for(int s=-1;s<=1;s+=2){
                V tie=center+tangent*(s*2.13f);
                mesh.Rod(P(tie+normal*.21f,lintel+.88f),P(tie+normal*1.41f,lintel+.05f),.034f,iron,0,6);
            }
            // Stepped window plinths in alternating panes. No fabricated shop names.
            for(int j=0;j<3;j++){
                int col=(j+bay)%3;
                float x=(j-1)*1.09f;
                float h=.34f+col*.25f;
                int paint=col==0?0x254244:col==1?0x99533d:0xc2a77e;
                Plate(x,sill+h*.5f,.093f,.79f,h,.042f,0x574238,Wood);
                Plate(x,sill+h,.113f,.88f,.074f,.082f,0xc79961,Wood);
                Plate(x,sill+h+.26f,.103f,.56f,.45f,.064f,paint);
                Plate(x,sill+h+.44f,.13f,.61f,.085f,.033f,0xe3ccb1);
            }
        }
    }

    void SignalHead(V p){
        town.Rod(P(p,.13f),P(p,.54f),.146f,0x676772,0,10,.79f);
        town.Box(p.x+.04f,1.12f,p.y,.269f,.382f,.19f,iron);
        town.Box(p.x-.11f,1.12f,p.y,.058f,.27f,.144f,0xf1be35);
        town.Box(p.x+.18f,4.26f,p.y,.125f,1.49f,.543f,0xdcddcf);
        town.Box(p.x+.108f,4.26f,p.y,.071f,1.44f,.488f,0x343338);
        // Six segments around each visor. Both the sunlit rim and dark underside
        // must read when the camera orbits around the intersection.
        for(int j=0;j<3;j++){
            float y=4.66f-j*.4f;
            town.Rod(new(p.x-.233f,y,p.y),new(p.x-.19f,y,p.y),.178f,iron,0,12);
            Vector3 back=default,lip=default;
            for(int k=-3;k<=3;k++){
                float angle=k*PI/6;
                var b=new Vector3(p.x-.22f,y+.176f*Cos(angle),p.y+.176f*Sin(angle));
                var e=b-Vector3.right*(.072f+.168f*Cos(angle));
                if(k>-3){
                    town.Facet(back,lip,e,b,0x494954);
                    town.Facet(back,b,e,lip,0x1e1f29);
                }
                back=b;lip=e;
            }
        }
    }
}
