using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    // Share the submitted tilemaps and real dirty queue with the woodland
    // tests. No prepared water or lighting fixture is used here.
    public sealed partial class FlatPixelSoddenTravelTests
    {
        void LoadFold()
        {
            zone = manager.GetZone(EarfoldPlan.ZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            Assert.True(EarfoldPlan.Built(zone));
        }

        [Test]
        public void EarfoldEveryOwnerHasOneNativeImageAndAllElevenLookLikeThemselves()
        {
            LoadFold();
            CheckVillageFrame(GroveVillage.Theatre, 648, 600, 0xd97dd73au);
        }

        [Test]
        public void LooseEndEveryPanelAndLikenessHasAnIndependentOwner()
        {
            zone = manager.GetZone(LooseEndPlan.ZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            CheckVillageFrame(GroveVillage.Weavers, 528, 434, 0xa339599eu);
        }

        void CheckVillageFrame(GroveVillage site, int height, int expected, uint footprint)
        {
            var pass = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            var atlas = Resources.Load<Texture2D>(site.Atlas);
            Assert.True(atlas);
            Assert.AreEqual(512,atlas.width);
            Assert.AreEqual(height,atlas.height);
            Assert.AreEqual(1,atlas.mipmapCount);
            Assert.AreEqual(FilterMode.Point,atlas.filterMode);
            Assert.False(pass.GroveStand);
            Assert.AreSame(site,pass.Village);
            var frames = new HashSet<Rect>();
            void Part(Tile tile, string where)
            {
                Assert.True(tile && tile.sprite,where);
                Assert.AreSame(atlas,tile.sprite.texture,where);
                Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size,where);
                Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot,where);
                Assert.True(frames.Add(tile.sprite.rect),where);
            }

            uint plan = 2166136261;
            int count = 0;
            for (int y=0; y<Zone.Height; ++y)
            for (int x=0; x<Zone.Width; ++x)
            {
                char mark = site.Mark(x,y);
                plan = unchecked((plan^mark)*16777619u);
                bool cap = site.Overhang(x,y);
                if (mark == '.' && !cap) continue;
                string where = $"{mark} at {x},{y}";
                Assert.True(world.TryResolvePresentation(zone,x,y,out var single),where);
                Assert.True(world.TryResolvePaint(zone,x,y,pass,out var together),where);
                Assert.AreSame(single.ForegroundTile,together.ForegroundTile,where);
                Assert.AreSame(single.GroundDecorationTile,together.GroundDecorationTile,where);
                Assert.AreSame(single.GroundTile,together.GroundTile,where);
                Assert.True(single.LocalGround,where);
                if (cap || site.Floor(mark)!=null) Part(single.GroundDecorationTile,where);
                if (site.Resident(mark)!=null)
                {
                    Part(single.ForegroundTile,where);
                    Assert.True(world.TryGetPresentationSubjectSprite(zone,single.Owner,x,y,out var face,out _),where);
                    Assert.AreSame(single.ForegroundTile.sprite,face,where);
                    count++;
                }
                else if (mark is '#' or '~' || site.Fixture(x,y)!=null)
                {
                    if (mark=='~' && frames.Contains(single.ForegroundTile.sprite.rect))
                        Assert.AreSame(atlas,single.ForegroundTile.sprite.texture,where);
                    else Part(single.ForegroundTile,where);
                }
            }
            Assert.AreEqual(site.Cast.Length,count);
            Assert.AreEqual(expected,frames.Count);
            Assert.AreEqual(footprint,plan,"Update the sheet and footprint together.");
        }

        [Test]
        public void EarfoldStockFollowsTheRealSpringThroughCoverDepletionAndRemoval()
        {
            LoadFold();
            var cell = zone.GetCell(8,19);
            var seep = cell.Objects.Single(e=>e.BlueprintName=="GroveSeep");
            var water = seep.GetPart<LiquidPoolPart>();
            Assert.AreEqual(0,FlatPixelGroveVillageCatalog.SpringState(cell,seep));
            using var paint = new Paint(world,zone);
            paint.Step();
            var fresh = paint.At(8,19);
            var root = paint.At(7,19);
            Assert.True(fresh && root && fresh != root);
            var atlas = Resources.Load<Texture2D>(GroveVillage.Theatre.Atlas);
            Assert.AreSame(atlas,fresh.sprite.texture);
            Assert.True(world.TryGetPresentationSubjectSprite(zone,seep,8,19,out var seen,out _));
            Assert.AreSame(fresh.sprite,seen);
            var visitor = zone.GetCell(46,14).Objects.Single(EarfoldPlan.IsResident);
            Assert.True(zone.MoveEntity(visitor,8,19));
            paint.Dirty(46,14); paint.Dirty(8,19); paint.Step();
            Assert.AreSame(fresh,paint.DecorationAt(8,19));
            Assert.AreNotSame(fresh,paint.At(8,19));
            water.Volume = 0;
            paint.Dirty(8,19); paint.Step();
            var dry = paint.DecorationAt(8,19);
            Assert.True(dry && dry != fresh);
            Assert.AreEqual(1,FlatPixelGroveVillageCatalog.SpringState(cell,seep));
            Assert.True(zone.MoveEntity(visitor,46,14));
            paint.Dirty(46,14); paint.Dirty(8,19); paint.Step();
            Assert.AreSame(dry,paint.At(8,19));
            Assert.True(world.TryGetPresentationSubjectSprite(zone,seep,8,19,out seen,out _));
            Assert.AreSame(dry.sprite,seen);
            cell.IsVisible = false;
            paint.Dirty(8,19); paint.Step();
            Assert.AreNotSame(dry,paint.At(8,19));
            Assert.AreEqual(-1,FlatPixelGroveVillageCatalog.SpringState(cell,seep));
            cell.IsVisible = true;
            water.Volume = 9;
            paint.Dirty(8,19); paint.Step();
            Assert.AreSame(fresh,paint.At(8,19));
            water.LiquidId = "acid";
            paint.Dirty(8,19); paint.Step();
            Assert.AreEqual(-1,FlatPixelGroveVillageCatalog.SpringState(cell,seep));
            Assert.AreNotSame(fresh,paint.At(8,19));
            Assert.False(paint.DecorationAt(8,19));
            Assert.True(zone.RemoveEntity(seep));
            paint.Dirty(8,19); paint.Step();
            var bare = paint.At(8,19);
            Assert.AreNotSame(dry,bare);
            Assert.AreNotSame(fresh,bare);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(bare,paint.At(8,19));
            Assert.AreSame(root,paint.At(7,19));
        }

        [Test]
        public void EarfoldElevenSingleBodiesReceiveTheTravelersLightAndReleaseWithSight()
        {
            LoadFold();
            using var paint = new Paint(world,zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var map = paint.Renderer.GetComponent<Tilemap>();
            // Paint drives a disabled bootstrap by hand. The live actor
            // pass needs an enabled root for light, shadows and nearby cues.
            var actors = new GameObject("Fold bodies").AddComponent<AnimatedEntityRenderer>();
            map.layoutGrid.cellSize = new Vector3(1,1.5f,1);
            var grid = new GameObject("Stage lighting");
            try
            {
                actors.Init((_,__,___) => Color.white, map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                using var light = new RegionalAtmosphere(grid.transform) { GroveActors = actors };
                light.Present(zone,3010,10,true);
                paint.Step();
                actors.CompleteFlatCellPass();
                Assert.AreEqual(11,actors.ActiveViewCount);
                var poses = new HashSet<Rect>();
                for (int y=0; y<Zone.Height; y++)
                for (int x=0; x<Zone.Width; x++)
                {
                    var id = EarfoldPlan.Resident(EarfoldPlan.Mark(x,y));
                    if (id == null) continue;
                    var owner = zone.GetCell(x,y).Objects.Single(EarfoldPlan.IsResident);
                    var body = actors.NearbyBody(zone,owner);
                    Assert.True(body,id);
                    Assert.False(paint.At(x,y),id+" drawn twice");
                    Assert.False(body.flipX,id+" faces its station");
                    Assert.AreEqual("Hidden/CavesOfOoo/GroveBody",body.sharedMaterial.shader.name,id);
                    Assert.AreEqual(new Vector2(8,0),body.sprite.pivot,id);
                    Assert.True(poses.Add(body.sprite.rect),id);
                    var feet = body.transform.parent.Find("Shadow").GetComponent<SpriteRenderer>();
                    Assert.True(feet.enabled,id);
                    Assert.AreNotSame(body.sharedMaterial,feet.sharedMaterial);
                    Assert.True(world.TryGetPresentationSubjectSprite(zone,owner,x,y,out var face,out _),id);
                    Assert.AreSame(face.texture,body.sprite.texture,id);
                    Assert.AreEqual(face.rect,body.sprite.rect,id);
                }
                Assert.AreEqual(11,poses.Count);
                var cell = zone.GetCell(37,10);
                var artist = cell.Objects.Single(EarfoldPlan.IsResident);
                var pose = actors.NearbyBody(zone,artist).sprite;
                var boards = paint.DecorationAt(37,10);
                Assert.True(boards);
                light.Present(zone,9010,11,true);
                var night = actors.NearbyBody(zone,artist).sharedMaterial.GetVector("_GroveLight");
                Assert.Greater(night.x,.9f);
                cell.IsVisible = false;
                paint.Dirty(37,10); paint.Step(); actors.ReconcileFlatViews();
                Assert.False(actors.NearbyBody(zone,artist));
                Assert.AreEqual(10,actors.ActiveViewCount);
                cell.IsVisible = true;
                paint.Dirty(37,10); paint.Step(); actors.ReconcileFlatViews();
                Assert.AreSame(pose,actors.NearbyBody(zone,artist).sprite);
                Assert.AreSame(boards,paint.DecorationAt(37,10));
                Assert.False(paint.At(37,10));
                paint.Renderer.MarkDirty(); paint.Step(); actors.ReconcileFlatViews();
                Assert.AreEqual(11,actors.ActiveViewCount);
                Assert.AreSame(pose,actors.NearbyBody(zone,artist).sprite);
            }
            finally
            {
                env.SetFlatActorObserver(null);
                Object.DestroyImmediate(actors.gameObject);
                Object.DestroyImmediate(grid);
            }
        }

        [Test]
        public void EarfoldAResidentBorrowsTheMatWithoutTakingItOrLeavingAPortraitOnStage()
        {
            LoadFold();
            using var paint = new Paint(world,zone);
            paint.Step();
            var artist = zone.GetCell(37,10).Objects.Single(EarfoldPlan.IsResident);
            var boards = paint.DecorationAt(37,10);
            var mat = paint.DecorationAt(20,13);
            var face = paint.At(37,10);
            Assert.True(face && boards && mat);
            Assert.AreNotSame(boards,mat);
            Assert.True(zone.MoveEntity(artist,20,13));
            paint.Dirty(37,10); paint.Dirty(20,13);
            paint.Step();
            Assert.AreSame(boards,paint.DecorationAt(37,10));
            Assert.False(paint.At(37,10));
            Assert.AreSame(face,paint.At(20,13));
            Assert.AreSame(mat,paint.DecorationAt(20,13));
            var cell = zone.GetCell(20,13);
            var straw = cell.Objects.Single(e=>e.BlueprintName=="EarfoldFloor");
            Assert.True(zone.RemoveEntity(straw));
            paint.Dirty(20,13); paint.Step();
            Assert.False(paint.DecorationAt(20,13));
            Assert.AreSame(face,paint.At(20,13));
            paint.Renderer.MarkDirty("Compare floor removal"); paint.Step();
            Assert.False(paint.DecorationAt(20,13));
            Assert.AreSame(face,paint.At(20,13));
        }

        [TestCase(62,15,true)]
        [TestCase(58,15,false)]
        [TestCase(14,9,false)]
        [TestCase(47,8,false)]
        public void LooseEndOnlyLiveDisclosedLinenCatchesWind(int x,int y,bool flutters)
        {
            zone = manager.GetZone(LooseEndPlan.ZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            using var paint = new Paint(world,zone);
            paint.Step();
            var source = zone.GetCell(x,y);
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var frame = source.Objects.Single(e=>e.BlueprintName==GroveVillage.Weavers.FixtureID);
            var cap = paint.DecorationAt(x,y-1);
            Assert.True(cap && paint.At(x,y));
            Assert.AreEqual(flutters,env.IsWovenHem(zone,source));
            source.IsVisible=false;
            paint.Dirty(x,y); paint.Step();
            Assert.False(paint.DecorationAt(x,y-1));
            Assert.False(env.IsWovenHem(zone,source));
            source.IsVisible=true;
            paint.Dirty(x,y); paint.Step();
            Assert.AreSame(cap,paint.DecorationAt(x,y-1));
            Assert.True(zone.RemoveEntity(frame));
            paint.Dirty(x,y); paint.Step();
            Assert.False(paint.At(x,y));
            Assert.False(paint.DecorationAt(x,y-1));
            Assert.False(env.IsWovenHem(zone,source));
            Assert.True(paint.DecorationAt(x+1,y-1));
            paint.Renderer.MarkDirty("Worn ground remains"); paint.Step();
            Assert.False(paint.DecorationAt(x,y-1));
            Assert.True(paint.DecorationAt(x+1,y-1));
        }

        [Test]
        public void EarfoldTheCrownFollowsItsOwnVisibleWallThroughLossAndRemoval()
        {
            LoadFold();
            using var paint = new Paint(world,zone);
            paint.Step();
            var source = zone.GetCell(36,3);
            var shelf = source.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
            var old = paint.DecorationAt(36,2);
            Assert.True(old && paint.At(36,3));
            Assert.True(paint.GroundAt(36,2) is ForestFloorTile);
            source.IsVisible = false;
            paint.Dirty(36,3); paint.Step();
            Assert.False(paint.DecorationAt(36,2),"Undisclosed caster");
            source.IsVisible = true;
            paint.Dirty(36,3); paint.Step();
            Assert.AreSame(old,paint.DecorationAt(36,2),"Return");
            Assert.True(zone.RemoveEntity(shelf));
            paint.Dirty(36,3); paint.Step();
            Assert.False(paint.At(36,3));
            Assert.False(paint.DecorationAt(36,2),"Removed caster");
            Assert.True(paint.DecorationAt(35,2),"Adjacent surviving fan");
            paint.Renderer.MarkDirty("Compare at the cut"); paint.Step();
            Assert.False(paint.DecorationAt(36,2));
            Assert.True(paint.DecorationAt(35,2));
        }

        [Test]
        public void EarfoldTheEastTipOnlyCastsOnDisclosedMossWhileItIsStanding()
        {
            LoadFold();
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var map=(Tilemap)Read(env,"_flatGroundShadowTilemap");
            Tile Shade(int x,int y)=>map.GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y,0));
            var tip=zone.GetCell(74,9);
            var lip=tip.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
            var moss=zone.GetCell(75,10);
            var cast=Shade(75,10);
            Assert.True(paint.GroundAt(75,10) is ForestFloorTile,"The receiver is live moss");
            Assert.True(world.VillageShade(zone,75,10),"A projection reaches the southeast square");
            Assert.True(cast && cast.sprite,"The receiver was actually shaded");
            Assert.AreSame(paint.At(74,9).sprite.texture,cast.sprite.texture);
            Assert.True(Shade(37,12),"Under the step");
            Assert.True(Shade(26,14),"Under Orrel's bench");
            Assert.False(Shade(40,13),"Clear between stage and first row");
            moss.IsVisible=false;
            paint.Dirty(75,10); paint.Step();
            Assert.False(Shade(75,10),"Hidden receiver");
            moss.IsVisible=true;
            tip.IsVisible=false;
            paint.Dirty(75,10); paint.Dirty(74,9); paint.Step();
            Assert.False(Shade(75,10),"Hidden source");
            tip.IsVisible=true;
            paint.Dirty(74,9); paint.Step();
            Assert.AreSame(cast,Shade(75,10));
            Write(env,"_flatWallShadowEnabled",false);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(Shade(75,10));
            Assert.True(paint.At(74,9));
            Write(env,"_flatWallShadowEnabled",true);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(cast,Shade(75,10));
            Assert.True(zone.RemoveEntity(lip));
            paint.Dirty(74,9); paint.Step();
            Assert.False(Shade(75,10),"A removed tip cannot darken its southeast neighbour");
            Assert.True(Shade(74,10),"The next live stretch still casts");
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(Shade(75,10));
            Assert.True(Shade(74,10));
        }

        [Test]
        public void EarfoldAHiddenOrRemovedGillCastsNoLightAndCannotLendItsGlowToTheNextZone()
        {
            LoadFold();
            var grid=new GameObject("Gills and footlights");
            try
            {
                using var air=new RegionalAtmosphere(grid.transform);
                var west=zone.GetCell(19,13);
                var shelf=west.Objects.Single(e=>e.BlueprintName=="EarfoldShelf");
                var lamp=shelf.GetPart<LightSourcePart>();
                Assert.AreSame(shelf,lamp.ParentEntity);
                air.Present(zone,9010,1,true);
                var mask=(Texture2D)Read(air,"mask");
                Color Beam(int x, int y) => mask.GetPixel(x,Zone.Height-1-y);
                Assert.Greater(Beam(20,13).r,.3f,"The warm lip reaches the empty mat");
                Assert.Greater(Beam(20,13).g,.5f,"An amber tip");
                Assert.AreEqual(16,Mathf.RoundToInt(255*(Beam(20,13).g-Beam(19,13).g)),
                    "The light stays anchored across a horizontal seam");
                Assert.AreEqual(24,Mathf.RoundToInt(255*(Beam(20,14).b-Beam(20,13).b)),
                    "The light stays anchored across a vertical seam");
                Assert.Greater(Beam(35,11).r,.4f);
                Assert.Less(Beam(35,11).g,.5f,"The buds are cool");
                Assert.Zero(Beam(52,10).r,"An unlit aisle");
                Assert.Greater(Beam(60,20).r,.6f,"The crossbar should light the cook");
                Assert.Greater(Beam(61,20).r,.6f,"The dishes are beyond the other lamp's reach");
                var revision=mask.updateCount;
                air.Present(zone,9010,2,false);
                Assert.AreEqual(revision,mask.updateCount);
                west.IsVisible=false;
                air.Present(zone,9010,3,true);
                Assert.Zero(Beam(19,13).a);
                Assert.Zero(Beam(20,13).r);
                west.IsVisible=true;
                air.Present(zone,9010,4,true);
                Assert.Greater(Beam(20,13).r,.3f);
                lamp.Enabled=false;
                air.Present(zone,9010,5,true);
                Assert.Zero(Beam(20,13).r);
                lamp.Enabled=true;
                Assert.True(zone.RemoveEntity(shelf));
                air.Present(zone,9010,6,true);
                Assert.Zero(Beam(20,13).r);
                var awning=zone.GetCell(60,19).Objects.Single(e=>e.BlueprintName=="EarfoldFixture");
                Assert.True(zone.RemoveEntity(awning));
                air.Present(zone,9010,6.5f,true);
                Assert.Zero(Beam(61,20).r,"No orphaned glow over the dishes");
                var next=manager.GetZone("Overworld.7.4.0");
                Reveal(next);
                air.Present(next,9010,7,true);
                using var fresh=new RegionalAtmosphere(grid.transform);
                fresh.Present(next,9010,7,true);
                CollectionAssert.AreEqual(((Texture2D)Read(fresh,"mask")).GetPixels32(),mask.GetPixels32());
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void EarfoldWalkChecksTheCurrentOwnerAndRefusesAnyExtraBodyOrHandler()
        {
            LoadFold();
            int plain = 0;
            for (int y=0; y<Zone.Height; ++y)
            for (int x=0; x<Zone.Width; ++x)
            {
                var square = zone.GetCell(x, y);
                if (!FlatPixelGroveVillageCatalog.SoleGrass(square, out var owner)) continue;
                Assert.AreSame(FlatPixelGreyboxCatalog.VisibleOwner(zone, square), owner);
                plain++;
            }
            Assert.Greater(plain, 1000);
            var cell = zone.GetCell(40, 12);
            Assert.True(FlatPixelGroveVillageCatalog.SoleGrass(cell, out var grass));
            var ink = grass.GetPart<RenderPart>();
            ink.Visible = false;
            Assert.True(FlatPixelGroveVillageCatalog.SoleGrass(cell, out var hidden));
            Assert.Null(hidden);
            ink.Visible = true;
            var physics = grass.GetPart<PhysicsPart>();
            physics.Takeable = true;
            Assert.False(FlatPixelGroveVillageCatalog.SoleGrass(cell, out _));
            physics.Takeable = false;
            grass.AddPart(new DamageFlashPart());
            Assert.False(FlatPixelGroveVillageCatalog.SoleGrass(cell, out _));
            Assert.False(FlatPixelGroveVillageCatalog.SoleGrass(zone.GetCell(37,10), out _));
            Assert.False(FlatPixelGroveVillageCatalog.SoleGrass(zone.GetCell(8,19), out _));
        }

        [Test]
        public void EarfoldAtEveryTwilightStepMatchesAllNativePixelsAndKeepsTheSameTile()
        {
            using var atlas = new PeatWorksPalette();
            var ends = (Color32[])Read(atlas, "endpoints");
            var middle = (Color32[])Read(atlas, "mixed");
            Tile first = null;
            // Compare to the original full painter including the hidden RGB of
            // a leaf edge, which is lost in a comparison of displayed images.
            for (int step = 0; step <= PeatWorksRelief.DuskSteps; step++)
            {
                atlas.SetLight(step);
                bool endpoint = step == 0 || step == PeatWorksRelief.DuskSteps;
                var reference = endpoint ? ends : middle;
                int start = step == PeatWorksRelief.DuskSteps ? middle.Length : 0;
                atlas.SetFoldLight(step);
                var tile = atlas.Get(PeatWorksPalette.Meadow);
                if (step == 0) first = tile;
                Assert.AreSame(first, tile);
                var actual = tile.sprite.texture.GetPixelData<Color32>(0);
                Assert.AreEqual(middle.Length, actual.Length);
                for (int i = 0; i < actual.Length; i++)
                {
                    var a = reference[start + i];
                    var b = actual[i];
                    if (a.a != b.a || a.r != b.r || a.g != b.g || a.b != b.b)
                        Assert.Fail($"Hour {step}, pixel {i}, expected {a}, found {b}");
                }
            }
            atlas.SetLight(0);
            Assert.AreNotSame(first, atlas.Get(PeatWorksPalette.Meadow));
        }

        [Test]
        public void EarfoldLightOnlyFollowsTheCurrentVillageThroughDepartureAndReturn()
        {
            LoadFold();
            using var paint = new Paint(world, zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            int initial = PeatWorksRelief.LightStep(WorldClock.CurrentTick);
            int next = initial == 0 ? 1 : 0;
            paint.Step();
            Assert.False(env.RelightsFold(zone, initial));
            Assert.True(env.RelightsFold(zone, next));
            var floor = paint.GroundAt(40, 12);
            Assert.True(floor);
            var dirty = new HashSet<int>();
            env.SetFoldLight(zone, next, dirty);
            Assert.False(env.RelightsFold(zone, next));
            Assert.True(env.RelightsFold(zone, initial));
            Assert.AreSame(floor, paint.GroundAt(40, 12));
            var other = manager.GetZone("Overworld.6.3.0");
            manager.SetActiveZone(other);
            Reveal(other);
            paint.Renderer.SetZone(other);
            paint.Step();
            Assert.False(env.RelightsFold(other, next));
            Assert.False(env.RelightsFold(zone, next));
            manager.SetActiveZone(zone);
            paint.Renderer.SetZone(zone);
            paint.Step();
            Assert.True(env.RelightsFold(zone, next));
            Assert.AreSame(floor, paint.GroundAt(40, 12));
        }

        [Test]
        public void EarfoldReusesThePleatedLightWithoutInheritingTheLastGreatFan()
        {
            LoadFold();
            using var floor = new GroveImprint();
            var ancient = GrovelandsCompositionPlan.ForFloor(manager.GetZone("Overworld.3.9.0"),65);
            floor.Prepare(ancient,-1);
            var here = GrovelandsCompositionPlan.ForFloor(zone,65);
            floor.Prepare(here,-1,fold:true);
            Assert.AreEqual(3,floor.Clearing.z);
            Assert.AreEqual(3,floor.Clearing.w);
            Assert.True(floor.Roof && floor.Texture);
            Assert.AreEqual(0,floor.GreatFan.width);
            var contact = floor.Texture.GetPixels32();
            var branches = floor.Roof.GetRawTextureData();
            var light = floor.Canopy;
            floor.Prepare(ancient,-1);
            floor.Prepare(here,-1,fold:true);
            Assert.True(contact.SequenceEqual(floor.Texture.GetPixels32()));
            Assert.True(branches.SequenceEqual(floor.Roof.GetRawTextureData()));
            CollectionAssert.AreEqual(light,floor.Canopy);
        }
    }
}
