using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
namespace CavesOfOoo.Tests
{
    public sealed class FlatPixelCausewayUpperTests
    {
        const int X=10,Y=10;
        const string Atlas="Sprites/Environment/acid_pond";
        const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        DensityLootTestScope content; OverworldZoneManager manager; Zone zone; FlatPixelGreyboxCatalog world;
        Dictionary<string,LiquidDefinition> liquids,previousLiquids;bool initialized;
        [SetUp] public void Setup()
        {
            liquids=(Dictionary<string,LiquidDefinition>)typeof(LiquidRegistry).GetField("_byId",S).GetValue(null);
            previousLiquids=new Dictionary<string,LiquidDefinition>(liquids);initialized=LiquidRegistry.IsInitialized;
            LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(t=>t.text));
            content=new DensityLootTestScope();manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=new Zone("Overworld.19.7.0");manager.SetActiveZone(zone);
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)zone.GetCell(x,y).IsVisible=zone.GetCell(x,y).Explored=true;
            Assert.True(FlatPixelSoddenTravelCatalog.IsSupportedZone(zone));world=new FlatPixelGreyboxCatalog();
        }
        [TearDown] public void Cleanup()
        {try{world?.Dispose();content?.Dispose();}finally{liquids.Clear();foreach(var p in previousLiquids)liquids[p.Key]=p.Value;typeof(LiquidRegistry).GetField("_initialized",S).SetValue(null,initialized);}}
        Entity Add(string name){var e=content.Factory.CreateEntity(name);Assert.NotNull(e,name);Assert.True(zone.AddEntity(e,X,Y));return e;}
        Entity Pool(){Add("Grass");return Add("AcidPool");}
        FlatPixelGreyboxCell View(){Assert.True(world.TryResolvePresentation(zone,X,Y,out var v));return v;}
        static object Read(object o,string n)=>o.GetType().GetField(n,I).GetValue(o);
        static void Write(object o,string n,object v)=>o.GetType().GetField(n,I).SetValue(o,v);
        static bool Native(Tile t)=>t?.sprite?.texture==Resources.Load<Texture2D>(Atlas);
        void Body(){var v=View();Assert.True(Native(v.ForegroundTile),"Native acid body required");Assert.AreEqual(Color.white,v.ForegroundColor);Assert.True(v.LocalGround);}
        bool Subject(Entity e)=>world.TryGetPresentationSubjectSprite(zone,e,X,Y,out var s,out _)&&s!=null&&s.texture==Resources.Load<Texture2D>(Atlas);
        [Test] public void OrdinaryAcidHasIndependentNativeBodyGroundReaderAndNoBlueWave()
        {
            var e=Pool();Body();Assert.True(Subject(e));var v=View();
            Assert.AreEqual(new Vector2(16,16),v.ForegroundTile.sprite.rect.size);Assert.AreEqual(16,v.ForegroundTile.sprite.pixelsPerUnit);
            Assert.AreSame(Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.GroundResourcePath),v.GroundTile.sprite.texture);
            Assert.False(v.RepresentedBrine);Assert.False(v.RepresentedMire);Assert.AreEqual(FlatPixelGreyboxGround.Ground,v.GroundKind);
            string state=zone.TileState.ToSaveString();int version=zone.EntityVersion;
            using(var paint=new Paint(world,zone)){paint.Step();Assert.AreSame(paint.SingleAcid,paint.At(X,Y));Assert.IsNull(paint.Mark);}
            for(int i=0;i<10;i++){Body();Assert.True(Subject(e));}
            Assert.AreEqual(state,zone.TileState.ToSaveString());Assert.AreEqual(version,zone.EntityVersion);Assert.AreEqual(60,e.GetPart<LiquidPoolPart>().Volume);
        }
        [TestCase("Player")][TestCase("LongSword")]
        public void CoveredAcidRetainsBodyAndReaderWithoutReplacingForeground(string cover)
        {
            var e=Pool();Body();var body=View().ForegroundTile;var actor=Add(cover);actor.GetPart<RenderPart>().RenderLayer=100;
            Assert.AreSame(actor,View().Owner);Assert.AreSame(body,View().GroundDecorationTile);Assert.True(Subject(e));
            using(var paint=new Paint(world,zone)){paint.Step();Assert.AreSame(paint.SingleAcid,paint.Decoration);Assert.IsNull(paint.Mark);
                zone.RemoveEntity(e);paint.Dirty(X,Y);paint.Step();
                Assert.IsNull(View().GroundDecorationTile);
                Assert.False(Subject(e));
                // With the water gone only the standing player has a shadow.
                var restored=paint.Decoration;
                if (cover=="Player")
                    Assert.True(paint.Relief.IsActorFooting(restored) || paint.Relief.IsLitFooting(restored),
                        $"Expected the player's contact shadow, found {restored}");
                else Assert.IsNull(restored);
                paint.Renderer.MarkDirty("removed acid parity");paint.Step();
                Assert.AreSame(restored,paint.Decoration);
                zone.TileState.WriteCoating(X,Y,"acid",ZoneTileState.Permanent);paint.Dirty(X,Y);paint.Step();Assert.NotNull(paint.Mark);}
        }
        [TestCase("heat",'^')][TestCase("cold",'^')][TestCase("charge",'*')][TestCase("embers",'"')][TestCase("veil-mist",'\'')]
        public void IndependentHazardMarksSurvive(string hazard,char expected)
        {
            Pool();Body();if(hazard=="heat")zone.TileState.AddHeat(X,Y,1);if(hazard=="cold")zone.TileState.AddCold(X,Y,1);
            if(hazard=="charge")zone.TileState.AddCharge(X,Y,1);if(hazard=="embers")zone.TileState.WriteResidue(X,Y,"embers",3);
            if(hazard=="veil-mist")zone.TileState.WriteCloud(X,Y,"veil-mist",3);
            using(var paint=new Paint(world,zone)){paint.Step();Assert.AreSame(paint.SingleAcid,paint.At(X,Y));Assert.AreSame(CP437TilesetGenerator.GetTile(expected),paint.Mark);
                zone.GetCell(X,Y).IsVisible=false;paint.Dirty(X,Y);paint.Step();Assert.IsNull(paint.Mark);Assert.AreNotSame(paint.SingleAcid,paint.At(X,Y));Assert.False(Native(paint.At(X,Y)));}
        }
        [TestCase("mixed")][TestCase("empty")][TestCase("finite")][TestCase("projected")][TestCase("missing")]
        [TestCase("wrong-liquid")][TestCase("negative-stock")][TestCase("frozen")][TestCase("vapor")][TestCase("nan")]
        [TestCase("hidden")][TestCase("memory")][TestCase("variant")][TestCase("glyph")][TestCase("color")]
        [TestCase("solid")][TestCase("other-pool")][TestCase("duplicate-pool")][TestCase("duplicate-grass")][TestCase("stairs")][TestCase("removed")][TestCase("no-floor")]
        public void UnsupportedAcidStateKeepsFallback(string fault)
        {
            var e=Pool();var state=zone.TileState.Get(X,Y);
            switch(fault){case "mixed":zone.TileState.WriteCoating(X,Y,"oil",3);break;
            case "empty":e.GetPart<LiquidPoolPart>().Volume=0;break;case "finite":state.Coatings[0].Turns=3;break;
            case "projected":state.Coatings[0].ProjectionOwnerId="unknown";break;case "missing":state.Coatings.Clear();break;
            case "wrong-liquid":e.GetPart<LiquidPoolPart>().LiquidId="water";break;case "negative-stock":e.GetPart<LiquidPoolPart>().Volume=-1;break;
            case "frozen":e.GetPart<ThermalPart>().Temperature=0;break;case "vapor":e.GetPart<ThermalPart>().Temperature=10000;break;
            case "nan":e.GetPart<ThermalPart>().VaporTemperature=float.NaN;break;
            case "hidden":e.GetPart<RenderPart>().Visible=false;break;case "memory":zone.GetCell(X,Y).IsVisible=false;break;
            case "variant":e.GetPart<RenderPart>().VisualVariant="unknown";break;case "glyph":e.GetPart<RenderPart>().RenderString="!";break;
            case "color":e.GetPart<RenderPart>().ColorString="&R";break;case "solid":e.GetPart<PhysicsPart>().Solid=true;break;
            case "other-pool":Add("BrinePool");break;case "duplicate-pool":Add("AcidPool");break;
            case "duplicate-grass":Add("Grass");break;case "stairs":Add("StairsDown");break;case "removed":zone.RemoveEntity(e);break;
            case "no-floor":zone.RemoveEntity(zone.GetCell(X,Y).Objects.First(o=>o.BlueprintName=="Grass"));break;}
            Assert.False(Native(View().ForegroundTile));Assert.False(Native(View().GroundDecorationTile));Assert.False(Subject(e));
        }
        [TestCase("intact")][TestCase("hot")][TestCase("gone")][TestCase("hidden")]
        public void DryBrushReusesExistingArtAndItsExistingStateRule(string state)
        {
            Add("Grass");var e=Add("DryBrush");if(state=="hot")e.GetPart<ThermalPart>().Temperature=200;
            if(state=="gone")e.GetPart<DestructiblePart>().Gone=true;if(state=="hidden")e.GetPart<RenderPart>().Visible=false;
            bool expected=state=="intact";var v=View();var atlas=Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath);
            Assert.AreEqual(expected,v.ForegroundTile?.sprite?.texture==atlas);
            if(expected){Assert.AreEqual(48,v.ForegroundTile.sprite.rect.x);Assert.True(v.LocalGround);
                Assert.True(world.TryGetPresentationSubjectSprite(zone,e,X,Y,out var s,out _));Assert.AreSame(atlas,s.texture);
                Assert.AreEqual(48,s.rect.x);Assert.False(v.BlocksMovement);}
        }
        [Test] public void ReplacedGraphCannotReadOldAcid()
        {var e=Pool();Body();manager.SetActiveZone(new Zone(zone.ZoneID));Assert.False(Subject(e));Assert.False(world.TryResolvePresentation(zone,X,Y,out _));}
        [TestCase(false)][TestCase(true)] public void OptionalArtFailureAndDisposalKeepFallback(bool malformed)
        {
            var e=Pool();var texture=malformed?new Texture2D(16,24):null;
            try {using(var selector=new FlatPixelFallbackCatalog())
                using(var adapter=new FlatPixelSoddenTravelCatalog(null,null,null,null,null,selector,
                    Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.GroundResourcePath),texture,
                    Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath)))
                {
                    Assert.False(adapter.TryResolveForeground(zone,X,Y,e,out _));Assert.False(adapter.TryGetSubjectSprite(zone,e,X,Y,out _));
                    Assert.IsNull(adapter.CoveredAcid(zone,X,Y));zone.RemoveEntity(e);var brush=Add("DryBrush");
                    Assert.True(adapter.TryResolveForeground(zone,X,Y,brush,out _));adapter.Dispose();Assert.False(adapter.TryResolveForeground(zone,X,Y,brush,out _));
                }}finally{if(texture!=null)Object.DestroyImmediate(texture);}
        }
        [Test] public void AcidDepletionIncrementalPaintRestoresHazardAndFallback()
        {
            var e=Pool();using(var paint=new Paint(world,zone)){paint.Step();Assert.AreSame(paint.SingleAcid,paint.At(X,Y));Assert.IsNull(paint.Mark);
                e.GetPart<LiquidPoolPart>().Volume=0;paint.Dirty(X,Y);Assert.False(paint.FullDirty);paint.Step();
                Assert.AreNotSame(paint.SingleAcid,paint.At(X,Y));Assert.False(Native(paint.At(X,Y)));Assert.NotNull(paint.Mark);Assert.False(Subject(e));
                var mark=paint.Mark;var body=paint.At(X,Y);paint.Renderer.MarkDirty("full parity");paint.Step();Assert.AreSame(mark,paint.Mark);Assert.AreSame(body,paint.At(X,Y));}
        }
        sealed class Paint : IDisposable
        {
            readonly HotbarSaveFixture saved;
            readonly GameObject root;
            readonly Tilemap overlay, marks, ground, decoration;
            public ZoneRenderer Renderer { get; }
            readonly Action<int, int, string> oldCell = ZoneRenderHooks.CellDirtyCallback;
            readonly Action<string> oldFull = ZoneRenderHooks.FullDirtyCallback;
            readonly FieldInfo bound = typeof(ZoneTileStateSystem).GetField("_boundRenderZone", S);
            readonly object oldBound; readonly Zone previous; readonly Action<int, int> oldChanged; readonly Action oldSight;
            readonly Dictionary<FieldInfo, object> perf = new Dictionary<FieldInfo, object>();
            public Paint(FlatPixelGreyboxCatalog catalog, Zone z)
            {
                oldBound = bound.GetValue(null);
                if (oldBound is WeakReference<Zone> weak && weak.TryGetTarget(out previous))
                { oldChanged = previous.TileState.OnCellChanged; oldSight = previous.TileState.OnSightChanged; }
                try
                {
                    foreach (var field in typeof(EnvironmentSpriteRenderer.Perf).GetFields(BindingFlags.Public | BindingFlags.Static)) perf[field] = field.GetValue(null);
                    saved = new HotbarSaveFixture(); root = new GameObject("Causeway submitted grid", typeof(Grid)); saved.Root.transform.SetParent(root.transform, false);
                    var main = saved.Root.GetComponent<Tilemap>(); var bg = new GameObject("Background", typeof(Tilemap)); bg.transform.SetParent(root.transform, false); ground = bg.GetComponent<Tilemap>();
                    var mark = new GameObject("Hazards", typeof(Tilemap)); mark.transform.SetParent(root.transform, false); marks = mark.GetComponent<Tilemap>();
                    Renderer = saved.Renderer; Write(Renderer, "_tilemap", main); Write(Renderer, "_bgTilemap", bg.GetComponent<Tilemap>()); Write(Renderer, "_tileStateTilemap", marks);
                    var camera = new GameObject("Camera", typeof(Camera)); camera.transform.SetParent(root.transform, false); camera.GetComponent<Camera>().orthographic = true; Write(Renderer, "_mainCamera", camera.GetComponent<Camera>());
                    var env = saved.Root.AddComponent<EnvironmentSpriteRenderer>(); env.Init(root.transform, main, bg.GetComponent<Tilemap>()); env.RenderingEnabled = true; env.FlatPixelGreyboxEnabled = true;
                    Write(env, "_flatPixelGreybox", catalog); overlay = (Tilemap)Read(env, "_overlayTilemap"); decoration = (Tilemap)Read(env, "_flatGroundDecorationTilemap");
                    Write(Renderer, "_envSpriteRenderer", env); Write(Renderer, "_flatPixelModeEnabled", true); Renderer.SetZone(z);
                    ZoneRenderHooks.CellDirtyCallback = Renderer.MarkCellDirty; ZoneRenderHooks.FullDirtyCallback = Renderer.MarkDirty;
                }
                catch { Dispose(); throw; }
            }
            public bool FullDirty => (bool)Read(Renderer, "_fullDirty");
            public Tile At(int x, int y) => overlay.GetTile<Tile>(new Vector3Int(x, Zone.Height - 1 - y, 0));
            public Tile GroundAt(int x, int y) => ground.GetTile<Tile>(new Vector3Int(x, Zone.Height - 1 - y, 0));
            public PeatWorksRelief Relief =>
                (PeatWorksRelief)Read(saved.Root.GetComponent<EnvironmentSpriteRenderer>(),"_peatWorks");

            // The reader and the raw catalog above must still use acid_pond.
            // On screen the relief painter replaces that source with the exact
            // world-keyed sulfur frame. All four neighbours here are empty.
            public Tile SingleAcid
            {
                get
                {
                    var palette=(PeatWorksPalette)Read(Relief,"atlas");
                    var tile=palette.Get(PeatWorksPalette.Sulfur+16*(PeatWorksRelief.Pattern(X,Y)%3));
                    Assert.NotNull(tile?.sprite);
                    return tile;
                }
            }
            public Tile Decoration => decoration.GetTile<Tile>(new Vector3Int(X, Zone.Height - 1 - Y, 0));
            public TileBase Mark => marks.GetTile(new Vector3Int(X, Zone.Height - 1 - Y, 0));
            public TileBase MarkAt(int x, int y) => marks.GetTile(new Vector3Int(x, Zone.Height - 1 - y, 0));
            public Color MarkTint => marks.GetColor(new Vector3Int(X, Zone.Height - 1 - Y, 0));
            public void Dirty(int x, int y) => Renderer.MarkCellDirty(x, y, "Causeway current material");
            public void Step()
            { try { typeof(ZoneRenderer).GetMethod("LateUpdate", I).Invoke(Renderer, null); } catch (TargetInvocationException e) { throw e.InnerException ?? e; } }
            public void Dispose()
            {
                try { var env=saved?.Root?.GetComponent<EnvironmentSpriteRenderer>();
                    if(env!=null){Write(env,"_flatPixelGreybox",null);typeof(EnvironmentSpriteRenderer).GetMethod("OnDestroy",I).Invoke(env,null);}
                    saved?.Dispose(); if (root != null) Object.DestroyImmediate(root); }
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
