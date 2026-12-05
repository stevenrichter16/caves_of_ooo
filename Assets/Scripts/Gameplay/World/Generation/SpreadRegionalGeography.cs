using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    [Flags]
    public enum SpreadTerrainFeature : byte
    {
        None = 0, River = 1, Wetland = 2, Woodland = 4, Fields = 8, Road = 16, Crossing = 32
    }

    /// <summary>The surface watershed above and below Sill and the trade road to Gantry.
    /// Constructed from world data only. A local zone may realize this plan in any order.</summary>
    public sealed class SpreadRegionalGeography
    {
        public const int West = 7, East = 10, North = 8, South = 11;
        private readonly Dictionary<(int x, int y), SpreadRegionCell> cells = new Dictionary<(int, int), SpreadRegionCell>();
        private readonly Dictionary<string, SpreadRegionCell> fordCells = new Dictionary<string, SpreadRegionCell>();
        private readonly int seed;
        private static readonly (int x, int y)[] Steps = { (0,-1), (1,0), (0,1), (-1,0) };
        private static readonly (int x, int y) Sill = (10,10), Gantry = (7,8);

        public SpreadRegionCell At(int worldX, int worldY) =>
            cells.TryGetValue((worldX, worldY), out var cell) ? cell : null;

        // This is a view of the current floor. Old saves, including cached chunks,
        // keep their original RoadStone objects and their original generation edition.
        public static Entity ObservedFordStone(Cell cell)
        {
            if (cell?.IsVisible != true || !cell.Explored) return null;
            var zone = cell.ParentZone;
            var manager = WorldLocationContext.For(zone);
            var geography = manager?.WorldMap?.SpreadGeography;
            if (geography == null || zone.ZoneID == null || !geography.fordCells.TryGetValue(zone.ZoneID, out var region)
                || !region.IsFordTile(cell.X, cell.Y) || zone.GetCell(cell.X, cell.Y) != cell
                || !manager.CachedZones.TryGetValue(zone.ZoneID, out var cached) || cached != zone) return null;
            foreach (var floor in cell.Objects)
                if (floor.BlueprintName == "RoadStone" && !floor.HasTag("Solid") && floor.GetPart<PhysicsPart>()?.Solid == false
                    && WorldResourceActions.DisclosedGroundOccupant(floor, zone, cell))
                    return floor;
            return null;
        }

        internal static bool IsObservedFordStone(Entity floor) => floor?.BlueprintName == "RoadStone"
            && ObservedFordStone(floor.SpatialZone?.GetEntityCell(floor)) == floor;

        public SpreadRegionalGeography(WorldMap map, int generationVersion = 1)
        {
            seed = map.Seed;
            for (int y = North; y <= South; y++)
            for (int x = West; x <= East; x++)
            {
                var poi = map.GetPOI(x,y);
                if (map.GetBiome(x,y) != BiomeType.Spread) continue;
                if (poi != null && !((x,y) == Sill && poi.Name == "Sill" && poi.Type == POIType.Village)
                    && !((x,y) == Gantry && poi.Name == "Gantry" && poi.Type == POIType.Village)) continue;
                cells.Add((x,y), new SpreadRegionCell(x,y,seed));
            }
            if (!cells.ContainsKey(Sill) || !cells.ContainsKey(Gantry)) { cells.Clear(); return; }

            // Springs and outlet pool are inside the chart. The river never ends at an
            // unplanned neighbor. Local protected town frontages confine Sill's reach to
            // its southern meadow. Gantry keeps all four authored public approaches.
            var source = (x: 9, y: 10);
            int best = -1;
            foreach (var p in cells.Keys)
            {
                if (p.x >= 9 || p == Gantry) continue;
                int rank = Hash(seed,p.x,p.y,13);
                if (rank > best) { best = rank; source = p; }
            }
            var river = FindPath(source, (9,10), 71, true);
            if (river.Count == 0) river.Add((9,10));
            river.Add(Sill);
            river.Add((10,11));
            DrawRoute(river, true);

            var road = FindPath(Sill, Gantry, 93, false);
            DrawRoute(road,false);
            var exchange=GantryCompositionPlan.Create(GantryCompositionPlan.ZoneID,seed);
            foreach (var step in Steps)
            {
                var neighbor=(x:Gantry.x+step.x,y:Gantry.y+step.y);
                if (!cells.TryGetValue(neighbor,out var approach)) continue;
                DrawArm(approach,neighbor,Gantry,approach.Hub(false),false);
                approach.MeetTownEdge(exchange.GroundAt,step.x,step.y);
            }
            foreach (var cell in cells.Values) cell.Finish(cell.Gantry ? exchange.GroundAt : (Func<int,int,string>)null);
            if (generationVersion >= 2) AddCinderholdApproaches(map, exchange);
            foreach (var entry in cells)
                if ((entry.Value.MapFeatures & SpreadTerrainFeature.Crossing) != 0)
                    fordCells.Add(WorldMap.ToZoneID(entry.Key.x, entry.Key.y), entry.Value);
        }

        private void AddCinderholdApproaches(WorldMap map, GantryCompositionPlan exchange)
        {
            var pruningPost = (x:6, y:6);
            if (!AreaCompositionScope.IsGantrySite(map.GetPOI(Gantry.x, Gantry.y))
                || !AreaCompositionScope.IsCinderholdSite(map.GetPOI(pruningPost.x, pruningPost.y))
                || map.GetBiome(pruningPost.x, pruningPost.y) != BiomeType.Grovelands) return;

            var westGate = (x:6, y:8);
            var westernFields = (x:6, y:7);
            var northGate = (x:7, y:7);
            var northernFields = (x:7, y:6);
            var approaches = new[] { westGate, westernFields, northGate, northernFields };
            foreach (var at in approaches)
                if (map.GetBiome(at.x, at.y) == BiomeType.Spread && map.GetPOI(at.x, at.y) == null)
                    cells.Add(at, new SpreadRegionCell(at.x, at.y, seed, foothills:true));

            // Each end of both trade roads uses its existing town frontage. Finish the
            // older chart first: none of the new roads or water can rewrite a v1 tile.
            var cinderhold = CinderholdCompositionPlan.Create(CinderholdCompositionPlan.ZoneID, seed);
            var town = new SpreadRegionCell(pruningPost.x, pruningPost.y, seed);
            cells.Add(pruningPost, town);
            DrawTownEntrance(westGate, Gantry, exchange.GroundAt, 12);
            DrawTownEntrance(northGate, Gantry, exchange.GroundAt, 40);
            DrawTownEntrance(westernFields, pruningPost, cinderhold.GroundAt, 40);
            DrawTownEntrance(northernFields, pruningPost, cinderhold.GroundAt, 14);
            Connect(westGate, westernFields, false);
            Connect(northGate, northernFields, false);
            if (Hash(seed,6,7,827)%2 == 0) Connect(westernFields, northGate, false);

            // A local watercourse runs from its headwater to a pool, both within this
            // watershed. One approach stays on dry trade ground in either arrangement.
            bool westernWater = Hash(seed,6,7,839)%2 == 0;
            if (westernWater && cells.ContainsKey(westGate) && cells.ContainsKey(westernFields)
                || !cells.ContainsKey(northGate) || !cells.ContainsKey(northernFields))
                Connect(westGate, westernFields, true);
            else
                Connect(northGate, northernFields, true);
            foreach (var at in approaches)
                if (cells.TryGetValue(at, out var land)) land.Finish(null);
            town.Finish(cinderhold.GroundAt);
        }

        private void Connect((int x,int y) a, (int x,int y) b, bool river)
        {
            if (!cells.TryGetValue(a, out var first) || !cells.TryGetValue(b, out var second)) return;
            DrawArm(first,a,b,first.Hub(river),river);
            DrawArm(second,b,a,second.Hub(river),river);
        }

        private void DrawTownEntrance((int x,int y) outside, (int x,int y) town,
            Func<int,int,string> ground, int port)
        {
            if (!cells.TryGetValue(outside, out var land)) return;
            DrawArm(land,outside,town,land.Hub(false),false,port);
            land.MeetTownEdge(ground,outside.x-town.x,outside.y-town.y);
        }

        // A small connected region only. Stable tie-breaking uses cardinal insertion
        // order. No dependency on dictionary hash order, visit order or the gameplay RNG.
        private List<(int x,int y)> FindPath((int x,int y) start, (int x,int y) goal, int salt, bool river)
        {
            var open = new List<(int x,int y)> { start };
            var cost = new Dictionary<(int,int),int> { [start] = 0 };
            var parent = new Dictionary<(int,int),(int,int)>();
            while (open.Count > 0)
            {
                int i = 0;
                for (int k=1; k<open.Count; k++) if (cost[open[k]] < cost[open[i]]) i=k;
                var current = open[i]; open.RemoveAt(i);
                if (current == goal)
                {
                    var result = new List<(int,int)> { current };
                    while (current != start) { current = parent[current]; result.Add(current); }
                    result.Reverse(); return result;
                }
                foreach (var step in Steps)
                {
                    var next = (x:current.x+step.x,y:current.y+step.y);
                    if (!cells.ContainsKey(next) || river && (next == Sill || next == Gantry || next == (10,11))) continue;
                    int price = cost[current] + 3 + Hash(seed,next.x,next.y,salt)%20;
                    if (cost.TryGetValue(next,out int known) && known <= price) continue;
                    cost[next]=price; parent[next]=current;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return new List<(int,int)>();
        }

        private void DrawRoute(List<(int x,int y)> path, bool river)
        {
            for (int i=0; i<path.Count; i++)
            {
                var here=path[i];
                if (!cells.TryGetValue(here,out var cell)) continue;
                var center=cell.Hub(river);
                if (i>0) DrawArm(cell,here,path[i-1],center,river);
                if (i+1<path.Count) DrawArm(cell,here,path[i+1],center,river);
            }
        }

        private void DrawArm(SpreadRegionCell cell, (int x,int y) here, (int x,int y) other,
            (int x,int y) center, bool river, int? townPort = null)
        {
            if (!cells.ContainsKey(other)) return;
            bool horizontal = here.y == other.y;
            int sharedX=Math.Max(here.x,other.x), sharedY=Math.Max(here.y,other.y);
            int value=Hash(seed,sharedX,sharedY,river?151:239);
            int port=horizontal?5+value%15:12+value%55;
            if (here==Gantry || other==Gantry) port=horizontal?12:40;
            if (here==Sill || other==Sill)
                port=river?(horizontal?20+value%2:60+value%12):(horizontal?12:22+value%5);
            if (townPort.HasValue) port=townPort.Value;
            var edge=horizontal?(x:other.x<here.x?0:79,y:port):(x:port,y:other.y<here.y?0:24);
            cell.DrawArm(edge,center,river,horizontal);
        }

        internal static int Hash(int seed,int x,int y,int salt)
        {
            unchecked
            {
                uint h=(uint)seed^2166136261u;
                h=(h^(uint)x)*16777619u; h=(h^(uint)y)*16777619u; h=(h^(uint)salt)*16777619u;
                h^=h>>16; h*=2246822519u; h^=h>>13;
                return (int)(h&0x7fffffffu);
            }
        }
    }

    /// <summary>Terrain intent at ground scale. Trees and crop rows denote real objects;
    /// wet ground is a permanent water coating. Fords carry an open strip of road stone.</summary>
    public sealed class SpreadRegionCell
    {
        private readonly SpreadTerrainFeature[] tiles = new SpreadTerrainFeature[Zone.Width*Zone.Height];
        private readonly int wx,wy,seed;
        private bool Sill => wx==10 && wy==10;
        internal bool Gantry => wx==7 && wy==8;
        // Features describes the generated materials, including every dry stone tile
        // that overlaps the channel. The chart only calls a bank-to-bank route a ford.
        public SpreadTerrainFeature Features { get; private set; }
        public SpreadTerrainFeature MapFeatures { get; private set; }
        private System.Collections.BitArray fordTiles;
        public bool IsFordTile(int x, int y) => fordTiles != null && x >= 0 && x < Zone.Width
            && y >= 0 && y < Zone.Height && fordTiles[y * Zone.Width + x];
        private static readonly (int dx,int dy)[] Neighbors = { (0,-1), (1,0), (0,1), (-1,0) };
        internal bool Foothills { get; }
        internal SpreadRegionCell(int x,int y,int worldSeed,bool foothills=false)
        {
            wx=x; wy=y; seed=worldSeed; Foothills=foothills;
        }
        public SpreadTerrainFeature TileAt(int x,int y) => x<0||y<0||x>=Zone.Width||y>=Zone.Height
            ? SpreadTerrainFeature.None : tiles[y*Zone.Width+x];
        private int Roll(int x,int y,int salt) => SpreadRegionalGeography.Hash(seed,x,y,salt);

        internal (int x,int y) Hub(bool river)
        {
            if (Sill) return river?(63+Roll(wx,wy,29)%6,21):(30,12);
            if (Gantry) return (40,12);
            return (23+Roll(wx,wy,river?33:37)%32,8+Roll(wx,wy,river?41:43)%9);
        }

        internal void DrawArm((int x,int y) edge,(int x,int y) center,bool river,bool horizontal)
        {
            var feature=river?SpreadTerrainFeature.River:SpreadTerrainFeature.Road;
            if (Gantry) return; // derive the road from the town's exact plan below
            int steps=Math.Max(Math.Abs(center.x-edge.x),Math.Abs(center.y-edge.y))*2;
            for(int i=0;i<=steps;i++)
            {
                double t=i/(double)steps;
                // A perpendicular curve eases to zero at each end, so adjacent ports agree.
                double bend = Sill ? 0 : Math.Sin(Math.PI*t)*((Roll(wx,wy,river?61:67)%7)-3);
                double a=edge.x+(center.x-edge.x)*t;
                double b=edge.y+(center.y-edge.y)*t;
                int cx=(int)Math.Round(a+(horizontal?0:bend)),cy=(int)Math.Round(b+(horizontal?bend:0));
                for(int sy=-1;sy<=1;sy++)
                for(int sx=-1;sx<=1;sx++)
                {
                    int x=cx+sx,y=cy+sy;
                    if(x<0||x>=80||y<0||y>=25)continue;
                    // Only the three cells centered on the agreed edge portal may touch
                    // a neighboring chunk. In particular a nearly parallel path cannot
                    // scrape a second border while curving near a corner.
                    bool border=x==0||x==79||y==0||y==24;
                    if(border && !(horizontal?x==edge.x && Math.Abs(y-edge.y)<=1:y==edge.y && Math.Abs(x-edge.x)<=1))continue;
                    tiles[y*80+x]|=feature;
                }
            }
        }

        public static SpreadTerrainFeature Classify(bool hasChannel,int wetTiles,int trees,int crops,int roadTiles,int crossings)
        {
            var result=SpreadTerrainFeature.None;
            if(hasChannel)result|=SpreadTerrainFeature.River;
            if(wetTiles>=160)result|=SpreadTerrainFeature.Wetland;
            if(trees>=32)result|=SpreadTerrainFeature.Woodland;
            if(crops>=40)result|=SpreadTerrainFeature.Fields;
            if(roadTiles>0)result|=SpreadTerrainFeature.Road;
            if(crossings>0)result|=SpreadTerrainFeature.Crossing;
            return result;
        }

        internal string SillFlowTag(int x,int y)
        {
            // Sill's western reach flows east and its outlet turns south.
            // Only animate an axis when there is an actual downstream water cell.
            // The bend and the dry passage retain their ordinary substrate.
            if (!Sill) return null;
            var center=Hub(true);
            bool OpenWater(int xx,int yy) => (TileAt(xx,yy)&(SpreadTerrainFeature.River|SpreadTerrainFeature.Crossing))==SpreadTerrainFeature.River;
            if(x<center.x-2 && OpenWater(x+1,y)) return "FlowsEast";
            if(y>center.y && OpenWater(x,y+1)) return "FlowsSouth";
            return null;
        }

        internal bool IntersectsTownRoute(int x,int y,int width,int height)
        {
            for(int yy=y-1; yy<=y+height; yy++)
            for(int xx=x-1; xx<=x+width; xx++)
                if ((TileAt(xx,yy)&(SpreadTerrainFeature.Road|SpreadTerrainFeature.River))!=0) return true;
            return false;
        }

        internal void MeetTownEdge(Func<int,int,string> ground,int dx,int dy)
        {
            // Authored town gates have different widths. Match the actual pavement tile by tile.
            for(int i=0;i<(dx!=0?Zone.Height:Zone.Width);i++)
            {
                int oursX=dx!=0?(dx>0?0:79):i, oursY=dy!=0?(dy>0?0:24):i;
                int townX=dx!=0?79-oursX:i, townY=dy!=0?24-oursY:i;
                int index=oursY*Zone.Width+oursX;
                if(ground(townX,townY)=="RoadStone")tiles[index]|=SpreadTerrainFeature.Road;
                else tiles[index]&=~SpreadTerrainFeature.Road;
            }
        }

        internal void Finish(Func<int,int,string> townGround)
        {
            int wet=0,trees=0,crops=0,roads=0,fords=0;
            bool river=false;
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                int index=y*Zone.Width+x;
                var flags=tiles[index];
                if (Sill && x>=30 && x<=37 && y>=12 && y<=13) flags|=SpreadTerrainFeature.Road;
                if(townGround!=null && townGround(x,y)=="RoadStone")flags|=SpreadTerrainFeature.Road;
                if((flags&SpreadTerrainFeature.River)!=0)
                {
                    river=true;
                    if((flags&SpreadTerrainFeature.Road)!=0) { flags|=SpreadTerrainFeature.Crossing; fords++; }
                }
                if((flags&SpreadTerrainFeature.Road)!=0)roads++;
                if(!Sill && townGround==null && flags==SpreadTerrainFeature.None && x>1&&x<78&&y>1&&y<23)
                {
                    // Interpolating shared regional lattice values makes broad woods,
                    // drainage hollows and arable belts cross chunk boundaries.
                    int gx=wx*80+x, gy=wy*25+y;
                    double moisture=Noise(gx,gy,83);
                    double cover=Noise(gx,gy,97);
                    if(moisture>.62) { flags|=SpreadTerrainFeature.Wetland; wet++; }
                    else if(cover>.55 && x%3==Roll(wx,wy,9)%3 && y%2==Roll(wx,wy,11)%2 && Roll(gx,gy,101)%100<68)
                    {flags|=SpreadTerrainFeature.Woodland;trees++;}
                    else if(cover<.47 && moisture<.55 && x%4<2 && (x/13+y/7)%4!=0 && y%7!=0)
                    {flags|=SpreadTerrainFeature.Fields;crops++;}
                }
                tiles[index]=flags;
            }
            if (Foothills)
            {
                // Ambient bogs and the two authored grain rows can add a few real
                // tiles later. When a belt is already close, finish the patch on
                // the ground so the chart can advertise it from regional data alone.
                wet = CompleteBorderlinePatch(SpreadTerrainFeature.Wetland, wet, 160, 12);
                crops = CompleteBorderlinePatch(SpreadTerrainFeature.Fields, crops, 40, 4);
            }
            Features=Classify(river,wet,trees,crops,roads,fords);
            MapFeatures = Features;
            if (fords > 0) MarkBankToBankFords();
            if (fordTiles == null)
                MapFeatures &= ~SpreadTerrainFeature.Crossing;
        }

        private void MarkBankToBankFords()
        {
            const SpreadTerrainFeature water = SpreadTerrainFeature.River;
            const SpreadTerrainFeature road = SpreadTerrainFeature.Road;
            const SpreadTerrainFeature overlap = water | road;
            var patches = new int[tiles.Length];
            var queue = new int[tiles.Length];

            // Label cardinally connected patches of one material. A tiny cap at a
            // road or river tip cannot represent the continuation on the other side.
            // Six tiles are two rows at the generator's three-tile channel width.
            int Flood(int start, SpreadTerrainFeature material)
            {
                int count = 1;
                int id = start + 1;
                queue[0] = start;
                patches[start] = id;
                for (int read = 0; read < count; read++)
                {
                    int current = queue[read];
                    foreach (var step in Neighbors)
                    {
                        int x = current % Zone.Width + step.dx, y = current / Zone.Width + step.dy;
                        if (x < 0 || x >= Zone.Width || y < 0 || y >= Zone.Height) continue;
                        int next = y * Zone.Width + x;
                        if (patches[next] != 0 || (tiles[next] & overlap) != material) continue;
                        patches[next] = id;
                        queue[count++] = next;
                    }
                }
                return count;
            }

            for (int i = 0; i < tiles.Length; i++)
            {
                var material = tiles[i] & overlap;
                if (patches[i] != 0 || (material != water && material != road)) continue;
                int size = Flood(i, material);
                if (size < 6)
                    for (int j = 0; j < size; j++) patches[queue[j]] = -1;
            }

            for (int i = 0; i < tiles.Length; i++)
            {
                if (patches[i] != 0 || (tiles[i] & overlap) != overlap) continue;
                int size = Flood(i, overlap);
                int firstRoad = 0, firstWater = 0;
                bool twoBanks = false, twoReaches = false;
                for (int j = 0; j < size && !(twoBanks && twoReaches); j++)
                {
                    int current = queue[j];
                    foreach (var step in Neighbors)
                    {
                        int x = current % Zone.Width + step.dx, y = current / Zone.Width + step.dy;
                        if (x < 0 || x >= Zone.Width || y < 0 || y >= Zone.Height) continue;
                        int next = y * Zone.Width + x;
                        int patch = patches[next];
                        if (patch <= 0) continue;
                        switch (tiles[next] & overlap)
                        {
                            case road:
                                if (firstRoad == 0) firstRoad = patch;
                                else if (firstRoad != patch) twoBanks = true;
                                break;
                            case water:
                                if (firstWater == 0) firstWater = patch;
                                else if (firstWater != patch) twoReaches = true;
                                break;
                        }
                    }
                }
                if (twoBanks && twoReaches)
                {
                    fordTiles ??= new System.Collections.BitArray(tiles.Length);
                    for (int j = 0; j < size; j++) fordTiles[queue[j]] = true;
                }
            }
        }

        private int CompleteBorderlinePatch(SpreadTerrainFeature feature,int count,int threshold,int margin)
        {
            if (count < threshold-margin || count >= threshold) return count;
            for (int y=2; y<Zone.Height-2 && count<threshold; y++)
            for (int x=2; x<Zone.Width-2 && count<threshold; x++)
            {
                int index=y*Zone.Width+x;
                if (tiles[index]!=SpreadTerrainFeature.None) continue;
                if ((tiles[index-1]&feature)==0 && (tiles[index+1]&feature)==0
                    && (tiles[index-Zone.Width]&feature)==0 && (tiles[index+Zone.Width]&feature)==0) continue;
                tiles[index]=feature;
                count++;
            }
            return count;
        }

        private double Noise(int gx,int gy,int salt)
        {
            const int width=61,height=21;
            int x=gx/width,y=gy/height;
            double u=(gx%width)/(double)width,v=(gy%height)/(double)height;
            u=u*u*(3-2*u);v=v*v*(3-2*v);
            double a=Roll(x,y,salt)%1000, b=Roll(x+1,y,salt)%1000;
            double c=Roll(x,y+1,salt)%1000,d=Roll(x+1,y+1,salt)%1000;
            return ((a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v)/999.0;
        }
    }
}
