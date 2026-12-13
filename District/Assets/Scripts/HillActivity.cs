using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    // The path is not a spawn volume. Walkers keep their route, gait, street
    // reactions and location even if the driver turns around or goes inside.
    void HillWalk(float pace,float phase,float pause,params V[] spine){
        var points=new List<V>(spine.Length*2+11);
        float length=0,end=0;
        void Add(V p){
            if(points.Count>0)length+=D(p,points[^1]);
            points.Add(p);
        }
        // Keep right along a surveyed walk and round off both ends. Don't
        // send anyone back into a stopped bus or pivot 180° on one frame.
        for(int pass=0;pass<2;pass++){
            for(int i=0;i<spine.Length-1;i++){
                V forward=(spine[i+1]-spine[Max(0,i-1)]).normalized;
                Add(spine[i]+Right(forward)*.42f);
            }
            V dir=(spine[^1]-spine[^2]).normalized;
            for(int j=0;j<6;j++){
                float angle=j*PI/6;
                Add(spine[^1]+.42f*(Right(dir)*Cos(angle)+dir*Sin(angle)));
                if(pass==0&&j==3)end=length;
            }
            System.Array.Reverse(spine);
        }
        Add(points[0]);
        float start=phase*length;
        var a=new Agent{person=true,route=points.ToArray(),length=length,rate=pace,
            travel=start,restSeconds=pause,restAt=start>end?end+length:end};
        a.Place();
        crowd.Add(a);
    }

    bool RestOnWalk(Agent a){
        if(a.restSeconds<=0)return false;
        if(a.travel>=a.restAt){
            a.restAt+=a.length;
            double hour=atmosphere?atmosphere.ClockHour:12;
            // A glance on the way home, a longer pause in daylight.
            a.dwell=a.restSeconds*(hour<6||hour>=21 ? .42f : 1);
        }
        if(a.dwell<=0)return false;
        a.dwell-=Step;
        a.moved=Lerp(a.moved,0,.08f);
        return true;
    }

    // Reverse the retained survey, not the trolley's uphill lane. The
    // divided road below Pod Babou has a separate outbound carriageway.
    HillLine Descent(List<V> outbound,int exit){
        var path=new List<V>();
        // Inherit the eastern runout, including any extension of the map.
        for(int i=outbound.Count-1;i>exit;i--){
            var dir=(outbound[Min(i+1,outbound.Count-1)]-outbound[i-1]).normalized;
            path.Add(outbound[i]-Right(dir)*5.2f);
        }
        var axis=new List<V>();
        int top=System.Array.IndexOf(hillAxis,hillDown[0]);
        int bottom=System.Array.IndexOf(hillAxis,hillDown[^1]);
        if(bottom<0||top<=bottom){
            Debug.LogWarning("K Pasekám: missing downhill carriageway; omitting descending traffic");
            return null;
        }
        int split=hillAxis.Length-1-top;
        for(int i=hillAxis.Length-1;i>=0;i--){
            if(i==top){
                axis.AddRange(hillDown);
                i=bottom;
            }else axis.Add(hillAxis[i]);
        }
        for(int i=0;i<axis.Count;i++){
            var p=axis[i];
            var dir=(axis[Min(i+1,axis.Count-1)]-axis[Max(i-1,0)]).normalized;
            // On the bridge the broken white line is 3.19 m off the
            // deck centre. Keep to the outside lane, not on the paint.
            if(p.y<544){
                path.Add(new(BridgeX(p.y)-4.62f,p.y));
                continue;
            }
            float offset=i>split&&i<split+hillDown.Length-1?1.35f:3.1f;
            path.Add(p+Right(dir)*offset);
        }
        path.AddRange(new V[]{new(382.6f,301.76f),new(384,251.36f),new(386.7f,168.8f),
            new(387.9f,145.7f),new(391.3f,98.2f),new(392.9f,69.6f),new(396.3f,-13.3f),new(398.7f,-36.4f),
            new(401.7f,-55.6f),new(401.3f,-106.9f),new(402,-121.8f),new(403,-151.3f),
            new(403.4f,-185.8f),new(404,-261)});
        return new HillLine(path.ToArray(),System.Array.Empty<V>());
    }

    void HillActivity(List<V> outbound,int turn,int turned,int exit){
        // Survey footway centrelines, clipped back from driveways, crossings
        // and the line 9 boarding aprons. Coordinates are in district metres.
        // West deck over Dřevnice, Čepkov and the turn onto K Pasekám.
        HillWalk(1.42f,.27f,4.6f,new(BridgeX(376)-8.17f,376),new(BridgeX(518)-8.17f,518));
        HillWalk(1.21f,.76f,2.4f,new(371.5f,601),new(361.71f,627.29f));
        HillWalk(1.56f,.03f,2.2f,new(304,668),new(295.09f,671.88f),
            new(283.27f,675.61f),new(273.37f,678.08f),new(235.69f,684.83f));
        HillWalk(1.15f,.39f,3.8f,new(154.43f,666.93f),new(158.93f,666.76f),
            new(172.67f,662.67f),new(193,661.19f));
        HillWalk(1.76f,.64f,1.8f,new(55.33f,762.59f),new(45.74f,774.12f),
            new(41.14f,781.16f),new(37.37f,789.4f),new(34.47f,798.86f),new(33.07f,809.37f),
            new(33.22f,818.48f),new(34.19f,827.94f),new(35.46f,835.32f),
            new(39.42f,851.77f),new(45.33f,873.12f),new(51.07f,889.06f),new(53.94f,898.57f));
        // Pod Babou, Okružní and the paths around the upper bend.
        HillWalk(1.12f,.09f,3.3f,new(104.56f,995.25f),new(131.07f,1045.82f),
            new(155.47f,1083.18f),new(166.88f,1101.39f));
        HillWalk(1.31f,.55f,4.3f,new(148,1111.7f),
            new(156.39f,1124.4f),new(179.7f,1162.56f),new(199.04f,1191.64f));
        HillWalk(1.33f,.92f,3.2f,new(308.77f,1285.32f),new(365.23f,1314.8f),new(426.32f,1350.83f));
        HillWalk(1.05f,.31f,5.3f,new(434.75f,1353.95f),new(451.12f,1357.37f),
            new(456.24f,1357.53f),new(463.92f,1357.02f),new(469.99f,1355.91f),new(473.33f,1354.8f));
        // Družstevní, first Segment and upper paths at Slunečná.
        HillWalk(1.27f,.43f,2.4f,new(514.86f,1277.8f),new(503.26f,1251.19f),new(498.17f,1238.51f));
        HillWalk(1.63f,.83f,1.7f,new(461.05f,1081.94f),new(474.68f,1054.63f),
            new(484.29f,1041.51f),new(494.73f,1028.68f),new(506.02f,1017.36f),
            new(517.04f,1007.2f),new(529.83f,998.21f));
        HillWalk(1.23f,.16f,3.4f,new(510.19f,1044.76f),new(533.38f,1028.18f),
            new(551.47f,1017.97f),new(555.38f,1004.24f));
        HillWalk(1.47f,.58f,2.8f,new(580.93f,995.06f),new(598.01f,989.19f),
            new(604.96f,992.27f),new(616.04f,985.39f));

        // Through traffic meets the player on both climbs and descents.
        // Uneven headways and a shared cruise speed on each carriageway;
        // uphill runs in the line 9 lane without inheriting bus dwells.
        void Traffic(HillLine lane,float speed,params float[] phases){
            if(lane==null)return;
            foreach(float phase in phases){
                var car=new Agent{hill=lane,rate=speed,length=lane.Length,travel=phase*lane.Length};
                car.Place();
                crowd.Add(car);
            }
        }
        Traffic(Descent(outbound,exit),8.9f,.054f,.239f,.468f,.65f,.811f);
        // The bus swings over a kerb corner at Gahurova. Take a tighter
        // inside line in the smaller cars; leave the wire and bus untouched.
        var uphill=outbound.ToArray();
        V corner=new(397,71.5f);
        for(int i=turn+1;i<turned;i++){
            float t=(i-turn)/(float)(turned-turn);
            uphill[i]=V.Lerp(V.Lerp(uphill[turn],corner,t),V.Lerp(corner,uphill[turned],t),t);
        }
        var uphillLane=new HillLine(uphill,System.Array.Empty<V>());
        BindPodMergeLane(uphillLane);
        Traffic(uphillLane,7.4f,.06f,.55f,.80f);

        // Real parking courts. Keep the usual parked body, claim and damage
        // handling; align each pair with its own local rows.
        void Bay(int style,int paint,float x,float z,float heading){
            V p=new(x,z);
            var model=Vehicle(style,paint);
            PlaceCar(model,p,F(heading));
            RegisterStreetCar(model,style,paint,p,heading,0);
        }
        Bay(4,0xe5e2d7,387,592,112);
        Bay(0,0x34615e,382.1f,606.3f,-68);
        Bay(2,0x8c4a47,42.3f,957.5f,24);
        Bay(5,0xc0c5c6,48,955,-156);
        Bay(1,0x34445b,493.8f,1195,111);
        Bay(3,0xe8e5db,501.7f,1214,-69);
        Bay(5,0xa34536,600,1027,22);
        Bay(2,0x45535e,610,1023,-158);
    }
}
