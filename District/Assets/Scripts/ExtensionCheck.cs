using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public partial class District {
    bool linkTest;
    int directions;
    void CheckCrossing(Agent a,V before){
        if((a.p.x<200)==(before.x<200)||Abs(before.x-a.p.x)>1)return;
        int bit=1<<((a.person?2:0)+(a.p.x>200?1:0));
        if((directions&bit)==0)Debug.Log($"CROSS {(a.person?"walker":"vehicle")} {before} -> {a.p}");
        directions|=bit;
    }
    void LinkTest(){
        if(delay-->0)return;
        if(stage==99){Application.Quit(2);return;}
        for(int i=0;i<12;i++){
            if(++ticks>90*86){
                Debug.LogError($"LINK STUCK {stage} {car} {yaw} {directions}");
                Checkpoint("stuck");stage=99;return;
            }
            Controls c=default;
            switch(stage){
                case 0:c.use=true;break;
                case 1:
                    if(car.x>201){Checkpoint("east");return;}
                    c=car.y>85?Drive(new(139.5f,81),4):Drive(new(car.x+5,Street(car.x+5,1)-1.75f),car.x<151?5:10);
                    break;
                case 2:
                    if(car.x>253){Checkpoint("kultura");return;}
                    c=Drive(new(car.x+5,Street(car.x+5,1)-1.75f),car.x<240?10:4);
                    break;
                case 3:
                    if(yaw< -78){Checkpoint("turn");return;}
                    c.axes=new(-1,speed<4?1:0);break;
                case 4:
                    if(car.x<194){Checkpoint("west");return;}
                    c=Drive(new(car.x-6,Street(car.x-6,1)+1.8f),8);break;
                default:
                    c.brake=true;
                    if(speed==0&&directions==15){Debug.Log("ROUTE PASS – J. A. Bati both ways, four observed flows");Application.Quit();return;}break;
            }
            Sim(c);if(stage==0&&driving)stage++;
            if(i%3==2)Draw(3*Step);
        }
    }
}

// Longer route from the normal parked crossover, across the southern edge.
public partial class District {
    bool southTrip;
    int leg;
    Controls SouthDrive(){
        float AxisAt(float z)=>z< -13?128.3f+(z+13)*.46f:129;
        switch(leg){
            case 0:
                if(car.y< -.8f)leg++;
                return Drive(new(.2f,car.y-4),4.6f);
            case 1:
                if(car.x>122)leg++;
                return Drive(new(car.x+5,Street(car.x+5)-4.5f),car.x<14||car.x>108?5:10);
            case 2:
                if(car.y< -42){leg++;Debug.Log($"SOUTH out {car}");}
                return Drive(new(AxisAt(car.y-5)-2.94f,car.y-5),4.7f);
            case 3:
                if(Abs(DeltaAngle(yaw,30))<4)leg++;
                return new Controls{axes=new(-1,speed<4?1:0)};
            case 4:
                if(car.y>9){leg++;Debug.Log($"SOUTH in {car}");}
                return Drive(new(AxisAt(car.y+5)+2.96f,car.y+5),4.75f);
            default:
                if(car.x<96){southTrip=false;Debug.Log($"SOUTH returned {car}");}
                return Drive(new(car.x-5,Street(car.x-5)+4.82f),5.4f);
        }
    }
}
