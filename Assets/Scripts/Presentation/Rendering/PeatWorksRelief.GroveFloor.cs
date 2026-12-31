using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private readonly Texture2D groveGrass = Resources.Load<Texture2D>(FlatPixelGrovelandsMaterialsCatalog.GroundResourcePath);
        private readonly HashSet<int> mendleaf = new HashSet<int>();
        private readonly GroveImprint forestBed = new();
        internal GroveImprint FloorPrint => grove && glade!=null ? forestBed : null;
        bool UseSourceBowl => FloorPrint?.Clearing.z==1 && !PeatWorksPalette.PolishedGrove;
        private int[] duff;
        private GrovelandsCompositionPlan.Bed[] groveBeds;
        private bool youngGrove;
        private List<(int x, int y)> naveColumns;
        private int heavyTurn;
        private (int x,int y)? leadingFan;
        private readonly Tile[] forestFrames = new Tile[4];
        private Zone glade;
        private int gladeSeed;
        private bool raining;
        private int showerWindow = -1;

        // A corner belongs to all four adjoining cells. The old floor and
        // authored mouths use whole tiles for roads. New woodland carries
        // individual tracks on GroveImprint over a continuous bed of moss.
        private void PrepareGrove(Zone zone)
        {
            var manager = WorldLocationContext.For(zone);
            int seed = manager.WorldSeed;
            if (glade == zone && gladeSeed == seed) return;
            // An underground chamber has a root mat, never an invented surface trail.
            if (FlatPixelGrovelandsMaterialsCatalog.IsBelowSurface(zone))
            {
                glade = null;
                youngGrove = false;
                naveColumns = null;
                heavyTurn = 0;
                leadingFan = null;
                groveBeds = null;
                return;
            }
            // Authored mouths bypass wilderness. A single broad way to
            // the east is the only shared opening in the physical rim.
            bool mouth = FlatPixelSiteAdmission.IsGroveSinkholeFloor(zone);
            var plan = mouth ? null : GrovelandsCompositionPlan.ForFloor(zone, seed);
            var (mx,my,_) = WorldMap.FromZoneID(zone.ZoneID);
            bool tiledWay = mouth || !plan.Site.Current;
            bool Track(int x,int y) => mouth ? x>=52 && y>=11 && y<=13 : plan.IsApproach(x,y);
            const int stride = Zone.Width + 1;
            System.Span<byte> corners = stackalloc byte[stride * (Zone.Height + 1)];
            for (int y=0; y<=Zone.Height; y++)
            for (int x=0; x<=Zone.Width; x++)
            {
                int a = Mathf.Max(0,x-1), b = Mathf.Min(Zone.Width-1,x);
                int c = Mathf.Max(0,y-1), d = Mathf.Min(Zone.Height-1,y);
                int count = tiledWay ? (Track(a,c)?1:0) + (Track(b,c)?1:0)
                    + (Track(a,d)?1:0) + (Track(b,d)?1:0) : 0;
                // Light grass fringes the track. Larger shaded patches interrupt the glades.
                int wx=mx*Zone.Width+x, wy=my*Zone.Height+y;
                int patch=Pattern((wx+wy/4)/5,(wy+wx/6)/3);
                bool cool=patch < 9 || (mouth ? patch<16 : plan.Canopy(x,y)>.56) && patch < 26;
                corners[y*stride+x]=(byte)(count==4 ? 2 : count>0 || !cool ? 1 : 0);
            }
            duff ??= new int[Zone.Width*Zone.Height];
            for (int y=0; y<Zone.Height; y++)
            for (int x=0; x<Zone.Width; x++)
            {
                int i=y*stride+x;
                int code = corners[i]+3*corners[i+1]+9*corners[i+stride]+27*corners[i+stride+1];
                duff[y*Zone.Width+x]=PeatWorksPalette.MossFrame(code,Pattern(x+mx*Zone.Width,y+my*Zone.Height));
            }
            // A committed lair stands on a wilderness address but replaces
            // its formation. Leave the den and nest free of borrowed field marks.
            if (LairStacks.IsCommittedSurface(manager, zone, BiomeType.Grovelands)) plan=null;
            youngGrove=plan?.Character=="young fringe";
            naveColumns = plan?.Site.Layout == GroveLayout.Cathedral ? plan.Spring?.Columns : null;
            heavyTurn=plan==null ? 0 : (mx+my)%2==0 ? 3 : 9;
            leadingFan=plan?.Site.Current==true && plan.Wall?.Shelves.Count>0
                ? plan.Wall.LeadingFan() : null;
            groveBeds=plan?.BedCount>0 ? new GrovelandsCompositionPlan.Bed[plan.BedCount] : null;
            if (groveBeds!=null)
                for(int j=0;j<groveBeds.Length;j++) groveBeds[j]=plan.GetBed(j);
            forestBed.Prepare(plan, CairnSite(zone));
            glade=zone;
            PrepareElder(zone,plan);
            gladeSeed=seed;
            showerWindow=-1;
        }

        Entity bellTree, bellObserver;
        bool alarmed;

        // Track only a previously drawn bell tree. A hulk may leave or die
        // away from the camera without moving the player or the tree.
        internal void CheckGroveChanges(Zone zone, ZoneRenderer renderer)
        {
            if (!grove || zone!=glade) return;
            CheckListeners(zone,renderer);
            if (bellTree != null)
            {
                var cell = zone.GetEntityCell(bellTree);
                if (cell == null || !cell.IsVisible || !cell.Explored) bellTree = null;
                else if (alarmed != GrovelandsLandmarks.Alarmed(zone, cell, renderer.PlayerEntity))
                {
                    // Only a live, visible source will register again on repaint.
                    // A covered or transformed tree must not keep dirtying the grid.
                    bellTree = null;
                    renderer.MarkCellDirty(cell, "Grove bells");
                    for (int dx = -1; dx <= 1; dx++)
                        renderer.MarkCellDirty(cell.X + dx, cell.Y - 1, "Grove bells");
                }
            }
            if (!RefreshRain(zone)) return;
            foreach (int cell in mendleaf)
                renderer.MarkCellDirty(cell%Zone.Width,cell/Zone.Width,"Mendleaf.Rain");
        }

        private bool RefreshRain(Zone zone)
        {
            int tick=WorldClock.CurrentTick, window=tick/RegionalWeather.WindowTicks;
            if (showerWindow==window) return false;
            showerWindow=window;
            bool wet=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion).Raining;
            if (raining==wet) return false;
            raining=wet;
            return true;
        }

        // A spreading crown can appear on the far side of a sight change.
        // Ask its real source before retaining an adjacent square of moss.
        internal bool OpenMoss(Zone zone,Cell cell,Tile original,out Tile ground)
        {
            int x=cell.X,y=cell.Y;
            ground=original;
            if (!grove || glade!=zone || leafSlices[y*Zone.Width+x]!=0 ||
                forestBed.InsideFan(x,y+1) || OverheadRoot(zone,x,y+1)>=0) return false;
            GroveGround(zone,x,y,original,ref ground);
            return ground is ForestFloorTile { Stone:false };
        }

        private void GroveGround(Zone zone,int x,int y,Tile original,ref Tile ground)
        {
            if (original is null || glade != zone) return;
            // Most cells use the same four source tiles. Avoid crossing into
            // Unity to read the sprite and texture again for every grass cell.
            if (!ReferenceEquals(original,forestFrames[0]) && !ReferenceEquals(original,forestFrames[1])
                && !ReferenceEquals(original,forestFrames[2]) && !ReferenceEquals(original,forestFrames[3]))
            {
                if (!groveGrass || !original || !original.sprite || original.sprite.texture!=groveGrass) return;
                int slot=(int)original.sprite.rect.x/16;
                if ((uint)slot<forestFrames.Length)forestFrames[slot]=original;
            }
            if (zone.TileState.Get(x,y) is not { IsEmpty:false })
                ground=atlas.GroveFloor(duff[y*Zone.Width+x], x, y, Step);
        }

        private static bool Herb(Entity owner) =>
            owner.GetPart<RenderPart>() is { Visible:true, RenderString:"\"", RenderLayer:4 } render
            && render.ParentEntity==owner && string.IsNullOrEmpty(render.VisualID)
            && string.IsNullOrEmpty(render.VisualVariant) && string.IsNullOrEmpty(render.GlyphVariants)
            && FlatPixelOpeningArtCatalog.ValidWorksHarvest(owner,"MendleafSprig");

        private static bool GrovePlot(Entity owner)
        {
            if (owner.BlueprintName is not ("ChoirwickCrop" or "SourmantleCrop")) return false;
            if (owner.GetPart<CropPart>() is not { GrowthStage:>=0 and <=2, HarvestAtMaturity:true,
                    MoistureTicks:>=0 } crop || crop.ParentEntity!=owner
                || owner.GetPart<PhysicsPart>() is not { Solid:false, Takeable:false,
                    InInventory:null, Equipped:null } physics || physics.ParentEntity!=owner
                || owner.HasTag("Creature") || owner.HasTag("Item") || owner.HasTag("Player")
                || !PlainForm(owner,crop.GrowthStage==0?".":crop.GrowthStage==1?";":"T")) return false;
            var species=BiomeCropCatalog.ByBlueprint(owner.BlueprintName);
            return species!=null && species.CropBlueprint==owner.BlueprintName
                && crop.YieldBlueprint==species.YieldBlueprint;
        }

        // Restrict these pieces to the living allotment. Resolve the real
        // owner's state, including rain's settling interval, on a local repaint.
        private static int? AllotmentPiece(Entity e)
        {
            var z=e.SpatialZone;
            if(z?.ZoneID!=RepairCultivationSite.ZoneID ||
                e.GetPart<PhysicsPart>() is not {InInventory:null,Equipped:null} p || p.ParentEntity!=e ||
                e.HasTag("Creature") || e.HasTag("Player") || e.HasPart<SpatialFootprintPart>()) return null;
            switch(e.BlueprintName)
            {
                case "Signpost" when e.GetProperty(RepairCultivationSite.RoleKey)=="notice" &&
                    e.ID==RepairCultivationSite.AnchorID && PlainForm(e,"I"):
                    return PeatWorksPalette.AllotNotice;
                case "RepairLinedWell":
                case "RepairRopeWell":
                    var well=e.GetPart<WellPart>();
                    bool hoist=e.BlueprintName=="RepairRopeWell";
                    if(!PlainForm(e,"O") || well?.ParentEntity!=e || p.Takeable ||
                       e.GetPart<RepairablePart>() is not {PortableEquipment:false} repair || repair.ParentEntity!=e ||
                       repair.RecipeId!=(hoist?"rope-well-line":"clay-well-lining"))return null;
                    return PeatWorksPalette.AllotWell+(hoist?3:0)+(!well.IsUsable?0:well.HasWater?1:2);
                case "RepairWoodenGate":
                    var door=e.GetPart<DoorPart>();
                    if(door?.ParentEntity!=e || !PlainForm(e,door.IsClosed?"+":"/") || p.Takeable ||
                       e.GetPart<RepairablePart>() is not {RecipeId:"timber-gate-frame",PortableEquipment:false} gate ||
                       gate.ParentEntity!=e)return null;
                    return PeatWorksPalette.AllotGate+(!gate.Repaired?0:door.IsClosed?1:2);
                case "CampAwning" when PlainForm(e,"^") &&
                    e.GetPart<RainCollectorPart>() is { } cloth && cloth.ParentEntity==e &&
                    cloth.Anchor?.ID==RepairCultivationSite.AnchorID:
                    return PeatWorksPalette.AllotCloth+(cloth.PublicClothAppearance(z).Glyph switch
                        { "v"=>1, "_"=>2, "="=>3, _=>0 });
                case "RainClaySeam":
                case "RainFallenSealbark":
                    if(!PlainForm(e,"_") || e.GetPart<HarvestablePart>() is not RainSeamHarvestPart seam ||
                        seam.ParentEntity!=e || seam.YieldBlueprint!=RainClaySeamSite.YieldFor(e.BlueprintName))return null;
                    var face=seam.Appearance(z);
                    if(face.Glyph==null)return null;
                    int stage=face.Glyph=="-"?3:face.Glyph=="_"?0:face.Color=="&y"?2:1;
                    return (seam.PreparesWetClay?PeatWorksPalette.AllotClay+2:PeatWorksPalette.AllotWood+1)+stage;
                case "RepairClayBank": case "RepairCordBundle": case "RepairTimberPile": case "DryClaySpoilHeap":
                    if(p.Takeable || e.GetPart<HarvestablePart>() is not {Harvested:false} h || h.ParentEntity!=e)return null;
                    return (e.BlueprintName,h.YieldBlueprint) switch
                    {
                        ("RepairClayBank","FireClay") when PlainForm(e,"~")=>PeatWorksPalette.AllotClay,
                        ("RepairCordBundle","KnotflaxCord") when PlainForm(e,"~")=>PeatWorksPalette.AllotCord,
                        ("RepairTimberPile","SalvagedTimber") when PlainForm(e,"=")=>PeatWorksPalette.AllotWood,
                        ("DryClaySpoilHeap","DryClaySpoil") when PlainForm(e,":")=>PeatWorksPalette.AllotClay+1,
                        _=>null
                    };
                default:return null;
            }
        }

        private static int WoodlandProp(Entity owner) => owner.BlueprintName switch
        {
            "SmithAnvil" when PlainForm(owner,"n") && owner.GetPart<PhysicsPart>() is
                { Solid:true, Takeable:false, InInventory:null, Equipped:null } iron && iron.ParentEntity==owner
                => PeatWorksPalette.StumpAnvil,
            "Warhammer" when PlainForm(owner,"T") && owner.GetPart<PhysicsPart>() is
                { Takeable:true, InInventory:null, Equipped:null } haft && haft.ParentEntity==owner
                && owner.GetPart<MeleeWeaponPart>()?.ParentEntity==owner
                => PeatWorksPalette.DroppedHammer,
            "Bedroll" when PlainForm(owner,"=") && owner.GetPart<BedPart>()?.ParentEntity==owner
                => PeatWorksPalette.GathererRoll,
            "WaysiteNoteGatherer1" or "WaysiteNoteGatherer2" when PlainForm(owner,"?")
                && owner.GetPart<ReadableDocumentPart>()?.ParentEntity==owner
                => PeatWorksPalette.GathererLetter,
            _ => -1
        };

        private static bool GroveProp(Entity owner)
            => WoodlandProp(owner)>=0 || AllotmentPiece(owner).HasValue || FlatPixelGrovelandsMaterialsCatalog.WallPlant(owner) || owner.BlueprintName=="MendleafPlant" || HasBeam(owner) || GrovePlot(owner)
                || owner.BlueprintName=="WovenDoll" && PlainForm(owner,"i") && owner.HasTag("Item")
                || owner.BlueprintName=="HollowLog" && PlainForm(owner,"=") && owner.HasPart<ContainerPart>();

        // Respect the same visible, topmost remnant as the foreground and the
        // examiner. A covered row and a never-seen row both end the strand.
        private static bool VisibleBed(Zone zone,int x,int y)
        {
            var bed=VisibleSource(zone,x,y);
            return bed?.BlueprintName is "CompostRow" or "CompostCache"
                && FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(bed,zone,zone.GetCell(x,y),x,y)>=0;
        }

        // Check the actual disclosed body, not its floor or the generator's
        // planting plan. A cut, an occluder or fog can end a strand.
        private static bool LiveShelf(Zone zone,int x,int y)
        {
            var body=VisibleSource(zone,x,y,"FruitingBody");
            return body?.BlueprintName=="FruitingBody"
                && FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(body,zone,zone.GetCell(x,y),x,y)>=0;
        }

        // A lobe has a real footing. Its upper half can fold down where
        // sight ends or another object, wall or stair already owns the space.
        static bool WholeFan(Zone zone,int x,int y)
        {
            var e=VisibleSource(zone,x,y,"FruitingBody");
            return e?.BlueprintName=="FruitingBody" &&
                e.GetPart<DestructiblePart>() is { } hp && hp.HP>hp.MaxHP/2 &&
                FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(e,zone,zone.GetCell(x,y),x,y)>=0;
        }

        int GreatFanFrame(Zone zone,int x,int y,bool above)
        {
            if (PeatWorksPalette.PolishedGrove || glade!=zone || !forestBed.InsideFan(x,y)) return -1;
            if (above && !WholeFan(zone,x,y)) return -1;
            var north=zone.GetCell(x,y-1);
            if (north is not { IsVisible:true, Explored:true, IsInterior:false } ||
                zone.TileState.Get(x,y-1) is { IsEmpty:false } ||
                zone.UpperLayout!=null && (zone.UpperLayout.TrySupport(x,y-1,out _) ||
                    zone.UpperLayout.TryStair(x,y-1,out _))) return -1;
            var cover=VisibleSource(zone,x,y-1);
            if (cover!=null && cover.BlueprintName!="Grass" && !cover.HasTag("Creature")
                && !cover.HasTag("Player")) return -1;
            var fan=forestBed.GreatFan;
            int i=x-fan.x;
            bool left=i!=0 && !WholeFan(zone,x-1,y);
            bool right=i!=fan.width-1 && !WholeFan(zone,x+1,y);
            if (left && right) return -1;
            return PeatWorksPalette.CorbelFrame(fan.width,i,above,left ? 1 : right ? 2 : 0);
        }

        // Same admission as the stone reader. The rendering pass only
        // selects materials for disclosed owners on the current visit.
        static int CairnSite(Zone zone) => zone.ZoneID switch
        {
            "Overworld.5.4.0"=>0, "Overworld.4.6.0"=>1, "Overworld.2.7.0"=>2, _=>-1
        };

        // Both heights use the same decay sequence. A plan can select a
        // material only after a visible row or a real pocket owns the tile.
        private int BedFrame(int x,int y,int links,bool pocket)
        {
            if (!PeatWorksPalette.PolishedGrove && FloorPrint?.Clearing.z == 4)
                return pocket ? PeatWorksPalette.TendedPocket + links
                    : PeatWorksPalette.TendedBed + PeatWorksPalette.CourseCount * links + forestBed.Tilth(x,y);
            if (pocket) return PeatWorksPalette.Pocket + links;
            int stage=-1;
            if(groveBeds!=null)
                foreach(var bed in groveBeds)
                    if(bed.Contains(x,y)) { stage=bed.Stage; break; }
            int n=Pattern(x,y);
            int remnant=stage switch
            {
                // Keep the most conspicuous remnants at local low
                // points in the noise. Never line up a row of shoes.
                0 when n<9 && n<Pattern(x-1,y) && n<Pattern(x+1,y) => n<4 ? 1 : 4,
                0 => n>=19 ? 2 : 0,
                1 when n<11 && n<Pattern(x-1,y) && n<Pattern(x+1,y) => n<5 ? 3 : 6,
                1 => n>23 ? 5 : n<17 ? 2 : 0, // shells in mycelium
                2 => n<18 ? 7 : n<29 ? 5 : 2,           // almost black humus
                _ => n%8
            };
            return PeatWorksPalette.RaisedBed+8*links+remnant;
        }

        // Only a matched pair in a living nave. Check the same foreground
        // admission as LiveShelf. If one end is damaged, dark or no longer
        // in sight, each survivor reverts to its own free-standing drawing.
        private int? PairedColumn(Zone zone, int x, int y)
        {
            if (PeatWorksPalette.PolishedGrove || naveColumns == null || !naveColumns.Contains((x, y))) return null;
            int other = naveColumns.Contains((x, y + 1)) ? y + 1 : y - 1;
            if (!naveColumns.Contains((x, other))) return null;
            int north = Mathf.Min(y, other);
            var post = VisibleSource(zone, x, other, "MycelialColumn");
            if (post?.BlueprintName != "MycelialColumn"
                || post.GetPart<DestructiblePart>() is not { } health || health.HP <= health.MaxHP / 3
                || post.GetPart<LightSourcePart>() is not { Enabled: true, Radius: > 0, Intensity: > 0 } glow
                || !float.IsFinite(glow.Intensity)
                || FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(post,zone,zone.GetCell(x,other),x,other)<0)
                return null;
            int form = Pattern(x, north) % 3;
            return PeatWorksPalette.PipeFrame(form, y != north);
        }

        private int? GrovePlant(Zone zone,int x,int y,Entity owner,bool inWater)
        {
            if(owner.BlueprintName=="SinkholeLip" && CairnSite(zone) is int site && site>=0 &&
                SpireBody(zone,x,y,owner) is int rock)
                return PeatWorksPalette.CairnLip+site*32+(rock-PeatWorksPalette.Rim)%32;
            int prop=WoodlandProp(owner);
            if(prop>=0) return prop==PeatWorksPalette.GathererRoll ? prop+(Pattern(x,y)&1) : prop;
            if(AllotmentPiece(owner) is int tool) return tool;
            int v=(Pattern(x,y/3)+3*y)%8;
            switch(owner.BlueprintName)
            {
                case "WovenDoll" when zone.ZoneID==OverworldZoneManager.WovenDollZoneID && GroveProp(owner):
                    var column=VisibleSource(zone,x-1,y,"MycelialColumn");
                    return PeatWorksPalette.WovenFigure+(column?.BlueprintName=="MycelialColumn" &&
                        FlatPixelGrovelandsMaterialsCatalog.ForegroundFrame(column,zone,zone.GetCell(x-1,y),x-1,y)>=0 ? 1 : 0);
                case "HollowLog" when GroveProp(owner) && HasMarshGrass(zone,owner):
                    return PeatWorksPalette.ChoirLog;
                case "VineWall":
                    return VineFrame(zone,x,y,owner)-PeatWorksPalette.Hurdle+PeatWorksPalette.Briar;
                case "Bush":
                    return PeatWorksPalette.Fern+v;
                case "ChoirTendril":
                    return Speaker(owner,inWater);
                case "SteamVent":
                    return PeatWorksPalette.FenVent+(v&1);
                case "ChoirIronVein":
                    return PeatWorksPalette.Outcrop;
                case "BloomingFruitingBody" when FlatPixelGrovelandsMaterialsCatalog.WallPlant(owner):
                    int life=owner.GetPart<DestructiblePart>().HP;
                    return PeatWorksPalette.BloomCup+3*(life<=2?2:life<=4?1:0)+v%3;
                case "DryBrush" when FlatPixelGrovelandsMaterialsCatalog.WallPlant(owner):
                    return PeatWorksPalette.KindlingTuft+v%4+(owner.GetPart<DestructiblePart>()?.HP<=2?4:0);
                case "FruitingBody":
                    var shelf=owner.GetPart<DestructiblePart>();
                    int joins=(LiveShelf(zone,x,y-1)?1:0) | (LiveShelf(zone,x+1,y)?2:0)
                        | (LiveShelf(zone,x,y+1)?4:0) | (LiveShelf(zone,x-1,y)?8:0);
                    if(shelf.HP<=shelf.MaxHP/2) return PeatWorksPalette.CutShelf+joins;
                    if (!PeatWorksPalette.PolishedGrove && FloorPrint?.Clearing.z == 3)
                    {
                        int large=GreatFanFrame(zone,x,y,false);
                        if (large>=0) return large;
                        return PeatWorksPalette.GillFrame(forestBed.ShelfProfile(x,y), joins);
                    }
                    if (!PeatWorksPalette.PolishedGrove && FloorPrint?.Clearing.z == 2 && joins != 0)
                        return PeatWorksPalette.GillFrame(forestBed.ShelfProfile(x,y), joins);
                    if(joins==0) return PeatWorksPalette.Fan+v;
                    int cap=joins==heavyTurn ? 3 : Pattern(x,y)%3;
                    if (leadingFan is {} fan && !PeatWorksPalette.PolishedGrove)
                    {
                        // The taper is material, never connectivity. Only
                        // currently visible neighbors can make a continuous lip.
                        int steps=Mathf.Abs(fan.x-x)+Mathf.Abs(fan.y-y);
                        cap=steps==0 ? 3 : steps==1 ? 2 : steps==2 ? 0 :
                            (x+2*y+Pattern(x/3,y/3))%3==0 ? 0 : 1;
                    }
                    return PeatWorksPalette.Braid+16*cap+joins;
                case "CompostRow":
                case "CompostCache":
                    int ends=(VisibleBed(zone,x-1,y)?1:0) | (VisibleBed(zone,x+1,y)?2:0);
                    return BedFrame(x,y,ends,owner.BlueprintName=="CompostCache");
                case "FallenBeam" when HasBeam(owner):
                    return PeatWorksPalette.Beam;
                case "ChoirwickCrop" or "SourmantleCrop" when GrovePlot(owner):
                    return (owner.BlueprintName=="ChoirwickCrop"?PeatWorksPalette.Wick:PeatWorksPalette.Fold)
                        +owner.GetPart<CropPart>().GrowthStage;
                case "MycelialColumn":
                    // Clumps share a strong spire, with low, folded forms
                    // between them on the open fringe.
                    int form=youngGrove && (x+2*y)%5>=2 ? 3 : v%PeatWorksPalette.ColumnForms;
                    var live=owner.GetPart<LightSourcePart>();
                    var structure=owner.GetPart<DestructiblePart>();
                    if(structure==null || live==null)return null;
                    if(structure.HP<=structure.MaxHP/3) return PeatWorksPalette.SplitPillar+form;
                    return live.Enabled && live.Radius>0 && live.Intensity>0 && float.IsFinite(live.Intensity)
                        ? PairedColumn(zone,x,y) ?? PeatWorksPalette.Pillar+form*PeatWorksPalette.PulseFrames
                        : PeatWorksPalette.ColdPillar+form;
                case "GroveSeep":
                    if(owner.GetPart<LiquidPoolPart>() is not { } source)return null;
                    if (inWater && UseSourceBowl)
                        return source.Volume>0 ? PeatWorksPalette.RisingWater : PeatWorksPalette.StillWater;
                    return source.Volume>0 ? PeatWorksPalette.Seep : PeatWorksPalette.QuietSeep;
                case "GroveSign":
                    return PeatWorksPalette.LivingSign;
                case "WineLeafSundew":
                    return PeatWorksPalette.Sundew+3*(v%4);
                case "GroveRedGrowth":
                    return PeatWorksPalette.RedFruit+v%4;
                case "MendleafPlant" when Herb(owner):
                    var cell=zone.GetCell(x,y);
                    bool fold=raining && !cell.IsInterior && leafSlices[y*Zone.Width+x]==0
                        && !ShadePart.VisibleFixtureFromAbove(zone,cell);
                    return PeatWorksPalette.HealingLeaf+v%4+(fold?4:0);
                default: return null;
            }
        }
    }
}
