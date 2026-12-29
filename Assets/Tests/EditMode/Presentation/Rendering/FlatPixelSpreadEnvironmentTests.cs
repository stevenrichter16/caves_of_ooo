using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    // Real owners/selector/painter; reflection makes the missing adapter an assertion RED.
    public sealed partial class FlatPixelSpreadEnvironmentTests
    {
        const string Home="Overworld.10.11.0", Turf="Sprites/Live16x24/sill-environment", Road="Sprites/Live16x24/opening-ground",
            Hedge="Sprites/Live16x24/hedge-continuity", Trees="Sprites/Live16x24/north-vegetation", Bush="Sprites/Live16x24/opening-base";
        const int X=10,Y=10;
        const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        delegate bool Ground(Zone zone,int x,int y,out Tile tile,out Entity owner);
        delegate bool Foreground(Zone zone,int x,int y,Entity owner,out Tile tile);
        delegate bool Portrait(Zone zone,Entity owner,int x,int y,out Sprite sprite);
        DensityLootTestScope content; OverworldZoneManager manager; Zone zone,oldSettlement;
        FlatPixelGreyboxCatalog world; FlatPixelFallbackCatalog selector; IDisposable adapter;
        Ground ground; Foreground foreground; Portrait portrait; Func<Zone,bool> supported;
        readonly List<Texture2D> textures=new List<Texture2D>();
        Action<int,int,string> oldDirty; Action<string> oldFull,oldMessage;
        EntityDamageVisualHandler oldDamage; Action<WorldAudioCombatReceipt> oldAudio;
        [SetUp] public void Setup()
        {
            oldSettlement=SettlementRuntime.ActiveZone;oldDirty=ZoneRenderHooks.CellDirtyCallback;oldFull=ZoneRenderHooks.FullDirtyCallback;
            oldMessage=MessageLog.OnMessage;oldDamage=EntityVisualHooks.DamageCallback;oldAudio=WorldAudioCombat.Callback;
            ZoneRenderHooks.CellDirtyCallback=null;ZoneRenderHooks.FullDirtyCallback=null;MessageLog.OnMessage=null;
            EntityVisualHooks.DamageCallback=null;WorldAudioCombat.Callback=null;
            content=new DensityLootTestScope();manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=Attach(Home);Assert.IsNull(manager.WorldMap.GetPOI(10,11));world=new FlatPixelGreyboxCatalog();
        }
        [TearDown] public void Cleanup()
        {
            try{world?.Dispose();adapter?.Dispose();selector?.Dispose();foreach(var t in textures)if(t!=null)Object.DestroyImmediate(t);textures.Clear();content?.Dispose();}
            finally{SettlementRuntime.ActiveZone=oldSettlement;ZoneRenderHooks.CellDirtyCallback=oldDirty;ZoneRenderHooks.FullDirtyCallback=oldFull;
                MessageLog.OnMessage=oldMessage;EntityVisualHooks.DamageCallback=oldDamage;WorldAudioCombat.Callback=oldAudio;}
        }
        Zone Attach(string id){var z=new Zone(id);manager.SetActiveZone(z);foreach(var c in z.Cells)c.IsVisible=c.Explored=true;return z;}
        Entity Add(string name,int x=X,int y=Y){var e=content.Factory.CreateEntity(name);Assert.NotNull(e,name);Assert.True(zone.AddEntity(e,x,y));return e;}
        static Texture2D Art(string path){var t=Resources.Load<Texture2D>(path);Assert.NotNull(t,path);return t;}
        static object Read(object o,string n){var f=o.GetType().GetField(n,I);Assert.NotNull(f,n);return f.GetValue(o);}
        static void Write(object o,string n,object v){var f=o.GetType().GetField(n,I);Assert.NotNull(f,n);f.SetValue(o,v);}
        FlatPixelGreyboxCell View(int x=X,int y=Y){Assert.True(world.TryResolvePresentation(zone,x,y,out var v));return v;}
        static void Frame(Tile t,string path,int low,int high){Assert.NotNull(t);Assert.AreSame(Art(path),t.sprite.texture);int f=(int)t.sprite.rect.x/16;
            Assert.That(f,Is.InRange(low,high));Assert.AreEqual(new Rect(f*16,0,16,24),t.sprite.rect);Assert.AreEqual(new Vector2(8,12),t.sprite.pivot);
            Assert.AreEqual(16,t.sprite.pixelsPerUnit);Assert.AreEqual(TileFlags.None,t.flags);Assert.AreEqual(Tile.ColliderType.None,t.colliderType);}
        // The catalog still verifies the original ground material. The desktop
        // renderer then submits the matching light page of the field palette.
        static void FieldFrame(Tile tile,string first,int variants)
        {
            var palette=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksPalette",true);
            int Constant(string key)=>(int)palette.GetField(key,BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
            Assert.NotNull(tile);
            var sprite=tile.sprite;
            Assert.AreEqual("Peat Works relief",sprite.texture.name);
            var index=(int)sprite.rect.y/24*Constant("Columns")+(int)sprite.rect.x/16;
            Assert.That(index%Constant("Count"),Is.InRange(Constant(first),Constant(first)+variants-1));
            Assert.AreEqual(new Vector2(16,24),sprite.rect.size);
            Assert.AreEqual(new Vector2(8,12),sprite.pivot);
            Assert.AreEqual(16,sprite.pixelsPerUnit);
            Assert.AreEqual(Tile.ColliderType.None,tile.colliderType);
        }
        void PaintedTurf(Paint paint,int x,int y)
        {
            Frame(View(x,y).GroundTile,Turf,0,3);
            FieldFrame(paint.GroundAt(x,y),"Pasture",36);
        }
        void Native(string role,int x=X,int y=Y)
        {
            var v=View(x,y);if(role=="Grass"||role=="RoadStone")
            {Assert.True(v.LocalGround,"Ordinary Spread ground still uses the glyph field.");Frame(v.GroundTile,role=="Grass"?Turf:Road,role=="Grass"?0:16,role=="Grass"?3:17);}
            else{Assert.True(v.NativeForeground,"Ordinary Spread environmental owner still uses a glyph.");Frame(v.ForegroundTile,role=="Hedge"?Hedge:role=="Tree"?Trees:Bush,role=="Bush"?5:0,role=="Hedge"?15:role=="Bush"?5:0);}
        }
        [TestCase("crossing", FlatPixelOpeningArtCatalog.ResourcePath, 2)]
        [TestCase("broken-wall", FlatPixelOpeningArtCatalog.CellarResourcePath, 8)]
        [TestCase("haul-bypass", FlatPixelOpeningArtCatalog.AnchorsResourcePath, 5)]
        [TestCase("cold-forage", FlatPixelOpeningArtCatalog.WorksResourcePath, 3)]
        public void DispatchYardSharesVisibleWorksiteArtWithItsReader(string role, string path, int frame)
        {
            const string yard = "Overworld.11.11.0";
            manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            content.Seed(unchecked(64 ^ FormationSelector.StableIndex(yard, int.MaxValue)));
            zone = manager.GetZone(yard);
            manager.SetActiveZone(zone);
            Assert.AreEqual(2, manager.Exploration.DispositionFor(yard));
            Assert.False(FlatPixelGreyboxCatalog.IsAdmitted(zone));
            var owners = zone.GetReadOnlyEntities().Where(e => e.GetProperty(SpreadExplorationWorksites.RoleKey) == role).ToArray();
            Assert.AreEqual(role == "broken-wall" ? 18 : 1, owners.Length);
            foreach (var owner in owners)
            {
                var cell = zone.GetEntityCell(owner);
                int x = cell.X, y = cell.Y;
                cell.Explored = cell.IsVisible = true;
                var shown = View(x, y);
                Assert.AreSame(owner, shown.Owner);
                Assert.AreEqual(cell.BlocksMovement(), shown.BlocksMovement);
                Frame(shown.ForegroundTile, path, frame, frame);
                Assert.True(shown.NativeForeground);
                Assert.True(world.TryGetPresentationSubjectSprite(zone, owner, x, y, out var portrait, out var tint));
                Assert.AreSame(shown.ForegroundTile.sprite, portrait);
                Assert.AreEqual(Color.white, tint);
                void Refuses()
                {
                    Assert.AreNotSame(shown.ForegroundTile, View(x, y).ForegroundTile);
                    if (world.TryGetPresentationSubjectSprite(zone, owner, x, y, out var other, out _))
                        Assert.AreNotSame(portrait, other);
                }
                cell.IsVisible = false;
                Refuses();
                cell.IsVisible = true;
                var render = owner.GetPart<RenderPart>();
                render.VisualVariant = "custom";
                Refuses();
                render.VisualVariant = "";
                Assert.AreSame(shown.ForegroundTile, View(x, y).ForegroundTile);
                if (role == "haul-bypass") owner.AddPart(new SledLoadPart());
                else if (role == "cold-forage") owner.GetPart<HarvestablePart>().Harvested = true;
                else owner.GetPart<DestructiblePart>().HP = 0;
                Refuses();
            }
        }

        [TestCase("HitchingPost")][TestCase("DroversTrough")]
        public void VisibleDroversStopUsesSharedFramesAndHonorsFog(string name)
        {
            Add("Grass");
            var e=Add(name);
            var tile=View().ForegroundTile;
            Assert.AreSame(e,View().Owner);
            Assert.AreEqual("Drovers' stop",tile.sprite.texture.name);
            Assert.AreSame(tile,View().ForegroundTile);
            if(name=="HitchingPost")
            {
                int frame=0;
                foreach(int hp in new[]{8,7,4,2})
                {
                    e.GetPart<DestructiblePart>().HP=hp;
                    Assert.AreEqual(16*frame++,View().ForegroundTile.sprite.rect.x);
                }
            }
            using var fallback=new FlatPixelFallbackCatalog();
            using var art=new FlatPixelSpreadEnvironmentCatalog(fallback);
            Assert.True(art.TryGetSubjectSprite(zone,e,X,Y,out _));
            zone.GetCell(X,Y).IsVisible=false;
            Assert.False(art.TryResolveForeground(zone,X,Y,e,out _));
            Assert.False(art.TryGetSubjectSprite(zone,e,X,Y,out _));
        }

        void Create(Texture2D[] inputs=null,bool inject=false)
        {
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.FlatPixelSpreadEnvironmentCatalog");
            Assert.NotNull(type,"The ordinary Spread material adapter is absent.");
            selector=new FlatPixelFallbackCatalog();inputs=inputs??new[]{Art(Turf),Art(Road),Art(Hedge),Art(Trees),Art(Bush)};
            adapter=(IDisposable)Activator.CreateInstance(type,new object[]{inputs[0],inputs[1],inputs[2],inputs[3],inputs[4],selector});
            ground=(Ground)Delegate.CreateDelegate(typeof(Ground),adapter,type.GetMethod("TryResolveGround",I));
            foreground=(Foreground)Delegate.CreateDelegate(typeof(Foreground),adapter,type.GetMethod("TryResolveForeground",I));
            portrait=(Portrait)Delegate.CreateDelegate(typeof(Portrait),adapter,type.GetMethod("TryGetSubjectSprite",I));
            supported=(Func<Zone,bool>)Delegate.CreateDelegate(typeof(Func<Zone,bool>),type.GetMethod("IsSupportedZone",S));
            if(inject){world.Dispose();world=new FlatPixelGreyboxCatalog((Texture2D)null);Write(world,"_spreadEnvironmentArt",adapter);}
        }
        void ReleaseAdapter(){adapter?.Dispose();selector?.Dispose();adapter=null;selector=null;}
        bool ResolveOwner(Entity e,out Tile tile){var c=zone.GetEntityCell(e);if(e.BlueprintName=="Grass"||e.BlueprintName=="RoadStone")return ground(zone,c.X,c.Y,out tile,out _);return foreground(zone,c.X,c.Y,e,out tile);}

        [TestCase("Grass")][TestCase("RoadStone")][TestCase("Hedge")][TestCase("Tree")][TestCase("Bush")]
        public void ExactOrdinaryWorldAndReaderReuseApprovedMaterialsWithoutOpeningAdmission(string role)
        {
            if(role!="Grass"&&role!="RoadStone")Add("Grass");var e=Add(role);int version=zone.EntityVersion;string state=zone.TileState.ToSaveString();Native(role);var v=View();Assert.AreSame(e,v.Owner);Assert.True(v.LocalGround,"The real grass beneath a shrub/tree/hedge must remain represented.");
            Assert.AreEqual(e.GetPart<PhysicsPart>().Solid,v.BlocksMovement);Assert.False(FlatPixelGreyboxCatalog.IsAdmitted(zone));
            Assert.True(world.TryGetPresentationSubjectSprite(zone,e,X,Y,out var sprite,out var tint));
            Assert.AreSame((role=="Grass"||role=="RoadStone"?v.GroundTile:v.ForegroundTile).sprite.texture,sprite.texture);
            Assert.AreEqual(Color.white,tint);Assert.AreEqual(version,zone.EntityVersion);Assert.AreEqual(state,zone.TileState.ToSaveString());
        }
        [Test] public void ScopeReservesOpeningAndSettlementAddressesEvenWhenTheirLabelsAreRemoved()
        {
            Create();Assert.True(supported(zone));
            foreach(string id in new[]{"Overworld.11.10.0","Overworld.11.9.0","Overworld.11.8.0","Overworld.12.10.0","Overworld.12.11.0","Overworld.10.10.0","Overworld.11.10.1","Overworld.18.8.0","Overworld.010.11.0","study"})
            {zone=Attach(id);var p=WorldMap.FromZoneID(id);if(WorldMapAuthoring.InBounds(p.x,p.y))manager.WorldMap.SetPOI(p.x,p.y,null);Assert.False(supported(zone),id);}
            zone=Attach(Home);Assert.True(supported(zone));var map=manager.WorldMap;var tiles=map.Tiles;var pois=map.POIs;
            foreach(string fault in new[]{"biome","poi","tiles","pois","replaced"})
            {
                if(fault=="biome")tiles[10,11]=BiomeType.Sodden;if(fault=="poi")map.SetPOI(10,11,new PointOfInterest(POIType.MerchantCamp,"changed site"));
                if(fault=="tiles")map.Tiles=new BiomeType[1,1];if(fault=="pois")map.POIs=new PointOfInterest[1,1];
                if(fault=="replaced")manager.CachedZones[Home]=new Zone(Home);Assert.False(supported(zone),fault);
                map.Tiles=tiles;map.POIs=pois;tiles[10,11]=BiomeType.Spread;map.SetPOI(10,11,null);manager.CachedZones[Home]=zone;Assert.True(supported(zone));
            }
        }
        [Test] public void SavedLairColumnCannotBecomeOrdinaryByErasingItsMapLabel()
        {
            Create();Assert.True(supported(zone));manager.CachedZones.Remove(Home);
            manager.WorldMap.SetPOI(10,11,new PointOfInterest(POIType.Lair,"authority probe",null,1,"MarlbackScrabbler"));
            LairStacks.Restore(manager,null);zone=manager.GetZone(Home);manager.SetActiveZone(zone);
            Assert.NotNull(LairStacks.Inspect(manager,Home));manager.WorldMap.SetPOI(10,11,null);
            Assert.False(supported(zone));Assert.NotNull(LairStacks.Inspect(manager,Home));
        }
        [Test] public void GroundPersistsBeneathActorsButNotCoatingsCultivationOrCompetingFloors()
        {
            Create();var grass=Add("Grass");Assert.True(ground(zone,X,Y,out var tile,out var floor));Frame(tile,Turf,0,3);
            var actor=Add("Player");Assert.True(ground(zone,X,Y,out var covered,out floor));Assert.AreSame(tile,covered);Assert.AreSame(grass,floor);
            foreach(string liquid in new[]{"water","oil"}){zone.TileState.WriteCoating(X,Y,liquid,3);Assert.False(ground(zone,X,Y,out _,out _));zone.TileState.RemoveCoating(X,Y,liquid);}
            foreach(string role in new[]{"StoneFloor","WaterPuddle"}){var other=Add(role);Assert.False(ground(zone,X,Y,out _,out _),role);zone.RemoveEntity(other);}
            // Ordinary dry rows now have native field soil; prepared rows still outrank turf.
            var prepared=Add("CropRow");prepared.AddPart(new CultivatedSoilPart());Assert.False(ground(zone,X,Y,out _,out _));zone.RemoveEntity(prepared);
            var soil=new CultivatedSoilPart();grass.AddPart(soil);Assert.False(ground(zone,X,Y,out _,out _));grass.RemovePart(soil);Assert.True(ground(zone,X,Y,out _,out _));
            var road=Add("RoadStone");Assert.True(ground(zone,X,Y,out tile,out floor));Assert.AreSame(road,floor);Frame(tile,Road,16,17);
            var duplicate=Add("RoadStone");Assert.False(ground(zone,X,Y,out _,out _));zone.RemoveEntity(duplicate);Assert.True(ground(zone,X,Y,out _,out _));
            Assert.AreSame(actor,View().Owner);Assert.True(View().LocalGround);Assert.AreSame(Art(Road),View().GroundTile.sprite.texture);
        }
        [TestCase("Grass")]
        [TestCase("RoadStone")]
        public void DryFireKeepsTheActualFloorAndYieldsToMixedHazards(string kind)
        {
            Create();
            var original = Add(kind);
            Assert.True(ground(zone,X,Y,out var tile,out _));
            zone.TileState.AddHeat(X,Y,1);
            Assert.True(ground(zone,X,Y,out var hot,out var floor));
            Assert.AreSame(original,floor);
            Assert.AreSame(tile,hot);
            zone.TileState.Clear(X,Y);
            zone.TileState.WriteResidue(X,Y,"embers",3);
            Assert.True(ground(zone,X,Y,out var burnt,out _));
            Assert.AreSame(tile,burnt);
            zone.TileState.WriteCoating(X,Y,"oil",3);
            Assert.False(ground(zone,X,Y,out _,out _));
        }

        [Test] public void UndisclosedForeignOrCarriedCompetingOwnersDoNotRevealThemselvesThroughGround()
        {
            Create();var grass=Add("Grass");Assert.True(ground(zone,X,Y,out var tile,out _));var crop=Add("CropRow");crop.AddPart(new CultivatedSoilPart());
            crop.GetPart<RenderPart>().Visible=false;Assert.True(ground(zone,X,Y,out var same,out _));Assert.AreSame(tile,same);
            crop.GetPart<RenderPart>().Visible=true;Assert.False(ground(zone,X,Y,out _,out _));
            crop.GetPart<PhysicsPart>().InInventory=new Entity();Assert.True(ground(zone,X,Y,out _,out _));crop.GetPart<PhysicsPart>().InInventory=null;
            crop.GetPart<RenderPart>().ParentEntity=new Entity();Assert.True(ground(zone,X,Y,out _,out _));
            var c=zone.GetCell(X,Y);c.IsVisible=false;Assert.False(ground(zone,X,Y,out _,out _));Assert.False(View().LocalGround);Assert.False(portrait(zone,grass,X,Y,out _));
            c.IsVisible=true;c.Explored=false;Assert.False(ground(zone,X,Y,out _,out _));Assert.False(world.TryResolvePresentation(zone,X,Y,out _));
        }
        [Test] public void ExactCoreOwnershipAndCustomVisualsCannotEscapeThroughApprovedBodies()
        {
            Create();foreach(string role in new[]{"Grass","RoadStone","Hedge","Tree","Bush"})foreach(string fault in new[]{"visual","glyph","color","foreign-render","duplicate-render","foreign-physics","carried","equipped","footprint","harvest"})
            {
                zone=Attach(Home);var e=Add(role);Assert.True(ResolveOwner(e,out _),role);var r=e.GetPart<RenderPart>();var p=e.GetPart<PhysicsPart>();
                switch(fault){case "visual":r.VisualID="different";break;case "glyph":r.RenderString="?";break;case "color":r.ColorString="&R";break;
                    case "foreign-render":r.ParentEntity=new Entity();break;case "duplicate-render":e.Parts.Add(new RenderPart{ParentEntity=e});break;
                    case "foreign-physics":p.ParentEntity=new Entity();break;case "carried":p.InInventory=new Entity();break;case "equipped":p.Equipped=new Entity();break;
                    case "footprint":e.AddPart(new SpatialFootprintPart{CellsRaw="0,0;1,0"});break;case "harvest":e.AddPart(new HarvestablePart());break;}
                Assert.False(ResolveOwner(e,out _),role+" "+fault);Assert.False(portrait(zone,e,X,Y,out _),role+" reader "+fault);
            }
        }
        [Test] public void HedgeMasksUseDisclosedSelectedCardinalsAndPortraitRemainsIsolated()
        {
            Create();for(int mask=0;mask<16;mask++)
            {
                zone=Attach(Home);var e=Add("Hedge");int[] dx={0,1,0,-1},dy={-1,0,1,0};
                for(int b=0;b<4;b++)if((mask&(1<<b))!=0)Add("Hedge",X+dx[b],Y+dy[b]);Add("Hedge",X+1,Y+1);
                Assert.True(foreground(zone,X,Y,e,out var tile));Frame(tile,Hedge,mask,mask);
                Assert.True(portrait(zone,e,X,Y,out var sprite));Assert.AreEqual(new Rect(0,0,16,24),sprite.rect);
                Assert.True(foreground(zone,X,Y,e,out var same));Assert.AreSame(tile,same);
            }
            zone=Attach(Home);var center=Add("Hedge");var east=Add("Hedge",X+1);Assert.True(foreground(zone,X,Y,center,out var connected));Frame(connected,Hedge,2,2);
            zone.GetCell(X+1,Y).IsVisible=false;Assert.True(foreground(zone,X,Y,center,out var cap));Frame(cap,Hedge,0,0);zone.GetCell(X+1,Y).IsVisible=true;
            var actor=Add("Player",X+1);Assert.True(foreground(zone,X,Y,center,out cap));Frame(cap,Hedge,0,0);zone.RemoveEntity(actor);
            east.GetPart<DestructiblePart>().Gone=true;Assert.True(foreground(zone,X,Y,center,out cap));Frame(cap,Hedge,0,0);
        }
        [Test] public void NativeGroundSelectionIsStableAndDoesNotAdvanceAnyWorldState()
        {
            Create();var seen=new HashSet<int>();for(int y=2;y<10;y++)for(int x=2;x<30;x++)Add("Grass",x,y);
            int version=zone.EntityVersion;string state=zone.TileState.ToSaveString();
            for(int y=2;y<10;y++)for(int x=2;x<30;x++){Assert.True(ground(zone,x,y,out var tile,out _));Frame(tile,Turf,0,3);seen.Add((int)tile.sprite.rect.x/16);
                Assert.True(ground(zone,x,y,out var same,out _));Assert.AreSame(tile,same);}
            Assert.Greater(seen.Count,1);Assert.AreEqual(version,zone.EntityVersion);Assert.AreEqual(state,zone.TileState.ToSaveString());
        }
        [Test] public void OptionalGroupsAreIndependentAndInvalidInjectionNeverReloadsResources()
        {
            string[] roles={"Grass","RoadStone","Hedge","Tree","Bush"};var bad=new Texture2D(16,16);textures.Add(bad);
            for(int missing=0;missing<5;missing++)foreach(bool malformed in new[]{false,true})
            {
                ReleaseAdapter();var inputs=new[]{Art(Turf),Art(Road),Art(Hedge),Art(Trees),Art(Bush)};inputs[missing]=malformed?bad:null;Create(inputs);
                for(int n=0;n<5;n++){zone=Attach(Home);var owner=Add(roles[n]);Assert.AreEqual(n!=missing,ResolveOwner(owner,out _),roles[n]);}
            }
        }
        [Test] public void CachedViewsAreDisposedIndependentlyOfBorrowedArtAndSelector()
        {
            Create();var e=Add("Hedge");Assert.True(foreground(zone,X,Y,e,out var tile));var sprite=tile.sprite;adapter.Dispose();adapter.Dispose();
            Assert.True(tile==null);Assert.True(sprite==null);Assert.NotNull(Art(Hedge));Assert.True(selector.TryResolve(zone,X,Y,out _));Assert.False(foreground(zone,X,Y,e,out _));
            world.Dispose();world=new FlatPixelGreyboxCatalog((Texture2D)null);Assert.False(View().NativeForeground);Assert.False(View().LocalGround);
        }
        [Test] public void RealHedgeDestructionRepaintsNeighborCapsWithoutAFullPass()
        {
            Add("Grass",X-1,Y);Add("Grass");Add("Grass",X+1,Y);Add("Hedge",X-1,Y);var center=Add("Hedge");Add("Hedge",X+1,Y);Native("Hedge");
            using(var paint=new Paint(world,zone))
            {
                paint.Step();Frame(paint.At(X,Y),Hedge,10,10);long full=EnvironmentSpriteRenderer.Perf.FullPasses;
                Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(center,999,null,zone));paint.Step();
                Frame(paint.At(X-1,Y),Hedge,0,0);Frame(paint.At(X+1,Y),Hedge,0,0);Assert.False(zone.GetCell(X,Y).BlocksMovement());
                Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);long resolved=EnvironmentSpriteRenderer.Perf.CellsResolved;paint.Step();Assert.AreEqual(resolved,EnvironmentSpriteRenderer.Perf.CellsResolved);
            }
        }
        [Test] public void OneActualRenderEventRetainsWetColorWithoutChangingNeutralReader()
        {
            var e=Add("Bush");Native("Bush");var effects=new StatusEffectsPart();e.AddPart(effects);var probe=new Probe();e.AddPart(probe);
            using(var paint=new Paint(world,zone))
            {
                paint.Step();Assert.True(effects.ForceApplyEffect(new WetEffect(),null,zone));int count=probe.Renders;paint.Dirty(X,Y);paint.Step();
                Assert.AreEqual(count+1,probe.Renders);Assert.AreEqual(QudColorParser.Parse("&B"),paint.Tint(X,Y));Frame(paint.At(X,Y),Bush,5,5);
                Assert.True(world.TryGetPresentationSubjectSprite(zone,e,X,Y,out var sprite,out var tint));Assert.AreSame(Art(Bush),sprite.texture);Assert.AreEqual(Color.white,tint);
            }
        }
        [TestCase("Overworld.8.9.0",2)]
        [TestCase("Overworld.7.11.0",1)]
        [TestCase("Overworld.8.7.0",2)]
        [TestCase("Overworld.7.9.0",1)]
        [TestCase("Overworld.12.6.0",0)]
        public void HedgeCutsTrackLiveWallFractionsWithoutLosingTheirNeighbors(string id,int height)
        {
            zone=Attach(id);
            Add("Grass");var stem=Add("Hedge");
            var body=stem.GetPart<DestructiblePart>();
            if(height!=0)stem.SetIntProperty("Spread.WovenHedge",height);
            Add("Grass",X+1);Add("Hedge",X+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var whole=paint.At(X,Y);
            var next=paint.At(X+1,Y);
            Assert.AreEqual(10,body.MaxHP);
            var seen=new HashSet<Tile>{whole};
            int last=0;
            for(int hp=9;hp>=1;hp--)
            {
                var previous=paint.At(X,Y);
                DestructionSystem.Damage(stem,1,null,zone);
                paint.Step();
                int stage=hp>=8?1:hp>=6?2:hp>=3?3:hp==2?4:5;
                Assert.AreEqual(hp,body.HP);
                var tile=paint.At(X,Y);
                Assert.AreSame(next,paint.At(X+1,Y));
                if(last!=stage)Assert.True(seen.Add(tile),"no visible change at "+hp+" HP");
                else Assert.AreSame(previous,tile);
                last=stage;
                FieldFrame(tile,"CutHedge",160);
                Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,stem,X,Y,out var look,out _));
                Assert.AreSame(tile.sprite.texture,look.texture);
                Assert.True(zone.GetCell(X,Y).BlocksMovement());
                Assert.False(zone.GetCell(X,Y).IsWall());
            }
            Assert.AreEqual(6,seen.Count);
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            var end=paint.At(X,Y);
            Assert.False(seen.Contains(end),"east connection leaked through fog");
            zone.GetCell(X+1,Y).IsVisible=true;
            body.HP=body.MaxHP;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(whole,paint.At(X,Y));
        }

        [TestCase("CharmFlowers",1,"Bells",24)]
        [TestCase("CharmFlowers",2,"Bells",24)]
        [TestCase("Tree",3,"BellTree",1)]
        [TestCase("Tree",4,"FieldOrchard",4)]
        [TestCase("Bush",4,"FieldShrub",4)]
        public void MeadowBodyAndLookFollowTheSameLivePlant(string bp,int kind,string start,int count)
            =>CheckPlant("Overworld.9.9.0","Spread.BellBank",bp,kind,start,count);

        [TestCase("Tree","CroftTree",5)]
        [TestCase("Bush","CroftBrush",4)]
        public void FallowBodyAndLookFollowTheSameLivePlant(string bp,string start,int count)
            =>CheckPlant("Overworld.8.9.0","Spread.CroftPlant",bp,1,start,count);

        void CheckPlant(string id,string key,string bp,int kind,string start,int count)
        {
            zone=Attach(id);
            Add("Grass");var plant=Add(bp);
            plant.SetIntProperty(key,kind);
            using var paint=new Paint(world,zone);
            paint.Step();
            var tile=paint.At(X,Y);
            FieldFrame(tile,start,count);
            Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,plant,X,Y,out var read,out _));
            Assert.AreSame(tile.sprite,read);
            // Generic inventory art is still legal. Neither a hidden nor a
            // detached plant may borrow the actual field tile from Look.
            void NoFieldArt()
            {
                bool ok=paint.Environment.TryGetFlatSubjectSprite(zone,plant,X,Y,out var fallback,out _);
                Assert.False(ok&&fallback!=null&&fallback.texture==tile.sprite.texture);
            }
            zone.GetCell(X,Y).IsVisible=false;NoFieldArt();zone.GetCell(X,Y).IsVisible=true;
            zone.RemoveEntity(plant);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(tile,paint.At(X,Y));
            NoFieldArt();
            PaintedTurf(paint,X,Y);
        }

        [Test]
        public void MeadowTrailUnderfootBelongsOnlyToAdmittedDryGrass()
            =>CheckDryFloor("Overworld.10.9.0","Spread.MeadowPath",6,"BellTrail",32);

        [TestCase("Spread.CroftPath",6,"CroftTread",32)]
        [TestCase("Spread.CroftSoil",1,"CroftSoil",24)]
        [TestCase("Spread.CroftSoil",2,"CroftSoil",24)]
        [TestCase("Spread.CroftSoil",3,"CroftSoil",24)]
        public void FallowTrailUnderfootBelongsOnlyToAdmittedDryGrass(string key,int value,string first,int count)
            =>CheckDryFloor("Overworld.8.9.0",key,value,first,count);

        void CheckDryFloor(string id,string key,int value,string first,int count)
        {
            zone=Attach(id);
            var grass=Add("Grass");Add("Player");
            using var paint=new Paint(world,zone);
            paint.Step();PaintedTurf(paint,X,Y);
            grass.SetIntProperty(key,value);
            paint.Dirty(X,Y);paint.Step();
            var track=paint.GroundAt(X,Y);
            FieldFrame(track,first,count);
            Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,grass,X,Y,out var seen,out _));
            Assert.AreSame(track.sprite,seen);
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(track,paint.GroundAt(X,Y));
        }

        [TestCase(1)][TestCase(2)][TestCase(16)]
        public void OldRoadSurfaceFollowsTheVisibleDryStoneUnderTheWalker(int paving)
        {
            var floor=Add("RoadStone");Add("Player");
            floor.SetIntProperty("Spread.Paving",paving);
            using var paint=new Paint(world,zone);
            paint.Step();
            var tile=paint.GroundAt(X,Y);
            Assert.AreNotSame(Art(Road),tile.sprite.texture);
            Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,floor,X,Y,out var sprite,out _));
            Assert.AreSame(tile.sprite,sprite);
            floor.SetIntProperty("Spread.Paving",17);
            paint.Dirty(X,Y);paint.Step();Frame(paint.GroundAt(X,Y),Road,16,17);
            floor.SetIntProperty("Spread.Paving",paving);
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            paint.Dirty(X,Y);paint.Step();Assert.AreNotSame(tile,paint.GroundAt(X,Y));
            Assert.False(paint.Environment.TryGetFlatSubjectSprite(zone,floor,X,Y,out var wet,out _) && wet==sprite);
        }

        [TestCase("Grass")][TestCase("RoadStone")]
        public void ExactUnderfootFloorReaderMatchesSubmittedGroundWithoutBorrowingActorSelection(string role)
        {
            var floor=Add(role);var player=Add("Player");string resource=role=="Grass"?Turf:Road;
            using(var paint=new Paint(world,zone))
            {
                paint.Step();var submitted=paint.GroundAt(X,Y);if(role=="Grass")PaintedTurf(paint,X,Y);else Frame(submitted,Road,16,17);
                Assert.AreSame(player,View().Owner,"The foreground remains the real actor, not an invented floor selection.");
                Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,floor,X,Y,out var sprite,out var tint));
                Assert.AreSame(submitted.sprite,sprite,"An authorized underfoot floor must use the same native material actually painted beneath the player.");
                Assert.AreEqual(Color.white,tint);
                var doc=ExamineDocumentBuilder.BuildWorld(floor,zone,zone.GetCell(X,Y),player);
                Assert.True(ExamineDocumentBuilder.IsCurrentSubject(doc));
                Assert.True(paint.Renderer.TryGetFlatExaminePortrait(doc,out var actual));Assert.AreSame(submitted.sprite.texture,actual.Texture);
                void Refused(string reason)
                {
                    bool handled=paint.Environment.TryGetFlatSubjectSprite(zone,floor,X,Y,out var rejected,out _);
                    Assert.True(!handled||rejected==null||(rejected.texture!=Art(resource) && rejected.texture!=submitted.sprite.texture),reason);
                }
                var render=floor.GetPart<RenderPart>();render.Visible=false;Refused("Hidden floor");render.Visible=true;
                zone.GetCell(X,Y).IsVisible=false;Refused("Remembered cell");zone.GetCell(X,Y).IsVisible=true;
                floor.GetPart<PhysicsPart>().InInventory=player;Refused("Carried floor");floor.GetPart<PhysicsPart>().InInventory=null;
                Assert.True(zone.MoveEntity(floor,X+1,Y));Refused("Floor moved away from the authorized cell");Assert.True(zone.MoveEntity(floor,X,Y));
                zone.TileState.WriteCoating(X,Y,"water",3);Refused("Coating outranks dry material");zone.TileState.RemoveCoating(X,Y,"water");
                var conflict=Add("StoneFloor");Refused("Another actual floor takes priority");Assert.True(zone.RemoveEntity(conflict));
                var cover=Add("Hedge");
                Assert.True(world.TryGetPresentationSubjectSprite(zone,cover,X,Y,out var plant,out _));
                Assert.AreNotSame(Art(Hedge),plant.texture,"A covered hedge still requires foreground selection; this exception is for the exact lower floor only.");
                Assert.True(zone.RemoveEntity(cover));
                paint.Dirty(X,Y);paint.Step();Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,floor,X,Y,out sprite,out _));
                Assert.AreSame(paint.GroundAt(X,Y).sprite,sprite,"Valid restoration regains the same current floor material.");
                Assert.True(zone.RemoveEntity(floor));Refused("Removed floor");Assert.False(ExamineDocumentBuilder.IsCurrentSubject(doc));
                Assert.True(paint.Renderer.TryGetFlatExaminePortrait(doc,out actual));Assert.IsNull(actual.Texture);
            }
        }
        [TestCase("CopperPipe")][TestCase("PeatBog")][TestCase("SteamVent")]
        public void EnvironmentalFixtureHasNativeBodyRealGroundAndExactReader(string role)
        {
            var floor=Add("Grass");var owner=Add(role);var v=View();
            Assert.True(v.NativeForeground,"Fixture body is still ASCII");Assert.True(v.LocalGround,"Fixture has a black hole instead of its actual grass");
            Frame(v.GroundTile,Turf,0,3);Assert.AreEqual(FlatPixelGreyboxGround.Ground,v.GroundKind);Assert.False(v.RepresentedBrine||v.RepresentedMire);
            if(role!="SteamVent")Frame(v.ForegroundTile,"Sprites/Live16x24/nella-corner",role=="PeatBog"?16:0,role=="PeatBog"?16:0);
            Assert.True(world.TryGetPresentationSubjectSprite(zone,owner,X,Y,out var sprite,out _));Assert.AreSame(v.ForegroundTile.sprite.texture,sprite.texture);
            var actor=Add("Player");Assert.AreSame(actor,View().Owner);Assert.True(View().LocalGround);
            Assert.True(world.TryGetPresentationSubjectSprite(zone,owner,X,Y,out sprite,out _));Assert.AreSame(v.ForegroundTile.sprite.texture,sprite.texture);
            zone.GetCell(X,Y).IsVisible=false;Assert.False(View().LocalGround);Assert.False(View().NativeForeground);
            zone.GetCell(X,Y).IsVisible=true;owner.GetPart<PhysicsPart>().InInventory=actor;
            Assert.True(!world.TryGetPresentationSubjectSprite(zone,owner,X,Y,out sprite,out _)||sprite.texture!=v.ForegroundTile.sprite.texture);
        }
        [Test] public void OrdinaryPipeJoinsOnlyDisclosedSelectedNeighborsAndMatchesConnectedPortrait()
        {
            Add("Grass");var center=Add("CopperPipe");var neighbors=new List<Entity>();int[] dx={0,1,0,-1},dy={-1,0,1,0};
            for(int mask=0;mask<16;mask++)
            {
                foreach(var e in neighbors)zone.RemoveEntity(e);neighbors.Clear();
                for(int n=0;n<4;n++)if((mask&(1<<n))!=0)neighbors.Add(Add("CopperPipe",X+dx[n],Y+dy[n]));
                Frame(View().ForegroundTile,"Sprites/Live16x24/nella-corner",mask,mask);
                Assert.True(world.TryGetPresentationSubjectSprite(zone,center,X,Y,out var image,out _));Assert.AreEqual(mask*16,image.rect.x);
            }
            zone.GetCell(X+1,Y).IsVisible=false;Frame(View().ForegroundTile,"Sprites/Live16x24/nella-corner",13,13);
            zone.GetCell(X+1,Y).IsVisible=true;Add("Player",X+1,Y);Frame(View().ForegroundTile,"Sprites/Live16x24/nella-corner",13,13);
        }
        [Test] public void StockedPondUsesTheMovingShoreOnlyWhereTheWaterIsVisible()
        {
            Add("Grass"); Add("Grass",X+1,Y);
            var center=Add("SprayPool");
            var east=Add("SprayPool",X+1,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var joined=paint.GroundAt(X,Y);
            FieldFrame(joined,"Reach",64);
            Assert.IsNull(paint.At(X,Y),"No wave glyph over the animated water.");
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            var shore=paint.GroundAt(X,Y);
            FieldFrame(shore,"Reach",64);
            Assert.AreNotSame(joined,shore);
            zone.GetCell(X+1,Y).IsVisible=true;
            east.GetPart<LiquidPoolPart>().Volume=0;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(shore,paint.GroundAt(X,Y));
            center.GetPart<LiquidPoolPart>().Volume=0;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(shore,paint.GroundAt(X,Y));
        }

        [TestCase("CopperPipe")][TestCase("PeatBog")][TestCase("SteamVent")]
        public void FixtureGroundKeepsActualHazardMarksAndSourceRemovalFallback(string role)
        {
            Add("Grass");var owner=Add(role);using(var paint=new Paint(world,zone))
            {
                foreach(string coating in new[]{"water","oil","ice"})
                {
                    zone.TileState.WriteCoating(X,Y,coating,4);paint.Dirty(X,Y);paint.Step();
                    if(role=="PeatBog" && coating=="water")
                    {
                        FieldFrame(paint.GroundAt(X,Y),"FieldBog",64);
                        Assert.IsNull(paint.Mark(X,Y),"the connected pool already shows the water");
                    }
                    else
                    {
                        PaintedTurf(paint,X,Y);
                        Assert.NotNull(paint.Mark(X,Y),coating+" mark must remain above native floor");
                    }
                    zone.TileState.RemoveCoating(X,Y,coating);
                }
                foreach(string cue in new[]{"heat","cold","charge","cloud"})
                {
                    zone.TileState.Clear(X,Y);
                    if(cue=="heat")zone.TileState.AddHeat(X,Y,2);if(cue=="cold")zone.TileState.AddCold(X,Y,2);
                    if(cue=="charge")zone.TileState.AddCharge(X,Y,2);if(cue=="cloud")zone.TileState.WriteCloud(X,Y,"marsh-gas",4);
                    paint.Dirty(X,Y);paint.Step();PaintedTurf(paint,X,Y);Assert.NotNull(paint.Mark(X,Y),cue);
                }
                zone.TileState.Clear(X,Y);zone.TileState.WriteCoating(X,Y,"water",4);Assert.True(View().LocalGround);
                zone.RemoveEntity(owner);
                // Removing PeatBog clears its projected water. Write an independent
                // remaining film explicitly so this tests residual-state fallback.
                zone.TileState.WriteCoating(X,Y,"water",4);paint.Dirty(X,Y);paint.Step();Assert.False(View().LocalGround);Assert.NotNull(paint.Mark(X,Y));
            }
        }
        [TestCase("CopperPipe")][TestCase("PeatBog")][TestCase("SteamVent")]
        public void InvalidFixtureCannotAuthorizeDryGroundOverItsHazardState(string role)
        {
            Add("Grass");var owner=Add(role);zone.TileState.WriteCoating(X,Y,"water",3);Assert.True(View().LocalGround);
            var r=owner.GetPart<RenderPart>();r.VisualID="other";Assert.False(View().LocalGround);r.VisualID=null;Assert.True(View().LocalGround);
            r.Visible=false;Assert.False(View().LocalGround);r.Visible=true;
            var conflict=Add("WaterPuddle");Assert.False(View().LocalGround);zone.RemoveEntity(conflict);Assert.True(View().LocalGround);
            owner.GetPart<MaterialPart>().MaterialID="Wood";Assert.False(View().LocalGround);
        }
        [Test] public void MissingPipePeatAtlasLeavesGlyphsButDoesNotBorrowPixelsOrSuppressHazards()
        {
            Add("Grass");var owner=Add("CopperPipe");var selector=new FlatPixelFallbackCatalog();
            using(var empty=new FlatPixelNellaCornerCatalog(null,selector))
            {
                Write(world,"_nellaCornerArt",empty);Assert.False(View().NativeForeground);Assert.True(View().LocalGround);
                Assert.True(world.TryGetPresentationSubjectSprite(zone,owner,X,Y,out var sprite,out _));Assert.AreNotSame(Art("Sprites/Live16x24/nella-corner"),sprite.texture);
                zone.TileState.WriteCoating(X,Y,"oil",3);using(var paint=new Paint(world,zone)){paint.Step();Assert.NotNull(paint.Mark(X,Y));PaintedTurf(paint,X,Y);}
                Write(world,"_nellaCornerArt",null);
            }
            selector.Dispose();
        }
        const string Flowers="Sprites/Live16x24/east-kitchen";
        void CreateFlowers(Texture2D flowers, bool inject=false)
        {
            var type=typeof(FlatPixelSpreadEnvironmentCatalog);
            var ctor=type.GetConstructor(new[]{typeof(Texture2D),typeof(Texture2D),typeof(Texture2D),typeof(Texture2D),
                typeof(Texture2D),typeof(Texture2D),typeof(FlatPixelFallbackCatalog)});
            Assert.NotNull(ctor,"The optional CharmFlowers atlas injection must preserve the old five-texture constructor.");
            selector=new FlatPixelFallbackCatalog();
            adapter=(IDisposable)ctor.Invoke(new object[]{Art(Turf),Art(Road),Art(Hedge),Art(Trees),Art(Bush),flowers,selector});
            ground=(Ground)Delegate.CreateDelegate(typeof(Ground),adapter,type.GetMethod("TryResolveGround",I));
            foreground=(Foreground)Delegate.CreateDelegate(typeof(Foreground),adapter,type.GetMethod("TryResolveForeground",I));
            portrait=(Portrait)Delegate.CreateDelegate(typeof(Portrait),adapter,type.GetMethod("TryGetSubjectSprite",I));
            if(inject){world.Dispose();world=new FlatPixelGreyboxCatalog((Texture2D)null);Write(world,"_spreadEnvironmentArt",adapter);}
        }
        [Test] public void CharmFlowersWorldAndAuthorizedReaderReuseFrame14OverActualGrass()
        {
            var grass=Add("Grass");var flowers=Add("CharmFlowers");var viewer=Add("Player",X-1,Y);
            Assert.False(flowers.GetPart<PhysicsPart>().Solid);Assert.IsNull(flowers.GetPart<CropPart>());
            Assert.IsNull(flowers.GetPart<HarvestablePart>());Assert.IsNull(flowers.GetPart<TileStateSourcePart>());
            int version=zone.EntityVersion;string state=zone.TileState.ToSaveString();
            var view=View();Assert.AreSame(flowers,view.Owner);Assert.True(view.NativeForeground,"CharmFlowers still uses the magenta glyph.");
            Frame(view.ForegroundTile,Flowers,14,14);Assert.True(view.LocalGround,"Flowers must not erase their real grass substrate.");
            Frame(view.GroundTile,Turf,0,3);Assert.False(view.BlocksMovement);
            using(var paint=new Paint(world,zone))
            {
                paint.Step();Frame(paint.At(X,Y),Flowers,14,14);PaintedTurf(paint,X,Y);
                Assert.True(world.TryGetPresentationSubjectSprite(zone,flowers,X,Y,out var sprite,out var tint));
                Assert.AreSame(paint.At(X,Y).sprite,sprite);Assert.AreEqual(Color.white,tint);
                var doc=ExamineDocumentBuilder.BuildWorld(flowers,zone,zone.GetCell(X,Y),viewer);
                Assert.True(ExamineDocumentBuilder.IsCurrentSubject(doc));
                Assert.True(paint.Renderer.TryGetFlatExaminePortrait(doc,out var actual));Assert.AreSame(sprite.texture,actual.Texture);
                Assert.True(paint.Environment.TryGetFlatSubjectSprite(zone,grass,X,Y,out var floorImage,out _));
                Assert.AreSame(paint.GroundAt(X,Y).sprite,floorImage);
            }
            Assert.AreEqual(version,zone.EntityVersion);Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.True(zone.MoveEntity(viewer,X,Y));Assert.AreSame(viewer,View().Owner);Assert.True(View().LocalGround);
            using(var paint=new Paint(world,zone))
            {
                paint.Step();var doc=ExamineDocumentBuilder.BuildWorld(flowers,zone,zone.GetCell(X,Y),viewer);
                Assert.True(ExamineDocumentBuilder.IsCurrentSubject(doc));
                Assert.True(world.TryGetPresentationSubjectSprite(zone,flowers,X,Y,out var sprite,out _));
                Assert.AreSame(Art(Flowers),sprite.texture);Assert.AreEqual(new Rect(14*16,0,16,24),sprite.rect);
                Assert.True(paint.Renderer.TryGetFlatExaminePortrait(doc,out var actual));Assert.AreSame(Art(Flowers),actual.Texture);
            }
        }
        [Test] public void CharmFlowersNeverSubstitutesForAuthoredConjuredFlowerField()
        {
            CreateFlowers(Art(Flowers),true);Add("Grass");var ordinary=Add("CharmFlowers");
            Assert.True(foreground(zone,X,Y,ordinary,out var body));Frame(body,Flowers,14,14);
            Assert.True(ground(zone,X,Y,out _,out _));Assert.True(zone.RemoveEntity(ordinary));
            var conjured=Add("FlowerField");Assert.AreEqual("*",conjured.GetPart<RenderPart>().RenderString);
            Assert.AreEqual("&M",conjured.GetPart<RenderPart>().ColorString);Assert.NotNull(conjured.GetPart<TileStateSourcePart>());
            Assert.False(foreground(zone,X,Y,conjured,out _));Assert.False(portrait(zone,conjured,X,Y,out _));
            Assert.False(ground(zone,X,Y,out _,out _));Assert.False(View().NativeForeground);
            Assert.True(world.TryGetPresentationSubjectSprite(zone,conjured,X,Y,out var glyph,out _));Assert.AreNotSame(Art(Flowers),glyph.texture);
        }
        [Test] public void CharmFlowersRequireCurrentDisclosureButAuthorizedUnderfootReaderKeepsItsOwner()
        {
            CreateFlowers(Art(Flowers),true);Add("Grass");var flowers=Add("CharmFlowers");var viewer=Add("Player",X-1,Y);
            Assert.True(foreground(zone,X,Y,flowers,out _));Assert.True(portrait(zone,flowers,X,Y,out _));
            var doc=ExamineDocumentBuilder.BuildWorld(flowers,zone,zone.GetCell(X,Y),viewer);Assert.True(ExamineDocumentBuilder.IsCurrentSubject(doc));
            var cell=zone.GetCell(X,Y);cell.IsVisible=false;
            Assert.False(foreground(zone,X,Y,flowers,out _));Assert.False(portrait(zone,flowers,X,Y,out _));Assert.False(View().NativeForeground);Assert.False(View().LocalGround);
            cell.IsVisible=true;cell.Explored=false;Assert.False(foreground(zone,X,Y,flowers,out _));Assert.False(world.TryResolvePresentation(zone,X,Y,out _));cell.Explored=true;
            var render=flowers.GetPart<RenderPart>();render.Visible=false;Assert.False(foreground(zone,X,Y,flowers,out _));Assert.False(portrait(zone,flowers,X,Y,out _));
            Assert.True(ground(zone,X,Y,out _,out _),"An undisclosed flower must not erase the disclosed floor.");render.Visible=true;
            Assert.True(zone.MoveEntity(viewer,X,Y));Assert.AreSame(viewer,View().Owner);Assert.True(View().LocalGround);
            Assert.False(foreground(zone,X,Y,flowers,out _));Assert.True(portrait(zone,flowers,X,Y,out var underfoot),"The separately authorized flower reader must not borrow the Player's glyph.");
            Assert.AreSame(Art(Flowers),underfoot.texture);Assert.AreEqual(new Rect(14*16,0,16,24),underfoot.rect);
            Assert.True(zone.MoveEntity(viewer,X-1,Y));Assert.True(portrait(zone,flowers,X,Y,out _));
            Assert.True(zone.MoveEntity(flowers,X+1,Y));Assert.False(portrait(zone,flowers,X,Y,out _));Assert.True(zone.MoveEntity(flowers,X,Y));
            Assert.True(zone.RemoveEntity(flowers));Assert.False(portrait(zone,flowers,X,Y,out _));Assert.False(ExamineDocumentBuilder.IsCurrentSubject(doc));
            Assert.True(ground(zone,X,Y,out _,out _));
        }
        [Test] public void CharmFlowersRejectsCustomForeignCarriedAndChangedMeaningOwners()
        {
            CreateFlowers(Art(Flowers),true);
            foreach(string fault in new[]{"visual","glyph","color","background","layer","foreign-render","duplicate-render","foreign-physics","carried","equipped","solid","footprint","harvest","source"})
            {
                zone=Attach(Home);Add("Grass");var e=Add("CharmFlowers");Assert.True(foreground(zone,X,Y,e,out _),fault+" positive");
                var r=e.GetPart<RenderPart>();var p=e.GetPart<PhysicsPart>();
                switch(fault)
                {
                    case "visual":r.VisualID="different";break;case "glyph":r.RenderString="?";break;case "color":r.ColorString="&R";break;
                    case "background":r.BackgroundColor="^r";break;case "layer":r.RenderLayer=1;break;
                    case "foreign-render":r.ParentEntity=new Entity();break;case "duplicate-render":e.Parts.Add(new RenderPart{ParentEntity=e});break;
                    case "foreign-physics":p.ParentEntity=new Entity();break;case "carried":p.InInventory=new Entity();break;case "equipped":p.Equipped=new Entity();break;
                    case "solid":p.Solid=true;break;case "footprint":e.AddPart(new SpatialFootprintPart{CellsRaw="0,0;1,0"});break;
                    case "harvest":e.AddPart(new HarvestablePart());break;case "source":e.AddPart(new TileStateSourcePart{Residue="petals",ResidueTurns=4});break;
                }
                Assert.False(foreground(zone,X,Y,e,out _),fault);Assert.False(portrait(zone,e,X,Y,out _),fault+" reader");
                Assert.False(View().NativeForeground,fault+" must not fall through to approved flower art");
            }
        }
        [Test] public void CharmFlowersDoNotAuthorizeDryGroundOverRealCoatingsOrCompetingTerrain()
        {
            CreateFlowers(Art(Flowers),true);var grass=Add("Grass");var flowers=Add("CharmFlowers");
            Assert.True(ground(zone,X,Y,out _,out _));Assert.True(foreground(zone,X,Y,flowers,out _));
            using(var paint=new Paint(world,zone))
            {
                foreach(string coating in new[]{"water","oil"})
                {
                    zone.TileState.WriteCoating(X,Y,coating,4);paint.Dirty(X,Y);paint.Step();
                    Assert.False(ground(zone,X,Y,out _,out _));Assert.False(View().LocalGround);Assert.NotNull(paint.Mark(X,Y),coating);
                    Frame(paint.At(X,Y),Flowers,14,14);zone.TileState.RemoveCoating(X,Y,coating);
                    paint.Dirty(X,Y);paint.Step();Assert.True(ground(zone,X,Y,out _,out _));PaintedTurf(paint,X,Y);
                }
            }
            foreach(string other in new[]{"WaterPuddle","StoneFloor","CropRow"})
            {
                var conflict=Add(other);Assert.False(ground(zone,X,Y,out _,out _),other);Assert.True(zone.RemoveEntity(conflict));
                Assert.True(ground(zone,X,Y,out _,out _),other+" removal restores real grass");
            }
            var soil=new CultivatedSoilPart();grass.AddPart(soil);Assert.False(ground(zone,X,Y,out _,out _));grass.RemovePart(soil);
            Assert.True(ground(zone,X,Y,out _,out _));
        }
        [Test] public void CharmFlowersAtlasIsOptionalIndependentAndBorrowsExistingArtAndSelector()
        {
            var malformed=new Texture2D(16,16);textures.Add(malformed);
            foreach(var input in new Texture2D[]{null,malformed,Art(Flowers)})
            {
                ReleaseAdapter();CreateFlowers(input,true);zone=Attach(Home);Add("Grass");var flowers=Add("CharmFlowers");bool valid=input==Art(Flowers);
                Assert.AreEqual(valid,foreground(zone,X,Y,flowers,out var body));Assert.AreEqual(valid,portrait(zone,flowers,X,Y,out _));
                Assert.AreEqual(valid,View().NativeForeground);Assert.True(ground(zone,X,Y,out var floor,out _));Frame(floor,Turf,0,3);
                var hedge=Add("Hedge",X+1,Y);Assert.True(foreground(zone,X+1,Y,hedge,out var existing));Frame(existing,Hedge,0,0);
                if(valid)
                {
                    Frame(body,Flowers,14,14);var sprite=body.sprite;adapter.Dispose();adapter.Dispose();
                    Assert.True(body==null);Assert.True(sprite==null);Assert.NotNull(Art(Flowers));Assert.True(selector.TryResolve(zone,X,Y,out _));
                    Assert.False(foreground(zone,X,Y,flowers,out _));
                }
            }
            ReleaseAdapter();Create(inject:true);zone=Attach(Home);Add("Grass");var legacy=Add("CharmFlowers");
            Assert.False(foreground(zone,X,Y,legacy,out _));Assert.False(View().NativeForeground,"Old explicit injection must not silently load the flower atlas.");
            Assert.True(ground(zone,X,Y,out var retained,out _));Frame(retained,Turf,0,3);
        }
        sealed class Probe:Part{public int Renders;public override bool HandleEvent(GameEvent e){if(e.ID=="Render")Renders++;return true;}}
        [Test] public void RealFieldHarvestRepaintsIncrementallyAndMatchesAFullPass()
        {
            Add("Grass");var row=Add("RipeCropRow");var actor=Add("Player",X-1,Y);Add("Grass",X+1,Y);
            var savedFactory=HarvestablePart.Factory;HarvestablePart.Factory=content.Factory;
            try
            {
                using(var paint=new Paint(world,zone))
                {
                    paint.Step();Frame(View().ForegroundTile,Bush,7,7);Frame(View().GroundTile,Road,18,18);
                    FieldFrame(paint.At(X,Y),"Heads",3);FieldFrame(paint.GroundAt(X,Y),"Furrow",48);
                    var neighbor=paint.GroundAt(X+1,Y).sprite;var soil=paint.GroundAt(X,Y).sprite;
                    var harvest=new GameEvent("InventoryAction");harvest.SetParameter("Actor",actor);
                    harvest.SetParameter("Zone",zone);harvest.SetParameter("Command","Harvest");row.FireEvent(harvest);
                    Assert.True(harvest.Handled);paint.Step();
                    Frame(View().ForegroundTile,Bush,8,8);FieldFrame(paint.At(X,Y),"Stubble",8);Assert.AreSame(soil,paint.GroundAt(X,Y).sprite);
                    var cut=paint.At(X,Y).sprite;var tint=paint.Tint(X,Y);
                    paint.Renderer.MarkDirty("field parity control");paint.Step();
                    Assert.AreSame(cut,paint.At(X,Y).sprite);Assert.AreEqual(tint,paint.Tint(X,Y));
                    Assert.AreSame(soil,paint.GroundAt(X,Y).sprite);
                    Assert.AreSame(neighbor,paint.GroundAt(X+1,Y).sprite);
                    Assert.AreSame(row,View().Owner);
                }
            }
            finally {HarvestablePart.Factory=savedFactory;}
        }

        sealed class Paint : IDisposable
        {
            readonly HotbarSaveFixture saved;
            readonly GameObject root;
            readonly Tilemap overlay, main, ground;
            public EnvironmentSpriteRenderer Environment => (EnvironmentSpriteRenderer)Read(Renderer,"_envSpriteRenderer");
            public ZoneRenderer Renderer { get; }
            public Transform RootTransform => root.transform;
            public Tilemap Main => main;
            readonly Action<int, int, string> oldCell = ZoneRenderHooks.CellDirtyCallback;
            readonly Action<string> oldFull = ZoneRenderHooks.FullDirtyCallback;
            readonly FieldInfo bound = typeof(ZoneTileStateSystem).GetField("_boundRenderZone", S);
            readonly object oldBound; readonly Zone previous; readonly Action<int, int> oldChanged; readonly Action oldSight;
            readonly Dictionary<FieldInfo, object> perf = new Dictionary<FieldInfo, object>();
            public Paint(FlatPixelGreyboxCatalog catalog, Zone z)
            {
                oldBound = bound.GetValue(null);
                if (oldBound is WeakReference<Zone> weak && weak.TryGetTarget(out previous)) { oldChanged = previous.TileState.OnCellChanged; oldSight = previous.TileState.OnSightChanged; }
                try
                {
                    foreach (var field in typeof(EnvironmentSpriteRenderer.Perf).GetFields(BindingFlags.Public | BindingFlags.Static)) perf[field] = field.GetValue(null);
                    saved = new HotbarSaveFixture(); root = new GameObject("Spread environment grid", typeof(Grid)); saved.Root.transform.SetParent(root.transform, false);
                    main = saved.Root.GetComponent<Tilemap>(); var bg = new GameObject("Background", typeof(Tilemap)); bg.transform.SetParent(root.transform, false); ground = bg.GetComponent<Tilemap>();
                    var marks = new GameObject("Hazards", typeof(Tilemap)); marks.transform.SetParent(root.transform, false);
                    Renderer = saved.Renderer; Write(Renderer, "_tilemap", main); Write(Renderer, "_bgTilemap", ground); Write(Renderer, "_tileStateTilemap", marks.GetComponent<Tilemap>());
                    var camera = new GameObject("Camera", typeof(Camera)); camera.transform.SetParent(root.transform, false); camera.GetComponent<Camera>().orthographic = true; Write(Renderer, "_mainCamera", camera.GetComponent<Camera>());
                    var env = saved.Root.AddComponent<EnvironmentSpriteRenderer>(); env.Init(root.transform, main, ground); env.RenderingEnabled = true; env.FlatPixelGreyboxEnabled = true;
                    Write(env, "_flatPixelGreybox", catalog); overlay = (Tilemap)Read(env, "_overlayTilemap"); Write(Renderer, "_envSpriteRenderer", env); Write(Renderer, "_flatPixelModeEnabled", true); Renderer.SetZone(z);
                    ZoneRenderHooks.CellDirtyCallback = Renderer.MarkCellDirty; ZoneRenderHooks.FullDirtyCallback = Renderer.MarkDirty;
                }
                catch { Dispose(); throw; }
            }
            static Vector3Int Position(int x, int y) => new Vector3Int(x, Zone.Height - 1 - y, 0);
            public Tile At(int x, int y) { var at = Position(x, y); return overlay.GetTile<Tile>(at) ?? main.GetTile<Tile>(at); }
            public Tile GroundAt(int x,int y) => ground.GetTile<Tile>(Position(x,y));
            public Matrix4x4 Transform(int x, int y) { var at = Position(x, y); return overlay.HasTile(at) ? overlay.GetTransformMatrix(at) : main.GetTransformMatrix(at); }
            public Color Tint(int x, int y) { var at = Position(x, y); return overlay.HasTile(at) ? overlay.GetColor(at) : main.GetColor(at); }
            public Color Lit(Color color, int x, int y) { var light = (LightMap)Read(Renderer, "_lightMap"); return light == null ? color : light.ApplyToColor(color, x, y); }
            public Tile Mark(int x,int y) => ((Tilemap)Read(Renderer,"_tileStateTilemap")).GetTile<Tile>(Position(x,y));
            public void Dirty(int x, int y) => Renderer.MarkCellDirty(x, y, "Spread environment fixture");
            public void Step() { try { typeof(ZoneRenderer).GetMethod("LateUpdate", I).Invoke(Renderer, null); } catch (TargetInvocationException e) { throw e.InnerException ?? e; } }
            public void Dispose()
            {
                try
                {
                    // The fixture owns this catalog across regions/save checks.
                    // EnvironmentSpriteRenderer owns its field in production,
                    // so detach this borrowed test injection before teardown.
                    if (saved?.Root != null)
                    {
                        var environment = saved.Root.GetComponent<EnvironmentSpriteRenderer>();
                        if (environment != null) Write(environment, "_flatPixelGreybox", null);
                    }
                    saved?.Dispose(); if (root != null) Object.DestroyImmediate(root);
                }
                finally
                {
                    ZoneRenderHooks.CellDirtyCallback = oldCell; ZoneRenderHooks.FullDirtyCallback = oldFull; bound.SetValue(null, oldBound);
                    if (previous != null) { previous.TileState.OnCellChanged = oldChanged; previous.TileState.OnSightChanged = oldSight; }
                    foreach (var entry in perf) entry.Key.SetValue(null, entry.Value);
                }
            }
        }
    }
}
