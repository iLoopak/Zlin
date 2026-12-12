namespace Zlin.Interiors {
    // Three isolated phases. Floors never become walkable until the car
    // is level *and* the doors have fully opened.
    internal sealed class VenueLift {
        internal enum Phase { Docked, Closing, Travel, Opening }
        readonly float[] levels;
        internal Phase State { get; private set; }
        internal int Floor { get; private set; }
        internal int Goal { get; private set; }
        internal int Origin { get; private set; }
        internal float Height { get; private set; }
        internal float Doors { get; private set; }=1;
        internal bool Busy=>State!=Phase.Docked;
        internal bool Returning { get; private set; }
        internal int Count=>levels.Length;
        internal float Level(int floor)=>levels[floor];
        const float DoorTime=.405f;
        float elapsed,from,length;
        internal VenueLift(params float[] levels){
            if(levels==null||levels.Length<2)throw new System.ArgumentException("A lift needs two distinct levels");
            for(int i=0;i<levels.Length;i++)
                if(float.IsNaN(levels[i])||float.IsInfinity(levels[i])||(i>0&&levels[i]-levels[i-1]<2.65f))
                    throw new System.ArgumentException("Lift levels must be finite and separated");
            this.levels=(float[])levels.Clone();Height=levels[0];
        }
        internal bool Depart(int target){
            if(Busy||target<0||target>=levels.Length||target==Floor)return false;
            Goal=target;Origin=Floor;Returning=false;elapsed=0;State=Phase.Closing;
            return true;
        }
        internal bool Return(){
            if(State==Phase.Opening||State==Phase.Docked||Returning)return false;
            Returning=true;Goal=Origin;
            if(State==Phase.Closing){elapsed=DoorTime*Doors;State=Phase.Opening;}
            else BeginTravel();
            return true;
        }
        void BeginTravel(){
            elapsed=0;from=Height;Doors=0;State=Phase.Travel;
            length=System.Math.Max(1.05f,System.Math.Abs(levels[Goal]-from)/8.1f+.35f);
        }
        internal void Tick(float dt){
            if(!Busy||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            elapsed+=dt;
            switch(State){
                case Phase.Closing:
                    Doors=1-System.Math.Min(elapsed/DoorTime,1);
                    if(elapsed>=DoorTime)BeginTravel();
                    break;
                case Phase.Travel:
                    float t=System.Math.Min(elapsed/length,1),p=t*t*(3-2*t);
                    Height=from+(levels[Goal]-from)*p;
                    if(t>=1){Floor=Goal;Height=levels[Floor];elapsed=0;State=Phase.Opening;}
                    break;
                case Phase.Opening:
                    Doors=System.Math.Min(1,elapsed/DoorTime);
                    if(Doors>=1){State=Phase.Docked;Returning=false;}
                    break;
            }
        }
    }
}
