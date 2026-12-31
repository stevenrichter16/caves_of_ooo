using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Paint only after the flat catalog has selected the real, visible material.
    // Only the disclosed ground material can be recalled on the map.
    internal sealed partial class PeatWorksRelief : IDisposable
    {
        private readonly Texture2D fen = Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.GroundResourcePath);
        private readonly Texture2D travel = Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.ResourcePath);
        private readonly Texture2D floor = Resources.Load<Texture2D>(FlatPixelCellarFloorCatalog.ResourcePath);
        private readonly PeatWorksPalette atlas = new PeatWorksPalette();
        internal Texture2D BladeHeights => atlas.BladeHeights;
        internal bool TryFooting(Tile tile, out DustSurface surface) => atlas.TryFooting(tile, out surface);

        // A cell can contribute slices to nine neighbors. Cache only the visual
        // response for this pass, never an entity or a remembered light.
        private enum Source : byte { Unknown, None, Tree, Crown, Elder, Reeds, LitReeds, Lamp, Wall, Post, Notice, Fire, Mooring }
        private readonly (Source kind, float strength)[] sources = new (Source, float)[Zone.Width * Zone.Height];

        internal const int DuskSteps = 20;
        // Center each gradual transition on the clock boundary. Stepping the
        // world clock drives both directions, including the midnight wrap.
        internal static int LightStep(int tick)
        {
            int t = WorldClock.TickOfDay(tick);
            int fromNight = Math.Abs(t - 3 * WorldClock.BandLengthTicks);
            int distance = Math.Min(fromNight, WorldClock.DayLengthTicks - fromNight);
            const int fade = WorldClock.BandLengthTicks * 2 / 3;
            int intoTransition = WorldClock.BandLengthTicks + fade / 2 - distance;
            return Mathf.Clamp((intoTransition * DuskSteps + fade / 2) / fade, 0, DuskSteps);
        }

        internal int Step { get; private set; } = -1;
        private bool Evening => Step > 0;

        // A one-shot splash belongs to the witnessed landing. A loaded
        // empty stand uses the static last frame, even at the same tick.
        private WeakReference<Entity> splashed, otherSplash;
        private int splashTick=-1;

        internal PeatWorksRelief()
        {
            BeginPass(true);
            ReedNurseryPart.Emerged+=Splash;
        }

        private int reedDrift=-1;

        // On load or sight recovery there may be no previously painted stand.
        // The walker is disclosed by PaintStand. Recheck the living plant,
        // including its native appearance, independently of that walker.
        internal static Entity ReedUnderfoot(Zone zone, Cell cell)
        {
            Entity reed=null;
            foreach (var owner in cell.Objects)
            {
                if (owner.BlueprintName!="Reeds" || !FlatPixelFallbackCatalog.CurrentOwner(zone,cell,owner,out _)) continue;
                if (reed!=null || !Native(zone,cell.X,cell.Y,owner) || WovenWall(zone,cell.X,cell.Y,owner)!=null) return null;
                reed=owner;
            }
            return reed;
        }

        internal Tile ReedTile(Zone zone, Entity plant, int x, int y)
        {
            int nursery=-1;
            if(plant.GetPart<ReedNurseryPart>() is { } bed)
            {
                bool first=splashed!=null && splashed.TryGetTarget(out var one) && plant==one;
                bool second=otherSplash!=null && otherSplash.TryGetTarget(out var two) && plant==two;
                bool splash=splashTick==WorldClock.CurrentTick && (first || second);
                nursery=PeatWorksPalette.NurseryFrame(bed.Stage(zone,WorldClock.CurrentTick),splash);
                if(first)splashed=null;
                if(second)otherSplash=null;
            }
            if (nursery>=0) return At(nursery);
            int form=plant.GetIntProperty(SoddenCompositionPlan.ReedFormKey);
            int pattern=form is 1 or 2 && reedDrift>=0
                ? ReedPattern(reedDrift,x,y) : Pattern(x,y);
            return At(PeatWorksPalette.ReedFrame(form,pattern));
        }

        // Offset successive sweeps of wind. One silhouette spans five
        // units. Even after varying a tip by two, neighbours (including
        // diagonals) are separated by at least five. No reads across fog.
        internal static int ReedPattern(int drift,int x,int y)
        {
            int tip=Pattern(x+drift,y)%3;
            return ((x*7+y*19+drift+tip)/5+drift)%10;
        }

        private void Splash(Entity reeds)
        {
            otherSplash=splashTick==WorldClock.CurrentTick ? splashed : null;
            splashed=new WeakReference<Entity>(reeds);
            splashTick=WorldClock.CurrentTick;
        }

        internal void BeginPass(bool full)
        {
            Array.Clear(sources, 0, sources.Length);
            markedTree = default;
            if (!full) return;
            bellTree = null;
            mendleaf.Clear();
            int step = LightStep(WorldClock.CurrentTick);
            if (step == Step && !atlas.Selective) return;
            Step = step;
            atlas.SetLight(step);
        }

        // Both endpoints have separate pages. Cross either endpoint, or
        // change the graph or the day band, through the normal full pass.
        internal bool MovingTwilight(int next) =>
            Step is >0 and <DuskSteps && next is >0 and <DuskSteps && next!=Step;

        internal void ShiftFenLight(int next)
        {
            atlas.ShiftFenLight(next);
            Step=next;
        }

        internal void EndPass() => atlas.FlushLight();
        internal PeatWorksFog Fog { get; private set; }
        private SoddenDistrictPlan wornLanes;
        private bool grove;
        internal bool PaintingGrove => grove;
        private readonly byte[] leafSlices=new byte[Zone.Width*Zone.Height];
        // At most one per grove. Cache only after resolving the live visible
        // owner, alongside sources, so a cut or hidden tree leaves no crown.
        private (int x, int y, GroveLandmark form) markedTree;
        private GroveLandmark MarkAt(int x, int y) =>
            markedTree.x == x && markedTree.y == y ? markedTree.form : GroveLandmark.None;

        private int GroveBranch(Zone zone, int x, int y, int root)
        {
            var mark = MarkAt(root, y);
            if (root != x)
                return mark == GroveLandmark.None ? PeatWorksPalette.GroveFrame(root, y) + 1 + x - root
                    : PeatWorksPalette.LandmarkCrown(mark, x - root, true, true);
            bool west = OverheadRoot(zone, x - 1, y) == root;
            bool east = OverheadRoot(zone, x + 1, y) == root;
            return mark == GroveLandmark.None ? PeatWorksPalette.RoundedCrown(x, y, west, east)
                : PeatWorksPalette.LandmarkCrown(mark, 0, west, east);
        }

        // The top and foot of a flight need an unbroken tread. Resolve this
        // for the owner and the wings alike, including fruiting boughs.
        static bool GroveCrownSpace(Zone zone,int x,int y) =>
            zone.UpperLayout?.TryStair(x,y-1,out _)!=true && CrownSpace(zone,x,y);

        // One application of the ownership rule for both a branch and the
        // center that leads to it. A spire yields to a spreading neighbor.
        private int OverheadRoot(Zone zone,int x,int y)
        {
            if((uint)x>=Zone.Width || y<1 || y>=Zone.Height || !GroveCrownSpace(zone,x,y)
                || leafSlices[(y-1)*Zone.Width+x] is >0 and <=6) return -1;
            if(SourceAt(zone,x,y).kind==Source.Crown)return x;
            bool left=SourceAt(zone,x-1,y).kind==Source.Crown;
            bool right=SourceAt(zone,x+1,y).kind==Source.Crown;
            if(left && right && PeatWorksPalette.GroveForm(x-1,y)==3)return x+1;
            return left ? x-1 : right ? x+1 : -1;
        }
        // A bower's six visible pieces share the same decision. Keep the
        // compact seasonal fruit sprite when the canopy's center would be
        // clipped by fog or another plant. Dapple still shows actual shelter.
        private bool RaisedBower(Zone zone,int x,int y,int slice)
        {
            int rootX=x+1-(slice-1)%3, rootY=y+1-(slice-1)/3;
            return rootY>0 && leafSlices[(rootY-1)*Zone.Width+rootX]==2
                && GroveCrownSpace(zone,rootX,rootY)
                && zone.UpperLayout?.TryStair(x,y,out _)!=true;
        }

        internal void BeginFog(Zone zone, Transform grid, Entity viewer = null)
        {
            bellObserver = viewer;
            // The plan supplies the old traffic pattern only. Never restore an
            // object, material or current state from a construction plan.
            gorge=IsGorge(zone);
            slope=SlopeOf(zone);
            summit=SummitOf(zone);
            verge=OverwritVerge.For(zone);
            fields=FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone);
            var formation=fields ? FormationSelector.For(BiomeType.Spread,zone.ZoneID) : Formation.None;
            fieldStrips=formation==Formation.FieldStrips && zone.ZoneID!="Overworld.11.8.0";
            flowerMeadow=formation==Formation.FlowerMeadow;
            fallow=formation==Formation.Fallow;
            riverMeadow=formation==Formation.RiverMeadow;
            oldRoad=formation==Formation.OldRoad;
            hedgerow=formation==Formation.Hedgerow && zone.ZoneID!="Overworld.12.11.0";
            grove=FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(zone);
            if(fields)Array.Clear(fieldCells,0,fieldCells.Length);
            if(!grove) glade=null;
            else
            {
                PrepareGrove(zone);
                RefreshRain(zone);
                LeafCover.Project(zone,leafSlices);
            }
            marsh=zone.ZoneID==QuietDoor || zone.ZoneID==Spivenor || IsMarsh(zone.ZoneID);
            copse=marsh && zone.ZoneID!=QuietDoor && IsCopse(zone.ZoneID);
            snagOffset=marsh && !copse ? TimberOffset(zone) : -1;
            reedDrift=marsh && zone.ZoneID!=QuietDoor && zone.ZoneID!=Spivenor &&
                FormationSelector.For(BiomeType.Sodden,zone.ZoneID) is Formation.ReedMaze or Formation.PeatCuts
                ? FormationSelector.StableIndex(zone.ZoneID,10) : -1;
            if (zone.ZoneID == Ledger)
            {
                wornLanes=null;
                PrepareDig(WorldLocationContext.For(zone).WorldSeed);
            }
            else if (zone.ZoneID == SumpholdCompositionPlan.ZoneID)
            {
                wornLanes = null;
                var seed = WorldLocationContext.For(zone).WorldSeed;
                if (boatyard == null || seed != yardSeed)
                    boatyard = SumpholdCompositionPlan.Create(zone.ZoneID, yardSeed = seed);
            }
            else if (zone.ZoneID==LampwellMouth || verge.Active || fields || grove || gorge || slope!=Formation.None || summit!=Formation.None || zone.ZoneID == MorrowfastSceneRuntime.ZoneID || zone.ZoneID == CinderholdCompositionPlan.ZoneID || zone.ZoneID == SoddenDistrictPlan.WorksZoneID || zone.ZoneID == OilCut || marsh) wornLanes = null;
            else if (wornLanes?.ZoneID != zone.ZoneID)
                wornLanes = SoddenDistrictPlan.Create(zone.ZoneID, WorldLocationContext.For(zone).WorldSeed);
            Fog ??= new PeatWorksFog(grid,atlas);
            Fog.Begin(zone);
        }
        public void Dispose() { ReedNurseryPart.Emerged-=Splash; Fog?.Dispose(); ReleaseElders(); forestBed.Dispose(); atlas.Dispose(); }

        // Keep the disclosed board and pool connection masks, including board
        // overlays below an occupant and the distinction between drained and full.
        private static bool Frame(Tile tile, Texture2D texture, out int index)
        {
            index = -1;
            if (!texture || !tile || !tile.sprite || tile.sprite.texture != texture) return false;
            index = (int)tile.sprite.rect.x / 16;
            return true;
        }

        internal static int WindbreakDamage(Entity owner)
        {
            var stone=owner.GetPart<DestructiblePart>();
            if(stone==null || stone.HP>=stone.MaxHP)return 0;
            int pct=100*stone.HP/System.Math.Max(1,stone.MaxHP);
            return pct<=10?5:pct<=25?4:pct<=50?3:pct<=75?2:1;
        }

        // Reuse the town atlas, including its dusk pages. No second wall sheet.
        internal Tile RoomWall(Cell c) => At(PeatWorksPalette.WallFrame(c.X,c.Y,ArchwayArt.RoomMask(c)));

        internal Tile UpperBody(Entity e) => e.BlueprintName switch
        {
            "OverwritNewGrowth" when verge.Active && e.SpatialZone?.HasRimBank==true &&
                e.SpatialZone.GetEntityCell(e) is { Level:WalkLevel.Upper } shoot
                => At(PeatWorksPalette.VergeSprig+((int)verge.Kind-1)*8+Pattern(shoot.X,shoot.Y)%8),
            "TankBrocchinia" when summit!=Formation.None && e.SpatialZone?.GetEntityCell(e) is Cell cup
                => At(PeatWorksPalette.Cup+Pattern(cup.X,cup.Y)%4),
            "Bed" when e.HasPart<BedPart>() => At(PeatWorksPalette.Cot),
            "Chair" when e.HasPart<ChairPart>() => At(PeatWorksPalette.Seat),
            "StoneWall" when summit!=Formation.None => At(PeatWorksPalette.Windbreak+WindbreakDamage(e)),
            "Rubble" when summit!=Formation.None => At(PeatWorksPalette.Windbreak+6),
            "CharmFlowers" when flowerMeadow && e.SpatialZone is { HasMeadowBank:true } garden && (garden.HasThornstep || garden.HasLarkspur) &&
                garden.GetEntityCell(e) is {Level:WalkLevel.Upper} bed && e.GetIntProperty(SpreadMeadowBuilder.BankKey)==0
                => At(PeatWorksPalette.Bells+Pattern(bed.X,bed.Y)%12),
            "CharmFlowers" when flowerMeadow && e.SpatialZone is Zone z && z.HasMeadowBank &&
                z.GetEntityCell(e) is {Level:WalkLevel.Upper} c && e.GetIntProperty(SpreadMeadowBuilder.BankKey) is 1 or 2
                => At(PeatWorksPalette.Bells+12*(e.GetIntProperty(SpreadMeadowBuilder.BankKey)-1)+Pattern(c.X,c.Y)%12),
            "Sack" when e.GetPart<DestructiblePart>() is not { Gone:true } => At(PeatWorksPalette.Bag),
            "TepuiboneVein" when slope!=Formation.None && e.SpatialZone is Zone mine &&
                mine.GetEntityCell(e) is { Level:WalkLevel.Upper } seam &&
                e.GetPart<HarvestablePart>() is { YieldBlueprint:"Tepuibone",Harvested:false }
                => At(PeatWorksPalette.BoneVein+Pattern(seam.X,seam.Y)%4),
            "Tepuibone" when slope!=Formation.None => At(PeatWorksPalette.WoodChunk),
            "HollowLog" when grove && GroveProp(e) => At(PeatWorksPalette.ChoirLog),
            "CompostRow" or "CompostCache" when grove && e.SpatialZone is { HasLoamyard:true } plot &&
                plot.GetEntityCell(e) is {Level:WalkLevel.Upper} row
                => At(BedFrame(row.X,row.Y,ArchwayArt.BedLinks(plot,row),e.BlueprintName=="CompostCache")),
            "ChoirTendril" => At(PeatWorksPalette.Voice),
            "GroveRedGrowth" => At(PeatWorksPalette.RedFruit),
            "Player" => At(PeatWorksPalette.Traveler),
            "SariSnake" => At(PeatWorksPalette.Snake),
            "Viper" => At(PeatWorksPalette.Adder),
            "MawToad" => At(PeatWorksPalette.Toad),
            "Reedfrog" => At(PeatWorksPalette.ReedFrog),
            "Bandfrog" => At(PeatWorksPalette.Banded),
            _ => null
        };

        private Tile At(int index) => grove ? atlas.GroveTile(index, Step) : atlas.Get(index);

        // Attacks and throws leave lamp pools fixed. A walking player carries
        // the lit footprint and any visible slices of its own light.
        internal bool IsLitFooting(TileBase tile) => tile && tile == At(PeatWorksPalette.LitFooting);
        internal bool IsLampSlice(Tile tile, int slice) => !grove && atlas.IsLampSlice(tile, slice);
        internal bool IsActorFooting(TileBase tile) => tile && tile == At(PeatWorksPalette.Footing);

        internal Tile BareSoil(Zone zone,int x,int y)
            => At(zone.ZoneID==MorrowfastSceneRuntime.ZoneID ? PeatWorksPalette.CourtGrass(x,y)
                : zone.ZoneID==CinderholdCompositionPlan.ZoneID ? PeatWorksPalette.ShoulderFrame(x,y)
                : verge.Active ? verge.Floor(x,y)
                : summit!=Formation.None ? PeatWorksPalette.SummitFloor(x,y,summit==Formation.RimForest)
                : slope!=Formation.None ? PeatWorksPalette.WoodFloor(x,y,slope==Formation.ButtressRidge)
                : gorge ? PeatWorksPalette.GorgeBed(x,y) : fields ? FieldGrass(x,y) : zone.ZoneID==Ledger ? DigFloor(x,y)
                : zone.ZoneID==SumpholdCompositionPlan.ZoneID ? PeatWorksPalette.YardFrame(x,y)
                : PeatWorksPalette.Clearing+Pattern(x,y)%8);

        // The outer two cells are kept free on every map edge for transfer.
        // Run the worn surface through them only where a real lane meets an edge.
        private bool Lane(int x, int y)
        {
            x=Math.Clamp(x,2,Zone.Width-3);
            y=Math.Clamp(y,2,Zone.Height-3);
            // Cutbank's north span moved. Only the shore paths are shared
            // by both layouts. Let actual planks carry the crossing.
            return wornLanes.IsApproach(x,y) && !(wornLanes.ZoneID==SoddenDistrictPlan.CrossingZoneID
                && y<Zone.Height/2 && wornLanes.ObjectAt(x,y)=="Duckboard");
        }

        private Tile Plank(Zone zone,int x,int y,int mask)
        {
            bool cut=(mask&10)==0 && PeatWorksPalette.NarrowWalk(zone.ZoneID);
            if (zone.HasCauseway || cut)
            {
                var cell=zone.GetCell(x,y);
                int damage=0;
                if (cell.IsVisible && cell.Explored)
                    foreach (var e in cell.Objects)
                        if (e.BlueprintName=="Duckboard" && e.GetPart<DestructiblePart>() is { } part)
                        {
                            damage=DestructiblePart.DamageBand(part.HP,part.MaxHP);
                            break;
                        }
                return At(cut ? PeatWorksPalette.Stringer(zone.ZoneID,x,y,mask,damage,true)
                    : PeatWorksPalette.ApronFrame(mask,damage));
            }
            // A three-wide walk may look like a narrow crosswalk when the
            // last row alone is visible. Only the known material affects
            // the cut of the wood. Never add a connection from memory.
            bool keepGrain = mask is 2 or 8 or 10 && zone.LastSeenTerrain!=null
                && (Remembered(y-1) || Remembered(y+1));
            return At(PeatWorksPalette.BoardFrame(zone.ZoneID,x,y,mask,keepGrain));

            bool Remembered(int row)
                => zone.GetCell(x,row) is { Explored:true, IsVisible:false }
                    && zone.LastSeenTerrain[row*Zone.Width+x]==SeenTerrain.Duckboard;
        }

        private Tile Water(Zone zone,int index, int x, int y, out SeenTerrain material)
        {
            material=SeenTerrain.Mire;
            // The map remembers the pool, never a promise of temporary footing.
            if(index<20 && zone.ZoneID==SoddenDistrictPlan.StopZoneID
                && FirmMirePart.At(zone.GetCell(x,y)) is { } mat)return At(PeatWorksPalette.RootFrame(mat));
            if(index>=20 && zone.ZoneID==SoddenDistrictPlan.WorksZoneID)
            {
                var face=PeatShelfPart.At(zone,x,y);
                if(face!=PeatShelfPart.Face.None)
                {
                    material=SeenTerrain.PeatShelf;
                    bool Joined(int u,int v)=>PeatShelfPart.At(zone,u,v)!=PeatShelfPart.Face.None;
                    int mask=(Joined(x,y-1)?1:0)|(Joined(x+1,y)?2:0)|(Joined(x,y+1)?4:0)|(Joined(x-1,y)?8:0);
                    return At(PeatWorksPalette.ShelfFrame(mask,face));
                }
            }
            return Water(index,x,y);
        }

        private Tile Water(int index, int x, int y)
        {
            if (index >= 20) return At(PeatWorksPalette.Spent + index - 20);
            return At(PoolFrame(index - 4, x, y));
        }

        internal static int PoolFrame(int mask, int x, int y)
        {
            // Follow the long axis across tile boundaries. Interior water keeps
            // its scattered ripples, independent of the contour of the bank.
            int phase = (mask & 5) != 5 ? x : (mask & 10) != 10 ? y : Pattern(x, y);
            return PeatWorksPalette.Mire + (phase % PeatWorksPalette.WaterPatterns) * 16 + mask;
        }

        // The peat cut and the reed bend can have a tree at the same
        // local position. Keep a standing tree's shape across every
        // slice, portrait, water crossing and reload.
        int snagOffset;
        static int TimberOffset(Zone zone)
        {
            const int count=PeatWorksPalette.TreeCount;
            return OpenFen(zone) ? FormationSelector.StableIndex(zone.ZoneID,count*count)/count : -1;
        }

        static int TimberShape(int x,int y,int offset)
            => (Pattern(x,y)+(offset<0 ? 0 : offset+y))%PeatWorksPalette.TreeCount;

        static int Snag(int x,int y,int offset)
            => (offset<0 ? PeatWorksPalette.Snag : PeatWorksPalette.MossSnag)
                + TimberShape(x,y,offset)*PeatWorksPalette.TreeSlices;

        internal static int Pattern(int x, int y)
        {
            uint v = unchecked((uint)(x * 982451653 ^ y * 961748927));
            v = unchecked((v ^ (v >> 16)) * 0x7feb352du);
            return (int)((v ^ (v >> 15)) & 31);
        }

        // Use the same NESW order as the last-seen terrain. Live joins and
        // cast shadows can only come from visible, disclosed masonry.
        private int Walls(Zone zone, int x, int y)
            => (SourceAt(zone,x,y-1).kind == Source.Wall ? 1 : 0)
             | (SourceAt(zone,x+1,y).kind == Source.Wall ? 2 : 0)
             | (SourceAt(zone,x,y+1).kind == Source.Wall ? 4 : 0)
             | (SourceAt(zone,x-1,y).kind == Source.Wall ? 8 : 0);

        internal Tile CastShade(Zone zone, int x, int y, in FlatPixelGreyboxCell flat, bool walls, bool trees)
        {
            if (!flat.LocalGround || flat.RepresentedMire || flat.Kind == FlatPixelGreyboxKind.Wall) return null;
            bool grass = Frame(flat.GroundTile,fen,out int i) && i < 4;
            if (!grass && !Frame(flat.GroundTile,floor,out _)) return null;
            int mask = walls ? Walls(zone,x,y) : 0;
            if (mask != 0) return At(PeatWorksPalette.Shade + mask);
            if (grass && trees)
                for (int row=0;row<=1;row++)
                for (int dx=-1;dx<=1;dx++)
                    if (SourceAt(zone,x+dx,y-row).kind == Source.Tree)
                        return At(PeatWorksPalette.TreeShade + row*3 + 1-dx);
            return null;
        }

        internal Tile RearWood { get; private set; }
        internal Tile ForegroundBranch { get; private set; }
        internal int BranchRow { get; private set; }
        internal bool SummitGrass { get; private set; }
        // The turf can be under still actors, fires and detail layers that
        // deliberately opt out of wind. Record what was actually submitted.
        internal byte FenTurf { get; private set; }
        internal bool FenBoard { get; private set; }
        internal bool LowBrine { get; private set; }
        internal bool Flood { get; private set; }
        internal float BranchAlpha { get; private set; }
        internal int WatchRow { get; private set; }

        internal void Paint(Zone zone, int x, int y, in FlatPixelGreyboxCell flat, ref Tile ground,
            ref Tile front, ref Tile detail, out Color detailColor, Entity drawingBrine=null)
        {
            ElderHere=RearWood=ForegroundBranch=null;
            BranchRow=0;
            SummitGrass=Flood=FenBoard=LowBrine=false;
            FenTurf=0;
            BranchAlpha=IsActor(flat) ? .84f : 1f;
            WatchRow=0;
            if (zone.ZoneID==LampwellMouth)
            {
                detailColor=Color.white;
                PaintLampwell(zone,x,y,flat,ref ground,ref front);
                return;
            }
            if(verge.Active)
            {
                detailColor=Color.white;
                PaintVerge(x,y,flat,ref ground,ref front);
                return;
            }
            if(summit!=Formation.None)
            {
                detailColor=Color.white;
                PaintSummit(zone,x,y,flat,ref ground,ref front);
                return;
            }
            if(slope!=Formation.None)
            {
                detailColor=Color.white;
                PaintSlope(zone,x,y,flat,ref ground,ref front);
                return;
            }
            if(gorge)
            {
                detailColor=Color.white;
                PaintGorge(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if (zone.ZoneID==MorrowfastSceneRuntime.ZoneID)
            {
                detailColor=Color.white;
                PaintStillcord(zone,x,y,flat,ref ground,ref front,ref detail);
                return;
            }
            if (zone.ZoneID==CinderholdCompositionPlan.ZoneID)
            {
                PaintIronTown(zone,x,y,flat,ref ground,ref front,ref detail,out detailColor);
                return;
            }
            if (fields)
            {
                detailColor=Color.white;
                PaintField(zone,x,y,flat,ref ground,ref front);
                if (ground is MarketLandingTile { Verge: true } && detail == null)
                {
                    detail = ground;
                    ground = At(FieldGrass(x,y));
                }
                return;
            }
            if (grove)
            {
                detailColor=Color.white;
                // Preserve the grove catalog's disclosure and apple animation.
                // Fog may remember terrain, never a tree, fruit or salvage.
                Fog?.Observe(x,y,flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Ground
                    ? SeenTerrain.Grass : SeenTerrain.Unknown);
                int key=y*Zone.Width+x;
                if(mendleaf.Count!=0) mendleaf.Remove(key);
                int slice=leafSlices[key];
                if (flat.Owner?.BlueprintName!="Tree" && y+1<Zone.Height)
                {
                    int root=OverheadRoot(zone,x,y+1);
                    if (root>=0)
                    {
                        BranchRow=1;
                        // Pale flowers and gold spokes compete with the hood.
                        // Clear only the player's tile and retain creature cover.
                        if (flat.Kind==FlatPixelGreyboxKind.Player || flat.Owner?.HasTag("Player")==true)
                            BranchAlpha=MarkAt(root,y+1)==GroveLandmark.None ? .18f : .05f;
                        ForegroundBranch=At(GroveBranch(zone,x,y+1,root));
                        if (root==x && !IsActor(flat)) WatchRow=1;
                    }
                }
                var current=flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water
                    ? ground as FlatPixelGrovelandsMaterialsCatalog.FenTile : null;
                if(current is not null)
                {
                    ground=At(current.DryEdges==15 && front && flat.NativeForeground
                        && flat.Owner?.BlueprintName=="GroveSeep"
                        ? PeatWorksPalette.WetRim : PeatWorksPalette.FenWater(current.DryEdges,x,y));
                }
                else if(flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.StoneFloor &&
                    CairnSite(zone) is int site && site>=0)
                    ground=At(PeatWorksPalette.CairnFloor+site*12+Pattern(x,y)%12);
                else if(slice==0 && flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Ground)
                    GroveGround(zone,x,y,flat.GroundTile,ref ground);
                if(slice>0 && flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Ground
                    && zone.TileState.Get(x,y) is not { IsEmpty:false })
                {
                    ground=At(PeatWorksPalette.Dapple+slice-1);
                    if(slice<=6 && RaisedBower(zone,x,y,slice))
                    {
                        if(slice==5 && flat.NativeForeground && front && flat.Owner?.HasPart<FruitingBoughPart>()==true)
                        {
                            front=At(PeatWorksPalette.Bower+4);
                            WatchRow=-1;
                        }
                        else if(slice!=5)
                        {
                            BranchRow=slice<=3 ? 1 : 0;
                            ForegroundBranch=At(PeatWorksPalette.Bower+slice-1);
                            if (slice==2) WatchRow=1;
                        }
                    }
                    // An adjacent occupied tile keeps its own silhouette.
                    if(slice<=6 && (!front || slice==5))return;
                }
                if (front && flat.Owner!=null && (flat.NativeForeground || GroveProp(flat.Owner))
                    && GrovePlant(zone,x,y,flat.Owner,current is not null) is int body)
                {
                    if(flat.Owner.BlueprintName=="MendleafPlant") mendleaf.Add(key);
                    if(flat.Owner.BlueprintName is "SourmantleCrop" or "ChoirwickCrop"
                        && zone.TileState.Get(x,y) is not { IsEmpty:false }
                        && flat.GroundKind is FlatPixelGreyboxGround.WetSoil or FlatPixelGreyboxGround.DrySoil)
                        ground=At(PeatWorksPalette.Plot+(flat.GroundKind==FlatPixelGreyboxGround.WetSoil?1:0));
                    front=At(body);
                }
                else if (PeatWorksPalette.PolishedGrove && flat.NativeForeground &&
                    front is SeasonalStandTile apple && flat.Owner?.BlueprintName=="Tree" &&
                    flat.Owner.GetPart<FruitingBoughPart>() is { } bough)
                    front=atlas.GroveOrchard(apple,(int)bough.Stage(zone,out _),Step);
                else if (front && flat.NativeForeground && flat.Owner?.BlueprintName=="Tree"
                    && !flat.Owner.HasPart<FruitingBoughPart>())
                {
                    var source = SourceAt(zone,x,y).kind;
                    if (source == Source.Elder)
                    {
                        ElderHere = ElderAt(out front);
                        return;
                    }
                    if (source == Source.Crown) WatchRow=-1;
                    var mark = MarkAt(x,y);
                    front=At(mark != GroveLandmark.None ? PeatWorksPalette.LandmarkBody(mark,source==Source.Crown)
                        : source == Source.Crown ? PeatWorksPalette.GroveFrame(x,y)+4
                        : PeatWorksPalette.Woodland+Pattern(x,y)%8);
                }
                return;
            }
            if (zone.ZoneID is Ledger or SumpholdCompositionPlan.ZoneID)
            {
                PaintQuay(zone,x,y,flat,ref ground,ref front,ref detail,out detailColor);
                return;
            }
            detailColor = Color.white;
            var variant = Pattern(x, y);
            var surface = SeenTerrain.Unknown;
            bool grass = false;
            // Keep mineral supply out of remembered terrain. Only a
            // submitted nearly dry bed should interrupt the reflection.
            if (marsh && flat.RepresentedBrine && flat.LocalGround &&
                FlatPixelSoddenTravelCatalog.BoardCover(flat.Owner) && ground && ground.sprite)
            {
                surface=SeenTerrain.Grass;
                int bed=PeatWorksPalette.LocalFrame(ground.sprite.rect)-PeatWorksPalette.MineralBed;
                LowBrine=(uint)(bed-16)<16;
                // The same grass surrounds the last flask and the spent
                // bed when a traveler takes the front layer.
                if ((uint)bed<64 && bed/16!=2) FenTurf=1;
            }
            bool quiet=zone.ZoneID==QuietDoor;
            bool flood = (copse || quiet) && flat.LocalGround && flat.GroundKind==FlatPixelGreyboxGround.Water
                && ForestWater(zone,x,y,ref ground);
            if (quiet && flat.LocalGround && Frame(ground,rooms,out int lawn) && lawn<4)
            {
                grass=true;
                surface=SeenTerrain.Grass;
                ground=At(PeatWorksPalette.Turf(QuietDoor,x,y));
            }
            else if (!flood && flat.LocalGround && Frame(ground, fen, out int substrate))
            {
                if (substrate < 4)
                {
                    grass = true;
                    surface = SeenTerrain.Grass;
                    if (wornLanes != null && Lane(x,y))
                    {
                        surface = SeenTerrain.Track;
                        int mask = (Lane(x,y-1)?1:0) | (Lane(x+1,y)?2:0)
                            | (Lane(x,y+1)?4:0) | (Lane(x-1,y)?8:0);
                        ground = At(PeatWorksPalette.TrackFrame(zone.ZoneID,x,y,mask));
                    }
                    else ground = At(PeatWorksPalette.Turf(zone.ZoneID,x,y));
                }
                else if (flat.RepresentedMire)
                {
                    ground = Water(zone,substrate,x,y,out surface);
                }
            }
            else if (flat.LocalGround && Frame(ground, floor, out _))
            {
                surface = SeenTerrain.StoneFloor;
                ground = At(PeatWorksPalette.PavingFrame(zone.ZoneID,x,y));
            }

            int resident=front ? PeatWorksFigures.LocalBody(zone,flat.Owner) : 0;
            // A screen of ordinary reeds may share a cell with a solid wall.
            // Only cover foliage. Actors, loot and special appearances keep priority.
            bool woven=false;
            if (front && flat.NativeForeground && flat.Owner?.BlueprintName is "VineWall" or "Reeds"
                && VineFrame(zone,x,y,flat.Owner) is int vines)
            {
                front=At(vines);
                woven=true;
            }
            else if (resident!=0)
                front=At(PeatWorksPalette.Residents+resident-PeatWorksFigures.Watch);
            // The two bolted fixtures can still arrive as glyphs. Respect the
            // renderer's selected body and any explicit change of appearance.
            else if (front && wornLanes != null && flat.Owner is { } landmark && Landmark(landmark,zone) is int marker)
                front = At(marker);
            else if (front && flat.Owner is { } item && (item.BlueprintName == "AbandonedFieldWorkRig"
                || item.BlueprintName == "PeatWorksStillCase"))
            {
                var render = item.GetPart<RenderPart>();
                var repair = item.GetPart<RepairablePart>();
                if (render != null && repair != null && item.GetPart<PhysicsPart>() is { Solid:true, Takeable:false }
                    && string.IsNullOrEmpty(render.GlyphVariants))
                {
                    int offset = repair.Repaired ? 1 : 0;
                    if (item.BlueprintName == "AbandonedFieldWorkRig" && render.RenderString == "n"
                        && render.ColorString == "&y" && item.GetPart<HarvestablePart>() is { Harvested:false })
                        front = At(PeatWorksPalette.Rig+offset);
                    if (item.BlueprintName == "PeatWorksStillCase" && render.RenderString == "="
                        && render.ColorString == "&c" && item.HasPart<ContainerPart>())
                        front = At(PeatWorksPalette.FieldCase+offset);
                }
            }
            else if (front && zone.ZoneID==Spivenor && SpireBody(zone,x,y,flat.Owner) is int spire)
                front=At(spire);
            else if (JoinedBank(zone,x,y,flat.Owner,drawingBrine) is int bank)
            {
                front=At(bank);
                LowBrine=(uint)(bank-PeatWorksPalette.LastBrine)<16;
            }
            else if (front && quiet && QuayProp(zone,flat.Owner) is int fixture)
                front=At(fixture);
            else if (front && (marsh || flat.Owner?.BlueprintName=="CreatureCorpse")
                && FerryBody(flat.Owner) is int prop)
                front=At(prop);
            else if (front && marsh && HasBeam(flat.Owner))
                front=At(PeatWorksPalette.Beam);
            else if (front && marsh && flat.NativeForeground && CopseFrog(flat.Owner) is int frog)
                front=At(frog);
            else if (front && (zone.ZoneID==OilCut || marsh && !FlatPixelSoddenFrogsCatalog.HasKnownRole(flat.Owner)) && CutSubject(zone,flat.Owner) is int field)
                front=At(field);
            else if (flat.NativeForeground && front)
            {
                switch (flat.Owner?.BlueprintName)
                {
                    case "Bed":
                    case "Chair":
                        if (ShelterFurniture(zone,flat.Owner,x,y) is int furniture) front=At(furniture);
                        break;
                    case "MirePool":
                        if (flat.RepresentedMire && Frame(front, fen, out int water) && water >= 4)
                        {
                            front = Water(zone,water,x,y,out surface);
                        }
                        break;
                    case "Duckboard":
                        if (Frame(front, travel, out int board) && board < 16)
                        {
                            surface = SeenTerrain.Duckboard;
                            front = Plank(zone,x,y,board);
                        }
                        break;
                    case "PeatBank":
                        surface = SeenTerrain.PeatBank;
                        front = At(PeatWorksPalette.BankFrame(zone.ZoneID,x,y));
                        if (flat.Owner.GetPart<PeatCapPart>() is { } colony)
                        {
                            int cap=PeatWorksPalette.CapFrame(colony.Stage(zone,WorldClock.CurrentTick));
                            if (cap>=0) { ground=front; front=At(cap); }
                        }
                        else if (!flat.Remembered && flat.Owner.GetPart<DestructiblePart>() is { } peat
                            && peat.HP<peat.MaxHP && peat.MaxHP>0
                            && SoddenCompositionPlan.IsWildernessZone(zone.ZoneID)
                            && !SoddenDistrictPlan.IsSupportedZone(zone.ZoneID))
                        {
                            // Keep the continuous bank behind the torn edge.
                            // Fog stores ordinary peat, never current HP.
                            ground=front;
                            front=At(PeatWorksPalette.CutFrame(WallArt.DamageStage(peat),variant));
                        }
                        break;
                    case "DeadTree":
                        front = At(copse ? Wood(zone,x,y)+4 : Snag(x,y,snagOffset)+PeatWorksPalette.Root);
                        break;
                    case "Player" when PlainForm(flat.Owner, "@"): front = At(PeatWorksPalette.Traveler); break;
                    case "MawToad": front = At(PeatWorksPalette.Toad); break;
                    case "SariSnake": front = At(PeatWorksPalette.Snake); break;
                    case "SoddenWorksLocker": front = At(PeatWorksPalette.Locker); break;
                    case OilStrainingPart.Blueprint: front = At(PeatWorksPalette.Strainer); break;
                    case "Reeds":
                        front = ReedTile(zone, flat.Owner, x, y);
                        break;
                    case "StoneWall":
                        surface = SeenTerrain.StoneWall;
                        int walls = Walls(zone,x,y);
                        front = At(PeatWorksPalette.WallFace(zone.ZoneID,x,y,walls));
                        break;
                }
            }
            if (marsh && flat.RepresentedAcid)
            {
                if (flat.Owner?.BlueprintName=="AcidPool") front=At(AcidFrame(zone,x,y));
                else if (Frame(detail,acidPond,out _))
                    detail=At(AcidFrame(zone,x,y));
            }
            if (Frame(detail, travel, out int covered) && covered < 16)
            {
                surface = SeenTerrain.Duckboard;
                detail = Plank(zone,x,y,covered);
            }
            if (marsh)
            {
                if (grass && (surface==SeenTerrain.Grass || surface==SeenTerrain.Duckboard))
                    FenTurf=1;
                FenBoard=surface==SeenTerrain.Duckboard;
                Flood=flood;
            }
            Fog?.Observe(x,y,surface);
            if (flat.Owner?.BlueprintName=="DeadTree" || zone.ZoneID==Spivenor && flat.Owner?.BlueprintName=="Tree")
                WatchRow=-1;
            if (flat.Owner?.BlueprintName is not ("DeadTree" or "Tree"))
            {
                // Resolve only disclosed trees, independently of the ground
                // being covered. The bottom middle slice is the solid trunk.
                for (int row=0;row<=(copse ? 1 : 2) && !ForegroundBranch;row++)
                for (int n=0;n<3;n++)
                {
                    int dx=n==0 ? 0 : n==1 ? -1 : 1;
                    if (row==0 && dx==0) continue;
                    int tx=x+dx,ty=y+row;
                    var kind=SourceAt(zone,tx,ty).kind;
                    if (kind==Source.Tree)
                    {
                        ForegroundBranch=At((copse ? Wood(zone,tx,ty)+(1-row)*3 : Snag(tx,ty,snagOffset)+(2-row)*3)+1-dx);
                        if (!copse && row==1)
                        {
                            int band=TimberShape(tx,ty,snagOffset)*3+1-dx;
                            if (marsh && flat.Owner?.BlueprintName is "MirePool" or "PeatBog" or "BrinePool")
                                ForegroundBranch=At((snagOffset<0 ? PeatWorksPalette.WetWood : PeatWorksPalette.MossWet)+band);
                            else RearWood=At((snagOffset<0 ? PeatWorksPalette.RearWood : PeatWorksPalette.MossBack)+band);
                        }
                    }
                    else if (kind==Source.Crown && row==1)
                        ForegroundBranch=At(SpireTree(tx,ty)+1-dx);
                    else continue;
                    BranchRow=row;
                    if (row==1 && dx==0 && !IsActor(flat))
                    {
                        // Two of the drowned silhouettes end below the
                        // waterline cell's upper edge. Leave those bare.
                        if (!copse || BoleShape(zone.ZoneID,tx,ty) is not (0 or 7))
                            WatchRow=1;
                    }
                    break;
                }
            }
            if (woven || zone.ZoneID==Spivenor && flat.Owner?.BlueprintName=="Tree") return;
            if (quiet && flood && !detail && flat.Owner?.BlueprintName!="StairsDown" && FloodedSteps(zone,x,y))
                detail=At(PeatWorksPalette.Descent);
            if (!detail && surface == SeenTerrain.StoneFloor && IsActor(flat))
                detail = At(PeatWorksPalette.Footing);
            if (detail || (!grass && !flood) || flat.Owner?.BlueprintName == "DeadTree") return;

            // Only the lower middle slice is solid. The copse trees are
            // one row shorter so their crowns fit between the next trunks.
            bool actor = IsActor(flat);
            float opacity = 1;
            int nearest = int.MaxValue, glow = -1, wearDistance = int.MaxValue;
            for (int row = -1; row <= 1; row++)
            for (int col = -1; col <= 1; col++)
            {
                // Prefer the trunk directly below, then the sideways boughs.
                int dx = zone.ZoneID==Spivenor && col<=0 ? -1-col : col;
                int tx = x + dx, ty = y + row;
                var source = SourceAt(zone, tx, ty);
                if (source.kind == Source.None) continue;
                if (row==1 && !front && !actor && surface==SeenTerrain.Grass)
                {
                    if (source.kind==Source.Post && dx<=0)
                    {
                        detail=At(PeatWorksPalette.Pennant-dx);
                        return;
                    }
                    if (source.kind==Source.Notice && dx==0)
                    {
                        detail=At(PeatWorksPalette.NoticeTop);
                        return;
                    }
                }
                int slice = (1 - row) * 3 + (1 - dx);
                int distance = dx * dx + row * row;
                // Wear belongs to dry grass under a visible object. The water,
                // boards, hazards and the actual light spill keep their layers.
                if (grass && row<=0 && distance<wearDistance && source.kind is Source.Fire or Source.Mooring)
                {
                    int first = source.kind==Source.Fire ? PeatWorksPalette.AshRing : PeatWorksPalette.Mooring;
                    ground = At(first+slice-3);
                    if (marsh) FenTurf=(byte)slice;
                    wearDistance = distance;
                }
                if (distance >= nearest) continue;
                bool skirt=source.kind is Source.Reeds or Source.LitReeds && surface==SeenTerrain.Grass
                    && (!front || flat.Owner?.BlueprintName=="Reeds");
                if (skirt)
                    glow = reedDrift>=0 && distance==0 && flat.Owner?.BlueprintName=="Reeds" &&
                        !flat.Owner.HasPart<ReedNurseryPart>()
                        ? PeatWorksPalette.ReedMat(flat.Owner.GetIntProperty(SoddenCompositionPlan.ReedFormKey),
                            ReedPattern(reedDrift,x,y))
                        : PeatWorksPalette.Glimmer + (Pattern(tx,ty)%PeatWorksPalette.ReedSkirts)*9 + slice;
                else if (source.kind is Source.Lamp or Source.LitReeds || source.kind==Source.Fire && source.strength>0)
                    glow = PeatWorksPalette.Lamp + slice;
                else continue;
                nearest = distance;
                opacity = skirt ? 1f : source.strength;
            }
            // The animated view carries its own contact shadow up the
            // flight. A second oval on the lower canvas hangs in midair.
            // Keep the real lamp spill, including its unshadowed center.
            bool onStep=actor && marsh && zone.UpperLayout!=null &&
                ArchwayArt.FootHeight(zone.GetCell(x,y))>0 && OpenFen(zone);
            if (actor && nearest != 0)
            {
                if (!onStep) detail = At(PeatWorksPalette.Footing);
            }
            else if (glow >= 0)
            {
                detail = At(actor && !onStep ? PeatWorksPalette.LitFooting : glow);
                detailColor.a = opacity;
            }
        }

        // The regional fallback classifies native actors as Unknown in some zones.
        private static bool IsActor(in FlatPixelGreyboxCell flat)
            => flat.Kind == FlatPixelGreyboxKind.Player || flat.Kind == FlatPixelGreyboxKind.Actor
                || flat.Owner != null && (flat.Owner.HasTag("Player") || flat.Owner.HasPart<BrainPart>());

        private static int? Landmark(Entity owner,Zone zone)
        {
            switch (owner.BlueprintName)
            {
                case "SoddenDressingBench":
                    if (SoddenDistrictRecipes.ResolveModel(zone,owner)!=null)
                        return PeatWorksPalette.Dressing+(owner.GetPart<RepairablePart>().Repaired?1:0);
                    break;
                case "SoddenRouteNotice":
                    if (SoddenDistrictRecipes.ResolveModel(zone,owner)!=null) return PeatWorksPalette.Notice;
                    break;
                case "SoddenPassagePost":
                    if (owner.GetPart<RenderPart>() is { RenderString:"I", ColorString:"&y", RenderLayer:1 } render
                        && string.IsNullOrEmpty(render.GlyphVariants) && owner.HasPart<ExaminablePart>()
                        && owner.GetPart<PhysicsPart>() is { Solid:true, Takeable:false })
                        return PeatWorksPalette.Post;
                    break;
            }
            return null;
        }

        // Only a bare grass receiver can use this. Check the same
        // disclosed sources as Paint and CastShade, including the far
        // row of the taller snags. The cache lasts one paint pass.
        internal bool OpenTurf(Zone zone,int x,int y)
        {
            for (int row=-1; row<=(copse ? 1 : 2); row++)
            for (int dx=-1; dx<=1; dx++)
                if (SourceAt(zone,x+dx,y+row).kind!=Source.None) return false;
            return true;
        }

        private (Source kind, float strength) SourceAt(Zone zone, int x, int y)
        {
            if ((uint)x >= Zone.Width || (uint)y >= Zone.Height) return (Source.None, 0f);
            ref var entry = ref sources[y * Zone.Width + x];
            if (entry.kind != Source.Unknown) return entry;
            var owner = VisibleSource(zone,x,y,grove ? "Tree" : null);
            if (owner != null)
            {
                if (grove)
                {
                    if (!FlatPixelGrovelandsMaterialsCatalog.HasWoodlandCrown(owner,zone,x,y))
                        return entry=(Source.None,0f);
                    if (HasElderSite && x==elderSite.x && y==elderSite.y && EnsureElders())
                        return entry=(Source.Elder,1f);
                    var mark = GrovelandsLandmarks.Read(owner);
                    if (mark == GroveLandmark.Bells)
                    {
                        bellTree = owner;
                        alarmed = GrovelandsLandmarks.Alarmed(zone, zone.GetCell(x,y), bellObserver);
                        if (alarmed) mark = GroveLandmark.Alarm;
                    }
                    if (mark != GroveLandmark.None) markedTree = (x,y,mark);
                    return entry=GroveCrownSpace(zone,x,y) && leafSlices[(y-1)*Zone.Width+x] is not (>0 and <=6)
                        ? (Source.Crown,1f) : (Source.None,0f);
                }
                if (zone.ZoneID==MorrowfastSceneRuntime.ZoneID && owner.BlueprintName=="TepuiStone"
                    && FlatPixelSettlementGroundCatalog.MorrowfastRole(owner)==MorrowfastSceneRuntime.WallName)
                    return entry = (Source.Wall, 1f);
                if ((zone.ZoneID is Ledger or SumpholdCompositionPlan.ZoneID or CinderholdCompositionPlan.ZoneID) && owner.BlueprintName=="SandstoneWall"
                    && PlainForm(owner, "#") && FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(owner,x,y)>=0)
                    return entry = (Source.Wall, 1f);
                if (owner.BlueprintName == "StoneWall" && Native(zone,x,y,owner))
                    return entry = (Source.Wall, 1f);
                if (zone.ZoneID==Spivenor && owner.BlueprintName=="Tree"
                    && FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner) && CrownSpace(zone,x,y))
                    return entry = (Source.Crown, 1f);
                if (owner.BlueprintName == "DeadTree" && Native(zone,x,y,owner))
                    return entry = (Source.Tree, 1f);
                if (owner.BlueprintName == "Reeds" && Native(zone,x,y,owner))
                    return entry = (Source.Reeds, 1f);
                if (marsh && owner.BlueprintName is "Campfire" or "BoatHookPost")
                {
                    var shape=FerryBody(owner);
                    if (shape==PeatWorksPalette.LandingPost) return entry=(Source.Mooring,1f);
                    if (shape==PeatWorksPalette.WoodFire)
                        return entry=(Source.Fire,Evening && WarmLamp(zone,owner,out var fire) ? fire : 0f);
                }
                if (wornLanes!=null && (owner.BlueprintName=="SoddenRouteNotice" || owner.BlueprintName=="SoddenPassagePost")
                    && Landmark(owner,zone) is int icon)
                    return entry = (icon==PeatWorksPalette.Post ? Source.Post : Source.Notice, 1f);
                float strength=0;
                bool lit=Evening && WarmLamp(zone,owner,out strength);
                // A walking body takes the foreground, but PaintStand still
                // draws the live reeds. Resolve their dry skirts from this
                // pass, independent of which neighbor is painted first.
                if (marsh && (owner.HasTag("Player") || owner.HasTag("Creature")) &&
                    !owner.HasTag("Corpse") && !owner.HasTag("Item") &&
                    zone.GetCell(x,y) is { IsInterior:false } cell && OpenFen(zone) && ReedUnderfoot(zone,cell)!=null &&
                    WorldResourceActions.DisclosedGroundOccupant(owner,zone,cell))
                    return entry = lit ? (Source.LitReeds,strength) : (Source.Reeds,1f);
                if (lit) return entry=(Source.Lamp,strength);
            }
            return entry = (Source.None, 0f);
        }

        private static bool Native(Zone zone, int x, int y, Entity owner)
            => FlatPixelSoddenTravelCatalog.ForegroundFrame(owner, zone.TileState.Get(x, y), x, y) >= 0;

        private static int? ShelterFurniture(Zone zone, Entity owner, int x, int y)
        {
            // The shelter's woodwork belongs to its furnished stone interior.
            // Outside it, including on bare ground, retain the shared body.
            if (zone.ZoneID!=SoddenDistrictPlan.StopZoneID || owner.BlueprintName is not ("Bed" or "Chair"))
                return null;
            var cell=zone.GetCell(x,y);
            foreach(var floor in cell.Objects)
                if (floor?.BlueprintName=="StoneFloor" && FlatPixelFallbackCatalog.CurrentOwner(zone,cell,floor,out _))
                    return QuayProp(zone,owner);
            return null;
        }

        // Follow the public source location, never the presence or contents of a shipment.
        internal static readonly string OilCut = RegionalSituations.Find("sumphold-oil").SourceZoneId;

        private static int? CutSubject(Zone zone,Entity owner)
        {
            if (owner?.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null } body
                || body.ParentEntity!=owner || owner.HasTag("Item") || owner.HasTag("Corpse")) return null;
            // A sealed sack has no container and is portable. Neither fact changes
            // its shape. Only inspect its disclosed body, never its cargo or tags.
            if (owner.BlueprintName=="Sack" && PlainForm(owner,"u") && !owner.HasTag("Creature")
                && owner.GetPart<DestructiblePart>() is not { Gone:true }) return PeatWorksPalette.Bag;
            if (body.Takeable) return null;
            return owner.BlueprintName switch
            {
                "Reedfrog" when PlainForm(owner,"f") && owner.HasTag("Creature") => PeatWorksPalette.ReedFrog,
                "Viper" when PlainForm(owner,"~") && owner.HasTag("Creature") => PeatWorksPalette.Adder,
                "Greatdew" when FlatPixelGreatdewCatalog.HasNativeForm(owner) => PeatWorksPalette.Dew,
                "HollowLog" when PlainForm(owner,"=") && owner.HasPart<ContainerPart>()
                    && HasMarshGrass(zone,owner) => PeatWorksPalette.Log,
                "Crate" or "WoodenBarrel" => QuayProp(zone,owner),
                _ => null
            };
        }

        // The mossy log is a treatment of a grassy bank. In a bare room,
        // keep the shared log in both the world and the reader.
        static bool HasMarshGrass(Zone zone,Entity owner)
        {
            var cell=zone.GetEntityCell(owner);
            if (cell==null || !cell.Explored || !cell.IsVisible) return false;
            foreach (var floor in cell.Occupants)
                if (floor.BlueprintName=="Grass" && FlatPixelFallbackCatalog.CurrentOwner(zone,cell,floor,out _)
                    && FlatPixelSillRiverCatalog.OrdinaryGrass(floor)) return true;
            return false;
        }

        internal Sprite ResidentPortrait(Zone zone,Entity owner,int x,int y,FlatPixelGreyboxCatalog catalog)
        {
            if (!Supports(zone) || owner==null || !ReferenceEquals(VisibleSource(zone,x,y),owner)) return null;
            if (zone.ZoneID==LampwellMouth && LampwellBody(zone,x,y,owner) is int lamp)
                return At(lamp).sprite;
            if (zone.ZoneID==CinderholdCompositionPlan.ZoneID && TownSubject(zone,owner) is int town)
                return At(town).sprite;
            if (grove && zone==glade && FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(zone)
                && catalog.TryResolvePresentation(zone,x,y,out var subject)
                && !subject.Remembered && subject.Owner==owner && (subject.NativeForeground || GroveProp(owner))
                && GrovePlant(zone,x,y,owner,subject.GroundTile is FlatPixelGrovelandsMaterialsCatalog.FenTile) is int plant)
                return At(plant).sprite;
            if (FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone))
            {
                if ((owner.BlueprintName is "BrinePool" or "PeatBog") && FieldPool(zone,x,y,owner) is int pool)
                    return At(pool).sprite;
                return FieldBody(owner,x,y) is int frame ? At(frame).sprite : null;
            }
            var body=PeatWorksFigures.LocalBody(zone,owner);
            if (body!=0) return At(PeatWorksPalette.Residents+body-PeatWorksFigures.Watch).sprite;
            if (owner.BlueprintName=="VineWall" && zone.ZoneID!=SumpholdCompositionPlan.ZoneID
                && VineFrame(zone,x,y,owner) is int wall) return At(wall).sprite;
            if (zone.ZoneID==Ledger && LedgerProp(zone,owner,x,y) is int item) return At(item).sprite;
            if ((zone.ZoneID is Ledger or SumpholdCompositionPlan.ZoneID or QuietDoor) && QuayProp(zone,owner) is int fixture)
                return At(fixture).sprite;
            if (zone.ZoneID==Spivenor && SpireBody(zone,x,y,owner) is int spire) return At(spire).sprite;
            if (JoinedBank(zone,x,y,owner) is int bank) return At(bank).sprite;
            if (owner.BlueprintName=="CreatureCorpse" && zone.ZoneID is not (Ledger or SumpholdCompositionPlan.ZoneID)
                && FerryBody(owner) is int remains) return At(remains).sprite;
            bool wild=zone.ZoneID==QuietDoor || zone.ZoneID==Spivenor || IsMarsh(zone.ZoneID);
            if (wild && MarshPortrait(zone,owner,x,y) is int portrait) return At(portrait).sprite;
            if ((zone.ZoneID==OilCut || wild) && CutSubject(zone,owner) is int field) return At(field).sprite;
            if (ShelterFurniture(zone,owner,x,y) is int furniture) return At(furniture).sprite;
            return null;
        }

        internal static bool CoversLandmark(Zone zone,int x,int y)
        {
            if (zone.ZoneID!=SoddenDistrictPlan.CrossingZoneID && zone.ZoneID!=SoddenDistrictPlan.StopZoneID)
                return false;
            var cell=zone.GetCell(x,y);
            if (cell==null || !cell.IsVisible || !cell.Explored) return false;
            var owner=VisibleSource(zone,x,y);
            if (owner!=null && Landmark(owner,zone)!=null) return true;
            if (y+1>=Zone.Height) return false;
            var below=VisibleSource(zone,x,y+1);
            if (below!=null && Landmark(below,zone) is PeatWorksPalette.Post or PeatWorksPalette.Notice) return true;
            var left=x>0 ? VisibleSource(zone,x-1,y+1) : null;
            return left!=null && Landmark(left,zone)==PeatWorksPalette.Post;
        }

        // The last equal layer wins just as in the catalog.
        internal static Entity VisibleSource(Zone zone, int x, int y, string requireBlueprint=null)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null || !cell.IsVisible || !cell.Explored || cell.ParentZone != zone
                || cell.X != x || cell.Y != y) return null;
            // Only reject a sole occupant. For piles, a higher layer can hide
            // a perfectly valid candidate. Resolve that case exactly as usual.
            var occupants=cell.Occupants;
            if (requireBlueprint!=null && occupants.Count==1 && occupants[0]?.BlueprintName!=requireBlueprint)
                return null;
            Entity top = null;
            int layer = int.MinValue;
            foreach (var candidate in occupants)
            {
                if (!FlatPixelFallbackCatalog.CurrentOwner(zone, cell, candidate, out var render)
                    || render.RenderLayer < layer) continue;
                top = candidate;
                layer = render.RenderLayer;
            }
            return top;
        }

        internal static bool WarmLamp(Zone zone, Entity owner, out float strength, bool includeOpenFlame=false)
        {
            strength = 0f;
            var light = owner.GetPart<LightSourcePart>();
            if (light == null || light.ParentEntity != owner || !light.Enabled || light.Radius < 1
                || !(light.Intensity > 0) || !float.IsFinite(light.Intensity)) return false;
            if (owner.GetPart<PlaceConditionLightPart>() is { } lamp &&
                (!lamp.TryReadState(zone, out bool lit) || !lit)) return false;
            strength = Mathf.Clamp01(light.Intensity);
            if(includeOpenFlame && owner.BlueprintName=="UntendedFire")
                return owner.GetPart<ThermalPart>()?.IsAflame==true;
            return light.LightColor == "&Y" || light.LightColor == "&y"
                || light.LightColor == "&R" || light.LightColor == "&r"
                || owner.HasPart<TorchLightPart>() || owner.HasPart<CampfirePart>();
        }
    }
}
