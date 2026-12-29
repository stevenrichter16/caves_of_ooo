using System;
using System.Text;

namespace CavesOfOoo.Core
{
    /// <summary>Three bounded cold-generation layouts in Sumphold's southern
    /// circuit. This plan describes construction only; native owners hold all
    /// damage, stock, harvest, crop and repair state after publication.</summary>
    public sealed class SoddenDistrictPlan
    {
        public const string StopZoneID="Overworld.15.7.0";
        public const string CrossingZoneID="Overworld.16.7.0";
        public const string WorksZoneID="Overworld.17.7.0";
        public string ZoneID {get;}
        public string Title {get;}
        readonly string[,] ground=new string[Zone.Width,Zone.Height];
        readonly string[,] objects=new string[Zone.Width,Zone.Height];
        readonly string[,] roles=new string[Zone.Width,Zone.Height];
        readonly bool[,] approach=new bool[Zone.Width,Zone.Height];
        readonly bool[,] interior=new bool[Zone.Width,Zone.Height];
        readonly int variation;

        public static bool IsSupportedZone(string id)=>id==StopZoneID||id==CrossingZoneID||id==WorksZoneID;
        public static SoddenDistrictPlan Create(string id,int seed,bool includeFieldWorkRig=false,bool includeOilStrainer=false)
        {
            if(!IsSupportedZone(id))throw new ArgumentException("Sodden district plans require an exact circuit surface address.",nameof(id));
            return new SoddenDistrictPlan(id,seed,includeFieldWorkRig,includeOilStrainer);
        }
        SoddenDistrictPlan(string id,int seed,bool includeFieldWorkRig,bool includeOilStrainer)
        {
            ZoneID=id;variation=(int)(unchecked((uint)seed)%5u);
            Title=id==StopZoneID?"the dressing shelter":id==CrossingZoneID?"the cutbank crossing":"the abandoned peat works";
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)ground[x,y]="Grass";
            if(id==StopZoneID)Shelter();else if(id==CrossingZoneID)Crossing();else { Works(seed); if(includeFieldWorkRig)Put(FieldWorkRigRules.Blueprint,56,5,"field-work-rig"); if(includeOilStrainer)Put(OilStrainingPart.Blueprint,59,5,"oil-strainer"); }
            // Adjacent chunks accept the actual arrival coordinate. Whole dry
            // edges and their inner shoulders preserve every existing transfer.
            for(int x=0;x<Zone.Width;x++){Lane(x,0,x,1);Lane(x,23,x,24);}
            for(int y=0;y<Zone.Height;y++){Lane(0,y,1,y);Lane(78,y,79,y);}
        }
        void Shelter()
        {
            Pool(5+variation,4,22,20,true);Pool(60,7,74-variation,21,true);Pool(47,3,64,6,true);
            Room(28,3,41,10,34,10,false);Room(44,16,58,22,50,16,false);
            Lane(0,12,79,12);Lane(40,0,40,2);Lane(42,2,42,15);Lane(40,2,42,2);
            Lane(42,15,40,15);Lane(40,15,40,24);Lane(34,10,34,12);Lane(50,12,50,16);
            Board(25,12,25,19);Board(25,19,40,19);Board(58,12,69,12);
            Put("SoddenRouteNotice",24,11,"notice");Put("SoddenDressingBench",34,6,"bench");Put("PeatCutter",35,6,"keeper");
            Put("SumpsieveCrop",47,9,"ripe-sumpsieve");Put("SumpsieveCrop",50,9,"dry-sumpsieve");
            Lane(46,10,51,10);Lane(47,10,47,12);Lane(50,10,50,12);
            Put("Duckboard",34,11);Put("Duckboard",50,15);
            Put("DeadTree",12+variation,3);Put("DeadTree",70-variation,5);
            Put("Bed",47,19,"bed");Put("Chair",55,19,"chair");
            ReedColonies((2,5),(2,16),(23,5),(23,15),(75,8),(75,17),(54,7));
        }
        void Crossing()
        {
            // Keep the three-cell throat open for a direct wade and pursuit.
            Pool(21,5,59,19);
            for(int y=6;y<=18;y++)if(y<11||y>13){Put("PeatBank",26,y);Put("PeatBank",54,y);}
            Lane(0,12,20,12);Lane(60,12,79,12);
            Lane(20,12,20,21);Lane(20,21,60,21);Lane(60,21,60,12);
            Lane(40,0,40,2);Lane(40,21,40,24);

            // The two inside corners face the watcher before entering the bend.
            // Leave actual bare grass for the optional watcher and post packet.
            Board(20,12,20,9);Board(20,9,39,9);
            Board(60,12,60,9);Board(60,9,41,9);
            Put("Duckboard",20,12,"west-landing");Put("Duckboard",60,12,"east-landing");
            Board(39,9,39,6);Board(39,6,41,6);Board(41,6,41,9);
            Put(null,40,8);Put(null,40,7);Put("StoneWall",40,9);

            // Five breaks in the old peat track. A single step into a pool
            // leaves a coat that can dry before the next cut. Stay in the
            // water and it builds up, even after climbing out on the bank.
            for (int x=21;x<60;x++)
                if (x is not (25 or 32 or 40 or 48 or 55)) Put(null,x,12);
            for (int x=27;x<=53;x+=8)
            {
                Put(null,x,11);
                Put(null,x+1,11);
                Put(null,x+3,13);
            }

            // Dry travelers have cover from the resting frog. The wet run stays exposed.
            for(int x=34;x<=46;x++)Put("PeatBank",x,10);
            for(int x=38;x<=42;x++)Put("PeatBank",x,15);

            // Side channels make the long banks a detour even for diagonal
            // arrivals from the road. Both rows of every edge stay dry.
            Pool(5+variation,4,14+variation,9,true);Pool(65-variation,15,74-variation,20,true);
            Channel(3,5,1,1);Channel(76,5,-1,1);
            Channel(3,19,1,-1);Channel(76,19,-1,-1);
            Put("DeadTree",64+variation,7);
            Put("SoddenRouteNotice",18,11,"notice");Put("Bandfrog",40,13,"frog");
            ReedColonies((7+variation,15),(12+variation,15),(18,17),(62,3),(62,7),(69-variation,7),(73-variation,6));

            void Channel(int x,int y,int dx,int dy)
            {
                Put("MirePool",x,y);Put("MirePool",x,y+dy);
                for(int i=0;i<3;i++)
                {
                    Put("MirePool",x+i*dx,y+(i+2)*dy);
                    Put("MirePool",x+(i+1)*dx,y+(i+2)*dy);
                }
                for(int i=3;i<=15;i++)Put("MirePool",x+i*dx,y+5*dy);
            }
        }
        void Works(int seed)
        {
            // Staggered long cuts and a broken, stone-sided equipment shed form
            // a recognisable work yard rather than another residential court.
            int west=7+variation, east=66-variation;
            Pool(west,5,35,8);Pool(17,18,east,21);
            for(int x=west;x<=35;x++)Put("PeatBank",x,4);
            for(int x=17;x<=east;x++)Put("PeatBank",x,17);
            Room(43,3,67,10,54,10,true);Room(11,14,31,20,20,14,true);
            Lane(0,12,79,12);Lane(40,0,40,24);Lane(54,10,54,12);Lane(20,12,20,14);
            Board(34,12,34,16);Board(34,16,59,16);Board(54,11,60,11);
            Put("SoddenRouteNotice",8,11,"notice");Put("SoddenWorksLocker",61,6,"locker");
            Put("SoddenWorksSalvage",27,16,"salvage");Put("MawToad",68,20,"toad");
            Put("DeadTree",70,17);Put("DeadTree",75,18);Put("DeadTree",72,22);
            Put("DeadTree",44,2);Put("DeadTree",69,9);
            // Follow the exposed lips of the two cuts. Use a separate seed
            // stream so changes to vegetation never consume gameplay rolls.
            var reeds=new Random(unchecked(seed^0x73d2e965));
            int split=reeds.Next(west+8,27);
            bool longFirst=reeds.Next(2)==0;
            ReedFringe(reeds,west,9,split-west,0,1,longFirst);
            ReedFringe(reeds,split+3,9,33-split,0,1,!longFirst);
            ReedFringe(reeds,west+1,3,34-west,0,-1);
            if (reeds.Next(2)==0) ReedFringe(reeds,west-1,5,4,-1,0);
            else ReedFringe(reeds,36,5,4,1,0);
            ReedFringe(reeds,60,16,east-59,0,-1);
            ReedFringe(reeds,east+1,18,4,1,0);
        }

        // One stand wanders along a stretch of bank with occasional side
        // shoots. Try another offset if the bank or its dry shoulder is busy.
        void ReedFringe(Random rng,int x,int y,int length,int inlandX,int inlandY,bool longBed=false)
        {
            int alongX=Math.Abs(inlandY), alongY=Math.Abs(inlandX);
            bool Clear(int u,int v)
            {
                if (u<2 || u>=Zone.Width-2 || v<2 || v>=Zone.Height-2 || IsReserved(u,v)
                    || IsSoftFooting(u,v) || GroundAt(u,v)!="Grass" || ObjectAt(u,v)!=null) return false;
                for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
                    if(ObjectAt(u+i,v+j)=="Reeds") return false;
                return true;
            }
            int start=rng.Next(length);
            for(int span=longBed?5:rng.Next(3,Math.Min(4,length)+1);span>=3;span--)
            for(int attempt=0;attempt<=length-span;attempt++)
            {
                int offset=(start+attempt)%(length-span+1);
                int a=x+alongX*offset, b=y+alongY*offset;
                int dry=0;
                for(int i=0;i<span;i++)
                {
                    int u=a+i*alongX,v=b+i*alongY;
                    string edge=ObjectAt(u-inlandX,v-inlandY);
                    if ((edge!="MirePool" && edge!="PeatBank") || !Clear(u,v))
                    { dry=0; break; }
                    if (Clear(u+inlandX,v+inlandY)) dry|=1<<i;
                }
                if (dry==0) continue;
                // Keep a gap in the middle of each row. Offset the two
                // openings so the stand still connects diagonally.
                int bend=rng.Next(1,span-1);
                while ((dry & (1<<bend))==0) bend=(bend+1)%span;
                int shore=bend>=span-2 ? bend-1 : bend+1;
                int extra=rng.Next(3)==0 ? -1 : rng.Next(2)==0 ? 0 : span-1;
                for(int i=0;i<span;i++)
                {
                    int u=a+i*alongX,v=b+i*alongY;
                    bool free=(dry & (1<<i))!=0;
                    bool inland=i==bend || (free && i!=shore && rng.Next(3)==0);
                    if (inland || (free && i==extra)) Put("Reeds",u+inlandX,v+inlandY);
                    if (!inland || i==extra) Put("Reeds",u,v);
                }
                return;
            }
        }
        void Room(int x0,int y0,int x1,int y1,int doorX,int doorY,bool damaged)
        {
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                ground[x,y]="StoneFloor";objects[x,y]=null;
                bool wall=x==x0||x==x1||y==y0||y==y1;
                bool gap=x==doorX&&y==doorY||damaged&&wall&&((x+variation*3+y)%11<2);
                if(wall&&!gap)Put("StoneWall",x,y);else interior[x,y]=!wall;
            }
        }
        void Pool(int x0,int y0,int x1,int y1,bool stepped=false)
        {
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                if(!stepped||Math.Min(x-x0,x1-x)+Math.Min(y-y0,y1-y)>=2)Put("MirePool",x,y);
        }
        // Small irregular native stands on already dry shore. Never replace
        // water, a useful owner, an interior or a route with decorative plants.
        void ReedColonies(params (int x,int y)[] anchors)
        {
            int[] shapes={53,58,45,29,61};
            for(int i=0;i<anchors.Length;i++)for(int trial=0;trial<shapes.Length;trial++)
            {
                int shape=shapes[(variation+i+trial)%shapes.Length];var at=anchors[i];bool fits=true;
                for(int dy=0;dy<3;dy++)for(int dx=0;dx<2;dx++)if((shape&(1<<(dy*2+dx)))!=0)
                    fits&=InBounds(at.x+dx,at.y+dy)&&GroundAt(at.x+dx,at.y+dy)=="Grass"
                        &&ObjectAt(at.x+dx,at.y+dy)==null&&!IsReserved(at.x+dx,at.y+dy);
                if(!fits)continue;
                for(int dy=0;dy<3;dy++)for(int dx=0;dx<2;dx++)if((shape&(1<<(dy*2+dx)))!=0)Put("Reeds",at.x+dx,at.y+dy);
                break;
            }
        }
        void Put(string bp,int x,int y,string role=null)
        {objects[x,y]=bp;roles[x,y]=role;}
        void Board(int x0,int y0,int x1,int y1)=>Lane(x0,y0,x1,y1,true);
        void Lane(int x0,int y0,int x1,int y1,bool board=false)
        {
            int count=Math.Max(Math.Abs(x1-x0),Math.Abs(y1-y0));
            for(int i=0;i<=count;i++)
            {
                int x=x0+(count==0?0:(x1-x0)*i/count),y=y0+(count==0?0:(y1-y0)*i/count);
                objects[x,y]=board?"Duckboard":null;roles[x,y]=null;approach[x,y]=true;
            }
        }
        public string GroundAt(int x,int y)=>InBounds(x,y)?ground[x,y]:null;
        public string ObjectAt(int x,int y)=>InBounds(x,y)?objects[x,y]:null;
        public string RoleAt(int x,int y)=>InBounds(x,y)?roles[x,y]:null;
        public bool IsWet(int x,int y)=>ObjectAt(x,y)=="MirePool";
        public bool IsApproach(int x,int y)=>InBounds(x,y)&&approach[x,y];
        public bool IsReserved(int x,int y)=>IsApproach(x,y)||RoleAt(x,y)!=null||IsWet(x,y)||IsInterior(x,y);
        public bool IsInterior(int x,int y)=>InBounds(x,y)&&interior[x,y];
        internal bool IsSoftFooting(int x, int y)
            => ZoneID == WorksZoneID && y == 13 && x >= 54 && x <= 59
                && GroundAt(x, y) == "Grass" && ObjectAt(x, y) == null && !IsReserved(x, y);
        static bool InBounds(int x,int y)=>x>=0&&y>=0&&x<Zone.Width&&y<Zone.Height;
        public string Signature()
        {
            var s=new StringBuilder(ZoneID+":");
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                s.Append(ground[x,y]).Append('/').Append(objects[x,y]??"_").Append(IsApproach(x,y)?'!':'.').Append('|');
            return s.ToString();
        }
    }
}
