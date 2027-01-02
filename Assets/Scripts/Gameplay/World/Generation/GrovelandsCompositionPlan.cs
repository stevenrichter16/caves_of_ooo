using System;
using System.Text;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Generation-only spatial intent. No entities, Unity objects or mutable
    /// world state: inspect, compare and render previews before realizing a chunk.</summary>
    public sealed partial class GrovelandsCompositionPlan
    {
        public readonly string ZoneID;
        public readonly int Seed, WorldX, WorldY, FocalX, FocalY, RadiusX, RadiusY;
        public readonly int WestY, EastY, NorthX, SouthX;
        public readonly Formation Formation;
        public readonly string Character;
        internal readonly GroveSite Site;
        internal GroveReach Reach => GroveSite.Reach(WorldX, WorldY);
        private readonly bool[,] approaches = new bool[Zone.Width,Zone.Height];
        private readonly bool[,] openings = new bool[Zone.Width,Zone.Height];
        // Grass shading reads only the approaches. Build the basin lazily
        // for plans that also need the original planting decisions.
        TendrilFenPlan fen;
        internal TendrilFenPlan Fen => Formation==Formation.TendrilFen
            ? fen ??= new TendrilFenPlan(this) : null;
        FruitingWallPlan wall;
        internal FruitingWallPlan Wall => Formation==Formation.FruitingWall
            ? wall ??= new FruitingWallPlan(this) : null;
        SpringGrovePlan spring;
        internal SpringGrovePlan Spring => Formation==Formation.Grove
            ? spring ??= new SpringGrovePlan(this) : null;
        CompostingFieldPlan field;
        internal CompostingFieldPlan Field => Formation==Formation.CompostingField
            ? field ??= new CompostingFieldPlan(this) : null;
        private readonly Bed[] beds;
        private readonly bool mirror;
        private readonly int copseShift;
        public int BedCount => beds.Length;
        public Bed GetBed(int index) => beds[index];
        public readonly struct Bed
        {
            public readonly int X,Y,Width,Height,Stage;
            public Bed(int x,int y,int width,int height,int stage)
            { X=x;Y=y;Width=width;Height=height;Stage=stage; }
            public bool Contains(int x,int y) => x>=X && x<X+Width && y>=Y && y<Y+Height;
        }

        public static GrovelandsCompositionPlan Create(string id,int seed,Formation formation=Formation.None)
            => Create(id, seed, formation, null);

        internal static GrovelandsCompositionPlan Create(string id, int seed, Formation formation, GrovelandsAtlas atlas)
        {
            var at=WorldMap.FromZoneID(id);
            if(!WorldMapAuthoring.InBounds(at.x,at.y)||at.z!=0)
                throw new ArgumentException("Composition requires an in-bounds surface chunk.",nameof(id));
            // Standalone design previews can supply just the seed. The game
            // uses the manager's map, including its actual occupied addresses.
            var site = IsWildernessZone(id)
                ? (atlas ?? new GrovelandsAtlas(WorldGenerator.Generate(seed))).At(at.x, at.y)
                : default;
            return new GrovelandsCompositionPlan(id,seed,at.x,at.y,formation,site);
        }

        internal static GrovelandsCompositionPlan ForFloor(Zone zone, int seed)
        {
            var at = WorldMap.FromZoneID(zone.ZoneID);
            return new GrovelandsCompositionPlan(zone.ZoneID,seed,at.x,at.y,Formation.None,
                IsWildernessZone(zone.ZoneID) ? GroveSite.Read(zone) : default);
        }
        /// <summary>Addresses that can host woodland, including pre-Earfold saves.
        /// The world's live POI table decides whether they actually do.</summary>
        private static readonly HashSet<string> Wilderness = BuildWildernessIndex();
        public static bool IsWildernessZone(string id) => id != null && Wilderness.Contains(id);
        private static HashSet<string> BuildWildernessIndex()
        {
            var result=new HashSet<string>(StringComparer.Ordinal);
            for(int x=0;x<20;x++)for(int y=0;y<20;y++)
                if(WorldMapAuthoring.BiomeAt(x,y)==BiomeType.Grovelands
                    && (!WorldMapAuthoring.PlaceAt(x,y).HasValue || GroveVillage.At(x,y))
                    && !SinkholeSites.IsMouth(x,y) && WorldMap.ToZoneID(x,y)!=OverworldZoneManager.WovenDollZoneID)
                    result.Add(WorldMap.ToZoneID(x,y));
            return result;
        }
        private GrovelandsCompositionPlan(string id,int seed,int wx,int wy,Formation formation,GroveSite site)
        {
            ZoneID=id;Seed=seed;WorldX=wx;WorldY=wy;Site=site;
            Formation=formation==Formation.None?FormationSelector.For(BiomeType.Grovelands,id):formation;
            if(Formation<Formation.Grove || Formation>Formation.CompostingField)
                throw new ArgumentException("Unsupported Grovelands formation.");
            var rng=new Random(unchecked(seed ^ FormationSelector.StableIndex(id,int.MaxValue)));
            FocalX=27+rng.Next(26); FocalY=9+rng.Next(7);
            RadiusX=10+rng.Next(4); RadiusY=4+rng.Next(2);
            mirror=rng.Next(2)==0; copseShift=rng.Next(7)-3;
            // The age of a monument belongs to the whole stand, including
            // the floor and understory. An elder cannot grow on a young fringe.
            int age=rng.Next(3);
            Character=age==2 ? "reclaiming thicket" :
                age==1 || Site.Layout==GroveLayout.Monument ? "mature sanctuary" : "young fringe";
            // Both sides hash the SAME world boundary; chunk-local RNG never
            // chooses portals. Three-cell mouths work with broad footprints.
            WestY=5+Hash(wx,wy,11)%15; EastY=5+Hash(wx+1,wy,11)%15;
            NorthX=12+Hash(wx,wy,23)%56; SouthX=12+Hash(wx,wy+1,23)%56;
            if (Site.Current) LayOutWood();
            else
            {
                // Previously grown ground and authored sites keep their wear.
                Ellipse(FocalX,FocalY,RadiusX+2,RadiusY+1);
                Ellipse(12+rng.Next(8),6+rng.Next(12),7,3);
                Ellipse(61+rng.Next(8),6+rng.Next(12),7,3);
                Route(0,WestY,FocalX,FocalY);
                Route(Zone.Width-1,EastY,FocalX,FocalY);
                Route(NorthX,0,FocalX,FocalY);
                Route(SouthX,Zone.Height-1,FocalX,FocalY);
            }
            beds=Formation==Formation.CompostingField
                ? CompostingFieldPlan.Beds(this) : Array.Empty<Bed>();
            foreach(var bed in beds)
                for(int x=bed.X-1;x<=bed.X+bed.Width;x++)
                    for(int y=bed.Y-1;y<=bed.Y+bed.Height;y++)
                        if(InBounds(x,y)) openings[x,y]=true;
            if (Site.Layout == GroveLayout.Monument) Elder = FindElder();
        }
        private void Ellipse(int cx,int cy,int rx,int ry)
        {
            for(int x=Math.Max(0,cx-rx);x<=Math.Min(Zone.Width-1,cx+rx);x++)
            for(int y=Math.Max(0,cy-ry);y<=Math.Min(Zone.Height-1,cy+ry);y++)
                if(Math.Pow((x-cx)/(double)rx,2)+Math.Pow((y-cy)/(double)ry,2)<=1) openings[x,y]=true;
        }
        private void Route(int ax,int ay,int bx,int by,byte[] spine=null)
        {
            int steps=Math.Max(Math.Abs(bx-ax),Math.Abs(by-ay));
            for(int i=0;i<=steps;i++)
            {
                double t=steps==0?0:i/(double)steps;
                int x=(int)Math.Round(ax+(bx-ax)*t), y=(int)Math.Round(ay+(by-ay)*t);
                if (spine != null) spine[x] = (byte)y;
                for(int dx=-1;dx<=1;dx++) for(int dy=-1;dy<=1;dy++)
                    if(InBounds(x+dx,y+dy)) approaches[x+dx,y+dy]=true;
            }
        }
        // The grove's one-cell seep is the destination, not dry approach ground.
        public bool IsApproach(int x,int y) => InBounds(x,y) && approaches[x,y]
            && !(Formation==Formation.Grove && x==FocalX && y==FocalY);
        public bool IsOpening(int x,int y) => InBounds(x,y) && openings[x,y];
        public bool IsReserved(int x,int y)
        {
            if(!InBounds(x,y))return false;
            if(Field!=null)return Field.Margin(x,y)==null &&
                (IsApproach(x,y) || IsOpening(x,y) || Field.Reserve(x,y));
            if(Spring!=null)return !Spring.TreeAt(x,y) &&
                (IsApproach(x,y) || IsOpening(x,y) || Spring.ReserveTerrain(x,y));
            if(Wall!=null)return Wall.Reserved(x,y) || (IsOpening(x,y) && Wall.Distance(x,y)>2);
            if(Fen==null)return IsApproach(x,y)||IsOpening(x,y);
            // The three banks replace the generic side clearings. Keep a
            // quiet patch at the heart and the shared cross-zone approaches.
            return IsApproach(x,y) || Fen.Reserved(x,y)
                || Math.Abs(x-FocalX)<7 && Math.Abs(y-FocalY)<3;
        }
        // The original terrain, before formations clear it or a player harvests
        // it. Keep this decision independent of entity order and of the turn RNG.
        internal string PlantingAt(int x, int y)
        {
            string plant = Understory(x,y);
            if (!Site.Current || plant!="Tree" || Elder==(x,y)) return plant;
            // A foreground crown projected north from the next tile can
            // disguise the boots of a traveler. Keep a low shoulder along
            // the road, and stagger neighboring crowns within a stand.
            if (IsApproach(x,y-1) || IsApproach(x,y-2) ||
                y==FocalY+3 && Math.Abs(x-FocalX)<=3) return "Bush";
            int priority = Roll(x,y,418);
            for (int dx=-1;dx<=1;dx++)
            for (int dy=-1;dy<=1;dy++)
            {
                if (dx==0 && dy==0 || dx*dy!=0 && priority>=35) continue;
                if (priority<Roll(x+dx,y+dy,418) && Understory(x+dx,y+dy)=="Tree") return "Bush";
            }
            return plant;
        }

        private string Understory(int x, int y)
        {
            if (x<2 || y<2 || x>=Zone.Width-2 || y>=Zone.Height-2 || IsReserved(x,y)) return null;
            if (Elder is { } root)
            {
                if (x==root.x && y==root.y) return "Tree";
                if (y<=root.y && Math.Abs(root.x-x)<=ElderClearance)
                    return Roll(x,y,396)<12 ? "Bush" : null;
                if (y>root.y && y<=root.y+3 && Math.Abs(root.x-x)<=3) return null;
            }
            if (Field?.Margin(x,y) is string planting) return planting;
            if (Spring!=null && Spring.TreeAt(x,y)) return "Tree";
            if (Fen!=null && Fen.Distance(x,y)<=5)
            {
                int stand=Roll(x/4,(y+x/4)/3,102);
                int roll=Roll(x,y,103);
                if (stand<48 && roll<26) return "Tree";
                return stand<55 && roll<51 ? "Bush" : null;
            }
            if (Wall!=null && Wall.Distance(x,y)<=4)
            {
                // Keep a clear first ring around the ends of the returning wall.
                int patch=Roll(x/4,y/3,181);
                int fill=Roll(x,y,182);
                if (patch<34 && fill<19) return "Tree";
                return patch<41 && fill<40 ? "Bush" : null;
            }
            if (Spring!=null && Spring.Fringe(x,y))
            {
                int roll=Roll(x,y,207);
                if (roll<13) return "Tree";
                return roll<44 ? "Bush" : null;
            }
            double growth=Canopy(x,y) + (Character=="young fringe" ? -.04 : Character=="reclaiming thicket" ? .04 : 0);
            if (Site.Current ? vines[y*Zone.Width+x] : growth>.77 && Roll(x,y,31)<60) return "VineWall";
            if (growth>.60 && Roll(x,y,37)<(Wall!=null || Spring!=null || Field!=null ? 14 : 18)) return "Tree";
            return growth>.49 && Roll(x,y,41)<10+Moisture(x,y)*10 ? "Bush" : null;
        }

        public double WaterDistance(int x,int y)
        {
            if(Fen!=null && InBounds(x,y))
            {
                // Cell centers on either side of the wet boundary, using
                // the same 1.2 cutoff as the original watercourse.
                int steps=Fen.Distance(x,y);
                return steps==0 ? 0 : steps+.5;
            }
            double t=x/(double)(Zone.Width-1);
            double mid=9+Hash(WorldX,WorldY,53)%6;
            double a=mid+Math.Sin(t*Math.PI*2+Seed*.017)*4;
            double b=mid+Math.Sin(t*Math.PI*3+Seed*.013+1.7)*5;
            return Math.Min(Math.Abs(y-a),Math.Abs(y-b));
        }
        /// <summary>Smooth world-space influences. Adjacent chunk edges sample
        /// consecutive positions, rather than restarting the noise in every chunk.</summary>
        public double Growth(int x,int y)
        {
            double gx=WorldX*Zone.Width+x, gy=WorldY*Zone.Height+y;
            return .5+.24*Math.Sin(gx*.105+gy*.13+Seed*.007)
                +.19*Math.Cos(gx*.057-gy*.27+Seed*.011);
        }
        /// <summary>Local canopy groups frame the feature spaces. Their centers
        /// mirror with the bed arrangement; the regional field remains continuous.</summary>
        public double Canopy(int x,int y)
        {
            if (groves!=null)
                return (uint)x<=Zone.Width && (uint)y<=Zone.Height
                    ? groves[y*(Zone.Width+1)+x] : Growth(x,y);
            double px=mirror?Zone.Width-1-x:x;
            double a=Math.Pow((px-14-copseShift)/12,2)+Math.Pow((y-20)/5.0,2);
            double b=Math.Pow((px-66+copseShift)/12,2)+Math.Pow((y-5)/5.0,2);
            double c=Math.Pow((px-38-copseShift)/10,2)+Math.Pow((y-3)/4.0,2);
            double local=.99-.22*Math.Min(a,Math.Min(b,c));
            return Math.Max(Growth(x,y),local);
        }
        public double Moisture(int x,int y)
        {
            double gx=WorldX*Zone.Width+x,gy=WorldY*Zone.Height+y;
            return .5+.3*Math.Sin(gx*.025+gy*.048+Seed*.003);
        }
        public int Roll(int x,int y,int salt) => Hash(WorldX*Zone.Width+x,WorldY*Zone.Height+y,salt)%100;
        private int Hash(int x,int y,int salt)
        {
            unchecked { uint h=(uint)Seed ^ 2166136261u;h=(h^(uint)x)*16777619u;
                h=(h^(uint)y)*16777619u;h=(h^(uint)salt)*16777619u;
                h^=h>>16;h*=2246822519u;h^=h>>13;return (int)(h&0x7fffffffu); }
        }
        private static bool InBounds(int x,int y) => x>=0&&y>=0&&x<Zone.Width&&y<Zone.Height;
        public string Signature()
        {
            var s=new StringBuilder();s.Append(Formation).Append(':').Append(Character).Append(':');
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                s.Append(IsApproach(x,y)?'p':IsReserved(x,y)?'.':Growth(x,y)>.65?'T':'_');
            return s.ToString();
        }
    }
}
