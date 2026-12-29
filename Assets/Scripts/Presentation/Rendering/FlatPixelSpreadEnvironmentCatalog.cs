using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>Approved turf, packed road and vegetation for ordinary Spread.
    /// Borrows immutable art/selector and owns cached views only. Opening sites,
    /// settlements, saved lairs, memory and gameplay remain separately authoritative.</summary>
    public sealed class FlatPixelSpreadEnvironmentCatalog : IDisposable
    {
        // Wilderness by default; a separate instance may admit its biome's ordinary special sites.
        System.Func<Zone, bool> admits = IsSupportedZone;
        /// <summary>Make this instance draw its biome's ordinary sinkhole surfaces
        /// (FlatPixelSiteAdmission) instead of the wilderness, with exactly the same rules and art.</summary>
        internal FlatPixelSpreadEnvironmentCatalog AdmittingSites(BiomeType biome)
        { admits = zone => FlatPixelSiteAdmission.IsOrdinarySite(zone, biome); return this; }

        const int Width=16, Height=24;
        readonly FlatPixelFallbackCatalog selector;
        public const string ConjuredFlowersResourcePath="Sprites/Live16x24/conjured-flowers";
        readonly Tile[] turf, road, hedges, tree, berry, bush, flowers, conjured, signpost, fieldSoil, fieldRows, plainWalls, reeds;
        // Only the default catalog may load optional local artwork.
        // Explicitly injected atlases keep their own resource boundaries.
        bool allowLocalArt;
        FlatPixelEastKitchenCatalog kitchen;
        readonly Tile[] shelterWall;
        bool disposed;
        static readonly Dictionary<string,Vector2Int> addresses=BuildAddresses();
        static Dictionary<string,Vector2Int> BuildAddresses()
        {
            var result=new Dictionary<string,Vector2Int>(StringComparer.Ordinal);
            for(int x=0;x<WorldMap.Width;x++)for(int y=0;y<WorldMap.Height;y++)
            {
                string id=WorldMap.ToZoneID(x,y);
                // Reserve addresses even when their mutable authority has been revoked.
                if(SpreadCompositionPlan.IsWildernessZone(id)&&id!=ReferenceGladePlan.ZoneID
                    &&id!="Overworld.11.9.0"&&id!="Overworld.11.8.0"
                    &&id!="Overworld.12.10.0"&&id!="Overworld.12.11.0")result.Add(id,new Vector2Int(x,y));
            }
            return result;
        }
        public FlatPixelSpreadEnvironmentCatalog(FlatPixelFallbackCatalog borrowedSelector)
            :this(Resources.Load<Texture2D>(FlatPixelSillEnvelopeCatalog.EnvironmentResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningGroundCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelHedgeCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelEastKitchenCatalog.ResourcePath),
                Resources.Load<Texture2D>(ConjuredFlowersResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.AnchorsResourcePath),
                Resources.Load<Texture2D>(FlatPixelEastFixtureCatalog.CellarResourcePath),borrowedSelector){ allowLocalArt = borrowedSelector != null; }

        /// <summary>Independent optional groups: Sill turf0–3 of9, opening road16/17 of21,
        /// sixteen hedge masks, north Tree0 of4, base Bush5 of10. Null/wrong-sized
        /// injection never reloads Resources. No soil frame is used as ordinary grass.</summary>
        public FlatPixelSpreadEnvironmentCatalog(Texture2D turf9,Texture2D ground21,Texture2D hedge16,
            Texture2D vegetation4,Texture2D base10,FlatPixelFallbackCatalog borrowedSelector)
            :this(turf9,ground21,hedge16,vegetation4,base10,null,borrowedSelector){ }

        /// <summary>Optional approved CharmFlowers frame14 of the18-frame East atlas.
        /// Older explicit injection stays unavailable; no hidden Resources reload.</summary>
        public FlatPixelSpreadEnvironmentCatalog(Texture2D turf9,Texture2D ground21,Texture2D hedge16,
            Texture2D vegetation4,Texture2D base10,Texture2D eastKitchen18,FlatPixelFallbackCatalog borrowedSelector)
            :this(turf9,ground21,hedge16,vegetation4,base10,eastKitchen18,null,borrowedSelector){ }

        /// <summary>Also the original conjured-flowers sprite (2 frames) for FlowerField.</summary>
        public FlatPixelSpreadEnvironmentCatalog(Texture2D turf9,Texture2D ground21,Texture2D hedge16,
            Texture2D vegetation4,Texture2D base10,Texture2D eastKitchen18,Texture2D conjured2,FlatPixelFallbackCatalog borrowedSelector)
            :this(turf9,ground21,hedge16,vegetation4,base10,eastKitchen18,conjured2,null,borrowedSelector){ }

        /// <summary>Also the opening's approved signpost, anchors frame 8 of 12, which the Beating
        /// already borrows (rank 2b, 2026-10-31: boundary-stone waysites).</summary>
        public FlatPixelSpreadEnvironmentCatalog(Texture2D turf9,Texture2D ground21,Texture2D hedge16,
            Texture2D vegetation4,Texture2D base10,Texture2D eastKitchen18,Texture2D conjured2,Texture2D anchors12,FlatPixelFallbackCatalog borrowedSelector)
            :this(turf9,ground21,hedge16,vegetation4,base10,eastKitchen18,conjured2,anchors12,null,borrowedSelector){ }

        public FlatPixelSpreadEnvironmentCatalog(Texture2D turf9,Texture2D ground21,Texture2D hedge16,
            Texture2D vegetation4,Texture2D base10,Texture2D eastKitchen18,Texture2D conjured2,Texture2D anchors12,Texture2D cellar9,FlatPixelFallbackCatalog borrowedSelector)
        {
            selector=borrowedSelector;if(selector==null)return;
            turf=Frames(turf9,9,0,4);road=Frames(ground21,21,16,2);hedges=Frames(hedge16,16,0,16);
            tree=Frames(vegetation4,4,0,1);berry=Frames(vegetation4,4,2,1);bush=Frames(base10,10,5,1);flowers=Frames(eastKitchen18,18,14,1);
            conjured=Frames(conjured2,2,0,2);signpost=Frames(anchors12,12,8,1);
            fieldSoil=Frames(ground21,21,18,1);fieldRows=Frames(base10,10,7,2);
            plainWalls=Frames(cellar9,9,8,1);
            shelterWall=Frames(turf9,9,8,1);
            reeds=Frames(base10,10,3,2);
        }
        public static bool IsSupportedZone(Zone zone)
        {
            if(zone?.ZoneID==null||!addresses.TryGetValue(zone.ZoneID,out var p))return false;
            var manager=WorldLocationContext.For(zone);var map=manager?.WorldMap;
            return manager?.CachedZones!=null&&manager.CachedZones.TryGetValue(zone.ZoneID,out var current)&&ReferenceEquals(zone,current)
                &&map?.Tiles!=null&&map.POIs!=null&&map.Tiles.GetLength(0)==WorldMap.Width&&map.Tiles.GetLength(1)==WorldMap.Height
                &&map.POIs.GetLength(0)==WorldMap.Width&&map.POIs.GetLength(1)==WorldMap.Height
                &&map.GetBiome(p.x,p.y)==BiomeType.Spread&&map.GetPOI(p.x,p.y)==null&&!LairStacks.HasSavedColumn(manager,zone.ZoneID);
        }
        public bool TryResolveGround(Zone zone,int x,int y,out Tile tile,out Entity floor)
        {
            tile=null;floor=null;if(!ReadyCell(zone,x,y,out var cell))return false;
            var state=zone.TileState.Get(x,y);bool fixture=false,petals=false;
            Entity grass=null,packed=null,field=null;
            foreach(var owner in cell.Occupants)
            {
                // Hidden/foreign/carried props cannot disclose themselves through a lower floor.
                if(!Placed(zone,cell,owner)||!VisiblePhysicalOwner(owner))continue;
                if(owner.BlueprintName=="Grass")
                {if(grass!=null||!Floor(owner,true))return false;grass=owner;}
                else if(owner.BlueprintName=="RoadStone")
                {if(packed!=null||!Floor(owner,false))return false;packed=owner;}
                else if(IsEligibleFieldRow(owner))
                {if(field!=null)return false;field=owner;}
                else if(IsEligibleFixture(owner))fixture=true;
                // An ordinary lit hearth stands on the real ground (2026-10-30).
                else if(FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(owner)){}
                // Only when its own sprite is available; otherwise it keeps competing as before.
                else if(conjured!=null&&IsConjuredFlowers(owner,state))petals=true;
                // Exact ordinary river reeds disclose their real floor, but do not
                // exempt it from live coatings as settlement fixtures can.
                else if(reeds!=null&&IsSupportedZone(zone)&&IsEligibleReed(owner)){}
                else if(CompetingGround(owner))return false;
            }
            // Hazard marks remain on the independent higher tile-state layer. This
            // exception represents real ground under exact fixtures, never Water.
            // A conjured patch re-asserts only its own petals residue; that is not foreign live state.
            // Dry heat and embers sit above the original grass or road. Keep
            // its surface beneath a fire death instead of exposing a glyph.
            if(state!=null&&!state.IsEmpty&&!fixture&&!(petals&&SolePetals(state))&&!FireGroundTile.DryFire(state))return false;
            // Old field soil belongs to the actual row, including row-only cells.
            // A road or any live state is not an ordinary dry field substrate.
            if(field!=null)
            {
                // A ground claim suppresses this owner's glyph in the world composer.
                // Keep that fallback visible when the optional body atlas is unavailable.
                if(packed!=null||fieldSoil==null||fieldRows==null||!DryFieldCell(zone,x,y))return false;
                floor=field;tile=fieldSoil[0];return true;
            }
            floor=packed??grass;if(floor==null)return false;
            tile=packed!=null?road==null?null:road[(x+y)&1]:turf==null?null:turf[VariantAt(x,y)];
            if(tile!=null)return true;floor=null;return false;
        }
        internal bool CanReceiveTreeContactShadow(Zone zone,int x,int y,Entity source)
        {
            if(zone?.ZoneID!="Overworld.10.15.0"||!IsSupportedZone(zone)||!ReadyCell(zone,x,y,out var cell)
                ||source?.BlueprintName!="Tree"||!IsEligiblePlant(source)||!Placed(zone,cell,source)||!Selected(zone,x,y,source)
                ||!TryResolveGround(zone,x,y,out var ground,out var floor)||ground==null||floor?.BlueprintName!="Grass")return false;
            var state=zone.TileState.Get(x,y);if(state!=null&&!state.IsEmpty)return false;
            foreach(var owner in cell.Occupants)
                if(Placed(zone,cell,owner)&&VisiblePhysicalOwner(owner)&&!ReferenceEquals(owner,source)&&!ReferenceEquals(owner,floor))return false;
            return true;
        }
        // A wayside kitchen is an ordinary wilderness stop. Do not admit the
        // connected kitchen, its services or the rest of its enclosing region.
        bool Wayside(Zone zone, Entity owner, int x, int y, out Tile tile)
        {
            tile = null;
            if(owner?.BlueprintName is "DroversTrough" or "HitchingPost")return Drovers(zone,owner,x,y,out tile);
            string role = owner?.BlueprintName switch
            {
                "SpreadWaysideCook" => "resident",
                "StoneWall" => "shelter",
                "Oven" => "oven",
                _ => null
            };
            if (role == null || owner.GetProperty(SpreadExplorationResidents.RoleKey) != role ||
                !IsSupportedZone(zone)) return false;
            var c=zone.GetCell(x,y,zone.LevelOf(owner));
            if(c==null || !Placed(zone,c,owner) || !c.IsVisible || !c.Explored ||
                c.Level==WalkLevel.Upper && !zone.HasBakehouse) return false;
            if (role == "shelter")
            {
                if (shelterWall == null || FlatPixelSillEnvelopeCatalog.ForegroundFrame(owner) != 8) return false;
                tile = shelterWall[0];
                return true;
            }
            if (!allowLocalArt) return false;
            kitchen ??= new FlatPixelEastKitchenCatalog();
            return kitchen.TryResolve(owner,out tile);
        }

        Texture2D droversSheet;
        Tile[] drovers;
        bool Drovers(Zone zone,Entity owner,int x,int y,out Tile tile)
        {
            tile=null;
            bool post=owner.BlueprintName=="HitchingPost";
            if(!allowLocalArt || !IsSupportedZone(zone) || !Placed(zone,zone.GetCell(x,y),owner) ||
                !Plain(owner) || !Owned<PhysicsPart>(owner).Solid || !owner.HasTag("Solid") ||
                Owned<RenderPart>(owner) is not {RenderLayer:1} r || r.RenderString!=(post ? "|" : "O") ||
                r.ColorString!=(post ? "&w" : "&C") || !string.IsNullOrEmpty(r.BackgroundColor) ||
                !string.IsNullOrEmpty(r.GlyphVariants))return false;
            int frame=4;
            if(post)
            {
                var hp=Owned<DestructiblePart>(owner);
                if(hp==null || hp.Gone || hp.HP<=0 || hp.MaxHP<=0)return false;
                frame=DestructionSystem.CrateDamage(hp.HP,hp.MaxHP);
            }
            else if(Owned<WellPart>(owner)==null)return false;
            if(drovers==null)
            {
                droversSheet=new Texture2D(Width*5,Height,TextureFormat.RGBA32,false)
                {
                    name="Drovers' stop",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                var pixels=new Color32[Width*5*Height];
                for(int f=0;f<=4;f++)DrawDrovers(pixels,f);
                droversSheet.SetPixels32(pixels);
                droversSheet.Apply(false,true);
                drovers=Frames(droversSheet,5,0,5);
            }
            tile=drovers[frame];
            return true;
        }

        static void DrawDrovers(Color32[] sheet,int f)
        {
            void Bar(int x,int y,int w,int h,int rgb,byte a=255)
            {
                var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
                for(int j=y;j<y+h;j++)
                for(int i=x;i<x+w;i++)sheet[f*Width+i+j*Width*5]=color;
            }
            const int iron=0x212025,oak=0x442519;
            if(f==4)
            {
                // Stone feet, curved end cheeks, polished lip and a split reed.
                Bar(1,2,14,3,0x1e170f,123);
                Bar(2,3,3,2,iron);Bar(11,3,3,2,iron);
                Bar(0,5,16,7,iron);Bar(1,4,14,9,iron);
                Bar(1,6,14,6,0x766956);Bar(2,5,11,1,0x544b47);
                Bar(2,6,3,1,0xaa9266);Bar(10,5,1,3,0x473d34);
                Bar(1,8,14,4,0xe7ca91);Bar(2,9,12,3,0x194153);
                Bar(2,9,12,2,0x408f98);Bar(3,10,4,1,0x96dbd2);
                Bar(13,6,2,3,0x928064);Bar(0,12,4,5,oak);Bar(1,12,2,4,0xb97934);
                Bar(1,14,6,3,oak);Bar(1,15,5,1,0xf7c47a);Bar(5,12,1,2,0x8fcdda);
                Bar(5,9,2,1,0xe5ffff);Bar(10,10,2,1,0xcafff1);
                return;
            }
            // A splintering rail and worn ring. The iron survives the last chip.
            Bar(3,2,10,2,0x201708,121);
            Bar(4,3,6,16,oak);Bar(5,4,3,14,0xb7793c);Bar(5,7,1,9,0xd3a756);
            Bar(5,17,4,1,0xffdc90);Bar(4,5,6,2,iron);Bar(5,6,3,1,0x897b66);
            int start=1+f;
            Bar(start,12,13-start,4,oak);Bar(start+1,13,11-start,2,0xa96d39);
            Bar(start+1,14,9-start,1,0xf4c578);Bar(7,11,5,2,iron);
            Bar(8,8,1,4,iron);Bar(12,8,1,4,iron);Bar(9,7,3,1,iron);
            Bar(9,8,1,4,0xb4b6ad);Bar(10,8,2,1,0x777977);Bar(11,10,1,2,0xf3e1b9);
            if(f>0){Bar(5,10,2,1,oak);Bar(6,9,1,1,0xffd693);}
            if(f>1){Bar(4,16,2,3,0,0);Bar(6,16,1,2,oak);Bar(5,11,1,1,oak);}
            if(f>2){Bar(4,8,2,4,0,0);Bar(6,7,1,4,oak);Bar(2,3,2,1,0xd99a4c);}
        }

        // The hinge repair is independent of impact damage. Both survive Continue.
        Texture2D wicketSheet;
        Tile[] wickets;
        bool Wicket(Zone zone,int x,int y,Entity e,out Tile tile)
        {
            tile=null;
            if(!allowLocalArt || !IsSupportedZone(zone) || !Placed(zone,zone.GetCell(x,y),e) || !Plain(e)
                || Owned<DoorPart>(e) is not DoorPart door || !string.IsNullOrEmpty(door.OwnerId)
                || Owned<DestructiblePart>(e) is not DestructiblePart hp || hp.Gone || hp.HP<=0 || hp.MaxHP<=0
                || e.HasPart<LockPart>() || e.HasPart<SpatialFootprintPart>()
                || Owned<RenderPart>(e).RenderString!=(door.IsClosed ? "+" : "/")) return false;
            bool bent=false;
            if(e.BlueprintName=="GleanersBuckledWicket")
            {
                if(Owned<RepairablePart>(e) is not {PortableEquipment:false,RecipeId:"timber-wicket-hinge"}) return false;
                bent=RepairablePart.BlocksFunction(e);
            }
            if(wickets==null)
            {
                wicketSheet=new Texture2D(Width*12,Height,TextureFormat.RGBA32,false)
                {
                    name="Field wicket",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
                var pixels=new Color32[Width*12*Height];
                for(int i=0;i<12;i++) DrawWicket(pixels,i);
                wicketSheet.SetPixels32(pixels);
                wicketSheet.Apply(false,true);
                wickets=Frames(wicketSheet,12,0,12);
            }
            int wear=DestructionSystem.CrateDamage(hp.HP,hp.MaxHP);
            tile=wickets[(bent ? 0 : door.IsClosed ? 4 : 8)+wear];
            return true;
        }

        static void DrawWicket(Color32[] sheet,int frame)
        {
            int wear=frame%4;
            bool broken=frame<4,open=frame>=8;
            void Dot(int x,int y,int tint,byte alpha=255)
            {
                sheet[frame*Width+x+y*Width*12]=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,alpha);
            }
            // Chopped oak posts with end grain, a cast foot shadow and iron straps.
            for(int i=0;i<2;i++)
            {
                int x=i*13;
                for(int u=0;u<3;u++)
                {
                    Dot(x+u,2,0x21180e,104);
                    for(int y=3;y<=17;y++) Dot(x+u,y,u==2 || y==3 ? 0x372116 :
                        y==17 ? 0x59341a : y==16 ? 0xe8bf73 : u==0 ? 0xb57b36 : 0x815127);
                }
                Dot(x+1,16,0xce9443);
                Dot(x,4,0x654328);
                if(i==1 && wear>=2) { Dot(x,13,0x372315);Dot(x+1,12,0xe2ac5c); }
            }
            for(int u=3;u<=12;u++)
            {
                if(open && u>5) break;
                int drop=broken ? (u-3)/2 : 0;
                if(!open) Dot(u,2,0x2c1b13,66);
                int x=u;
                if((u-3)%3==0 && (wear<2 || u!=9))
                {
                    for(int j=5;j<=14;j++)Dot(x,j-drop,j==14 ? 0xf0be67 : j==5 ? 0x36221a : 0x764121);
                    if(x<12)for(int j=5;j<=14;j++)Dot(x+1,j-drop,0x51321c);
                }
                for(int rail=7;rail<=12;rail+=5)
                {
                    if(rail==12 && (wear>=1 && u>=8 && u<=9 || wear>=2 && u==10))continue;
                    if(rail==7 && wear==3 && u>=6 && u<=10)continue;
                    int y=rail-drop+(open ? 4*(u-3) : 0);
                    Dot(x,y-1,0x301a11);
                    Dot(x,y,0xa46527);
                    Dot(x,y+1,0xe1a455);
                }
                if(!open && wear<3)Dot(x,7+(u-3)*5/9-drop,0xc8863d);
            }
            for(int h=0;h<2;h++)
            {
                int y=7+h*5;
                for(int i=1;i<5;i++)Dot(i,y,0x353432);
                Dot(2,y,0xc2c7ad);
                Dot(3,y,0x787a69);
            }
            if(broken) { Dot(12,12,0x362214);Dot(12,11,0xc2813c); }
            else if(!open){Dot(12,11,0x34281c);Dot(13,11,0xe2c477);}
        }

        public bool TryResolveForeground(Zone zone,int x,int y,Entity owner,out Tile tile)
        {
            tile=null;if(!ReadyCell(zone,x,y,out _)||!Selected(zone,x,y,owner))return false;
            if(Wayside(zone,owner,x,y,out tile))return true;
            if(owner.BlueprintName is "GleanersBuckledWicket" or "SpreadFieldGate") return Wicket(zone,x,y,owner,out tile);
            if(owner.BlueprintName=="Reeds")
            {
                if(reeds==null||!IsSupportedZone(zone)||!IsEligibleReed(owner))return false;
                tile=reeds[(x+y)&1];return true;
            }
            if(owner.BlueprintName=="Wall")
            {
                if(!IsSupportedZone(zone)||plainWalls==null||!FlatPixelStumpMaterialsCatalog.IsOrdinaryStoneWall(owner))return false;
                tile=plainWalls[0];return true;
            }
            if(IsEligibleFieldRow(owner))
            {
                if(fieldRows==null||!DryFieldCell(zone,x,y))return false;
                tile=fieldRows[owner.GetPart<FieldHarvestPart>()?.Harvested==false?0:1];return true;
            }
            if(owner.BlueprintName=="FlowerField")
            {
                if(conjured==null||!IsConjuredFlowers(owner,zone.TileState.Get(x,y)))return false;
                tile=conjured[(x+y)&1];return true;
            }
            if(owner.BlueprintName=="Signpost")
            {if(signpost==null||!IsEligibleSignpost(owner))return false;tile=signpost[0];return true;}
            if(!EligibleBody(owner)&&!IsEligibleBerryBush(owner))return false;
            switch(owner.BlueprintName)
            {
                case "Tree":tile=tree==null?null:tree[0];break;
                case "BerryBush":tile=berry==null?null:berry[0];break;
                case "Bush":tile=bush==null?null:bush[0];break;
                case "CharmFlowers":tile=flowers==null?null:flowers[0];break;
                case "Hedge":
                    if(hedges==null)return false;int mask=0;
                    if(HedgeAt(zone,x,y-1))mask|=1;if(HedgeAt(zone,x+1,y))mask|=2;
                    if(HedgeAt(zone,x,y+1))mask|=4;if(HedgeAt(zone,x-1,y))mask|=8;
                    tile=hedges[mask];break;
            }
            return tile!=null;
        }
        /// <summary>Current disclosed floor or selected vegetation; caller still authorizes its
        /// exact document. A covering actor does not replace the lower floor's identity.
        /// Hedge portraits use isolated frame0 and cannot reveal surrounding topology.</summary>
        public bool TryGetSubjectSprite(Zone zone,Entity owner,int x,int y,out Sprite sprite)
        {
            sprite=null;if(owner==null||!ReadyCell(zone,x,y,out _))return false;
            if(Wayside(zone,owner,x,y,out var stop)){sprite=stop.sprite;return sprite!=null;}
            // The exact reader subject may be under the Player without becoming
            // the selected world foreground. Never substitute the Player's body.
            if(owner.BlueprintName=="Reeds")
            {
                if(reeds==null||!IsSupportedZone(zone)||!IsEligibleReed(owner)||!Placed(zone,zone.GetCell(x,y),owner))return false;
                sprite=reeds[(x+y)&1].sprite;return true;
            }
            if(IsEligibleFieldRow(owner))
            {
                if(fieldRows==null||!Placed(zone,zone.GetCell(x,y),owner)||!DryFieldCell(zone,x,y))return false;
                sprite=fieldRows[owner.GetPart<FieldHarvestPart>()?.Harvested==false?0:1].sprite;return true;
            }
            if(owner.BlueprintName=="Grass"||owner.BlueprintName=="RoadStone")
            {
                if(!TryResolveGround(zone,x,y,out var material,out var floor)||!ReferenceEquals(floor,owner))return false;
                sprite=material.sprite;return true;
            }
            // The reader separately authorizes its exact subject. A Player may
            // cover these non-solid flowers without replacing their portrait.
            if(owner.BlueprintName=="FlowerField")
            {
                if(conjured==null||!Placed(zone,zone.GetCell(x,y),owner)||!IsConjuredFlowers(owner,zone.TileState.Get(x,y)))return false;
                sprite=conjured[(x+y)&1].sprite;return true;
            }
            if(owner.BlueprintName=="CharmFlowers")
            {
                if(flowers==null||!EligibleFlowers(owner)||!Placed(zone,zone.GetCell(x,y),owner))return false;
                sprite=flowers[0].sprite;return true;
            }
            if(!Selected(zone,x,y,owner))return false;
            if(owner.BlueprintName=="Hedge")
            {if(hedges==null||!EligibleBody(owner))return false;sprite=hedges[0].sprite;return true;}
            if(TryResolveForeground(zone,x,y,owner,out var body)){sprite=body.sprite;return true;}
            return false;
        }
        bool ReadyCell(Zone zone,int x,int y,out Cell cell)
        {
            cell=null;if(disposed||selector==null||!admits(zone))return false;cell=zone.GetCell(x,y);
            return cell!=null&&cell.ParentZone==zone&&ReferenceEquals(zone.GetCell(cell.X,cell.Y),cell)
                &&cell.X==x&&cell.Y==y&&cell.Explored&&cell.IsVisible;
        }
        bool Selected(Zone zone,int x,int y,Entity owner)
            =>owner!=null&&selector.TryResolve(zone,x,y,out var v)&&!v.Remembered&&ReferenceEquals(v.Owner,owner);
        bool HedgeAt(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);return cell!=null&&cell.Explored&&cell.IsVisible
                &&selector.TryResolve(zone,x,y,out var v)&&!v.Remembered&&v.Owner?.BlueprintName=="Hedge"&&EligibleBody(v.Owner);
        }
        static bool IsEligibleReed(Entity owner)
        {
            if(owner?.BlueprintName!="Reeds"||!Plain(owner)||ForeignMeaning(owner)
                ||!FlatPixelSoddenTravelCatalog.IsSettlementFixture(owner,0,0))return false;
            var render=Owned<RenderPart>(owner);
            return render.RenderString=="|"&&render.GlyphVariants=="|!"&&render.ColorString=="&G"
                &&render.RenderLayer==1&&string.IsNullOrEmpty(render.BackgroundColor);
        }
        static bool Floor(Entity owner,bool grass)
        {
            if(!Plain(owner)||!owner.HasTag("Terrain")||owner.HasTag("Wall")||owner.HasTag("Solid")||owner.HasTag("Barren")
                ||Owned<PhysicsPart>(owner).Solid||ForeignMeaning(owner))return false;
            var r=Owned<RenderPart>(owner);
            if(grass)return owner.HasTag("Vegetation")&&owner.HasTag("Plantable")&&r.RenderString=="."
                &&r.ColorString=="&g"&&r.BackgroundColor=="^g"&&r.GlyphVariants=="...,.'`"&&r.RenderLayer==0;
            return !owner.HasTag("Vegetation")&&r.RenderString=="="&&r.ColorString=="&y"
                &&string.IsNullOrEmpty(r.BackgroundColor)&&string.IsNullOrEmpty(r.GlyphVariants)&&r.RenderLayer==0;
        }
        /// <summary>A Bush or Tree the Spread would draw natively, by exactly its rule. Shared with
        /// ordinary settlements.</summary>
        internal static bool IsEligiblePlant(Entity owner)
            => (owner?.BlueprintName == "Bush" || owner?.BlueprintName == "Tree") && EligibleBody(owner);
        /// <summary>Canonical FlowerField ("conjured flowers"): magenta '*' vegetation terrain with its own charm,
        /// lifespan and a petals-only residue source (no coating, heat, cold or charge); the cell holds nothing
        /// but that petals residue, if anything. Never CharmFlowers, which keep their own approved bells.</summary>
        public static bool IsConjuredFlowers(Entity owner, ZoneTileState.TileState state)
        {
            if(owner?.BlueprintName!="FlowerField"||!Plain(owner)||!owner.HasTag("Terrain")||!owner.HasTag("Vegetation")
                ||owner.HasTag("Wall")||owner.HasTag("Solid")||Owned<PhysicsPart>(owner).Solid)return false;
            if(owner.HasPart<CropPart>()||owner.HasPart<FieldHarvestPart>()||owner.HasPart<CultivatedSoilPart>()||owner.HasPart<HarvestablePart>()
                ||owner.HasPart<LiquidPoolPart>()||owner.HasPart<GasPoolPart>()||owner.HasPart<TriggerOnStepPart>()||owner.HasPart<ContainerPart>()
                ||owner.HasPart<BrainPart>()||owner.HasPart<DestructiblePart>())return false;
            var render=Owned<RenderPart>(owner);var source=Owned<TileStateSourcePart>(owner);
            if(render.RenderString!="*"||render.ColorString!="&M"||render.RenderLayer!=0
                ||!string.IsNullOrEmpty(render.BackgroundColor)||!string.IsNullOrEmpty(render.GlyphVariants)
                ||Owned<FlowerCharmPart>(owner)==null||Owned<LifespanPart>(owner)==null
                ||source==null||source.Residue!="petals"||!string.IsNullOrEmpty(source.Coating)
                ||source.Heat!=0||source.Cold!=0||source.Charge!=0)return false;
            return state==null||state.IsEmpty||SolePetals(state);
        }
        internal static bool SolePetals(ZoneTileState.TileState state)
            =>state!=null&&state.Coatings.Count==0&&state.Residues.Count==1&&state.Residues[0].Id=="petals"&&state.Residues[0].Turns>0
                &&state.Heat==0&&state.Cold==0&&state.Charge==0&&string.IsNullOrEmpty(state.Cloud);
        static bool EligibleBody(Entity owner)
        {
            if(owner?.BlueprintName=="CharmFlowers")return EligibleFlowers(owner);
            if(owner==null||!Plain(owner)||ForeignMeaning(owner, ownHarvest: owner.BlueprintName=="Tree"
                && Owned<HarvestablePart>(owner)?.IsTimberChop==true)||!owner.HasTag("Vegetation")||owner.HasTag("Wall"))return false;
            string role=owner.BlueprintName;if(role!="Hedge"&&role!="Tree"&&role!="Bush")return false;
            var render=Owned<RenderPart>(owner);var structure=Owned<DestructiblePart>(owner);var thermal=Owned<ThermalPart>(owner);
            bool low=role=="Bush";
            if(render.RenderString!=(low?";":role=="Tree"?"T":"#")||render.ColorString!="&G"||render.RenderLayer!=(low?0:1)
                ||!string.IsNullOrEmpty(render.BackgroundColor)||!string.IsNullOrEmpty(render.GlyphVariants)
                ||Owned<PhysicsPart>(owner).Solid==low||structure==null||structure.Gone||structure.HP<=0
                ||Owned<MaterialPart>(owner)?.MaterialID!=(role=="Tree"?"Wood":"Plant")
                ||thermal==null||!float.IsFinite(thermal.Temperature)||!float.IsFinite(thermal.FlameTemperature)||!float.IsFinite(thermal.FreezeTemperature))return false;
            return low?owner.HasTag("Terrain")&&!owner.HasTag("Solid"):!owner.HasTag("Terrain");
        }
        /// <summary>The opening's berry-bush rule (FlatPixelOpeningArtCatalog.VegetationFrameOf), held to the
        /// canonical ';' &r body: non-solid standing vegetation with one unspent WildBerries harvest in range,
        /// whole, and nothing else foreign. A real harvest removes the bush; no spent frame exists.</summary>
        internal static bool IsEligibleBerryBush(Entity owner)
        {
            if(owner?.BlueprintName!="BerryBush"||!Plain(owner)||ForeignMeaning(owner,true)||!owner.HasTag("Vegetation")
                ||owner.HasTag("Terrain")||owner.HasTag("Wall")||owner.HasTag("Solid")||Owned<PhysicsPart>(owner).Solid)return false;
            var render=Owned<RenderPart>(owner);var structure=Owned<DestructiblePart>(owner);var harvest=Owned<HarvestablePart>(owner);
            return render.RenderString==";"&&render.ColorString=="&r"&&string.IsNullOrEmpty(render.BackgroundColor)&&string.IsNullOrEmpty(render.GlyphVariants)
                &&structure!=null&&!structure.Gone&&structure.HP>0
                &&harvest!=null&&!harvest.Harvested&&harvest.YieldBlueprint=="WildBerries"&&harvest.YieldMin>0&&harvest.YieldMax>=harvest.YieldMin
                &&harvest.YieldMax<=HarvestablePart.MaximumYieldCount&&harvest.YieldChance>0&&harvest.YieldChance<=100;
        }
        /// <summary>The canonical weathered signpost: the solid 'I' &amp;y post whose only meaning is its
        /// carved directions (RegionalSignpostPart), with no material, structure or other state.
        /// The Beating admits the same body to the same frame.</summary>
        internal static bool IsEligibleSignpost(Entity owner)
        {
            if(owner?.BlueprintName!="Signpost"||!Plain(owner)||ForeignMeaning(owner)||Owned<RegionalSignpostPart>(owner)==null
                ||owner.HasTag("Terrain")||owner.HasTag("Wall")||owner.HasTag("Vegetation")||!Owned<PhysicsPart>(owner).Solid
                ||owner.HasPart<MaterialPart>()||owner.HasPart<ThermalPart>()||owner.HasPart<DestructiblePart>())return false;
            var render=Owned<RenderPart>(owner);
            return render.RenderString=="I"&&render.ColorString=="&y"&&render.RenderLayer==1
                &&string.IsNullOrEmpty(render.BackgroundColor)&&string.IsNullOrEmpty(render.GlyphVariants);
        }
        static bool EligibleFlowers(Entity owner)
        {
            if(owner?.BlueprintName!="CharmFlowers"||!Plain(owner)||ForeignMeaning(owner)
                ||!owner.HasTag("Terrain")||!owner.HasTag("Vegetation")||owner.HasTag("Wall")||owner.HasTag("Solid")
                ||Owned<PhysicsPart>(owner).Solid)return false;
            var render=Owned<RenderPart>(owner);
            return render.RenderString=="*"&&render.ColorString=="&M"&&render.RenderLayer==0
                &&string.IsNullOrEmpty(render.BackgroundColor)&&string.IsNullOrEmpty(render.GlyphVariants);
        }
        static bool Plain(Entity owner)
        {
            if(owner==null||owner.HasTag("Creature")||owner.HasTag("Player")||owner.HasTag("Item"))return false;
            var render=Owned<RenderPart>(owner);var physics=Owned<PhysicsPart>(owner);
            if(render==null||!render.Visible||physics==null||physics.Takeable||physics.InInventory!=null||physics.Equipped!=null
                ||!string.IsNullOrEmpty(render.VisualID)||!string.IsNullOrEmpty(render.VisualVariant)
                ||!string.IsNullOrEmpty(render.DetailColor)||!string.IsNullOrEmpty(render.TileColor))return false;
            if(owner.HasPart<StackerPart>()){var s=Owned<StackerPart>(owner);if(s==null||s.StackCount<=0)return false;}
            if(owner.HasPart<StatusEffectsPart>()&&Owned<StatusEffectsPart>(owner)==null)return false;
            if(!owner.HasPart<SpatialFootprintPart>())return true;
            var footprint=Owned<SpatialFootprintPart>(owner);
            return footprint!=null&&footprint.Offsets.Length==1&&footprint.Offsets[0]==Vector2Int.zero;
        }
        static bool Placed(Zone zone,Cell cell,Entity owner)
        {
            if(owner==null||owner.SpatialZone!=zone)return false;var anchor=zone.GetEntityCell(owner);
            if(anchor==null||!anchor.Objects.Contains(owner))return false;var footprint=owner.GetPart<SpatialFootprintPart>();
            return footprint==null?anchor==cell:footprint.ParentEntity==owner&&zone.IsFootprintCurrent(owner)
                &&SpatialQuery.DistanceToCell(zone,owner,cell.X,cell.Y)==0;
        }
        static bool VisiblePhysicalOwner(Entity owner)
        {
            var r=Owned<RenderPart>(owner);var p=Owned<PhysicsPart>(owner);var stack=owner.GetPart<StackerPart>();
            return r!=null&&r.Visible&&p!=null&&p.InInventory==null&&p.Equipped==null
                &&(stack==null||stack.ParentEntity==owner&&stack.StackCount>0);
        }
        static bool CompetingGround(Entity owner)
            =>owner.HasPart<CropPart>()||owner.HasPart<FieldHarvestPart>()||owner.HasPart<CultivatedSoilPart>()
                ||owner.HasPart<LiquidPoolPart>()||BloomSporeArt.BlocksGround(owner)||owner.HasPart<TileStateSourcePart>()||owner.HasPart<TriggerOnStepPart>()
                ||owner.HasTag("WellGroundMarker")||owner.HasTag("OvenGroundMarker")||owner.HasTag("LanternGroundMarker")
                ||owner.HasTag("Terrain")&&!owner.HasTag("Wall")
                &&!(owner.BlueprintName=="Bush"&&EligibleBody(owner))&&!EligibleFlowers(owner);
        // Shared by the ordinary-Spread body and lower-ground paths. Existing
        // opening contracts are intentionally unchanged. No rendering/allocation here.
        internal static bool IsEligibleFixture(Entity owner)
        {
            if(owner==null||(owner.BlueprintName!="CopperPipe"&&owner.BlueprintName!="PeatBog"&&owner.BlueprintName!="SteamVent"))return false;
            if(!Plain(owner)||!owner.HasTag("Terrain")||owner.HasTag("Solid")||owner.HasTag("Wall")
                ||owner.HasPart<Body>()||owner.HasPart<BrainPart>()||owner.HasPart<ContainerPart>()
                ||owner.HasPart<DoorPart>()||owner.HasPart<RepairablePart>()||owner.HasPart<HarvestablePart>()
                ||owner.HasPart<CropPart>()||owner.HasPart<FieldHarvestPart>()||owner.HasPart<CultivatedSoilPart>()
                ||owner.HasPart<TriggerOnStepPart>()||owner.HasPart<WellPart>()||owner.HasPart<ForgePart>()
                ||owner.HasPart<AlchemyStillPart>()||owner.HasPart<GasPoolPart>()||owner.GetStat("Hitpoints")!=null)return false;
            // Reject duplicate or foreign parts instead of borrowing another owner's identity.
            for(int i=0;i<owner.Parts.Count;i++)
            {
                if(owner.Parts[i].ParentEntity!=owner)return false;
                for(int j=0;j<i;j++)if(owner.Parts[i].GetType()==owner.Parts[j].GetType())return false;
            }
            if(owner.BlueprintName=="SteamVent")return FlatPixelSharedSteamVentCatalog.IsEligibleBody(owner);
            if(!FlatPixelNellaCornerCatalog.IsEligibleFixtureBody(owner))return false;
            var render=Owned<RenderPart>(owner);
            if(render.RenderLayer!=1||!string.IsNullOrEmpty(render.BackgroundColor))return false;
            if(owner.BlueprintName=="CopperPipe")return !owner.HasPart<LiquidPoolPart>()&&!owner.HasPart<TileStateSourcePart>();
            var source=Owned<TileStateSourcePart>(owner);
            return source!=null&&source.CoatingTurns==4&&source.Heat==0&&source.Cold==0&&source.Charge==0
                &&!source.RadiatesEnergy&&string.IsNullOrEmpty(source.Residue);
        }
        /// <param name="ownHarvest">The owner's own harvest is part of its identity, such as berries or timber.</param>
        static bool ForeignMeaning(Entity owner,bool ownHarvest=false,bool ownField=false,bool prepared=false)
            =>owner.HasPart<CropPart>()||!ownField&&owner.HasPart<FieldHarvestPart>()||(!prepared&&owner.HasPart<CultivatedSoilPart>())||!ownHarvest&&owner.HasPart<HarvestablePart>()
                ||owner.HasPart<RepairablePart>()||owner.HasPart<DoorPart>()||owner.HasPart<ContainerPart>()||owner.HasPart<BrainPart>()||owner.HasPart<Body>()
                ||owner.HasPart<LiquidPoolPart>()||owner.HasPart<GasPoolPart>()||owner.HasPart<TileStateSourcePart>()||owner.HasPart<TriggerOnStepPart>()
                ||owner.HasPart<WellPart>()||owner.HasPart<ForgePart>()||owner.HasPart<AlchemyStillPart>()||owner.HasPart<CampfirePart>()||owner.HasPart<TorchLightPart>()
                ||owner.HasTag("WellGroundMarker")||owner.HasTag("OvenGroundMarker")||owner.HasTag("LanternGroundMarker");
        static T Owned<T>(Entity owner) where T:Part
        {
            T found=null;for(int i=0;i<owner.Parts.Count;i++)if(owner.Parts[i] is T part)
            {if(found!=null||part.ParentEntity!=owner)return null;found=part;}return found;
        }
        // Harvest keeps RipeCropRow and layer2; prepared beds retain their own policy.
        internal static bool IsEligibleFieldRow(Entity owner) => OrdinaryRow(owner,false);

        // Prepare keeps the harvested terrain owner and its original layer.
        // Only this exact spent bed yields foreground priority to new crops.
        internal static bool PreparedStubble(Entity owner)
            => owner?.BlueprintName=="RipeCropRow" && owner.HasPart<CultivatedSoilPart>()
                && owner.GetPart<FieldHarvestPart>() is { Harvested:true }
                && OrdinaryRow(owner,true);

        static bool OrdinaryRow(Entity owner,bool prepared)
        {
            if(owner==null||(owner.BlueprintName!="CropRow"&&owner.BlueprintName!="RipeCropRow")
                ||!Plain(owner)||ForeignMeaning(owner,ownField:true,prepared:prepared)||!owner.HasTag("Terrain")
                ||!owner.HasTag("Vegetation")||owner.HasTag("Wall")||owner.HasTag("Solid")
                ||Owned<PhysicsPart>(owner).Solid)return false;
            var render=Owned<RenderPart>(owner);var field=Owned<FieldHarvestPart>(owner);
            if(!string.IsNullOrEmpty(render.BackgroundColor)||!string.IsNullOrEmpty(render.GlyphVariants))return false;
            bool ripe=owner.BlueprintName=="RipeCropRow";
            if(ripe&&(field==null||field.YieldBlueprint!="Emberwheat"||field.YieldCount!=1))return false;
            if(!ripe&&owner.HasPart<FieldHarvestPart>())return false;
            bool standing=ripe&&!field.Harvested;
            return render.RenderLayer==(ripe?2:0)&&render.RenderString==(standing?"Y":"\"")
                &&render.ColorString==(standing?"&Y":"&w");
        }
        internal static bool DryFieldCell(Zone zone,int x,int y)
        {
            var cell=zone.GetCell(x,y);var state=zone.TileState.Get(x,y);
            if(cell==null||state!=null&&!state.IsEmpty)return false;
            int rows=0;
            foreach(var owner in cell.Occupants)
            {
                if(!Placed(zone,cell,owner)||!VisiblePhysicalOwner(owner))continue;
                if(IsEligibleFieldRow(owner)){if(++rows>1)return false;}
                else if(owner.BlueprintName=="Grass"){if(!Floor(owner,true))return false;}
                else if(CompetingGround(owner)||owner.HasTag("Terrain")&&!owner.HasTag("Wall"))return false;
            }
            return rows==1;
        }
        static int VariantAt(int x,int y)
        {uint value=unchecked((uint)x*0x9e3779b1u^(uint)y*0x85ebca77u);value^=value>>16;value=unchecked(value*0x7feb352du);value^=value>>15;return(value&15u)<12u?0:1+(int)((value>>4)%3u);}
        static Tile[] Frames(Texture2D source,int atlasCount,int start,int count)
        {
            if(source==null||source.width!=atlasCount*Width||source.height!=Height)return null;var result=new Tile[count];
            for(int i=0;i<count;i++)
            {
                var sprite=Sprite.Create(source,new Rect((start+i)*Width,0,Width,Height),new Vector2(.5f,.5f),Width,0,SpriteMeshType.FullRect);
                sprite.name="Live16x24 Spread "+source.name+" "+(start+i);sprite.hideFlags=HideFlags.HideAndDontSave;
                var tile=ScriptableObject.CreateInstance<Tile>();tile.name=sprite.name;tile.hideFlags=HideFlags.HideAndDontSave;
                tile.sprite=sprite;tile.flags=TileFlags.None;tile.colliderType=Tile.ColliderType.None;result[i]=tile;
            }
            return result;
        }
        public void Dispose(){if(disposed)return;disposed=true;Release(turf);Release(road);Release(hedges);Release(tree);Release(berry);Release(bush);Release(flowers);Release(conjured);Release(signpost);Release(fieldSoil);Release(fieldRows);Release(plainWalls);Release(reeds);Release(shelterWall);Release(drovers);if(droversSheet)Destroy(droversSheet);Release(wickets);if(wicketSheet)Destroy(wicketSheet);kitchen?.Dispose();}
        static void Release(Tile[] tiles){if(tiles==null)return;foreach(var tile in tiles)if(tile!=null){Destroy(tile.sprite);Destroy(tile);}}
        static void Destroy(Object value){if(value==null)return;if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);}
    }
}
