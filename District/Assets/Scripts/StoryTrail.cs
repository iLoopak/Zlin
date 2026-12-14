namespace Zlin.Dispatch {
    // Durable decisions, not partially played actors, objectives or scripts.
    // 0..1: Odvoz + optional programme; each following two bits hold a
    // finished choice (0 = not finished); 10: guide is a campaign trail.
    internal readonly struct StoryTrail {
        public readonly ushort bits;
        internal StoryTrail(ushort bits){this.bits=bits;}
        public bool Journey=>(bits&1024)!=0;
        public bool OdvozDone=>(bits&1)!=0;
        public bool Programme=>(bits&2)!=0;
        public int Barumka=>(bits>>2)&3;
        public int Mycka=>(bits>>4)&3;
        public int Nocni=>(bits>>6)&3;
        public int Kotelna=>(bits>>8)&3;
        public bool Valid=>bits<2048&&(!Programme||OdvozDone)&&Barumka<=2&&Mycka<=2&&Nocni<=2&&Kotelna<=2;
        public static StoryTrail Pack(bool journey,bool odvozDone,bool programme,int barumka,int mycka,int nocni,int kotelna)
            =>new((ushort)((journey?1024:0)|(odvozDone?1:0)|(programme&&odvozDone?2:0)|
                barumka<<2|mycka<<4|nocni<<6|kotelna<<8));
        public int Seen(bool ranni)=> (ranni?1:0)|(OdvozDone?2:0)|(Barumka>0?4:0)|(Mycka>0?8:0)|(Nocni>0?16:0)|(Kotelna>0?32:0);
        // Existing saves after Ranní get the next lead without replaying its
        // opening. Old plain exploration saves retain their optional guide.
        internal static StoryTrail Legacy(byte memory)=>new((ushort)((memory&1)!=0?1024:0));
    }
}
