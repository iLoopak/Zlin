using System.Collections.Generic;
using V=UnityEngine.Vector2;

// ./mission.command pas 1440 833 -passportCheck
// Spawn to the first table, two directions on the same circuit, back to a normal job.
// Real Sim + public streets, no forced positions or traffic. Never touches PlayerPrefs.
public partial class District {
    IEnumerable<Controls> PassportScript(){
        Expect(testing&&stampCount==0&&!PassActive,"isolated empty passport in free roam");
        int count=stamps.Count;
        RegisterDiscovery(passDesk.id,passDesk.p,"duplicate");
        Expect(stamps.Count==count&&circuits.Count>=2,"stable keys and multiple selectable circuits");
        foreach(var s in stamps)Expect(!Solid(s.p,.32f),"station clear: "+s.label);
        var six=circuits[0].a;
        var shop=circuits[0].b;
        V entrance=new(-7.7f,38),inside=new(-7.7f,43.6f),corner=new(-.5f,36);
        V crossing=new(-.5f,23.9f),front=new(40,23.9f),stop=new(40,15.13f);
        V west=new(-.5f,92.36f),north=new(110,92.36f),gate=new(110,98);
        foreach(var c in WalkPath(false,entrance,inside,passDesk.p))yield return c;
        Expect(NearbyStamp()==passDesk&&!AtCounter,"visitor desk distinct from mission counter");
        Expect(!PassRoutePreview&&PassNext(passDesk)==null,"no route or destination card before player asks");
        Snap("pas00-volitelny-okruh");yield return default;
        atlasOpen=true;StampHere();NextCircuit();atlasOpen=false;
        Expect(!PassActive&&stampCount==0&&passSelection==0,"map owns input");
        NextCircuit();Expect(passSelection==1&&PassRoutePreview,"Tab previews actual stops on an alternate course");
        Snap("pas01-volba-trasy");yield return default;
        for(int i=1;i<circuits.Count;i++)NextCircuit();

        for(int lap=0;lap<2;lap++){
            StampHere();NextCircuit();
            Expect(circuit==circuits[0]&&passMask==0&&stampCount==(lap==0?1:3),"only live visits count");
            Expect(!PassRoutePreview&&PassStamps(passMask)==0&&PassNext(passDesk)==six,"J starts immediately; next cue is the nearest uncollected stamp");
            if(lap==0){Snap("pas02-dalsi-razitko");yield return default;}
            foreach(var c in Idle(.5f))yield return c;
            StampHere();
            Expect(PassActive,"cannot claim a finish at the start");
            foreach(var c in WalkPath(true,inside,entrance,corner))yield return c;
            var first=lap==0?six:shop;
            var second=lap==0?shop:six;
            V[] toStop={crossing,front,stop,six.p};
            V[] toShop={west,north,gate,shop.p};
            foreach(var c in WalkPath(true,lap==0?toStop:toShop))yield return c;
            if(lap==0)foreach(var c in Idle(2))yield return c;
            Expect(NearbyStamp()==first&&PassNext(first)==first&&PassStampReady,"J prompt uses the stamp that can be collected here");
            if(lap==0){Snap("pas03-vzit-razitko");yield return default;}
            StampHere();int mask=passMask;
            Expect(mask==(lap==0?1:2)&&first.found&&Wanted(second),"first stamp either order");
            Expect(PassStamps(mask)==1&&PassNext(first)==second,"taking one stamp moves cue to the other stop");
            foreach(var c in Idle(.45f))yield return c;
            StampHere();
            Expect(passMask==mask&&!Wanted(passDesk),"repeated visit cannot replace missing station");
            foreach(var c in WalkPath(true,lap==0?new[]{stop,front,crossing}:new[]{gate,north,west}))yield return c;
            foreach(var c in WalkPath(true,lap==0?toShop:toStop))yield return c;
            StampHere();
            Expect(passMask==3&&stampCount==3&&Wanted(passDesk),"two visits, one finish left");
            Expect(PassStamps(passMask)==2&&PassNext(second)==passDesk,"two stamps point back to the starting table");
            if(lap==0){Snap("pas04-zpet-ke-stolu");yield return default;}
            foreach(var c in WalkPath(true,lap==0?new[]{gate,north,west}:new[]{stop,front,crossing}))yield return c;
            foreach(var c in WalkPath(true,corner,entrance,inside,passDesk.p))yield return c;
            if(lap==0){Snap("pas05-dokoncit-okruh");yield return default;}
            int previous=circuit.onFoot,elapsed=PassElapsed;
            StampHere();
            Expect(!PassActive&&circuits[0].onFoot==(previous==0||elapsed<previous?elapsed:previous)
                &&circuits[0].withCar==0,"finish saves fastest clean foot time only");
            Snap("pas-"+lap);
            foreach(var c in Idle(.6f))yield return c;
        }
        NextCircuit();StampHere();
        Expect(circuit==circuits[1]&&passMask==0,"alternate circuit starts with a blank card");
        foreach(var c in WalkPath(false,inside,counter))yield return c;
        foreach(var c in Press())yield return c;
        Expect(!PassActive&&job==Job.Active&&stampCount==3,"delivery supersedes circuit, keeps souvenirs");
    }
}
