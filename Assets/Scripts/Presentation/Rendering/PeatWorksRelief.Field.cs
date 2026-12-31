using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        private bool fields,fieldStrips,hedgerow,oldRoad,flowerMeadow,fallow,riverMeadow;
        private readonly Texture2D stopSheet=Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.AnchorsResourcePath);
        private readonly Texture2D bellSheet=Resources.Load<Texture2D>(FlatPixelEastKitchenCatalog.ResourcePath);
        private readonly Texture2D hedgeSheet=Resources.Load<Texture2D>(FlatPixelHedgeCatalog.ResourcePath);
        private readonly Texture2D orchardSheet=Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath);
        private readonly Texture2D brushSheet=Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath);
        // -1 is ordinary ground, +1 a visible bed. A cell is inspected at most
        // once per paint pass, even between four adjoining plots.
        private readonly sbyte[] fieldCells=new sbyte[Zone.Width*Zone.Height];
        private readonly Texture2D turfSheet = Resources.Load<Texture2D>(FlatPixelSillEnvelopeCatalog.EnvironmentResourcePath);
        private readonly Texture2D earthSheet = Resources.Load<Texture2D>(FlatPixelOpeningGroundCatalog.ResourcePath);

        // Broad patches, then fine marks within each patch. Neither consumes game RNG.
        internal static int FieldGrass(int x,int y)
        {
            int patch=Pattern((x+y/3)/5,(y+x/6)/4)%3;
            int variant=Pattern(x,y);
            return PeatWorksPalette.Pasture+patch*12+(variant<18 ? variant%6 : variant%12);
        }

        // A harvested row is still worked earth. A prepared bed has its own art.
        internal static int FieldEdges(Zone zone,int x,int y,sbyte[] cells)
        {
            bool Row(int u,int v)
            {
                if ((uint)u>=Zone.Width || (uint)v>=Zone.Height) return false;
                ref var state=ref cells[v*Zone.Width+u];
                if (state!=0) return state>0;
                state=-1;
                var cell=zone.GetCell(u,v);
                if (!cell.IsVisible || !cell.Explored) return false;
                foreach (var entity in cell.Occupants)
                    if (entity.BlueprintName is "CropRow" or "RipeCropRow")
                    {
                        if (FlatPixelSpreadEnvironmentCatalog.DryFieldCell(zone,u,v)) state=1;
                        break;
                    }
                return state>0;
            }
            return (Row(x,y-1)?1:0)|(Row(x+1,y)?2:0)|(Row(x,y+1)?4:0)|(Row(x-1,y)?8:0);
        }

        internal static int? FieldBody(Entity owner,int x,int y)
        {
            switch (owner?.BlueprintName)
            {
                case "RipeCropRow":
                case "CropRow":
                    if (!FlatPixelSpreadEnvironmentCatalog.IsEligibleFieldRow(owner)) return null;
                    return owner.GetPart<FieldHarvestPart>() is { Harvested:false }
                        ? PeatWorksPalette.Heads + Pattern(x,y)%3
                        : PeatWorksPalette.Stubble + Pattern(x,y)%8;
                case "Player" when PlainForm(owner,"@"): return PeatWorksPalette.Traveler;
                case "SariSnake" when PlainForm(owner,"s"): return PeatWorksPalette.Snake;
                case "Viper" when PlainForm(owner,"~"): return PeatWorksPalette.Adder;
                // Wet suppresses the ordinary fauna sprite in favor of a
                // blue glyph. Retain the live color cue on a tucked wing.
                case "Magpie" when PlainForm(owner,"b") && owner.HasTag("Creature")
                    && !owner.HasTag("Corpse") && !owner.HasTag("Item") && !owner.HasTag("Player")
                    && owner.HasPart<Body>() && owner.HasPart<BrainPart>()
                    && owner.GetPart<PhysicsPart>() is { Takeable:false, InInventory:null, Equipped:null }
                    && owner.GetPart<RenderPart>().ColorString=="&K" && owner.HasEffect<WetEffect>()
                    && owner.GetPart<StatusEffectsPart>()?.GetRenderColorOverride()=="&B":
                    return PeatWorksPalette.WetMagpie;
                case "ReedbackGrazer" when PlainForm(owner,"g") && owner.HasTag("Creature")
                    && owner.HasPart<SpreadGrazerPart>() && owner.HasPart<BrainPart>()
                    && !owner.HasTag("Corpse") && !owner.HasTag("Item")
                    && owner.GetPart<PhysicsPart>() is { Takeable:false, InInventory:null, Equipped:null }:
                    return PeatWorksPalette.Grazer;
                default: return null;
            }
        }

        // Preserve the pool underneath a traveler. Reject hidden or ambiguous
        // sources, ice and mixtures before suppressing the ordinary coating mark.
        private static int? FieldWaterBand(Zone zone,int x,int y,Entity drawingBrine=null)
        {
            var cell=zone.GetCell(x,y);
            if (cell==null || !cell.Explored || !cell.IsVisible) return null;
            Entity pool=null;
            bool grass=false;
            foreach (var e in cell.Occupants)
            {
                if (!FlatPixelFallbackCatalog.CurrentOwner(zone,cell,e,out _)) continue;
                if (e.BlueprintName=="Grass" && !grass && FlatPixelSillRiverCatalog.OrdinaryGrass(e))
                    grass=true;
                else if ((e.BlueprintName is "BrinePool" or "PeatBog") && pool==null) pool=e;
                else if (!e.HasTag("Player") && !e.HasTag("Creature")
                    && e.GetPart<PhysicsPart>()?.Takeable!=true) return null;
            }
            return grass && pool!=null ? BankMaterial(zone,x,y,pool,drawingBrine) : null;
        }

        // A historic floor mark alone cannot represent a liquid. Require
        // the surviving, exposed permanent film even under a passing actor.
        private static bool LiveReach(Zone z,int x,int y)
        {
            var cell=z.GetCell(x,y);
            if(cell==null||!cell.IsVisible||!cell.Explored)return false;
            var state=z.TileState.Get(x,y);
            if(state==null||state.Coatings.Count!=1||state.Residues.Count!=0||state.Cold!=0)return false;
            var film=state.Coatings[0];
            if(film.Id!="water"||film.Turns!=ZoneTileState.Permanent||!string.IsNullOrEmpty(film.ProjectionOwnerId))return false;
            bool marked=false;
            foreach(var e in cell.Occupants)
            {
                if(!FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out _))continue;
                if(e.BlueprintName=="Grass"&&!marked&&e.GetIntProperty(SpreadRiverMeadowBuilder.Channel) is 1 or 2
                    &&FlatPixelSillRiverCatalog.OrdinaryGrass(e))marked=true;
                else if(!e.HasTag("Player")&&!e.HasTag("Creature")&&e.GetPart<PhysicsPart>()?.Takeable!=true)return false;
            }
            return marked;
        }

        private static int? RiverFrame(Zone z,int x,int y)
        {
            if(!LiveReach(z,x,y)||!FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(z))return null;
            int mask=(LiveReach(z,x,y-1)?1:0)|(LiveReach(z,x+1,y)?2:0)
                |(LiveReach(z,x,y+1)?4:0)|(LiveReach(z,x-1,y)?8:0);
            int phase=(mask&5)!=5?x:(mask&10)!=10?y:Pattern(x,y);
            return PeatWorksPalette.Reach+mask+16*(phase&3);
        }

        private static int? StonePocket(Zone zone,int x,int y,Entity e)
        {
            if(e!=VisibleSource(zone,x,y)||!FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone)
                ||!e.HasTag("Terrain")||e.HasTag("Creature")||e.HasTag("Item")
                ||e.GetPart<RenderPart>() is not { RenderString:"~", ColorString:"&c" } render
                ||!string.IsNullOrEmpty(render.VisualID)||!string.IsNullOrEmpty(render.VisualVariant)
                ||e.GetPart<PhysicsPart>() is not { Takeable:false, Solid:false }
                ||e.GetPart<LiquidPoolPart>() is not { LiquidId:"water", Volume:>=0 and <=3 } pool
                ||pool.ParentEntity!=e||e.HasPart<WellPart>()||e.HasPart<TileStateSourcePart>())return null;
            var state=zone.TileState.Get(x,y);
            if(state!=null&&(state.Cold!=0||state.Residues.Count!=0||state.Coatings.Count>1
                ||state.Coatings.Count==1&&state.Coatings[0].Id!="water"))return null;
            // Rain and residual wet ground are independent of the stock.
            int bowl=pool.Volume>0?0:state?.Coatings.Count==1?2:1;
            foreach(var floor in zone.GetCell(x,y).Occupants)
                if(floor.BlueprintName=="Grass"&&floor.GetIntProperty(SpreadRiverMeadowBuilder.Draw)==1
                    &&FlatPixelSillRiverCatalog.OrdinaryGrass(floor))
                    return PeatWorksPalette.DrawStone+bowl;
            return null;
        }

        // A stocked freshwater pond can also sit on the newer turf. Only join
        // visible, thawed pool cells. Do not infer water across fog or a dry rim.
        private static int? PondFrame(Zone zone,int x,int y)
        {
            if(!Supports(zone)) return null;
            bool Wet(int u,int v)
            {
                var pool=VisibleSource(zone,u,v);
                return pool?.BlueprintName == FishPond.LegacyBlueprint
                    && pool.GetPart<RenderPart>() is { RenderString:"~", ColorString:"&C" or "&c" } render
                    && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant)
                    && FishPond.PoolAt(zone,u,v)==pool;
            }
            if(!Wet(x,y))return null;
            int mask=(Wet(x,y-1)?1:0)|(Wet(x+1,y)?2:0)|(Wet(x,y+1)?4:0)|(Wet(x-1,y)?8:0);
            return PeatWorksPalette.Reach + mask + 16*(Pattern(x,y)&3);
        }

        internal static int? FieldPool(Zone zone,int x,int y,Entity top)
        {
            if (top==null || zone==null) return null;
            if (top.BlueprintName==FishPond.LegacyBlueprint)return PondFrame(zone,x,y);
            if (top.BlueprintName=="SpreadDrawPoint")return StonePocket(zone,x,y,top);
            if (top.BlueprintName=="Grass"&&top.IntProperties.Count==0) return null;
            if (top.BlueprintName is not ("BrinePool" or "PeatBog"))
            {
                var state=zone.TileState.Get(x,y);
                if (state==null || state.Coatings.Count!=1 || state.Coatings[0].Id is not ("water" or "brine"))
                    return null;
                if (state.Coatings[0].Id=="water"&&RiverFrame(zone,x,y) is int reach)
                    return top==VisibleSource(zone,x,y)?reach:null;
                if (top.BlueprintName=="Grass")return null;
            }
            if ((!FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone)
                 && !FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(zone)) || top!=VisibleSource(zone,x,y)
                || FieldWaterBand(zone,x,y) is not int band) return null;
            // The field atlas mirrors the salt and bog bands of the shoreline sheet.
            return PeatWorksPalette.FieldSalt+band-PeatWorksPalette.Salt+BasinEdges(zone,x,y,band);
        }

        // A walking body can cross a brine pan between two dry steps.
        // Keep the basin on the lower layer only while the same exposed
        // stock would have been drawn if the traveler stepped aside.
        internal static int? CoveredMarshBrine(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,Entity drawingBrine)
        {
            if (flat.Remembered || !flat.LocalGround || flat.RepresentedBrine ||
                flat.GroundKind!=FlatPixelGreyboxGround.Ground || flat.GroundDecorationTile ||
                flat.Owner?.BlueprintName=="Grass" || !FlatPixelSoddenTravelCatalog.BoardCover(flat.Owner) ||
                zone.TileState.Get(x,y) is { Cold:>0 } ||
                !OpenFen(zone) || IsCopse(zone.ZoneID) || flat.Owner!=VisibleSource(zone,x,y) ||
                FieldWaterBand(zone,x,y,drawingBrine) is not int band ||
                (uint)(band-PeatWorksPalette.Salt)>=64) return null;
            return PeatWorksPalette.MineralBed+band-PeatWorksPalette.Salt+BasinEdges(zone,x,y,band,drawingBrine);
        }

        static int BasinEdges(Zone zone,int x,int y,int band,Entity drawingBrine=null)
        {
            return (FieldWaterBand(zone,x,y-1,drawingBrine)==band?1:0)+(FieldWaterBand(zone,x+1,y,drawingBrine)==band?2:0)
                +(FieldWaterBand(zone,x,y+1,drawingBrine)==band?4:0)+(FieldWaterBand(zone,x-1,y,drawingBrine)==band?8:0);
        }

        internal FlatPixelGreyboxCell WithFieldPool(in FlatPixelGreyboxCell flat,int frame)
        {
            // Ground is requested before BeginFog on a full light transition.
            if (Step!=LightStep(WorldClock.CurrentTick)) BeginPass(true);
            bool exposed=flat.Owner.BlueprintName is FishPond.LegacyBlueprint or "BrinePool" or "PeatBog" or "Grass" or "SpreadDrawPoint";
            bool brine=frame<PeatWorksPalette.FieldBog || (uint)(frame-PeatWorksPalette.MineralBed)<64;
            bool water=!brine&&frame!=PeatWorksPalette.DrawStone+1;
            return new FlatPixelGreyboxCell(At(frame),exposed?null:flat.ForegroundTile,
                Color.white,flat.ForegroundColor,flat.Owner,flat.Kind,
                water?FlatPixelGreyboxGround.Water:FlatPixelGreyboxGround.Ground,
                false,flat.BlocksMovement,flat.GroundDecorationTile,
                nativeForeground:!exposed && flat.NativeForeground,localGround:true,
                representedBrine:brine,preserveRenderColorCue:flat.PreserveRenderColorCue,
                preserveAuthoredNativeColor:flat.PreserveAuthoredNativeColor);
        }

        private Tile RoadFloor(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);
            if(cell==null||!cell.IsVisible||!cell.Explored||zone.TileState.Get(x,y) is { IsEmpty:false })return null;
            foreach(var e in cell.Occupants)
            {
                if(e.BlueprintName!="RoadStone")continue;
                int rim=e.GetIntProperty(SpreadOldRoadBuilder.PavingKey)-1;
                if((uint)rim<16)return At(PeatWorksPalette.OldStone+rim+16*(Pattern(x,y)%6));
            }
            return null;
        }

        private static int? FieldDescent(Entity owner)
        {
            return owner?.BlueprintName=="StairsDown" && PlainForm(owner,">")
                && owner.HasTag("Terrain") && owner.HasTag("StairsDown") && !owner.HasTag("StairsUp")
                && !owner.HasTag("Creature") && !owner.HasTag("Item")
                && owner.GetPart<RenderPart>().ColorString=="&W"
                && owner.GetPart<StairsDownPart>()?.ParentEntity==owner
                ? PeatWorksPalette.FieldSteps : null;
        }

        // Use the same material in Look and the world. The native catalog
        // must already have admitted this exact plant and its visible sprite.
        internal Tile FieldPlant(Entity e,int x,int y,Sprite approved)
        {
            if(e==null||!approved)return null;
            // Keep the approved shape. Look receives an isolated portrait
            // while the current world frame carries only disclosed joins.
            if(fields&&e.BlueprintName=="Hedge"&&approved.texture==hedgeSheet)
            {
                int mask=(int)approved.rect.x/16;
                return (uint)mask<16?DamagedHedge(e,mask):null;
            }
            if((riverMeadow||flowerMeadow||fallow||fieldStrips||hedgerow||oldRoad)
                &&e.BlueprintName=="StairsDown"&&FieldDescent(e) is int stair)return At(stair);
            if(riverMeadow)
            {
                int index=(int)approved.rect.x/16;
                if(e.BlueprintName=="Reeds"&&approved.texture==brushSheet&&index is 3 or 4
                    &&e.GetIntProperty(SpreadRiverMeadowBuilder.Reed) is 1 or 2)
                    return At(PeatWorksPalette.RushBed+Pattern(x,y)%PeatWorksPalette.RushStride);
                if(e.BlueprintName=="SpreadDrawPoint"&&approved.texture==stopSheet&&index is 2 or 3
                    &&e.SpatialZone!=null&&StonePocket(e.SpatialZone,x,y,e) is int pocket)
                    return At(pocket);
                return null;
            }
            if(hedgerow && e.BlueprintName=="Oven" && approved.texture==bellSheet &&
               (int)approved.rect.x/16==1)return At(PeatWorksPalette.BreadOven);
            if(!(flowerMeadow||fallow))return null;
            // Hunts and resident sites keep the original object receipts. Match
            // approved native plants without stamping or moving their owners.
            int frame=(int)approved.rect.x/16;
            // Keep the live catalog's fixture checks and the very same
            // frame for the world and Look. No heat or occupation is implied.
            if(fallow && approved.texture==bellSheet)
            {
                if(e.BlueprintName=="Oven" && frame==1)return At(PeatWorksPalette.BreadOven);
                if(e.BlueprintName=="MillStone" && frame==17)return At(PeatWorksPalette.HandMill);
            }
            if(flowerMeadow && e.BlueprintName is "Crate" or "Sack" && e.SpatialZone is Zone z &&
               VisibleSource(z,x,y)==e && CutSubject(z,e) is int stock)return At(stock);
            if(fallow)
            {
                if(e.GetIntProperty(SpreadFallowBuilder.PlantKey) is not (0 or 1))return null;
                if(e.BlueprintName=="Tree"&&approved.texture==orchardSheet&&frame==0)
                    return At(PeatWorksPalette.CroftTree+Pattern(x,y)%5);
                if(e.BlueprintName=="Bush"&&approved.texture==brushSheet&&frame==5)
                    return At(PeatWorksPalette.CroftBrush+Pattern(x,y)%4);
                return null;
            }
            int bank=e.GetIntProperty(SpreadMeadowBuilder.BankKey);
            if(bank==0)bank=e.BlueprintName=="CharmFlowers" ? 1 : 4;
            if(e.BlueprintName=="CharmFlowers"&&bank is 1 or 2&&approved.texture==bellSheet&&frame==14)
                return At(PeatWorksPalette.Bells+12*(bank-1)+Pattern(x,y)%12);
            if(e.BlueprintName=="Tree"&&bank is 3 or 4&&approved.texture==orchardSheet&&frame==0)
                return At(bank==3?PeatWorksPalette.BellTree:PeatWorksPalette.FieldOrchard+Pattern(x,y)%4);
            if(e.BlueprintName=="Bush"&&bank==4&&approved.texture==brushSheet&&frame==5)
                return At(PeatWorksPalette.FieldShrub+Pattern(x,y)%4);
            return null;
        }

        internal Sprite FieldFloorPortrait(Zone zone,int x,int y,Sprite approved)
        {
            if (!fields || !approved || !FlatPixelSpreadEnvironmentCatalog.IsSupportedZone(zone)) return approved;
            if(oldRoad && approved.texture==earthSheet && (int)approved.rect.x/16 is 16 or 17)
                return RoadFloor(zone,x,y)?.sprite ?? approved;
            if(riverMeadow&&RiverFrame(zone,x,y) is int reach)return At(reach).sprite;
            if (approved.texture!=turfSheet || approved.rect.x>=64) return approved;
            // Look is a separate observation. Old visibility and neighbors from
            // the last paint cannot authorize a connection.
            System.Array.Clear(fieldCells,0,fieldCells.Length);
            return FieldFloor(zone,x,y,false).sprite;
        }

        // The approved native grass frame already proves one plain Render
        // and Physics. With exactly one other part there is no need to repeat
        // dozens of exclusions. More complex owners use the complete check.
        private static bool AdmittedTurf(Entity floor)
        {
            if(floor.Parts.Count!=3)return FlatPixelSillRiverCatalog.OrdinaryGrass(floor);
            return floor.GetPart<ExaminablePart>()?.ParentEntity==floor&&floor.GetStat("Hitpoints")==null
                &&!floor.HasTag("Restable");
        }

        static bool VisibleTread(ZoneTileState.TileState state) =>
            state is not { IsEmpty:false } || FireGroundTile.DryFire(state);

        private Tile FieldFloor(Zone zone,int x,int y,bool bed,Entity selected=null)
        {
            if((flowerMeadow||fallow||riverMeadow)&&!bed)
            {
                // With a bare foreground the selector already identified our
                // grass. Only look beneath other owners when actually covered.
                var floor=selected;
                if(floor?.BlueprintName!="Grass")
                {
                    floor=null;
                    foreach(var e in zone.GetCell(x,y).Occupants)
                        if(e.BlueprintName=="Grass"){floor=e;break;}
                }
                if(floor!=null&&floor.IntProperties.Count!=0)
                {
                    int mask=floor.GetIntProperty(riverMeadow?SpreadRiverMeadowBuilder.PathKey:fallow?SpreadFallowBuilder.PathKey:SpreadMeadowBuilder.PathKey);
                    int soil=fallow?floor.GetIntProperty(SpreadFallowBuilder.SoilKey):0;
                    bool trail=mask>0&&mask<16;
                    if((trail||soil is >=1 and <=3)&&VisibleTread(zone.TileState.Get(x,y))
                        &&AdmittedTurf(floor))
                    {
                        if(trail)
                        {
                            int wear=floor.GetIntProperty(SpreadWorkingPaths.WearKey);
                            if((flowerMeadow&&wear==1)||(fallow&&wear==2))
                                return At(PeatWorksPalette.Footpath+48*(wear-1)+mask+16*(Pattern(x,y)%3));
                            int start=riverMeadow?PeatWorksPalette.Shingle:fallow?PeatWorksPalette.CroftTread:PeatWorksPalette.BellTrail;
                            return At(start+mask+16*(Pattern(x,y)&1));
                        }
                        return At(PeatWorksPalette.CroftSoil+(soil-1)*8+Pattern(x,y)%8);
                    }
                }
            }
            if ((fieldStrips || hedgerow || oldRoad) && !bed)
            {
                foreach (var e in zone.GetCell(x,y).Occupants)
                {
                    if(e.BlueprintName!="Grass")continue;
                    int wear=e.GetIntProperty(SpreadFieldLayout.WearKey);
                    if((uint)wear<64 && (wear&15)!=0 && FlatPixelSillRiverCatalog.OrdinaryGrass(e)
                        && VisibleTread(zone.TileState.Get(x,y)))
                    {
                        int variant=Pattern(x,y);
                        if(e.GetIntProperty(SpreadFarmTracksBuilder.Tread)==1)
                        {
                            if(wear/16==1)return At(PeatWorksPalette.Footpath+48+(wear&15)+16*(variant%3));
                            if(wear/16 is 0 or 3)
                                return At(PeatWorksPalette.FarmLane+(wear&31)+32*(variant&1));
                        }
                        return At(PeatWorksPalette.FieldLane+wear+64*(variant&1));
                    }
                    break;
                }
            }
            int edges=FieldEdges(zone,x,y,fieldCells);
            int alt=Pattern(x,y)%3;
            return At(bed ? PeatWorksPalette.Furrow+edges+16*alt
                : edges!=0 ? PeatWorksPalette.Headland+edges+16*alt : FieldGrass(x,y));
        }

        private Tile DamagedHedge(Entity hedge,int mask)
        {
            var body=hedge.GetPart<DestructiblePart>();
            if(body==null||body.Gone||body.HP<=0||body.HP>=body.MaxHP)return null;
            bool tall=hedge.GetIntProperty(SpreadHedgerowLayout.WovenKey)==2;
            return At(PeatWorksPalette.CutHedge+mask+16*(WallArt.DamageStage(body)-1+(tall?5:0)));
        }

        // Keep native fixture selection, ownership and state checks. Only
        // replace an approved frame in the original kitchen texture.
        internal Tile FarmOven(Tile native)
            => fields && Frame(native,bellSheet,out int slot) && slot==1
                ? At(PeatWorksPalette.BreadOven) : native;

        private void PaintField(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,ref Tile ground,ref Tile front)
        {
            // Match the ground already admitted by the ordinary Spread catalog.
            // Only dry, marked paving replaces the two approved packed road frames.
            bool pasture=flat.LocalGround && Frame(ground,turfSheet,out int sod) && sod<4;
            int soil=-1;
            bool earth=flat.LocalGround && Frame(ground,earthSheet,out soil);
            bool bed=earth && soil==18;
            if(oldRoad && earth && soil is 16 or 17)ground=RoadFloor(zone,x,y)??ground;
            Fog.Observe(x,y,pasture ? SeenTerrain.Grass : SeenTerrain.Unknown);
            if (pasture || bed) ground=FieldFloor(zone,x,y,bed,flat.Owner);
            if(fieldStrips && front && flat.Owner?.BlueprintName=="MillStone" &&
               Frame(front,bellSheet,out int fixture) && fixture==17 && flat.Owner==VisibleSource(zone,x,y))
            {
                front=At(PeatWorksPalette.HandMill);
                return;
            }
            if (front && (riverMeadow || flowerMeadow || fallow || hedgerow && flat.Owner?.BlueprintName=="Oven" || flat.Owner?.BlueprintName is "Hedge" or "StairsDown")
                && FieldPlant(flat.Owner,x,y,front.sprite) is Tile plant)
            {
                front=plant;
                return;
            }
            if (front && flat.Owner!=null && (bed || !flat.Owner.HasTag("Terrain"))
                && FieldBody(flat.Owner,x,y) is int body && flat.Owner==VisibleSource(zone,x,y))
                front=At(body);
            else if (fieldStrips && front && flat.Owner?.BlueprintName=="CopperPipe"
                && JoinedBank(zone,x,y,flat.Owner) is int pipe)
                front=At(pipe);
            else if (fieldStrips && front && flat.Owner?.BlueprintName=="SteamVent"
                && FlatPixelSpreadEnvironmentCatalog.IsEligibleFixture(flat.Owner)
                && VisibleSource(zone,x,y)==flat.Owner)
                front=At(PeatWorksPalette.FenVent+(Pattern(x,y)&1));
            else if (front && flat.Owner?.BlueprintName=="Hedge"
                && Frame(front,hedgeSheet,out int mask) && (uint)mask<16)
            {
                int height=flat.Owner.GetIntProperty(SpreadHedgerowLayout.WovenKey);
                if(fieldStrips || fallow && height==0 || (hedgerow||oldRoad||fallow) && height is 1 or 2)
                {
                    int start=height==2?PeatWorksPalette.Woven:PeatWorksPalette.FieldFence;
                    front=At(start+mask+16*(Pattern(x,y)%3));
                }
            }
            else if (fieldStrips && front && flat.Owner?.BlueprintName=="Tree"
                && Frame(front,orchardSheet,out int tree) && tree==0)
                front=At(PeatWorksPalette.FieldOrchard+Pattern(x,y)%4);
            else if (fieldStrips && front && flat.Owner?.BlueprintName=="Bush"
                && Frame(front,brushSheet,out int index) && index==5)
                front=At(PeatWorksPalette.FieldShrub+Pattern(x,y)%4);
            else if (fieldStrips && front && front is not MarketLandingTile && flat.Owner?.BlueprintName is "Sack" or "Crate"
                && CutSubject(zone,flat.Owner) is int stock && flat.Owner==VisibleSource(zone,x,y))
                front=At(stock);
        }
    }
}
