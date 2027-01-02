using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // The mint cue can follow liquid within the actual submitted shore.
    // Remembered terrain and the alternate sheets keep their own treatment.
    internal sealed class BrineEdgeTile : Tile
    {
        internal int Joins;
    }

    // A small independent page for the open flats. The existing catalog still
    // owns eligibility, live liquid receipts and the physical occupant.
    internal sealed partial class BeatingRelief : IDisposable
    {
        const int W=16, H=24, Columns=32, Width=Columns*W;
        const int Run=24, Rows=11, Sand=0, Plate=Run*Rows,
            Pool=Plate+64, Film=Pool+64, Wall=Film+64, Boulder=Wall+64,
            Grass=Boulder+8, Briar=Grass+12, Seam=Briar+6, Pillar=Seam+4,
            Tank=Pillar+1, Jar=Tank+1, Hood=Jar+1, Stair=Hood+1,
            Ripples=Stair+1, Stone=Ripples+32, Seep=Stone+64, Slick=Seep+64, Trace=Slick+64,
            Height=((Frontier+Columns-1)/Columns)*H;
        readonly Texture2D materials=Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath);
        Texture2D page;
        Texture2D crossings,encampments,frontier,retreat;
        // Additional native drawings occupy spare slots at the end of the
        // first uploaded page. Keep all existing page IDs and seeds.
        const int BrushFire=Count, HeatFrames=4, Cookfire=BrushFire+HeatFrames,
            Fracture=Cookfire+2, Sentry=Fracture+2, LooseStone=Sentry+4,
            Fallen=LooseStone+4, LowTuft=Fallen+4, ExtraSlots=LowTuft+1-BrushFire;
        // Extend only the open-country crossing page, into the space
        // otherwise used for named camps on a different CPU sheet.
        // Keep the numbered originals and alternate atlas unchanged.
        const int WildDoor=Count+ExtraSlots, GuestScreen=WildDoor+4, OtherPanels=GuestScreen+32,
            CoolFloor=OtherPanels+24, GuestPole=CoolFloor+10, GuestKeeper=GuestPole+1,
            GuestWell=GuestKeeper+1, Draws=GuestWell+1, Arms=Draws+4, SpreadRoll=Arms+4, WallLee=SpreadRoll+1,
            SeedBed=WallLee+5, WildCrop=SeedBed+2, Corbel=WildCrop+7, Weathered=Corbel+4,
            Drift=Weathered+64, Skirt=Drift+8*16, EarthenRoad=Skirt+8*4, WildEnd=EarthenRoad+8;
        static int WildSlot(int id) => Indigo+id-WildDoor;
        Tile[] tiles;
        Color32[] pixels;
        // One renderer and one fog surface. Cache the other set of native
        // floors only after a visit that needs it. The stable tile handles
        // survive going from a tent court into the wild and back.
        (Texture2D main, Texture2D road, Tile[] handles, Color32[] cpu) other;
        // Avoid retaining a frontier-sized CPU copy on the open flats.
        Color32[] frontierPixels;
        internal readonly PeatWorksFog Fog;
        readonly BeatingImprint imprint = new();
        internal Texture2D FloorPrint => openFlats ? imprint.Texture : null;
        internal Vector4 Reflection => openFlats ? imprint.Reflection : default;
        internal bool OpenFlats => openFlats;
        internal byte Profile(BeatingFloorTile tile) => (byte)(imprint.Palette+tile.Profile);
        internal int Step { get; private set; }
        internal static readonly Color Night=new Color(.302f,.425f,.776f);
        Color light, mineralLight, waterLight, standingLight;
        internal Vector4 SaltToSand { get; private set; }
        internal Vector4 WaterToSalt { get; private set; }

        internal static bool Supports(Zone zone)
            => SettlementSite(zone) || FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone)
                || OutlyingFlat(zone);

        bool openFlats;
        internal BeatingRelief(Transform grid) : this(grid,true) { }

        internal BeatingRelief(Transform grid,bool open)
        {
            SelectGround(open);
            Fog=new PeatWorksFog(grid,null,this);
        }

        void SelectGround(bool open)
        {
            if (page && openFlats==open) return;
            var next=other;
            other=(page,crossings,tiles,pixels);
            (page,crossings,tiles,pixels)=next;
            openFlats=open;
            drawing=null;
            if (page) return;
            pixels=new Color32[Width*Height];
            tiles=new Tile[WildEnd];
            Draw();
            page=Upload(0,Track+ExtraSlots);
        }

        // One CPU copy for the fog and small GPU pages. A first visit
        // to a tent town need not generate the entire open desert.
        static int PageRow(int slot)=>slot>=Scoured?Scoured/Columns:slot>=Frontier?Frontier/Columns:slot>=Indigo?Indigo/Columns:slot>=Track?Track/Columns:0;

        Texture2D Upload(int first,int end)
        {
            int row=PageRow(first);
            int height=((end+Columns-1)/Columns-row)*H;
            var texture=new Texture2D(Width,height,TextureFormat.RGBA32,false)
            {
                name="The Beating", hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            if(first==Scoured)texture.SetPixelData(drawing,0);
            else if(first==Frontier)texture.SetPixelData(frontierPixels,0);
            else texture.SetPixelData(pixels,0,row*H*Width);
            texture.Apply(false,true);
            return texture;
        }

        internal void Begin(Zone zone,bool full)
        {
            Array.Clear(floors,0,floors.Length);
            Array.Clear(edges,0,edges.Length);
            if (!Fog.Tracks(zone))
            {
                SelectGround(FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone));
                EnterCamp(zone);
                PrepareShelters(zone);
                if (openFlats) imprint.Prepare(zone);
            }
            Fog.Begin(zone);
            if (full) SetLight(PeatWorksRelief.LightStep(WorldClock.CurrentTick));
            CollectPools(zone);
            GatherLight(zone);
            ReadTracks(zone);
        }

        internal void SetLight(int step)
        {
            Step=step;
            float t=step/(float)PeatWorksRelief.DuskSteps;
            light=Color.Lerp(Color.white,openFlats ? Night : new Color(.48f,.51f,.72f),t);
            // Dry clay retains its red edge under a clear night sky. The
            // last neutral values sit on the salt, not the smooth liquid.
            mineralLight=openFlats ? Color.Lerp(Color.white,new Color(.465f,.563f,.745f),t) : light;
            waterLight=openFlats ? Color.Lerp(Color.white,new Color(.24f,.454f,.784f),t) : light;
            standingLight=openFlats ? Color.Lerp(Color.white,new Color(.536f,.585f,.803f),t) : light;
            // The tile renderer receives one tint. A chipped edge can
            // contain both materials, each with its own moon response.
            static Vector4 Ratio(Color a,Color b) => new(a.r/b.r,a.g/b.g,a.b/b.b,1);
            SaltToSand=Ratio(light.linear,mineralLight.linear);
            WaterToSalt=Ratio(mineralLight.linear,waterLight.linear);
        }

        internal Color DryLight(BeatingFloorTile ground) =>
            ground.Profile==BeatingFloorTile.Salt ? mineralLight : light;

        static void Release(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public void Dispose()
        {
            Fog.Dispose();
            imprint.Dispose();
            DropShelters();
            ReleasePolish();
            ReleaseTracks();
            if (saltFrames != null) foreach (var frame in saltFrames) Release(frame);
            Release(saltBloom);
            Release(saltSheet);
            if(desertFrames!=null)foreach(var frame in desertFrames)Release(frame);
            if(desertTiles!=null)foreach(var tile in desertTiles)Release(tile);
            Release(desertSheet);
            if(driftFrames!=null)foreach(var frame in driftFrames)Release(frame);
            if(drifts!=null)foreach(var tile in drifts)Release(tile);
            Release(driftSheet);
            Release(FireSheet);
            ReleaseGround(oasisSheet,null,springTiles);
            ReleaseGround(page,crossings,tiles);
            ReleaseGround(other.main,other.road,other.handles);
            Release(encampments);Release(frontier);Release(retreat);
        }

        static void ReleaseGround(Texture2D main,Texture2D road,Tile[] handles)
        {
            if (handles==null) return;
            foreach (var tile in handles)
                if (tile) { Release(tile.sprite); Release(tile); }
            Release(main);
            Release(road);
        }

        private static readonly string HostArt="Beating "+Host, ShopArt="Beating "+Merchant,
            HoodArt="Beating "+Hood, GuestArt="Beating "+GuestKeeper;
        internal static int FaceOf(Sprite sprite)
        {
            string label=sprite.name;
            return label==HostArt || label==ShopArt || label==GuestArt ? 0 : label==HoodArt ? 1 : -1;
        }

        Tile Get(int id)
        {
            if (Polished && PolishedFrame(id) && LoadPolish()) return PolishedTile(id);
            if (tiles[id]) return tiles[id];
            Tile t;
            if (openFlats && (id < Pool || id is >=Track and <Crest || id>=EarthenRoad))
            {
                var dry=ScriptableObject.CreateInstance<BeatingFloorTile>();
                dry.Profile=id switch
                {
                    >=EarthenRoad => BeatingFloorTile.Road,
                    >=Court => BeatingFloorTile.Court,
                    >=Road => BeatingFloorTile.Road,
                    >=ChalkBed => BeatingFloorTile.Salt,
                    >=Gravel => BeatingFloorTile.Shingle,
                    >=Clay => BeatingFloorTile.Clay,
                    >=Track => BeatingFloorTile.Track,
                    >=Plate => BeatingFloorTile.Salt,
                    _ => BeatingFloorTile.Sand
                };
                t=dry;
            }
            // The reserved number 15 in each group is a collectible flake.
            // The unbroken sheet of liquid lives on the ripple page.
            else if(openFlats && (id is >=Pool and <Film && (id-Pool)%16!=15
                || id is >=Ripples and <Stone))
            {
                var bank=ScriptableObject.CreateInstance<BrineEdgeTile>();
                bank.Joins=id>=Ripples ? 15 : (id-Pool)%16;
                t=bank;
            }
            else t=ScriptableObject.CreateInstance<Tile>();
            bool wayside=id>=WildDoor;
            int index=wayside?WildSlot(id):id>=BrushFire?Track+id-BrushFire:id;
            int row=wayside?Track/Columns:id>=BrushFire?0:PageRow(id);
            var frame=new Rect(index%Columns*W,(index/Columns-row)*H,W,H);
            if(outlying)LoadSupplement(id);
            var source=wayside?crossings:id>=BrushFire?page:id>=Scoured?retreat:id>=Frontier?frontier:id>=Indigo?encampments:id>=Track?crossings:page;
            t.sprite=Sprite.Create(source,frame,new Vector2(.5f,.5f),W,0,SpriteMeshType.FullRect);
            t.flags=TileFlags.None;
            t.colliderType=Tile.ColliderType.None;
            t.hideFlags=t.sprite.hideFlags=HideFlags.HideAndDontSave;
            t.name=t.sprite.name="Beating "+id;
            return tiles[id]=t;
        }

        static int SandAt(int x,int y)=>Sand+(x/Run*3+y)%Rows*Run+x%Run;
        static int Style(int x,int y)=>PeatWorksRelief.Pattern(x,y);
        // Fully surrounded water always uses Ripples. Reuse its vacant
        // shore slots so that adding the flake moves no other material.
        static int RimFrame(int state)=>Pool+16*state+15;
        static int Join(int block,int x,int y,int mask)
            => block==Pool && mask==15 ? Ripples+Style(x,y) :
                block+16*(block switch
                {
                    Clay or ChalkBed => (y%SheetRows)*SheetCols+x%SheetCols,
                    Crest => x%DuneSpan,
                    _ => Style(x,y)%4
                })+mask;
        internal int MemoryFrame(SeenTerrain kind,int x,int y,int mask)
        {
            if((camp || vault) && shelterSheet)
            {
                int cloth=ShelterGround(kind,x,y,mask);
                if(cloth>=0)return GuestMemory+cloth;
            }
            if(camp && kind is SeenTerrain.Sand or SeenTerrain.GuestLane)
            {
                int frame=CourtFrame(x,y);
                if(frame>=0)return frame;
            }
            // Fog remembers the cloth wall, never its HP, occupants or
            // the host's location. Reconstruct joins from seen tiles only.
            if(kind==SeenTerrain.GuestWall && openFlats)
                return WildSlot(PanelId(mask,x,false));
            if(kind==SeenTerrain.OasisPool && openFlats)
            {
                DrawSpring();
                return SpringMemory+mask;
            }
            int id=RememberedMaterial(kind,x,y,mask);
            if(outlying && id>=Track)LoadSupplement(id);
            return id;
        }

        static int RememberedMaterial(SeenTerrain kind,int x,int y,int mask) => kind switch
        {
            SeenTerrain.Sand=>SandAt(x,y),
            SeenTerrain.SaltPlate=>Join(Plate,x,y,mask),
            SeenTerrain.SaltWater=>Join(Pool,x,y,mask),
            SeenTerrain.DesertWall=>Join(Wall,x,y,mask),
            SeenTerrain.RuinStone=>Join(Stone,x,y,mask),
            SeenTerrain.PackedTrail=>Join(Track,x,y,mask),
            SeenTerrain.DryClay=>Join(Clay,x,y,mask),
            SeenTerrain.Shingle=>Join(Gravel,x,y,mask),
            SeenTerrain.SaltFlat=>Join(ChalkBed,x,y,mask),
            SeenTerrain.Paving=>Join(Road,x,y,mask),
            SeenTerrain.Court=>Join(Court,x,y,mask),
            SeenTerrain.Dune=>Join(Crest,x,y,mask),
            SeenTerrain.GuestLane=>Join(Lane,x,y,mask),
            SeenTerrain.GuestRoom=>Join(Mat,x,y,mask),
            SeenTerrain.GuestWall=>Join(Indigo,x,y,mask),
            SeenTerrain.FrontierDust=>DustAt(x,y),
            SeenTerrain.FreightLane=>FreightFrame(x,y,Join(Haul,x,y,mask)),
            SeenTerrain.StoreFloor=>Join(Depot,x,y,mask),
            SeenTerrain.CounterWall=>Join(PostWall,x,y,mask),
            SeenTerrain.ArchiveFloor=>Join(Archive,x,y,mask),
            SeenTerrain.ArchiveWall=>Join(PaleWall,x,y,mask),
            SeenTerrain.VaultRiver=>Join(Pool,x,y,mask),
            SeenTerrain.OathWall=>Join(Russet,x,y,mask),
            _=>-1
        };

        internal Color32 MemoryPixel(int frame,int x,int y)
        {
            if(frame>=GuestMemory)return LastCloth(frame,x,y);
            if(frame>=SpringMemory)return springPixels[y*Width+(frame-SpringMemory)*W+x];
            int index=(frame/Columns*H+y)*Width+frame%Columns*W+x;
            var p=frame<Frontier?pixels[index]:frontierPixels[index-Frontier/Columns*H*Width];
            return p.a==255 ? p : pixels[y*Width+x];
        }

        // Only ask about a neighbor when painting a corresponding edge.
        // A hidden resource, invalid overlay or foreign appearance cannot
        // complete the ring. Join like supplies, not wet stock to a film.
        static bool SaltUnderfoot(Zone z,int x,int y)
        {
            var cell=z.GetCell(x,y);
            bool salt=false,sand=false;
            foreach (var obj in cell.Occupants)
            {
                if (!FlatPixelFallbackCatalog.CurrentOwner(z,cell,obj,out _)) continue;
                if (obj.BlueprintName=="SaltCrust")
                {
                    if (salt || !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(obj)) return false;
                    salt=true;
                }
                else if (obj.BlueprintName=="Sand")
                {
                    if (sand || !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(obj)) return false;
                    sand=true;
                }
                else if (obj.BlueprintName is "SandstoneFloor" or "RoadStone" || obj.HasPart<LiquidPoolPart>())
                    return false;
            }
            return salt;
        }

        static int Oil(Entity e, ZoneTileState.TileState state)
            => FlatPixelBeatingMaterialsCatalog.SurfaceOil(e,state) switch
            {
                FlatPixelBeatingMaterialsCatalog.OilBody.Seep=>Seep,
                FlatPixelBeatingMaterialsCatalog.OilBody.Slick=>Slick,
                FlatPixelBeatingMaterialsCatalog.OilBody.Trace=>Trace,
                _=>-1
            };

        // The base canvas asks before Begin, including on first entry. Use the
        // same physical pool check for its coating, the shore and the water
        // beneath a visitor. The visitor still owns the foreground and actions.
        internal static bool ShowsBrine(Zone z,int x,int y,in FlatPixelGreyboxCell flat)
        {
            if(flat.Remembered || flat.Owner==null)return false;
            if(flat.Owner.BlueprintName=="BrinePool")
                return OutlyingFlat(z) && flat.ForegroundTile && BrineStyle(z,x,y,flat.Owner)>=0
                    || DisclosedPan(z,x,y,flat) && flat.Owner.GetPart<LiquidPoolPart>().Volume>0 &&
                        FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(z.TileState.Get(x,y));
            return CoveredBrine(z,x,y,flat.Owner)>=0 && flat.ForegroundTile
                && (OutlyingFlat(z) || FlatPixelBeatingMaterialsCatalog.IsSupportedZone(z));
        }

        static int BrineStyle(Zone z,int x,int y,Entity e)
        {
            int frame=FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,z.TileState.Get(x,y),x,y);
            return frame is >=20 and <24 ? Pool : frame is >=24 and <28 ? Film : -1;
        }

        static int CoveredBrine(Zone z,int x,int y,Entity visitor)
        {
            if(visitor==null || !FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(z.TileState.Get(x,y))
                || !(visitor.HasTag("Player") || visitor.HasTag("Creature") || visitor.HasTag("Item"))
                || PeatWorksRelief.VisibleSource(z,x,y)!=visitor)return -1;
            var cell=z.GetCell(x,y);
            Entity pool=null;
            bool sand=false;
            foreach(var e in cell.Occupants)
            {
                if(e==visitor || !FlatPixelFallbackCatalog.CurrentOwner(z,cell,e,out _))continue;
                if(e.BlueprintName=="BrinePool")
                {
                    if(pool!=null)return -1;
                    pool=e;
                }
                else if(e.HasPart<LiquidPoolPart>())return -1;
                else if(e.HasTag("Terrain"))
                {
                    if(sand || e.BlueprintName!="Sand" || !FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e))return -1;
                    sand=true;
                }
            }
            // With no unambiguous ground, keep the ordinary coating warning.
            return sand && pool!=null ? BrineStyle(z,x,y,pool) : -1;
        }

        // Neighbor masks often ask the same question from four directions.
        // Cache both matches and misses, scoped to a single repaint. No
        // entity or state references survive it. Every edge family is > 0.
        readonly int[] edges=new int[Zone.Width*Zone.Height];
        bool Meets(Zone z,int x,int y,int style)
        {
            if ((uint)x>=Zone.Width || (uint)y>=Zone.Height) return false;
            ref int last=ref edges[y*Zone.Width+x];
            if (last==style || last==-style) return last==style;
            last=CheckEdge(z,x,y,style)?style:-style;
            return last==style;
        }

        static bool CheckEdge(Zone z,int x,int y,int style)
        {
            var e=PeatWorksRelief.VisibleSource(z,x,y);
            if (e==null) return false;
            if (style==GuestScreen) return IsGuestScreen(e);
            if (style is Indigo or Russet)
                return e.BlueprintName=="TentWall" && FlatPixelSharedCampClothCatalog.CanonicalCloth(e);
            if (style is Wall or PostWall or PaleWall) return FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)>=0;
            if (style==Stone) return e.BlueprintName=="StoneWall"
                && FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0;
            if (style==Crest) return e.BlueprintName=="DuneCrest"
                && FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0;
            if (style is Footing or Screen) return e.BlueprintName=="Rubble"
                && e.GetIntProperty(BeatingPassageBuilder.Trace)==(int)(style==Screen?BeatingTrace.WindScreen:BeatingTrace.Footing)
                && e.GetPart<RenderPart>() is { RenderString:"," } r
                && string.IsNullOrEmpty(r.VisualID) && string.IsNullOrEmpty(r.VisualVariant);
            var state=z.TileState.Get(x,y);
            if (style is Seep or Slick or Trace) return Oil(e,state)==style;
            if (style==Plate)
                return (state==null || state.IsEmpty) && SaltUnderfoot(z,x,y);
            return style==(e.BlueprintName=="BrinePool" ? BrineStyle(z,x,y,e) : CoveredBrine(z,x,y,e));
        }

        int Shape(Zone z,int x,int y,int style)
        {
            int mask=(Meets(z,x,y-1,style)?1:0)|(Meets(z,x+1,y,style)?2:0)
                |(Meets(z,x,y+1,style)?4:0)|(Meets(z,x-1,y,style)?8:0);
            // Only visible art uses the continuous water run and staggered dunes.
            // Memory and the original renderer still use the native Join variants.
            if (Polished && style == Pool && mask == 15 && LoadPolish())
                return Ripples + (y % 4) * 8 + x % 8;
            if (Polished && style == Crest && LoadPolish())
                return Join(style, x + 5 * y, y, mask);
            return Join(style,x,y,mask);
        }

        int Base(Tile tile)
        {
            if (!tile || !tile.sprite || !materials || tile.sprite.texture!=materials) return -1;
            return (int)tile.sprite.rect.x/W;
        }

        internal Tile Portrait(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
        {
            // Examine can run between a world mutation and the next repaint.
            Array.Clear(edges,0,edges.Length);
            Array.Clear(floors,0,floors.Length);
            if (flat.Owner?.HasTag("Crop")==true && Disclosed(zone,x,y,flat.Owner))
            {
                var body=flat.ForegroundTile;
                var detail=flat.GroundDecorationTile;
                var ink=Color.white;
                if (CropBed(zone,zone.GetCell(x,y),flat,ref body,ref detail,ref ink) && body!=flat.ForegroundTile)
                    return body;
            }
            return Body(zone,x,y,flat);
        }

        static bool Disclosed(Zone zone,int x,int y,Entity e) =>
            zone.GetCell(x,y) is { IsVisible:true,Explored:true } c && c.GetTopVisibleObject()==e &&
            c.ShowsOccupant(e) && zone.GetEntityCell(e)==c;

        Tile Body(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
        {
            var e=flat.Owner;
            if (flat.Remembered || !flat.ForegroundTile || e==null
                || e.GetPart<RenderPart>() is not { Visible:true } r
                || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant)) return null;
            if(e.BlueprintName=="Bedroll" && PlainBedding(zone,x,y,e) && Disclosed(zone,x,y,e))
                return Get(SpreadRoll);
            // The wild fauna catalog has already checked the exact living
            // body. A custom appearance, glyph or unrelated ruin keeps its art.
            if (openFlats && e.BlueprintName=="SkeletalSentry" && flat.NativeForeground
                && flat.ForegroundTile.sprite && flat.ForegroundTile.sprite.name=="Live16x24 wild skeletal_sentry"
                && e.GetProperty("NaturalWeapon")=="BoneBlade" && e.GetStatValue("Hitpoints")>0
                && zone.GetCell(x,y) is { IsVisible:true,Explored:true } site
                && site.GetTopVisibleObject()==e && zone.GetEntityCell(e)==site
                && e.GetPart<CavesOfOoo.Core.Body>() is { } skeleton
                && skeleton.GetPartByType("Head") is { } head
                && (head.Equipped==null || head.Equipped.BlueprintName=="IronHelmet")
                && e.GetPart<InventoryPart>()?.GetEquippedWithPart<MeleeWeaponPart>()==null)
                return Get(Sentry+(head.Equipped==null?2:0)+(r.VisualFacing==EntityVisualFacing.West?1:0));
            if (openFlats && !Polished && e.BlueprintName=="TentRightHost" && GuestPerson(e,r) && Disclosed(zone,x,y,e))
                return Get(GuestKeeper);
            if (openFlats && e.BlueprintName=="Campfire" && FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(e) &&
                zone.GetCell(x,y) is { IsVisible:true,Explored:true } hearth && zone.GetEntityCell(e)==hearth)
                return Get(Cookfire+(LiveCampfire(e)?1:0));
            // A burning plant no longer qualifies for the neutral material
            // catalog. Never use a live body from a remembered or covered cell.
            if (openFlats && e.BlueprintName=="DryBrush" && e.HasEffect<BurningEffect>())
            {
                int fuel=BurningBrush(zone,zone.GetCell(x,y),e);
                return fuel>0 ? Get(BrushFire+fuel-1) : null;
            }
            if (e.BlueprintName=="DryBrush" && r.RenderString=="\"" && e.HasTag("Vegetation")
                && e.GetPart<DestructiblePart>() is { Gone:false,HP:>0 } bush &&
                e.HasEffect<BurningEffect>() && zone.GetCell(x,y) is { IsVisible:true,Explored:true } cell &&
                zone.GetEntityCell(e)==cell && e.GetPart<PhysicsPart>() is { InInventory:null,Equipped:null })
                return Get(BrushFire+Math.Min(bush.HP,HeatFrames)-1);
            // Use the same disclosed state as the action and reader. A
            // normal salt plate, an absent flake or a covered rim has no cue.
            if(e.BlueprintName==BrineRimStockPart.Ground && !flat.NativeForeground
                && e.HasPart<BrineRimStockPart>() && FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e)
                && FieldOpportunityAppearance.TryGet(zone,e,out var state,out _))
                return state switch
                {
                    ':'=>Get(RimFrame(0)), '*'=>Get(RimFrame(1)), '-'=>Get(RimFrame(2)),
                    '+'=>LiftedSalt(), _=>null
                };
            if (outlying && Remnant(zone,x,y,flat,r) is Tile relic) return relic;
            if (counter || vault) return FrontierBody(zone,x,y,flat,r);
            if (camp) return GuestBody(zone,x,y,flat,r);
            int v=Style(x,y);
            if (flat.NativeForeground)
            {
                switch (e.BlueprintName)
                {
                    case "Player" when r.RenderString=="@" && e.HasTag("Player"): return Get(Hood);
                    case "DuneCrest" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:
                        return Get(Shape(zone,x,y,Crest));
                    case "BrinePool" when flat.RepresentedBrine:
                        int f=Base(flat.ForegroundTile);
                        if (f is >=20 and <28) return Get(Shape(zone,x,y,f<24?Pool:Film));
                        break;
                    case "Rock" when Base(flat.ForegroundTile) is 18 or 19:
                        int fracture=openFlats ? imprint.FractureAt(x,y) : -1;
                        return fracture>=0 ? Get(Fracture+fracture) : Get(Boulder+(openFlats ? imprint.RockAt(x,y) : v%8));
                    case "Saltbriar" when Base(flat.ForegroundTile) is 30 or 31:
                        return e.GetPart<RainShootPart>() is { } shoot
                            ? RainTip(shoot.Stage(zone,WorldClock.CurrentTick),v) : Get(Briar+v%6);
                    case "DryBrush" when FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(e):
                        if (openFlats && BehindSideLanding(zone,x,y))
                            return Get(LowTuft);
                        return Get(Grass+(openFlats ? imprint.BrushAt(x,y) : v%12));
                    case "PaleSaltVein" when Base(flat.ForegroundTile)==28:return Get(Seam+v%4);
                    case "SandstoneWall" when Base(flat.ForegroundTile) is 16 or 17:
                        int masonry=Shape(zone,x,y,Wall);
                        return Get(WaysideWall(zone,x,y,masonry));
                    case "StoneWall" when FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)>=0:
                        return Get(Shape(zone,x,y,Stone));
                    case "Pillar" when r.RenderString=="I":return Get(Pillar);
                }
            }
            if (e.HasTag("Item") || e.HasTag("Creature") || e.HasTag("Player")
                || e.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null }
                || e.GetPart<DestructiblePart>() is { Gone:true }
                || !string.IsNullOrEmpty(r.GlyphVariants)) return null;
            if(openFlats && !Polished && e.BlueprintName=="GuestClothPole" && e.GetIntProperty(StampCatalog.GuestPiece)==38
                && r.ColorString=="&Y" && FlatPixelSharedCampClothCatalog.CanonicalCloth(e) && Disclosed(zone,x,y,e))
                return Get(GuestPole);
            if(openFlats && !Polished && e.BlueprintName=="Well" && WellInCamp(e,r)
                && Disclosed(zone,x,y,e) && zone.TileState.Get(x,y) is not { IsEmpty:false })
                return Get(GuestWell);
            if(openFlats && !Polished && !outlying && e.BlueprintName=="Cistern" && r.ColorString=="&W"
                && e.GetPart<WellPart>() is { Stock:>=0 and <=WaysiteCatalog.CisternDraws } supply
                && OrdinaryWell(e,r) && Disclosed(zone,x,y,e))
                return Get(Draws+supply.Stock);
            if(openFlats && !Polished && !outlying && e.BlueprintName=="Signpost" && r.ColorString=="&y"
                && FlatPixelBeatingMaterialsCatalog.ForegroundFrame(e,null,x,y)==8 && Disclosed(zone,x,y,e))
                return Get(Arms+imprint.RockAt(x,y)%4);
            if(openFlats && !Polished && IsGuestScreen(e) && Disclosed(zone,x,y,e))
            {
                int mask=(Shape(zone,x,y,GuestScreen)-GuestScreen)%16;
                return Get(PanelId(mask,x,e.GetPart<DestructiblePart>().HP<=4));
            }
            if(openFlats && !outlying && !Polished && e.BlueprintName=="VillageDoor" &&
                r.RenderLayer==5 && r.ColorString=="&w" && string.IsNullOrEmpty(r.BackgroundColor) &&
                !e.HasPart<SpatialFootprintPart>())
            {
                // Reuse the ordinary door validation, including locks and
                // closed state. Leave narrative barriers to their owners.
                int frame=FlatPixelSillEnvelopeCatalog.ForegroundFrame(e);
                if(frame is >=16 and <20) return Get(WildDoor+frame-16);
            }
            if (e.BlueprintName is "OilSeep" or "OilSlick")
            {
                int band=Oil(e,zone.TileState.Get(x,y));
                return band<0 ? null : Get(Shape(zone,x,y,band));
            }
            if(e.BlueprintName=="Rubble" && r.RenderString=="," && e.HasTag("Terrain"))
                return (BeatingTrace)e.GetIntProperty(BeatingPassageBuilder.Trace) switch
                {
                    BeatingTrace.None when openFlats && !flat.BlocksMovement &&
                        FlatPixelLimestoneCavesCatalog.OrdinaryRubble(e) => Get(LooseStone+v%4),
                    BeatingTrace.Cairn=>Get(Cairn+(openFlats ? imprint.RockAt(x,y)%4 : v%4)),BeatingTrace.Hearth=>Get(FireRing+v%4),
                    BeatingTrace.Peg=>Get(Peg+v%4),BeatingTrace.SortingBed=>Get(Sorting+v%4),
                    BeatingTrace.WindScreen=>Get(Screen+4*(openFlats && !outlying && !Polished ? imprint.ScreenAt(y) : v%4)
                        +(Meets(zone,x-1,y,Screen)?1:0)+(Meets(zone,x+1,y,Screen)?2:0)),
                    BeatingTrace.Jar=>Sherds(zone,e,v),BeatingTrace.Footing=>Get(Footing+(Shape(zone,x,y,Footing)-Footing)%16),
                    _=>null
                };
            return e.BlueprintName switch
            {
                "Signpost" when r.RenderString=="I" && e.HasPart<RegionalSignpostPart>() => Get(Waypost+v%4),
                "BrokenColumn" when r.RenderString=="," && e.HasTag("Terrain")
                    && (!openFlats || flat.LocalGround && !flat.BlocksMovement && r.ColorString=="&w") =>
                    BrokenShaft(openFlats?imprint.MemberAt(x,y):v%4),
                "Cistern" when r.RenderString=="O" && r.ColorString=="&W" && e.HasPart<WellPart>() => Get(Tank),
                // A regional jar belongs on a disclosed local surface. On an
                // empty or replaced floor keep the shared body, cue and tint.
                "Urn" when (!openFlats || flat.LocalGround) && r.RenderString=="8"
                    && r.ColorString=="&y" && e.HasPart<ContainerPart>() => Get(Jar),
                "StairsDown" when r.RenderString==">" && e.HasTag("StairsDown") && e.HasPart<StairsDownPart>() => Get(Stair),
                _=>null
            };
        }

        Tile BrokenShaft(int part)=>part<4?Get(Column+part):Get(Fallen+part-4);

        internal void Paint(Zone zone,int x,int y,in FlatPixelGreyboxCell flat,
            ref Tile ground,ref Tile front,ref Color tint,bool bare)
        {
            if (counter || vault)
            {
                PaintFrontier(zone,x,y,flat,ref ground,ref front,ref tint,bare);
                return;
            }
            if (camp)
            {
                PaintCamp(zone,x,y,flat,ref ground,ref front,ref tint,bare);
                return;
            }
            // For old saves accept only the static substrate already returned
            // by the memory catalog. Never look through fog for current water.
            if (flat.Remembered && !Fog.ImportingLegacy) return;
            if(AtOasis && wet[y*Zone.Width+x]!=0 && ShowsOasis(zone,x,y,flat))
            {
                PaintOasis(x,y,flat,ref ground,ref front,ref tint);
                return;
            }
            int floor=flat.LocalGround ? Base(ground) : -1;
            var kind=floor is >=0 and <4 ? SeenTerrain.Sand :
                floor is >=4 and <8 ? SeenTerrain.SaltPlate :
                floor is 12 or 13 or 14 or 15 ? SeenTerrain.Court :
                floor is 32 or 33 ? SeenTerrain.Paving : SeenTerrain.Unknown;
            if (flat.Remembered)
            {
                if (Base(front) is 16 or 17) kind=SeenTerrain.DesertWall;
                Fog.Observe(x,y,kind);
                return;
            }
            var body=Body(zone,x,y,flat);
            if (outlying && (bare || flat.AmbientBackdrop))
            {
                kind=SeenTerrain.Sand;
                // The open flats catalog omits isolated landmark sites. A
                // disclosed substrate can still have its own fallback glyph.
                var e=flat.Owner;
                if(e!=null && ((e.BlueprintName is "Sand" or "SaltCrust" or "RoadStone" or "SandstoneFloor"
                    && FlatPixelBeatingMaterialsCatalog.OrdinaryGround(e))
                    || (e.BlueprintName=="Floor" && FlatPixelSettlementGroundCatalog.OrdinaryGround(e))))
                    front=null;
            }
            if (kind!=SeenTerrain.Unknown || bare)
            {
                // A trap or an active coating can suppress local ground. Keep
                // its original foreground and marks over the visible floor.
                if ((bare || outlying) && Meets(zone,x,y,Plate)) kind=SeenTerrain.SaltPlate;
                int floorStyle=kind==SeenTerrain.SaltPlate ? Plate : Floor(zone,x,y);
                if (floorStyle>=Track && floorStyle<=Court)
                {
                    // The whole route supplies the shoulder. On the old
                    // approach the road takes the local color of blown sand.
                    if(floorStyle==Road && openFlats && imprint.OnRoad(x,y) && (imprint.Palette==40 || !Polished))
                        ground=Get(imprint.Palette==32 ? EarthenRoad+(Style(x,y)&7) : Road+15);
                    else ground=Get(GroundShape(zone,x,y,floorStyle));
                    // A clay or chalk sheet spans more frames than a path.
                    // Save material identity independently of the sprite layout.
                    kind=floorStyle switch
                    {
                        Track=>SeenTerrain.PackedTrail, Clay=>SeenTerrain.DryClay,
                        Gravel=>SeenTerrain.Shingle, ChalkBed=>SeenTerrain.SaltFlat,
                        Road=>SeenTerrain.Paving, Court=>SeenTerrain.Court, _=>SeenTerrain.Unknown
                    };
                }
                else ground=Get(floorStyle==Plate ? GroundShape(zone,x,y,Plate) : SandAt(x,y));
                // A shadow cannot confer shelter. Use the same interior
                // bit as the glare rule, and only replace plain dry sand.
                bool mat=false, lee=false;
                if(openFlats && !Polished && floorStyle is 1 or Track or Clay or Gravel or ChalkBed
                    && zone.GetCell(x,y) is { IsInterior:true,Explored:true,IsVisible:true }
                    && zone.TileState.Get(x,y) is not { IsEmpty:false })
                {
                    mat=Meets(zone,x,y-1,GuestScreen) || Meets(zone,x-1,y,GuestScreen) ||
                        Meets(zone,x+1,y,GuestScreen) || Meets(zone,x,y+1,GuestScreen);
                    int profile=floorStyle switch {Track=>1,Clay=>2,Gravel=>3,ChalkBed=>4,_=>0};
                    // The two wings of a wayside cistern flank a dry gap.
                    // Only an actual interior under disclosed masonry qualifies.
                    lee=!mat && Meets(zone,x,y-1,Wall);
                    ground=Get(lee ? WallLee+profile
                        : CoolFloor+2*profile+(mat?1:0));
                }
                var sun=mat ? Color.Lerp(Color.white,standingLight,.71f)
                    : lee ? mineralLight
                    : ground is BeatingFloorTile bed ? DryLight(bed) : light;
                tint=bare || (outlying && flat.AmbientBackdrop) ? sun : tint*sun;
            }
            int water=flat.Owner?.BlueprintName=="BrinePool" ? -1 : CoveredBrine(zone,x,y,flat.Owner);
            if(water>=0 && flat.ForegroundTile)
            {
                ground=Get(Shape(zone,x,y,water));
                kind=SeenTerrain.SaltWater;
                tint=waterLight;
            }
            if (body)
            {
                front=body;
                if (flat.Owner.BlueprintName=="BrinePool") kind=SeenTerrain.SaltWater;
                else if (flat.Owner.BlueprintName=="SandstoneWall") kind=SeenTerrain.DesertWall;
                else if (flat.Owner.BlueprintName=="StoneWall") kind=SeenTerrain.RuinStone;
                else if (flat.Owner.BlueprintName=="DuneCrest")
                {
                    kind=SeenTerrain.Dune;
                    // A front flight is painted behind the standing traveler.
                    // Its own solid backing must stay underneath as well,
                    // including the row overlapped by the projected landing.
                    // Only a native crest can move. Never suppress an actor.
                    if(openFlats && zone.HasDunePass && ArchwayArt.PlatformSetting==PlatformArtMode.Original
                        && zone.UpperLayout is { } layout && layout.TrySupport(x,y,out var support)
                        && support==UpperSupport.Solid &&
                        (layout.TryStair(x,y,out var landing) && landing.y>y ||
                         layout.TryStair(x,y+1,out var south) && south.y>y+1))
                    {
                        ground=body;
                        tint=light;
                        front=null;
                    }
                }
                else if (openFlats && flat.Owner.BlueprintName=="TentWall") kind=SeenTerrain.GuestWall;
            }
            Fog.Observe(x,y,kind);
        }

        // Keep the old village hearth distinct from packable finite
        // hearths. This is the same flame test used for the spark source.
        internal static bool LiveCampfire(Entity e) =>
            e?.GetPart<CampfirePart>() is { FiniteCooking:false } &&
            e.GetPart<ThermalPart>() is { IsAflame:true } &&
            e.GetPart<FuelPart>() is { IsExhausted:false };

        internal Color Tint(Tile t,Color color) => TintMaterial(t,color,light);

        internal Color ForegroundInk(Tile t,Color color,Entity owner)
        {
            if (!openFlats || owner?.BlueprintName is "DuneCrest" or "SandstoneWall" or "StoneWall")
                return Tint(t,color);
            // Iron and bone keep a readable edge against blue vault walls.
            // Preserve the ordinary sprite tint and any live status cue.
            if (owner?.BlueprintName=="SkeletalSentry" && IsSentry(t) || t && t==tiles[GuestKeeper])
                return color*Color.Lerp(Color.white,standingLight,.42f);
            // Lift the visible indigo edge out of the nearby remembered
            // cloth at night. Retain any color already applied by the game.
            if (t && owner?.BlueprintName=="TentWall" && IsGuestScreen(owner))
                return TintMaterial(t,color,Color.Lerp(Color.white,standingLight,.58f));
            if (t && (t==tiles[GuestPole] || t==tiles[GuestWell]))
                return color*Color.Lerp(Color.white,standingLight,.68f);
            return TintMaterial(t,color,owner?.BlueprintName=="BrinePool" ? waterLight : standingLight);
        }

        internal bool IsGuestPole(Tile tile) => openFlats && tile && tile==tiles[GuestPole];

        internal bool WearingHelm(Tile tile) => tile==tiles[Sentry] || tile==tiles[Sentry+1];

        internal bool IsSentry(Tile tile)
            => openFlats && tile && (tile==tiles[Sentry] || tile==tiles[Sentry+1]
                || tile==tiles[Sentry+2] || tile==tiles[Sentry+3]);

        Color TintMaterial(Tile t,Color color,Color grade)
        {
            if (!t || !t.sprite || t==tiles[Hood]) return color;
            if(t==tiles[Flame] || t==tiles[BrushFire] || t==tiles[BrushFire+1] ||
               t==tiles[BrushFire+2] || t==tiles[BrushFire+3] || t==tiles[Cookfire+1]) return Color.white;
            var source=t.sprite.texture;
            if (source!=page && source!=polishedSheet && source!=saltSheet && source!=crossings &&
                source!=shelterSheet && source!=encampments && source!=frontier && source!=retreat) return color;
            return color*grade;
        }
    }
}
