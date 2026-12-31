using System;
using System.Collections;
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
    public sealed class FlatPixelActorMotionTests
    {
        [TestCase("take")]
        [TestCase("hide")]
        [TestCase("leave")]
        public void SoddenBasketStaysBehindTheMovingFeet(string action)
        {
            using var f=new Fixture(map:"Overworld.17.2.0");
            var plan=new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(9,9,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(10,9,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,9,9));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            typeof(Zone).GetProperty("HasPeatRim").SetValue(f.Zone,true);
            foreach (var c in f.Zone.UpperCells) c.Explored=c.IsVisible=true;
            var deck=f.Zone.GetCell(10,9,WalkLevel.Upper);
            var basket=f.CreateActual("WovenBasket");
            Assert.True(f.Zone.AddEntity(basket,10,9,WalkLevel.Upper));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Renderer.MarkDirty(); f.Frame(); f.Tick(.45f);
            var env=(EnvironmentSpriteRenderer)typeof(ZoneRenderer).GetField("_envSpriteRenderer",I).GetValue(f.Renderer);
            var layer=(Tilemap)typeof(EnvironmentSpriteRenderer).GetField("upperObjects",I).GetValue(env);
            var pos=new Vector3Int(10,Zone.Height-1-9,0);
            var empty=layer.GetTile(pos);
            Assert.NotNull(empty);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Frame();
            Assert.AreSame(empty,layer.GetTile(pos),"First moving frame");
            Assert.Less(layer.GetComponent<TilemapRenderer>().sortingOrder,f.Body.sortingOrder);
            f.Tick(.4f); f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(empty,layer.GetTile(pos),"Resting on the mat");
            var peat=f.CreateActual("DriedPeatBrick");
            var container=basket.GetPart<ContainerPart>();
            Assert.True(container.AddItem(peat));
            f.Renderer.MarkCellDirty(deck,"fill"); f.Frame();
            Assert.NotNull(layer.GetTile(pos));
            Assert.AreNotSame(empty,layer.GetTile(pos),"Currently filled");
            Assert.True(container.RemoveItem(peat));
            f.Renderer.MarkCellDirty(deck,"empty"); f.Frame();
            Assert.AreSame(empty,layer.GetTile(pos));
            if (action=="take") Assert.True(f.Zone.RemoveEntity(basket));
            if (action=="hide") deck.IsVisible=false;
            if (action=="leave") Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-1,0));
            f.Renderer.MarkCellDirty(deck,"basket"); f.Frame();
            Assert.AreSame(action=="leave" ? empty : null,layer.GetTile(pos));
        }

        [TestCase(6)]
        [TestCase(18)]
        public void SoddenUnderfootJoin(int volume)
        {
            using var liquids=new ShippedLiquidScope();
            using var f=new Fixture(map:"Overworld.14.2.0");
            for(int x=8;x<=9;x++)
            {
                f.AddActual("Grass",x,8);
                var source=f.AddActual("BrinePool",x,8);
                source.GetPart<TileStateSourcePart>().Seed(f.Zone,x,8);
                source.GetPart<LiquidPoolPart>().Volume=volume;
            }
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,0,-1));
            f.Frame();f.Tick(.5f);
            f.Renderer.MarkDirty(); f.Frame();
            var held=f.Foreground(9,8);
            var joined=f.Background(8,8);
            var cell=f.Zone.GetCell(9,8);
            var pool=cell.Objects.Single(e=>e.BlueprintName=="BrinePool");
            pool.GetPart<LiquidPoolPart>().Volume=System.Math.Max(0,volume-12);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,ToolGesture.FillFlask,"brine");
            f.Renderer.MarkCellDirty(cell,"FillLiquid");
            f.Frame(); f.Tick(.04f); f.Frame();
            Assert.AreSame(held,f.Foreground(9,8),"Exposed target");
            var covered=f.Background(8,8);
            f.Tick(.24f);f.Frame();
            Assert.AreNotSame(joined,f.Background(8,8),"Seam changed at contact");
            Assert.AreSame(joined,covered,"Seam lost under visitor before dip");
        }

        [TestCase(true,6)]
        [TestCase(false,6)]
        [TestCase(true,18)]
        [TestCase(false,18)]
        public void SoddenUnderfootTest(bool underfoot,int volume)
        {
            using var liquids=new ShippedLiquidScope();
            using var f=new Fixture(map:"Overworld.14.2.0");
            f.AddActual("Grass",8,8);
            var basin=f.AddActual("BrinePool",8,8);
            var water=basin.GetPart<LiquidPoolPart>();
            var source=f.Zone.GetEntityCell(basin);
            basin.GetPart<TileStateSourcePart>().Seed(f.Zone,8,8);
            water.Volume=volume;
            var pack = new InventoryPart();
            f.Actor.AddPart(pack);
            var vessel=f.AddActual("LiquidFlask",10,10);
            Assert.True(f.Zone.RemoveEntity(vessel));
            Assert.True(pack.AddObject(vessel));
            if(underfoot)
            {
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,0,-1));
                f.Frame(); f.Tick(.5f);
            }
            f.Renderer.MarkDirty(); f.Frame();
            TileBase Surface()=>underfoot?f.Background(8,8):f.Foreground(8,8);
            var before=Surface();Assert.NotNull(before);
            var menu=new InventoryActionList();
            LiquidVesselService.AddActions(f.Actor,vessel,f.Zone,menu);
            var action=menu.Actions.Single(a=>a.Name=="FillLiquid");
            if(underfoot) StringAssert.Contains("underfoot",action.Display);
            Assert.True(LiquidVesselService.TryAct(f.Actor,vessel,f.Zone,action.Command));
            f.Renderer.MarkCellDirty(source,"draw");
            f.Frame(); f.Tick(.13f); f.Frame();
            var mid=Surface();
            object Field(string name) => typeof(AnimatedEntityRenderer).GetField(name,I).GetValue(f.Actors);
            var art=Field("_work");
            Assert.AreEqual(underfoot,art.GetType().GetField("dipAtBoot",I).GetValue(art));
            if (underfoot)
            {
                // Include the pixel pushed out along the neck in DipAt
                // and the two pixels of foam either side of the lip.
                var target=new Vector2((int)Field("_workX")-76,(int)Field("_workY")-44);
                var mouth=target+(target-Vector2.up*10).normalized;
                int px=Mathf.RoundToInt(mouth.x)*(int)Field("_workFacing");
                Assert.That(px,Is.InRange(-5,-3),"Aim over the glint inside the left edge");
                Assert.That(Mathf.RoundToInt(mouth.y),Is.InRange(2,4));
            }
            var env=(EnvironmentSpriteRenderer)typeof(ZoneRenderer).GetField("_envSpriteRenderer",I).GetValue(f.Renderer);
            Assert.True(env.ReflectsRain(f.Zone,8,8),"Drops still land in the visible water during the reach");
            f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(before,Surface(),"Repaint before the dip");
            Assert.AreEqual(System.Math.Max(0,volume-12),water.Volume);
            f.Tick(.15f); f.Frame();
            var end=Surface();
            Assert.AreEqual(water.Volume>0,env.ReflectsRain(f.Zone,8,8),"Rain follows the last water at contact");
            f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(end,Surface(),"Repaint after the dip");
            Assert.AreNotSame(before,end,"Surface should eventually show draw");
            Assert.AreSame(before,mid,$"{action.Display} before dip at 130ms. Same as final={mid==end}. Final={end}");
        }


        [TestCase(18,6,ToolGesture.FillFlask)]
        [TestCase(6,0,ToolGesture.FillFlask)]
        [TestCase(16,4,ToolGesture.FillClayFlask)]
        [TestCase(4,0,ToolGesture.FillTonicFlask)]
        public void SoddenDrawHoldsOnlyTheVisibleSurfaceUntilTheDip(int before,int after,ToolGesture gesture)
        {
            using var liquids=new ShippedLiquidScope();
            using var f=new Fixture(map:"Overworld.14.2.0");
            f.AddActual("Grass",8,8);
            var basin=f.AddActual("BrinePool",8,8);
            var water=basin.GetPart<LiquidPoolPart>();
            var source=f.Zone.GetEntityCell(basin);
            basin.GetPart<TileStateSourcePart>().Seed(f.Zone,8,8);
            water.Volume=before;
            f.Renderer.MarkDirty(); f.Frame();
            var shown=f.Foreground(8,8);
            Assert.NotNull(shown);
            StringAssert.StartsWith("Peat Works",shown.sprite.name);
            water.Volume=after;
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,source,gesture,"brine");
            f.Renderer.MarkCellDirty(source,"draw");
            f.Frame(); f.Tick(.13f); f.Frame();
            Assert.AreEqual(after,water.Volume);
            Assert.AreSame(shown,f.Foreground(8,8),"Surface emptied before the lip arrived");
            f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(shown,f.Foreground(8,8),"A repaint interrupted the dip");
            f.Tick(.15f); f.Frame();
            var drained=f.Foreground(8,8);
            Assert.NotNull(drained);
            Assert.AreNotSame(shown,drained,"Contact must show the committed stock");
            f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(drained,f.Foreground(8,8));
            Assert.AreEqual(after,water.Volume);
        }

        [TestCase(0,1)]
        [TestCase(1,0)]
        [TestCase(1,1)]
        public void SoddenWetReadoutTravelsWithTheVisibleStep(int dx,int dy)
        {
            using var f=new Fixture(map:"Overworld.14.2.0");
            f.ClearReadouts();
            var start=f.View.position;
            var span=f.CellBounds(8+dx,9+dy).center-f.CellBounds(8,9).center;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            f.Frame(); f.Tick(.02f);
            AsciiFxBus.EmitStatusText(f.Zone,f.Actor,"Briny","&C",true);
            f.ReadoutFrame();
            var delta=f.View.position-start-span;
            Assert.Greater(delta.sqrMagnitude,.02f);
            var label=f.GlyphPositions('B',"Briny").Single();
            var pos=new Vector3Int(label.x,Zone.Height-1-label.y,0);
            var at=f.FxTiles.GetTransformMatrix(pos);
            Assert.AreEqual(Mathf.RoundToInt(16*delta.x),at.m03*16,"Horizontal step");
            Assert.AreEqual(Mathf.RoundToInt(16*delta.y),at.m13*16,"Vertical step");
            f.Tick(.35f); f.ReadoutFrame();
            Assert.AreEqual(Matrix4x4.identity,f.FxTiles.GetTransformMatrix(pos));
        }

        [TestCase("release")]
        [TestCase("cover")]
        [TestCase("gone")]
        [TestCase("mixture")]
        [TestCase("hit")]
        public void SoddenDrawReleasesTheJoinWithItsVisibleOwner(string interruption)
        {
            using var liquids=new ShippedLiquidScope();
            using var f=new Fixture(map:"Overworld.14.2.0");
            for(int x=8;x<=9;x++)
            {
                f.AddActual("Grass",x,8);
                var source=f.AddActual("BrinePool",x,8);
                source.GetPart<TileStateSourcePart>().Seed(f.Zone,x,8);
                source.GetPart<LiquidPoolPart>().Volume=6;
            }
            f.Renderer.MarkDirty(); f.Frame();
            var held=f.Foreground(8,8);
            var joined=f.Foreground(9,8);
            var cell=f.Zone.GetCell(8,8);
            var pool=cell.Objects.Single(e=>e.BlueprintName=="BrinePool");
            pool.GetPart<LiquidPoolPart>().Volume=0;
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,ToolGesture.FillFlask,"brine");
            f.Renderer.MarkCellDirty(cell,"FillLiquid");
            f.Frame(); f.Tick(.04f); f.Frame();
            Assert.AreSame(held,f.Foreground(8,8));
            Assert.AreSame(joined,f.Foreground(9,8));
            switch(interruption)
            {
                case "release": f.Tick(.24f); break;
                case "gone": Assert.True(f.Zone.RemoveEntity(pool)); break;
                case "cover": cell.IsVisible=false; break;
                case "mixture": f.Zone.TileState.WriteCoating(8,8,"water",2); break;
                case "hit": EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false); break;
            }
            if (interruption is not ("release" or "hit")) f.Renderer.MarkCellDirty(cell,"changed");
            f.Frame();
            Assert.AreNotSame(held,f.Foreground(8,8),interruption);
            Assert.AreNotSame(joined,f.Foreground(9,8),interruption);
            var own=f.Foreground(8,8); var side=f.Foreground(9,8);
            f.Renderer.MarkDirty(); f.Frame();
            Assert.AreSame(own,f.Foreground(8,8));
            Assert.AreSame(side,f.Foreground(9,8));
            f.Tick(.4f);
            if (interruption=="cover")
            {
                cell.IsVisible=true;
                f.Renderer.MarkDirty(); f.Frame();
                Assert.AreNotSame(held,f.Foreground(8,8));
            }
        }

        [TestCase("hidden")]
        [TestCase("body")]
        [TestCase("number")]
        [TestCase("dry")]
        public void SoddenWetReadoutRespectsVisibilityAndCompetingClaims(string guard)
        {
            using var f=new Fixture(map:"Overworld.14.2.0");
            f.ClearReadouts();
            var edge=f.Zone.GetCell(7,8);
            if (guard=="hidden") edge.IsVisible=false;
            if (guard=="body") Assert.True(f.Zone.AddEntity(Actor("guard","MarlbackScrabbler"),7,8));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Frame(); f.Tick(.02f);
            AsciiFxBus.EmitStatusText(f.Zone,f.Actor,"Briny","&C",guard!="dry");
            if (guard=="number") AsciiFxBus.EmitFloatingNumber(f.Zone,f.Actor,2,"&R");
            f.ReadoutFrame();
            var label=f.GlyphPositions('B',"Briny").Single();
            var at=f.FxTiles.GetTransformMatrix(new Vector3Int(label.x,Zone.Height-1-label.y,0));
            Assert.AreEqual(Matrix4x4.identity,at);
            Assert.False(f.Readouts.HasReadoutAt(f.Zone,7,8));
            f.Zone.GetEntityCell(f.Actor).IsVisible=false; f.ReadoutFrame();
            Assert.Zero(f.Readouts.ActiveEventTextCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SoddenBranchReviewDeckHit(bool attacked)
            => DeckLoss("Overworld.18.2.0","HasCauseway",attacked ? "north" : "empty",attacked ? 10 : 7);

        [TestCase("Overworld.18.2.0","HasCauseway","hidden",7)]
        [TestCase("Overworld.18.2.0","HasCauseway","unseen",7)]
        [TestCase("Overworld.18.2.0","HasCauseway","both",-1)]
        [TestCase("Overworld.18.2.0","HasCauseway","below",7)]
        [TestCase("Overworld.18.2.0","HasCauseway","behind",10)]
        [TestCase("Overworld.18.2.0","HasCauseway","under",10)]
        [TestCase("Overworld.18.2.0","HasCauseway","dark",10)]
        [TestCase("Overworld.15.2.0","HasCopseWalk","north",10)]
        [TestCase("Overworld.17.2.0","HasPeatRim","north",10)]
        public void SoddenBranchReviewDeckProjection(string address,string flag,string occupants,int expectedRow)
            => DeckLoss(address,flag,occupants,expectedRow);

        private static void DeckLoss(string address,string flag,string occupants,int expectedRow)
        {
            using var f=new Fixture(map:address);
            var plan=new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(9,9,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(10,9,UpperSupport.Span));
            Assert.True(plan.TryAddSurface(10,8,UpperSupport.Span));
            Assert.True(plan.TryAddStair(8,9,9,9));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            typeof(Zone).GetProperty(flag).SetValue(f.Zone,true);
            foreach (var c in f.Zone.UpperCells) c.Explored=c.IsVisible=true;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Frame(); f.Tick(.45f);
            var attacker=Actor("opponent","MarlbackScrabbler");
            bool attacked=occupants is not ("empty" or "below");
            bool visible=occupants is not ("hidden" or "unseen");
            if (attacked) Assert.True(f.Zone.AddEntity(attacker,10,8,WalkLevel.Upper));
            if (occupants is "both" or "below")
                Assert.True(f.Zone.AddEntity(Actor("bystander","MarlbackScrabbler"),10,10));
            if (occupants=="under")
                Assert.True(f.Zone.AddEntity(Actor("wading","MarlbackScrabbler"),10,9));
            if (occupants=="dark") f.Zone.GetCell(10,9).IsVisible=false;
            if (occupants=="hidden") attacker.GetPart<RenderPart>().Visible=false;
            if (occupants=="unseen") f.Zone.GetCell(10,8,WalkLevel.Upper).IsVisible=false;
            if (occupants=="behind") f.Zone.GetCell(10,8).IsVisible=false;
            f.Renderer.MarkDirty();f.Frame(); f.Tick(.45f); f.ClearReadouts();
            Assert.True(AsciiFxBus.CanShowEventText(f.Zone,f.Actor));
            if(attacked) Assert.AreEqual(visible,AsciiFxBus.CanShowEventText(f.Zone,attacker));
            Assert.AreEqual(1,CombatSystem.ApplyDamageAndGetAmount(f.Actor,new Damage(1),attacked?attacker:null,f.Zone,"bog mire"));
            Assert.AreEqual(19,f.Actor.GetStatValue("Hitpoints"));
            f.Frame();
            f.ReadoutFrame();
            int count=expectedRow<0?0:1;
            Assert.AreEqual(count,f.Readouts.ActiveNumberCount,"Visible readout, attacker north="+attacked);
            Assert.AreEqual(count,f.GlyphPositions('1').Count,"Number drawn, attacker north="+attacked);
            if (count==0) return;
            Assert.AreEqual(new Vector2Int(10,expectedRow),f.GlyphPositions('1').Single());
            var position=new Vector3Int(10,Zone.Height-1-expectedRow,0);
            bool lifted=expectedRow==10 && occupants is not ("under" or "dark");
            Assert.AreEqual(lifted ? 1.5f : 0f,f.FxTiles.GetTransformMatrix(position).m13,"Pointer stays near the raised feet when clear");
            Assert.AreEqual(lifted,f.Readouts.HasReadoutAt(f.Zone,10,9));
            if (occupants!="north" || flag!="HasCauseway") return;
            AsciiFxBus.EmitFloatingNumber(f.Zone,f.Actor,4,"&R");
            AsciiFxBus.EmitEventText(f.Zone,f.Actor,"Guard","&R");
            f.ReadoutFrame();
            Assert.AreEqual(2,f.Readouts.ActiveNumberCount);
            var word=f.GlyphPositions('G',"Guard").Single();
            var label=new Vector3Int(word.x,Zone.Height-1-word.y,0);
            Assert.AreEqual(1.5f,f.FxTiles.GetTransformMatrix(label).m13);
            f.Readouts.Update(0,.72f);
            Assert.Zero(f.Readouts.ActiveNumberCount);
            Assert.AreEqual(word,f.GlyphPositions('G',"Guard").Single());
            Assert.AreEqual(1.5f,f.FxTiles.GetTransformMatrix(label).m13,"Status stays put after both numbers expire");
        }

        const float Plant = .120f, Settle = .072f;
        const float StrideSeconds = Plant + Settle;
        const float BoundSeconds = .160f;
        const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        [Test] public void AcceptedBodySuppressesOnlyItsStaticForegroundAndKeepsGround()
        {
            using(var f = new Fixture())
            {
                Assert.AreEqual(1, f.Actors.ActiveViewCount);
                Assert.IsNull(f.Foreground(8,9)); Assert.NotNull(f.Background(8,9));
                Assert.AreEqual(new Rect(0,0,16,24), f.Body.sprite.rect);
                Assert.AreEqual(new Vector2(8,0), f.Body.sprite.pivot);
                Assert.AreEqual(Color.white,f.Body.color); Assert.False(f.Shadow.enabled);
                Assert.That(f.Body.sharedMaterial.shader.name, Does.Not.Contain("Lit-Default"));
                Assert.That(Vector3.Distance(new Vector3(8.5f, (Zone.Height-10)*1.5f,-.009f),f.View.position),Is.LessThan(.0001f));
            }
        }
        private static SpriteRenderer WaitForBlink(Fixture f)
        {
            SpriteRenderer lids=null;
            for(int i=0;i<900 && !lids;i++)
            {
                f.Actors.AdvancePresentation(.005f);
                lids=f.Body.transform.Find("Eyelids")?.GetComponent<SpriteRenderer>();
            }
            Assert.IsTrue(lids && lids.enabled);
            return lids;
        }

        [Test] public void EyelidsCloseAndReopenWithinFiftyMilliseconds()
        {
            using var f=new Fixture();
            var lids=WaitForBlink(f);
            Sprite half=lids.sprite;
            f.Actors.AdvancePresentation(.02f);
            Assert.IsTrue(lids.enabled);
            Assert.AreNotSame(half,lids.sprite);
            f.Actors.AdvancePresentation(.019f);
            Assert.IsTrue(lids.enabled);
            Assert.AreSame(half,lids.sprite);
            f.Actors.AdvancePresentation(.011f);
            Assert.IsFalse(lids.enabled);
            for (int i=0;i<30;i++)
            {
                f.Actors.AdvancePresentation(.08f);
                Assert.IsFalse(lids.enabled,"The rest interval must not shrink with eyelid duration.");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EyelidsCloseOnAnIdleBodyAndYieldToMotionAndFog(bool walk)
        {
            using var f=new Fixture();
            var idle=f.Body.sprite;
            long writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
            var lids=WaitForBlink(f);
            var half=lids.sprite;
            f.Actors.AdvancePresentation(.013f);
            Assert.AreNotSame(half,lids.sprite);
            Assert.AreSame(idle,f.Body.sprite);
            Assert.Greater(lids.sortingOrder,f.Body.sortingOrder);
            Assert.AreEqual(f.Body.flipX,lids.flipX);
            Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
            if (walk) Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            else EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);
            Assert.IsFalse(lids.enabled);
            f.Tick(.3f);
            f.Tick(.02f);
            Assert.IsFalse(lids.enabled,"An interrupted blink must not resume on the next idle pose.");
            f.Zone.GetCell(walk?9:8,9).IsVisible=false;
            f.Tick(.05f);
            Assert.IsFalse(lids.gameObject.activeInHierarchy);
        }

        [Test] public void MissingMotionKeepsStaticTileAndDoesNotCreateBody()
        {
            using(var f = new Fixture(false))
            { Assert.Zero(f.Actors.ActiveViewCount); Assert.NotNull(f.Foreground(8,9)); Assert.NotNull(f.Background(8,9)); }
        }

        [TestCase("burning")]
        [TestCase("venom")]
        [TestCase("gas")]
        [TestCase("shock")]
        public void AfflictionMovesOnlyTheLivingBodyUntilTheEffectEnds(string which)
        {
            using var f = new Fixture();
            Effect effect = which switch
            {
                "burning" => new BurningEffect(2f),
                "venom" => new PoisonedEffect(),
                "gas" => new PoisonedByGasEffect { Duration = 5 },
                _ => new ElectrifiedEffect(2f),
            };
            Assert.True(f.Actor.ApplyEffect(effect));
            Vector3 anchor = f.View.position;
            int hp = f.Actor.GetStatValue("Hitpoints");
            int duration = effect.Duration;

            Call(f.Actors, "AdvanceBodyPresentation", 0f, which is "venom" or "gas" ? 6 : 1);
            Assert.AreNotEqual(Vector3.one, f.Body.transform.localScale);
            Assert.AreEqual(anchor, f.View.position);
            Assert.AreEqual((8, 9), f.Zone.GetEntityPosition(f.Actor));
            Assert.AreEqual(hp, f.Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(duration, effect.Duration);

            effect.Duration = 0;
            Call(f.Actors, "AdvanceBodyPresentation", 0f, 7);
            Assert.AreEqual(Vector3.one, f.Body.transform.localScale);
            Assert.AreEqual(Quaternion.identity, f.Body.transform.localRotation);
        }

        [Test] public void TileResidentKeepsOneBodyAndWalksFromTheDepartedCell()
        {
            using var f = new Fixture(sill: true);
            var resident = f.AddActual("Warden", 10, 9);
            f.Renderer.MarkCellDirty(10, 9, "resident");
            f.Frame();
            var env = (EnvironmentSpriteRenderer)typeof(ZoneRenderer).GetField("_envSpriteRenderer", I).GetValue(f.Renderer);
            var tiles = (Tilemap)typeof(EnvironmentSpriteRenderer).GetField("_overlayTilemap", I).GetValue(env);
            Assert.NotNull(f.Foreground(10,9));
            Assert.True(MovementSystem.TryMove(resident, f.Zone, 1, 0));
            f.Frame();
            var pos = new Vector3Int(11, Zone.Height - 10, 0);
            var tile = f.Foreground(11,9);
            Assert.NotNull(tile);
            Assert.AreEqual(tile.transform.m03 - 1, tiles.GetTransformMatrix(pos).m03, .001f);
            typeof(EnvironmentSpriteRenderer).GetField("_walkClock", I).SetValue(env, Plant / 2);
            Call(env, "AdvanceStaticAfflictions", 73);
            Assert.That(tiles.GetTransformMatrix(pos).m03 - tile.transform.m03, Is.InRange(-.70f, -.43f));
            typeof(EnvironmentSpriteRenderer).GetField("_walkClock", I).SetValue(env, StrideSeconds);
            Call(env, "AdvanceStaticAfflictions", 74);
            Assert.AreEqual(tile.transform, tiles.GetTransformMatrix(pos));
        }

        [Test] public void StaticActorAnimatesAfterBeingPaintedAndResetsWhenHiddenOrCured()
        {
            using var f = new Fixture(false);
            var pos = new Vector3Int(8, Zone.Height - 10, 0);
            var env = (EnvironmentSpriteRenderer)typeof(ZoneRenderer).GetField("_envSpriteRenderer", I).GetValue(f.Renderer);
            var tiles = (Tilemap)typeof(EnvironmentSpriteRenderer).GetField("_overlayTilemap", I).GetValue(env);
            var original = tiles.GetTransformMatrix(pos);
            Tile foreground = f.Foreground(8, 9);
            TileBase ground = f.Background(8, 9);
            Assert.True(f.Actor.ApplyEffect(new PoisonedEffect()));

            Call(env, "AdvanceStaticAfflictions", 6);
            Assert.AreNotEqual(original, tiles.GetTransformMatrix(pos));
            Assert.AreSame(foreground, f.Foreground(8, 9));
            Assert.AreSame(ground, f.Background(8, 9));

            var cell = f.Zone.GetCell(8, 9);
            cell.IsVisible = false;
            Call(env, "AdvanceStaticAfflictions", 7);
            Assert.AreEqual(original, tiles.GetTransformMatrix(pos));
            cell.IsVisible = true;
            Call(env, "AdvanceStaticAfflictions", 8);
            Assert.AreNotEqual(original, tiles.GetTransformMatrix(pos));

            f.Actor.GetEffect<PoisonedEffect>().Duration = 0;
            Call(env, "AdvanceStaticAfflictions", 9);
            Assert.AreEqual(original, tiles.GetTransformMatrix(pos));
        }

        [Test] public void SimultaneousAfflictionsKeepDistinctPosesAndIndefiniteEffectsRemainVisible()
        {
            using var f = new Fixture();
            Assert.True(f.Actor.ApplyEffect(new BurningEffect(2f)));
            Assert.True(f.Actor.ApplyEffect(new PoisonedEffect()));
            Assert.True(f.Actor.ApplyEffect(new ElectrifiedEffect(2f)));
            f.Actor.GetEffect<PoisonedEffect>().Duration = Effect.DURATION_INDEFINITE;

            Call(f.Actors, "AdvanceBodyPresentation", 0f, 6);
            Vector3 burning = f.Body.transform.localScale;
            Call(f.Actors, "AdvanceBodyPresentation", 0f, 22);
            Vector3 poison = f.Body.transform.localScale;
            Call(f.Actors, "AdvanceBodyPresentation", 0f, 35);
            Vector3 shock = f.Body.transform.localScale;

            Assert.That(burning.y, Is.GreaterThan(1f));
            Assert.That(poison.y, Is.LessThan(.7f));
            Assert.That(shock.y, Is.GreaterThan(burning.y));
            Assert.That(shock.x, Is.LessThan(burning.x));
        }
        [Test] public void IncrementalUnrelatedRenderRetainsUntouchedActorAndCachedBody()
        {
            using(var f = new Fixture())
            {
                var view=f.View;var sprite=f.Body.sprite;int children=f.Actors.transform.childCount;
                for(int i=0;i<6;i++){f.Renderer.MarkCellDirty(20,20,"counter");f.Frame();f.Tick(.02f);}
                Assert.AreSame(view,f.View); Assert.AreSame(sprite,f.Body.sprite);
                Assert.AreEqual(children,f.Actors.transform.childCount);Assert.AreEqual(1,f.Actors.ActiveViewCount);f.Quiet();
            }
        }
        [Test] public void NativeMoveUsesBothPosesAndPreservesImmediateSimulation()
        {
            using(var f = new Fixture())
            {
                Vector3 start=f.View.position; Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
                Assert.AreEqual((9,9),f.Zone.GetEntityPosition(f.Actor));f.Frame();
                Assert.AreEqual(start.x,f.View.position.x);f.Pose(0);
                f.Tick(Plant / 2); f.Pose(1);
                Assert.That(f.View.position.x-start.x, Is.InRange(.30f,.55f));
                f.Tick(Plant / 2);
                Assert.AreEqual(start.x+1,f.View.position.x);
                f.Tick(.020f);
                Assert.Greater(Quaternion.Angle(Quaternion.identity,f.Body.transform.localRotation),2f);
                f.Tick(Settle-.020f); f.Idle();
                Assert.AreEqual(Quaternion.identity,f.Body.transform.localRotation);
                Assert.AreEqual(start.x+1,f.View.position.x);Assert.False(f.Shadow.enabled);
                Assert.IsNull(f.Foreground(9,9));Assert.IsNull(f.Foreground(8,9));
            }
        }
        [Test] public void ChoppingKeepsTheActualBeamUntilTheCutAndDoesNotReviveIt()
        {
            using var f = new Fixture(sill:true);
            var beam=f.AddActual("FallenBeam",9,9);
            var cell=f.Zone.GetCell(9,9);
            f.Renderer.MarkCellDirty(9,9,"beam"); f.Frame();
            var before=f.Foreground(9,9);
            Assert.NotNull(before);
            Assert.True(f.Zone.RemoveEntity(beam));
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,ToolGesture.Chop);
            f.Renderer.MarkCellDirty(9,9,"harvested"); f.Tick(.15f); f.Frame();
            Assert.AreSame(before,f.Foreground(9,9));
            Assert.IsNull(f.Zone.GetEntityCell(beam));
            f.Tick(.23f); f.Frame();
            Assert.AreSame(before,f.Foreground(9,9));
            f.Tick(.13f); f.Frame();
            Assert.AreNotSame(before,f.Foreground(9,9));
            f.Tick(.4f); f.Frame();
            Assert.AreNotSame(before,f.Foreground(9,9));
            f.Idle();
        }

        [TestCase(ToolGesture.PlaceLantern,null)]
        [TestCase(ToolGesture.LoadTrap,"cold")]
        [TestCase(ToolGesture.ChargeRod,null)]
        [TestCase(ToolGesture.MarkTrail,"north")]
        [TestCase(ToolGesture.BottleInk,"iron-gall-ink")]
        [TestCase(ToolGesture.ReinkGrimoire,"iron-gall-ink")]
        [TestCase(ToolGesture.LightTorch,"FlintStriker")]
        [TestCase(ToolGesture.LightCandle,"Torch")]
        [TestCase(ToolGesture.CutWithDagger,"CuredLeatherOffcut")]
        [TestCase(ToolGesture.CutWithSword,"LeatherArmor")]
        [TestCase(ToolGesture.Screen,"QuarrySweepings")]
        [TestCase(ToolGesture.SetTray,null)]
        [TestCase(ToolGesture.DrinkGourd,"SunbladderShell")]
        [TestCase(ToolGesture.PourCup,"water")]
        [TestCase(ToolGesture.FillFlask,"brine")]
        [TestCase(ToolGesture.SetFishTrap,"CampFishTrap")]
        [TestCase(ToolGesture.SetFishTrap,"WovenFishTrap")]
        public void ClosingPackPresentsTheCommittedToolOnTheRestoredPlayer(ToolGesture gesture,string material)
        {
            using var f = new Fixture(sill:true);
            f.Renderer.Paused = true;
            f.Frame();
            var cell = f.Zone.GetEntityCell(f.Actor);
            bool placing = gesture is ToolGesture.SetTray or ToolGesture.SetFishTrap;
            if (placing)
            {
                var tray = f.AddActual(material ?? "CampSettlingTray",9,9);
                var installed = tray.GetPart<InstallablePart>();
                if (installed == null) tray.AddPart(installed = new InstallablePart());
                installed.State = InstallablePart.Installed;
                cell = f.Zone.GetEntityCell(tray);
            }
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,gesture,material);
            Assert.Zero(f.Actors.ActiveViewCount);
            f.Renderer.Paused = false;
            f.Frame(); f.Tick(.16f);
            var layer = f.Actors.transform.Find("Tool action");
            Assert.NotNull(layer);
            Assert.True(layer.GetComponent<SpriteRenderer>().enabled);
            Assert.AreEqual(1,f.Actors.ActiveViewCount);
            if (placing)
            {
                Assert.Greater(f.ForegroundTransform(9,9).m13,0);
                f.Renderer.MarkCellDirty(9,9,"relight"); f.Frame();
                Assert.Greater(f.ForegroundTransform(9,9).m13,0);
                f.Tick(.2f); f.Frame();
                Assert.AreEqual(Matrix4x4.identity,f.ForegroundTransform(9,9));
            }
            f.Tick(.75f); f.Frame();
            Assert.False(layer.GetComponent<SpriteRenderer>().enabled);
            f.Idle();
            f.Renderer.Paused = true; f.Frame();
            f.Renderer.Paused = false; f.Frame(); f.Tick(.1f);
            Assert.False(layer.GetComponent<SpriteRenderer>().enabled,"Reopening a menu cannot replay the action.");
        }

        [Test]
        public void DamageBeforePackClosesCancelsPendingWork()
        {
            using var f = new Fixture();
            f.Renderer.Paused = true; f.Frame();
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,f.Zone.GetEntityCell(f.Actor),ToolGesture.Screen,"QuarrySweepings");
            EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
            f.Renderer.Paused = false;
            f.Frame(); f.Tick(.3f);
            Assert.IsNull(f.Actors.transform.Find("Tool action"));
            f.Idle();
        }

        [TestCase("CampFishTrap")]
        [TestCase("WovenFishTrap")]
        public void InterruptedPlacementLeavesTheCreelOnItsBankAndTheCatchStaysUntilContact(string blueprint)
        {
            using var f = new Fixture(sill:true);
            var kit = f.AddActual(blueprint,9,9);
            var installed = kit.GetPart<InstallablePart>();
            if (installed == null) kit.AddPart(installed = new InstallablePart());
            installed.State = InstallablePart.Installed;
            var bank = f.Zone.GetEntityCell(kit);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,bank,ToolGesture.SetFishTrap,blueprint);
            f.Renderer.MarkCellDirty(9,9,"placed"); f.Frame(); f.Tick(.14f);
            var empty = f.Foreground(9,9);
            var floor = f.Background(9,9);
            Assert.NotNull(empty);
            Assert.Greater(f.ForegroundTransform(9,9).m13,0);
            EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
            f.Frame();
            Assert.AreEqual(Matrix4x4.identity,f.ForegroundTransform(9,9));
            Assert.AreSame(empty,f.Foreground(9,9));
            f.Tick(1f);

            var trap = kit.GetPart<FishTrapPart>();
            trap.Held = 1;
            f.Renderer.MarkCellDirty(9,9,"caught"); f.Frame();
            var full = f.Foreground(9,9);
            Assert.AreNotSame(empty,full);
            trap.Held = 0;
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,bank,ToolGesture.TakeTrapFish,blueprint);
            f.Renderer.MarkCellDirty(9,9,"taken"); f.Tick(.30f); f.Frame();
            Assert.AreSame(full,f.Foreground(9,9));
            f.Tick(.05f); f.Frame();
            Assert.AreSame(empty,f.Foreground(9,9));
            Assert.AreSame(floor,f.Background(9,9));
            Assert.AreSame(bank,f.Zone.GetEntityCell(kit));
        }

        [Test] public void TrayPlacementMovesOnlyTheSubmittedPanAndEmptiesAtContact()
        {
            using var f = new Fixture(sill:true);
            var tray = f.AddActual("CampSettlingTray",9,9);
            var installed = tray.GetPart<InstallablePart>();
            if (installed == null) tray.AddPart(installed = new InstallablePart());
            installed.State = InstallablePart.Installed;
            var cell = f.Zone.GetEntityCell(tray);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,ToolGesture.SetTray);
            f.Renderer.MarkCellDirty(9,9,"placed"); f.Frame();
            var pan = f.Foreground(9,9);
            var floor = f.Background(9,9);
            Assert.NotNull(pan);
            Assert.Greater(f.ForegroundTransform(9,9).m13,0,"First paint must already be in hand");
            f.Tick(.125f); f.Renderer.MarkCellDirty(9,9,"relight"); f.Frame();
            Assert.AreSame(pan,f.Foreground(9,9));
            Assert.Greater(f.ForegroundTransform(9,9).m13,0);
            f.Tick(.25f); f.Frame();
            Assert.AreEqual(Matrix4x4.identity,f.ForegroundTransform(9,9));
            Assert.AreSame(floor,f.Background(9,9));
            f.Tick(.5f); f.Frame();
            var part = tray.GetPart<SettlingTrayPart>();
            part.Held=1; part.Element="electric";
            f.Renderer.MarkCellDirty(9,9,"full"); f.Frame();
            var full = f.Foreground(9,9);
            Assert.AreNotSame(pan,full);
            part.Held=0; part.Element="";
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,cell,ToolGesture.GatherTray,"BrineCrust");
            f.Renderer.MarkCellDirty(9,9,"gathered"); f.Tick(.21f); f.Frame();
            Assert.AreSame(full,f.Foreground(9,9));
            f.Tick(.15f); f.Frame();
            Assert.AreSame(pan,f.Foreground(9,9));
            Assert.AreSame(cell,f.Zone.GetEntityCell(tray));
        }

        [TestCase("CampPumpIntake",ToolGesture.SetIntake)]
        [TestCase("CampBench",ToolGesture.SetBench)]
        [TestCase("CampStill",ToolGesture.SetStill)]
        [TestCase("CampTrough",ToolGesture.SetTrough)]
        public void FixtureIsTheInstalledTileThroughoutItsPlacement(string name, ToolGesture gesture)
        {
            using var f = new Fixture(sill:true);
            var kit = f.AddActual(name,9,9);
            var installed = kit.GetPart<InstallablePart>();
            if (installed == null) kit.AddPart(installed = new InstallablePart());
            installed.State = InstallablePart.Installed;
            var bank = f.Zone.GetEntityCell(kit);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,bank,gesture);
            f.Renderer.MarkCellDirty(9,9,"placed"); f.Frame();
            var brace = f.Foreground(9,9);
            Assert.NotNull(brace);
            StringAssert.StartsWith("Work fixture",brace.sprite.name);
            Assert.Greater(f.ForegroundTransform(9,9).m13,0);
            var ground = f.Background(9,9);
            f.Tick(.36f); f.Frame();
            Assert.AreEqual(Matrix4x4.identity,f.ForegroundTransform(9,9));
            Assert.AreSame(ground,f.Background(9,9));
            Assert.AreSame(brace,f.Foreground(9,9));
            Assert.AreSame(bank,f.Zone.GetEntityCell(kit));
        }

        [Test] public void BracedPumpReachesPastPlayerAndReleasesWhenFixtureIsHidden()
        {
            using var f = new Fixture(sill:true);
            var bank = f.Zone.GetCell(9,9);
            var pool = f.Zone.GetCell(10,9);
            var outlet = f.Zone.GetCell(9,10);
            foreach(var c in new[] { bank, pool, outlet }) c.IsVisible=c.Explored=true;
            EntityVisualHooks.EmitPump(f.Actor,f.Zone,pool,outlet,"bog-mire");
            Assert.IsNull(f.Actors.transform.Find("Tool action"));
            EntityVisualHooks.EmitPump(f.Actor,f.Zone,pool,outlet,"bog-mire",bank);
            f.Frame(); f.Tick(.22f);
            var layer = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            Assert.True(layer.enabled);
            bank.IsVisible=false;
            f.Tick(.03f);
            Assert.False(layer.enabled);
        }

        [TestCase(true,1,0)]
        [TestCase(false,0,-1)]
        public void PumpTracksBothTilesAndStopsWhenTheInletIsHidden(bool pack,int dx,int dy)
        {
            using var f = new Fixture(sill:true);
            var inlet=f.Zone.GetCell(7,9);
            var outlet=f.Zone.GetCell(8+dx,9+dy);
            inlet.IsVisible=inlet.Explored=outlet.IsVisible=outlet.Explored=true;
            if(pack){ f.Renderer.Paused=true; f.Frame(); }
            EntityVisualHooks.EmitPump(f.Actor,f.Zone,inlet,outlet,"water");
            f.Renderer.Paused=false; f.Frame(); f.Tick(.2f);
            var layer=f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            Assert.True(layer.enabled);
            Assert.Greater(layer.sprite.texture.GetPixels32().Count(p=>p.a!=0),50);
            if (pack)
            {
                f.Tick(.60f); Assert.True(layer.enabled);
                f.Tick(.04f);
            }
            else
            {
                inlet.IsVisible=false;
                f.Tick(.015f);
            }
            Assert.False(layer.enabled);
            Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Actor));
            f.Idle();
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void MountedPumpCompressesWithoutLiftingTheTraveler(int side)
        {
            using var f = new Fixture();
            var bank = f.Zone.GetCell(8+side,9);
            EntityVisualHooks.EmitPump(f.Actor,f.Zone,f.Zone.GetCell(8+2*side,9),
                f.Zone.GetCell(8+side,10),"bog-mire",bank);
            var art = typeof(AnimatedEntityRenderer).GetField("_work",I).GetValue(f.Actors);
            var hand = art.GetType().GetField("workWrist",I);
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            for (int n=1;n<=49;n++)
            {
                f.Tick(1f/60);
                Assert.AreEqual(0,f.Body.transform.localPosition.y,.001f,$"feet at frame {n}");
                Assert.AreEqual(side < 0,f.Body.flipX);
                if (n<10 || n>32) continue;
                var wrist = (Vector2)hand.GetValue(art);
                low = Mathf.Min(low,wrist.y);
                high = Mathf.Max(high,wrist.y);
            }
            Assert.Greater(high-low,4.5f,"The plunger must still travel through the hand stroke.");
        }

        [Test]
        public void EveryToolUsesTheTravelersSleevesOnBothSidesOfTheGrip()
        {
            using var f = new Fixture();
            var tools = new HashSet<string>();
            var site = f.Zone.GetCell(9,9);
            Sprite workSprite = null;
            foreach (ToolGesture gesture in Enum.GetValues(typeof(ToolGesture)))
            {
                // Only a commissioned intake provisioner can salt meat at
                // the rack. SetTray and GatherTray cover the traveller's tray.
                if (gesture == ToolGesture.SaltMeat)
                {
                    EntityVisualHooks.EmitTool(f.Actor,f.Zone,f.Zone.GetEntityCell(f.Actor),gesture,"PaleSalt");
                    f.Tick(1f/60);
                    f.Idle();
                    Assert.AreNotSame(workSprite,f.Body.sprite);
                    continue;
                }
                var materials = gesture switch
                {
                    ToolGesture.SetCampFixture => new[] { "CampHearth","CampAwning","CampBedroll","CampGuard",
                        "CampBox","BaseChest","TimberWallPanel","HingedTimberDoor" },
                    ToolGesture.FillGourd => new[] { "RaingourdCup","SunbladderShell","DrawgourdShell" },
                    ToolGesture.SetFishTrap or ToolGesture.TakeTrapFish => new[] { "CampFishTrap","WovenFishTrap" },
                    ToolGesture.DrinkGourd => new[] { "SunbladderShell" },
                    ToolGesture.LightTorch or ToolGesture.LightCandle => new[] { "Campfire" },
                    ToolGesture.BrewWardOil => new[] { "LampOil" },
                    ToolGesture.CookMeal => new[] { "CutlassPerch" },
                    ToolGesture.StrikeFlint => new[] { "oil" },
                    _ => new string[] { null }
                };
                foreach (var material in materials)
                {
                    if (gesture is ToolGesture.PumpMire or ToolGesture.HandPump)
                        EntityVisualHooks.EmitPump(f.Actor,f.Zone,f.Zone.GetCell(7,9),site,"water",
                            gesture == ToolGesture.PumpMire ? f.Zone.GetCell(8,10) : null);
                    else EntityVisualHooks.EmitTool(f.Actor,f.Zone,site,gesture,material);
                    var art = typeof(AnimatedEntityRenderer).GetField("_work",I).GetValue(f.Actors);
                    var type = art.GetType();
                    var near = type.GetField("leading",I);
                    var far = type.GetField("supporting",I);
                    var tool = type.GetField("tool",I).GetValue(art).ToString();
                    tools.Add(tool);
                    // An anvil uses the same hammer stroke and receipt.
                    if (gesture == ToolGesture.DressWithHammer) tools.Add("SmithAnvil");

                    for (int n=1;n<=49;n++)
                    {
                        f.Tick(1f/60);
                        var first = near.GetValue(art);
                        var second = far.GetValue(art);
                        string at = $"{tool} {gesture}, frame {n}";
                        Assert.True(first != null || second != null,at);
                        Check(first,at);
                        Check(second,at);
                        workSprite ??= f.Body.sprite;
                        Assert.AreSame(workSprite,f.Body.sprite,at);
                        Assert.AreEqual(Vector3.one,f.Body.transform.localScale,at);
                        if (gesture == ToolGesture.HandPump)
                            Assert.Less(Mathf.Abs(f.Body.transform.localPosition.y),.001f,at);
                    }
                    f.Tick(1f/60);
                    f.Idle();
                }
            }
            CollectionAssert.AreEquivalent(Enumerable.Range(0,ToolFieldGuide.Count)
                .Select(i => ToolFieldGuide.Chapter(i).Split('\t')[0]),tools);

            static void Check(object arm,string at)
            {
                if (arm == null) return;
                Vector2 Joint(string name) => (Vector2)arm.GetType().GetField(name,I).GetValue(arm);
                var root = Joint("Shoulder");
                var elbow = Joint("Elbow");
                var hand = Joint("Hand");
                Assert.AreEqual(5,Vector2.Distance(root,elbow),.01,at);
                Assert.AreEqual(5,Vector2.Distance(elbow,hand),.01,at);
                Assert.Less(Vector2.Distance(root,hand),9.2f,at);
            }
        }

        [TestCase(ToolGesture.BrewWardOil, 1,0)]
        [TestCase(ToolGesture.BrewWardOil,-1,0)]
        [TestCase(ToolGesture.BrewWardOil,0,-1)]
        [TestCase(ToolGesture.SettleMire,0,1)]
        [TestCase(ToolGesture.SettleMire,1,1)]
        [TestCase(ToolGesture.SettleMire,-1,-1)]
        [TestCase(ToolGesture.SettleMire,1,0)]
        [TestCase(ToolGesture.SettleMire,-1,0)]
        public void StillReachKeepsBentElbowAndFixedBonesThroughPourAndCollection(ToolGesture gesture,int dx,int dy)
        {
            using var f = new Fixture();
            var site = f.Zone.GetCell(8+dx,9+dy);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,site,gesture,gesture==ToolGesture.BrewWardOil ? "LampOil" : "water");
            var art = typeof(AnimatedEntityRenderer).GetField("_work",I).GetValue(f.Actors);
            Vector2 Point(string field) => (Vector2)art.GetType().GetField(field,I).GetValue(art);
            for(int frame=1;frame<=49;frame++)
            {
                f.Tick(1f/60f);
                var shoulder=Point("shoulder");
                var elbow=Point("stillElbow");
                var hand=Point("stillWrist");
                Assert.AreEqual(5f,Vector2.Distance(shoulder,elbow),.01f,$"upper arm frame {frame}");
                Assert.AreEqual(5f,Vector2.Distance(elbow,hand),.01f,$"forearm frame {frame}");
                Assert.Less(Vector2.Distance(shoulder,hand),9.2f,$"elbow straightened at frame {frame}");
                Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Actor));
            }
            f.Tick(1f/60f);
            Assert.AreEqual(Vector3.zero,f.Body.transform.localPosition);
        }

        [TestCase(ToolGesture.LightTorch,1,0,"SpreadCookingCoals")]
        [TestCase(ToolGesture.LightTorch,0,-1,"Campfire")]
        [TestCase(ToolGesture.LightCandle,-1,0,"Campfire")]
        [TestCase(ToolGesture.LightCandle,0,1,"FieldCampfire")]
        public void WickMeetsTheSelectedFireWithoutStraighteningTheArm(ToolGesture gesture,int dx,int dy,string source)
        {
            using var f = new Fixture();
            var site = f.Zone.GetCell(8+dx,9+dy);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,site,gesture,source);
            object Field(string name) => typeof(AnimatedEntityRenderer).GetField(name,I).GetValue(f.Actors);
            var art = Field("_work");
            Vector2 Point(string name) => (Vector2)art.GetType().GetField(name,I).GetValue(art);
            var target = new Vector2((int)Field("_workX"),(int)Field("_workY"));
            for (int frame=1; frame<=49; ++frame)
            {
                f.Tick(1f/60f);
                var shoulder=Point("shoulder");
                var elbow=Point("fireElbow");
                var hand=Point("fireWrist");
                Assert.AreEqual(5f,Vector2.Distance(shoulder,elbow),.01f,$"upper arm frame {frame}");
                Assert.AreEqual(5f,Vector2.Distance(elbow,hand),.01f,$"forearm frame {frame}");
                Assert.LessOrEqual(Vector2.Distance(shoulder,hand),8.41f,$"reach frame {frame}");
                // From first ignition until the wick catches at double speed.
                if (frame>=17 && frame<=20)
                    Assert.Less(Vector2.Distance(target,Point("fireContact")),.1f,$"missed flame frame {frame}");
            }
        }

        [TestCase("Torch")]
        [TestCase("WickrushCandle")]
        public void EquippedLightFollowsTheMovingBodyAndGoesOutWhenExtinguished(string blueprint)
        {
            using var f = new Fixture();
            var pack = new InventoryPart();
            f.Actor.AddPart(pack);
            var item = new Entity { BlueprintName=blueprint };
            var light = new LightSourcePart { Enabled=true };
            item.AddPart(light);
            item.AddPart(new FuelPart { FuelMass=20, BurnRate=.2f });
            item.AddPart(new ThermalPart { Temperature=500 });
            item.AddPart(new TorchLightPart());
            pack.EquippedItems["Hand"] = item;
            f.Tick(.1f);
            var layer = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            Assert.True(layer.enabled);
            Assert.False(f.Actors.transform.Find("Tool worksite").GetComponent<SpriteRenderer>().enabled,
                "The unpainted tool sheet must stay hidden at the world origin.");
            var offset = layer.transform.position - f.Body.transform.position;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Tick(.065f);
            Assert.True(layer.enabled);
            Assert.Less(Vector3.Distance(offset,layer.transform.position-f.Body.transform.position),.001f);
            light.Enabled = false;
            f.Tick(.02f);
            Assert.False(layer.enabled);
        }

        [TestCase(ToolGesture.SetCampFixture,1,0,"CampHearth")]
        [TestCase(ToolGesture.SetCampFixture,0,-1,"CampBedroll")]
        [TestCase(ToolGesture.SetCampFixture,1,1,"CampAwning")]
        [TestCase(ToolGesture.SetCampFixture,0,1,"CampBox")]
        [TestCase(ToolGesture.SetCampFixture,-1,0,"BaseChest")]
        [TestCase(ToolGesture.SetCampFixture,-1,-1,"CampGuard")]
        [TestCase(ToolGesture.SetCampFixture,1,0,"TimberWallPanel")]
        [TestCase(ToolGesture.SetCampFixture,-1,1,"HingedTimberDoor")]
        [TestCase(ToolGesture.CookMeal,1,0,"CutlassPerch")]
        [TestCase(ToolGesture.DirectHeat,0,1,"ice")]
        [TestCase(ToolGesture.PlaceLantern,0,0)]
        [TestCase(ToolGesture.CrackQuartz,1,-1)]
        [TestCase(ToolGesture.SleepOnRoll,0,0)]
        [TestCase(ToolGesture.StoreInBox,1,0,"KnotflaxCord")]
        [TestCase(ToolGesture.StoreInChest,0,1,"IronSpikeComponent")]
        [TestCase(ToolGesture.AssignGuard,-1,0)]
        [TestCase(ToolGesture.SwingDoor,1,0,"open")]
        [TestCase(ToolGesture.SwingDoor,-1,0,"close")]
        [TestCase(ToolGesture.SpikeDoor,0,-1)]
        [TestCase(ToolGesture.WedgeDoor,0,1)]
        [TestCase(ToolGesture.FitSled,1,0)]
        [TestCase(ToolGesture.SoundFloor,0,0)]
        [TestCase(ToolGesture.MarkTrail,0,0,"east")]
        [TestCase(ToolGesture.PushCloud,0,-1)]
        [TestCase(ToolGesture.FanCloud,0,1)]
        [TestCase(ToolGesture.ChargeRod,0,0)]
        [TestCase(ToolGesture.Discharge,2,0)]
        [TestCase(ToolGesture.Discharge,0,2)]
        [TestCase(ToolGesture.GroundCharge,-1,0)]
        [TestCase(ToolGesture.BraceWall,0,-1)]
        [TestCase(ToolGesture.PlantBoots,0,0)]
        [TestCase(ToolGesture.LayHush,-1,0)]
        [TestCase(ToolGesture.LoadTrap,0,0,"cold")]
        [TestCase(ToolGesture.LayTrap,1,1,"cold")]
        public void FieldToolsKeepBentElbowsAndPlantTheirFeetAgain(ToolGesture gesture,int dx,int dy,string material=null)
        {
            using var f = new Fixture();
            var site = f.Zone.GetCell(8+dx,9+dy);
            site.IsVisible = site.Explored = true;
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,site,gesture,material);
            var art = typeof(AnimatedEntityRenderer).GetField("_work",I).GetValue(f.Actors);
            Vector2 Point(string field) => (Vector2)art.GetType().GetField(field,I).GetValue(art);
            var layer = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            for(int frame=1;frame<=49;frame++)
            {
                f.Tick(1f/60f);
                Assert.True(layer.enabled);
                Assert.True((bool)art.GetType().GetField("armDrawn",I).GetValue(art));
                var shoulder=Point("shoulder");
                var elbow=Point("workElbow");
                var hand=Point("workWrist");
                Assert.AreEqual(5f,Vector2.Distance(shoulder,elbow),.01f,$"upper arm frame {frame}");
                Assert.AreEqual(5f,Vector2.Distance(elbow,hand),.01f,$"forearm frame {frame}");
                Assert.Less(Vector2.Distance(shoulder,hand),9.2f,$"reach frame {frame}");
                var span=hand-shoulder;
                Assert.Greater(span.x,1.9f,$"wrist folded behind shoulder at {frame}");
                Assert.Greater(Vector2.Dot(elbow-shoulder,new Vector2(span.y,-span.x)),0,$"elbow flipped at {frame}");
                Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Actor));
            }
            f.Tick(1f/60f);
            Assert.False(layer.enabled);
            Assert.AreEqual(Vector3.zero,f.Body.transform.localPosition);
            Assert.AreEqual(Vector3.one,f.Body.transform.localScale);
        }

        [TestCase(ToolGesture.BottleInk,0,0,"iron-gall-ink")]
        [TestCase(ToolGesture.ReinkGrimoire,0,0,"iron-gall-ink")]
        [TestCase(ToolGesture.StrikeFlint,1,0,"oil")]
        [TestCase(ToolGesture.StrikeFlint,-1,-1,"oil")]
        [TestCase(ToolGesture.LightTorch,-1,0,"Campfire")]
        [TestCase(ToolGesture.LightTorch,0,-1,"SpreadCookingCoals")]
        [TestCase(ToolGesture.LightCandle,0,1,"FieldCampfire")]
        [TestCase(ToolGesture.LightCandle,1,0,"Campfire")]
        [TestCase(ToolGesture.FillFlask,-1,0,"brine")]
        [TestCase(ToolGesture.CondenseSteam,-1,0,"LiquidFlask")]
        [TestCase(ToolGesture.CondenseSteam,0,1,"Waterskin")]
        [TestCase(ToolGesture.SetBench,-1,0)]
        [TestCase(ToolGesture.SetStill,1,0)]
        [TestCase(ToolGesture.SetTrough,0,-1)]
        [TestCase(ToolGesture.WindRod,1,0,"IronSpikeComponent")]
        [TestCase(ToolGesture.PatchRig,-1,0,"FireClay")]
        [TestCase(ToolGesture.BrewWardOil,1,0,"LampOil")]
        [TestCase(ToolGesture.SettleMire,-1,0,"water")]
        [TestCase(ToolGesture.SettleMire,0,-1,"oil")]
        [TestCase(ToolGesture.ProofGarment,0,1,"cold")]
        [TestCase(ToolGesture.ProofGarment,-1,0,"heat")]
        [TestCase(ToolGesture.DressWithHammer,1,0,"RecoveredIronBlank")]
        [TestCase(ToolGesture.DressWithMallet,-1,0,"RecoveredIronBlank")]
        [TestCase(ToolGesture.ShapeNozzle,0,-1,"IronSpikeComponent")]
        [TestCase(ToolGesture.SetIntake,-1,0)]
        [TestCase(ToolGesture.FillClayFlask,0,1,"bog-mire")]
        [TestCase(ToolGesture.FillTonicFlask,1,0,"water")]
        [TestCase(ToolGesture.PourCup,1,0,"water")]
        [TestCase(ToolGesture.PourCup,0,0,"water")]
        [TestCase(ToolGesture.CastNet,1,0)]
        [TestCase(ToolGesture.Chop,-1,0)]
        [TestCase(ToolGesture.Till,0,1)]
        [TestCase(ToolGesture.Scrape,1,-1)]
        [TestCase(ToolGesture.FillSkin,0,-1)]
        [TestCase(ToolGesture.CutWithDagger,0,0)]
        [TestCase(ToolGesture.CutWithSword,0,0)]
        [TestCase(ToolGesture.Screen,0,0)]
        [TestCase(ToolGesture.Winnow,-1,0)]
        [TestCase(ToolGesture.Winnow,0,-1)]
        [TestCase(ToolGesture.SetTray,0,1)]
        [TestCase(ToolGesture.SetTray,1,0)]
        [TestCase(ToolGesture.GatherTray,-1,1)]
        [TestCase(ToolGesture.SetFishTrap,1,0,"CampFishTrap")]
        [TestCase(ToolGesture.TakeTrapFish,-1,0,"CampFishTrap")]
        [TestCase(ToolGesture.SetFishTrap,0,1,"WovenFishTrap")]
        [TestCase(ToolGesture.TakeTrapFish,1,-1,"WovenFishTrap")]
        [TestCase(ToolGesture.FillGourd,0,1,"DrawgourdShell")]
        [TestCase(ToolGesture.FillGourd,-1,0,"RaingourdCup")]
        [TestCase(ToolGesture.DrinkGourd,0,0,"SunbladderShell")]
        public void ToolUseReusesOneBodyAndRestoresItAtRest(ToolGesture gesture,int dx,int dy,string material=null)
        {
            using var f = new Fixture();
            var body = f.Body;
            var position = f.View.position;
            var target = f.Zone.GetCell(8+dx,9+dy);
            target.IsVisible = target.Explored = true;
            bool wasFlipped = body.flipX;
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,target,gesture,material);
            f.Tick(.22f);
            var layer = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            Assert.True(layer.enabled);
            // Only the grip crosses a fixture. The sleeve is part of the
            // player sprite, so check the actual joint on both layers.
            var art = typeof(AnimatedEntityRenderer).GetField("_work",I).GetValue(f.Actors);
            var hand = (Vector2)art.GetType().GetField("workWrist",I).GetValue(art);
            var elbow = (Vector2)art.GetType().GetField("workElbow",I).GetValue(art);
            int Foot(string key) => (int)art.GetType().GetField(key,I).GetValue(art);
            Vector2 Local(Vector2 joint) => joint-new Vector2(Foot("actorX"),Foot("actorY"))+body.sprite.pivot;
            bool Opaque(Texture2D sheet,Vector2 point) =>
                sheet.GetPixel(Mathf.RoundToInt(point.x),Mathf.RoundToInt(point.y)).a > .99f;
            Assert.True(Opaque(layer.sprite.texture,hand),"Missing grip on the implement.");
            Assert.True(Opaque(body.sprite.texture,Local(hand)),"Sleeve missed the wrist.");
            Assert.True(Opaque(body.sprite.texture,Local(elbow)),"Missing bend in the sleeve.");
            Assert.AreEqual(Vector3.one,body.transform.localScale);
            if (dx != 0) Assert.AreEqual(dx < 0, body.flipX);
            Assert.AreSame(body, f.Body);
            Assert.AreEqual(1, f.Actors.ActiveViewCount);
            Assert.AreEqual(position, f.View.position);
            Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Actor));
            f.Tick(.58f);
            Assert.True(layer.enabled, "The tool should still be recovering at 0.80 seconds.");
            f.Tick(.04f);
            Assert.False(layer.enabled, "The tool should finish by 0.84 seconds at double speed.");
            Assert.AreEqual(wasFlipped, body.flipX);
            Assert.AreEqual(Vector3.one, body.transform.localScale);
            Assert.AreEqual(Vector3.zero, body.transform.localPosition);
            f.Idle();

            EntityVisualHooks.EmitTool(f.Actor,f.Zone,target,gesture,material);
            f.Tick(.2f);
            Assert.True(layer.enabled);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            Assert.False(layer.enabled, "A new move must not drag the previous action across the map.");
            f.Tick(StrideSeconds);
            f.Idle();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OilRemainsOnTheTargetUntilSparkOrInterruption(bool interrupt)
        {
            using var f = new Fixture(sill:true);
            var slick = f.Zone.GetCell(9,9);
            f.Zone.TileState.WriteResidue(9,9,"embers",3);
            EntityVisualHooks.EmitTool(f.Actor,f.Zone,slick,ToolGesture.StrikeFlint,"oil");
            f.Tick(.15f);
            f.Renderer.MarkDirty("repaint during spark");
            f.Frame();
            var oil = f.Hazard(9,9);
            Assert.NotNull(oil);
            Assert.AreNotSame(CP437TilesetGenerator.GetTile('"'),oil);
            Assert.IsTrue(f.Zone.TileState.HasResidue(9,9,"embers"), "Presentation must not defer the committed fire.");
            if (interrupt) Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-1,0));
            else f.Tick(.14f);
            f.Frame();
            Assert.AreSame(CP437TilesetGenerator.GetTile('"'),f.Hazard(9,9));
        }

        [Test] public void BlockedNativeMoveDoesNotStartAnimation()
        {
            using(var f = new Fixture())
            {
                var wall=new Entity{BlueprintName="Wall"};wall.AddPart(new PhysicsPart{Solid=true});f.Zone.AddEntity(wall,9,9);
                Assert.False(MovementSystem.TryMove(f.Actor,f.Zone,1,0));f.Tick(.03f);f.Idle();
                Assert.AreEqual((8,9),f.Zone.GetEntityPosition(f.Actor));
            }
        }
        [Test]
        public void CutStepsStayInsideTheirColumnOnEveryFace()
        {
            var z=new Zone("Overworld.7.3.0");
            var plan=new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(8,8,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(9,8,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(7,8,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,8,8));
            Assert.True(plan.TryAddStair(10,8,9,8));
            Assert.True(z.TryInstallUpperLevel(plan));
            var type=typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            using var art=(IDisposable)Activator.CreateInstance(type,I,null,new object[]{z},null);
            var tiles=(Dictionary<(int,int),Tile>)type.GetField("Floor",I).GetValue(art);
            var front=tiles[(8,9)].sprite;
            Assert.AreEqual(16,front.rect.width);
            Assert.AreEqual(front.rect.width,tiles[(8,8)].sprite.rect.width);
            Assert.AreEqual(16,tiles[(10,8)].sprite.rect.width);
            Assert.AreEqual(front.rect.width/2,front.pivot.x);
            Assert.AreEqual(12,front.pivot.y);
            Assert.AreSame(front.texture,tiles[(8,8)].sprite.texture);
            var cuts=(Dictionary<(int,int),(int stairX,Tile tile)>)type.GetField("Cuts",I).GetValue(art);
            Assert.AreEqual(1,cuts.Count);
            Assert.AreEqual(8,cuts[(7,8)].stairX);
            Assert.AreSame(front.texture,cuts[(7,8)].tile.sprite.texture);
            Assert.AreNotSame(tiles[(7,8)],cuts[(7,8)].tile);
        }

        [TestCase(0,-1)]
        [TestCase(1,0)]
        public void PoisonDuringDesertStepShowsHurtWithoutTeleporting(int dx,int dy)
        {
            using var f=new Fixture(map:"Overworld.19.14.0");
            var plan=new UpperLevelLayout();
            int x=8+dx,y=9+dy;
            Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,x,y));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            var landing=f.Zone.GetCell(x,y,WalkLevel.Upper);
            landing.IsVisible=landing.Explored=true;
            f.Renderer.MarkDirty();
            f.Frame();
            Vector3 start=f.View.position;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            // Starting a northward move changes draw order in Z. Compare
            // all three coordinates at impact, after that sort has run.
            Vector3 launch=f.View.position;
            Assert.AreEqual(start.x,launch.x,.001f);
            Assert.AreEqual(start.y,launch.y,.001f);
            var walking=f.Body.sprite;
            EntityVisualHooks.EmitHealthLoss(f.Actor,null,f.Zone,1,false,"poison");
            Assert.AreNotSame(walking,f.Body.sprite);
            Assert.AreEqual(launch,f.View.position);
            Assert.IsNull(EntityVisualHooks.PeriodicCause);
            f.Frame();
            f.Tick(.10f);
            Vector3 midway=f.View.position;
            f.Tick(.25f);
            Vector3 end=f.View.position;
            Assert.That(midway.y,Is.GreaterThan(start.y).And.LessThan(end.y));
            Assert.True(f.Shadow.enabled);
            Assert.AreSame(landing,f.Zone.GetEntityCell(f.Actor));
            // A direct blow uses the ordinary immediate contact at the
            // destination, even after the previous dose.
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-dx,-dy));
            EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
            Assert.AreEqual(start.y,f.View.position.y,.001f);
        }

        [TestCase(1,0)]
        [TestCase(0,-1)]
        [TestCase(-1,1)]
        public void SoddenCoatingShowsTheFlinchAndStillPlantsEachFoot(int dx,int dy)
        {
            using var f=new Fixture(map:"Overworld.18.2.0");
            var start=f.View.position;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            var launch=f.View.position;
            var walking=f.Body.sprite;
            EntityVisualHooks.EmitHealthLoss(f.Actor,null,f.Zone,1,false,"bog mire");
            Assert.AreNotSame(walking,f.Body.sprite);
            Assert.AreEqual(launch,f.View.position);
            Assert.IsNull(EntityVisualHooks.PeriodicCause);
            f.Frame();
            f.Tick(.064f);
            var middle=f.View.position;
            f.Tick(.25f);
            var end=f.View.position;
            var advance=new Vector2(dx,-dy);
            float Travel(Vector3 p)=>Vector2.Dot(advance,p-start);
            Assert.That(Travel(middle),Is.GreaterThan(0).And.LessThan(Travel(end)));
            Assert.AreSame(f.Zone.GetCell(8+dx,9+dy),f.Zone.GetEntityCell(f.Actor));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-dx,-dy));
            EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
            Assert.AreEqual(start.x,f.View.position.x,.001f);
            Assert.AreEqual(start.y,f.View.position.y,.001f);
        }

        [Test]
        public void SoddenUpperReadoutRequiresTheActualVisibleOwnerOnTheDeck()
        {
            using var f=new Fixture(map:"Overworld.18.2.0");
            var plan=new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(9,9,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(10,9,UpperSupport.Span));
            Assert.True(plan.TryAddStair(8,9,9,9));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            typeof(Zone).GetProperty(nameof(Zone.HasCauseway)).SetValue(f.Zone,true);
            var deck=f.Zone.GetCell(10,9,WalkLevel.Upper);
            var water=f.Zone.GetCell(10,9);
            deck.IsVisible=deck.Explored=true;
            f.Zone.GetCell(9,9,WalkLevel.Upper).IsVisible=f.Zone.GetCell(9,9,WalkLevel.Upper).Explored=true;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            Assert.AreSame(deck,f.Zone.GetEntityCell(f.Actor));
            Assert.True(AsciiFxBus.CanShowEventText(f.Zone,f.Actor));
            deck.IsVisible=false;
            Assert.True(water.IsVisible);
            Assert.False(AsciiFxBus.CanShowEventText(f.Zone,f.Actor));
            water.IsVisible=false;
            deck.IsVisible=true;
            Assert.True(AsciiFxBus.CanShowEventText(f.Zone,f.Actor));
            deck.Explored=false;
            Assert.False(AsciiFxBus.CanShowEventText(f.Zone,f.Actor));
        }

        [TestCase(0,-1)]
        [TestCase(1,0)]
        public void SoddenCoatingWithoutGroundContextKeepsTheClimbAndShowsTheActualLoss(int dx,int dy)
        {
            using var f=new Fixture(map:"Overworld.18.2.0");
            var plan=new UpperLevelLayout();
            int x=8+dx,y=9+dy;
            Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,x,y));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            typeof(Zone).GetProperty(nameof(Zone.HasCauseway)).SetValue(f.Zone,true);
            var deck=f.Zone.GetCell(x,y,WalkLevel.Upper);
            deck.Explored=deck.IsVisible=true;
            for(int row=3;row<=6;row++)
                f.Zone.GetCell(x,row).Explored=f.Zone.GetCell(x,row).IsVisible=true;
            f.Renderer.MarkDirty();
            f.Frame();
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            var start=f.Actors.CameraOffset(f.Zone,f.Actor);
            Assert.That(Vector3.Distance(start,Vector3.zero),Is.GreaterThan(.9f));
            var moving=f.View.position;
            // ResolveActorZone deliberately supplies no ground context here.
            Assert.IsNull(AsciiFxBus.LossDisplay(null,f.Actor,null));
            var other=new Zone("Overworld.17.2.0");
            Assert.AreSame(other,AsciiFxBus.LossDisplay(other,f.Actor,"bog mire"));
            Assert.AreEqual(1,CombatSystem.ApplyDamageAndGetAmount(f.Actor,new Damage(1),null,null,"bog mire"));
            Assert.AreEqual(19,f.Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(moving,f.View.position);
            f.Frame();
            f.ReadoutFrame();
            Assert.AreEqual(1,f.Readouts.ActiveNumberCount);
            Assert.AreEqual(new Vector2Int(x,y-2),f.GlyphPositions('1').Single());
            f.Tick(.12f);
            var midway=f.Actors.CameraOffset(f.Zone,f.Actor);
            Assert.That(midway.magnitude/start.magnitude,Is.InRange(.25f,.65f));
            f.Tick(.2f);
            Assert.AreEqual(Vector3.zero,f.Actors.CameraOffset(f.Zone,f.Actor));
            Assert.AreSame(deck,f.Zone.GetEntityCell(f.Actor));
            deck.IsVisible=false;
            f.ReadoutFrame();
            Assert.Zero(f.Readouts.ActiveNumberCount);
            Assert.IsNull(AsciiFxBus.LossDisplay(null,f.Actor,"bog mire"));
            Assert.True(f.Zone.GetCell(x,y).IsVisible);
        }

        [Test]
        public void NestedDirectHitSeesItsOwnCauseAndRestoresTheOriginalDose()
        {
            var original=EntityVisualHooks.DamageCallback;
            int calls=0;
            try
            {
                EntityVisualHooks.DamageCallback=(target,source,zone,amount,lethal)=>
                {
                    if (++calls==1)
                    {
                        Assert.AreEqual("poison",EntityVisualHooks.PeriodicCause);
                        EntityVisualHooks.EmitDamage(target,source,zone,amount,false);
                        Assert.AreEqual("poison",EntityVisualHooks.PeriodicCause);
                    }
                    else Assert.IsNull(EntityVisualHooks.PeriodicCause);
                };
                EntityVisualHooks.EmitHealthLoss(null,null,null,1,false,"poison");
                Assert.IsNull(EntityVisualHooks.PeriodicCause);
                Assert.AreEqual(2,calls);
            }
            finally { EntityVisualHooks.DamageCallback=original; }
        }

        [TestCase(1,0,18)][TestCase(-1,0,18)][TestCase(0,-1,20)]
        public void BootsStartOnTheTreadAndClimbFacesTheLanding(int dx,int dy,int inset)
        {
            using var f=new Fixture(map:"Overworld.7.3.0");
            var plan=new UpperLevelLayout();
            int x=8+dx,y=9+dy;
            Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,x,y));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            var deck=f.Zone.GetCell(x,y,WalkLevel.Upper);
            deck.IsVisible=deck.Explored=true;
            f.Renderer.MarkDirty();f.Frame();
            float origin=(Zone.Height-1-9)*1.5f;
            Assert.AreEqual(inset,(f.View.position.y-origin)*16,.01f);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            f.Frame();f.Tick(.06f);
            var first=f.View.position;
            var up=f.Body.sprite;
            if(dy!=0)
            {
                StringAssert.Contains("Ascent",up.name);
                Assert.AreEqual(26,(first.y-origin)*16,.01f);
            }
            f.Tick(.30f);
            Assert.AreEqual(26-24*dy,(f.View.position.y-origin)*16,.01f);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-dx,-dy));
            f.Frame();f.Tick(.18f);
            if(dy!=0)
            {
                StringAssert.Contains("Descent",f.Body.sprite.name);
                Assert.AreNotSame(up,f.Body.sprite);
            }
            Assert.AreEqual(first.y,f.View.position.y,.001f);
            Assert.AreEqual(first.x,f.View.position.x,.001f);
            f.Tick(.25f);
            Assert.AreEqual(inset,(f.View.position.y-origin)*16,.01f);
            Assert.True(f.Shadow.enabled);
        }

        [TestCase(1,0)][TestCase(0,-1)]
        public void RaisedWalkPlantsFeetInsideDeckAndTakesTimeOnSteps(int dx,int dy)
        {
            using var f=new Fixture();
            var plan=new UpperLevelLayout();
            int x=8+dx,y=9+dy;
            Assert.True(plan.TryAddSurface(x,y,UpperSupport.Solid));
            Assert.True(plan.TryAddSurface(x+dx,y+dy,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(8,9,x,y));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            foreach(var deck in new[]{f.Zone.GetCell(x,y,WalkLevel.Upper),f.Zone.GetCell(x+dx,y+dy,WalkLevel.Upper)})
                deck.IsVisible=deck.Explored=true;
            f.Renderer.MarkDirty();
            f.Frame();
            var start=f.View.position;
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            f.Frame();
            f.Tick(.10f);
            var partway=f.View.position;
            f.Tick(.18f);
            var top=f.View.position;
            Assert.That(partway.y,Is.GreaterThan(start.y).And.LessThan(top.y));
            Assert.That(top.y,Is.GreaterThan((Zone.Height-1-y)*1.5f+1.5f));
            Assert.True(f.Shadow.enabled);
            Assert.Less(f.Shadow.sortingOrder,f.Body.sortingOrder);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,dx,dy));
            f.Frame(); f.Tick(.25f);
            Assert.AreEqual(top.y-dy*1.5f,f.View.position.y,.001f);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-dx,-dy));
            f.Frame(); f.Tick(.25f);
            Assert.AreEqual(top,f.View.position);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-dx,-dy));
            f.Frame(); f.Tick(.25f);
            Assert.AreEqual(start,f.View.position);
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-1,0));
            f.Frame(); f.Tick(.25f);
            Assert.False(f.Shadow.enabled);
        }

        [Test]
        public void OnlyAVisibleNearBankPassesInFrontOfTheLowWalker()
        {
            using var f=new Fixture();
            var plan=new UpperLevelLayout();
            Assert.True(plan.TryAddSurface(8,10,UpperSupport.Solid));
            Assert.True(plan.TryAddStair(7,10,8,10));
            Assert.True(f.Zone.TryInstallUpperLevel(plan));
            var bank=f.Zone.GetCell(8,10);
            f.Renderer.MarkDirty();f.Frame();
            Assert.Less(f.Body.sortingOrder,AnimatedEntityRenderer.ShadowSortingOrder);
            bank.IsVisible=false;bank.Explored=false;
            f.Renderer.MarkDirty();f.Frame();
            Assert.AreEqual(AnimatedEntityRenderer.BodySortingOrder,f.Body.sortingOrder);
            bank.IsVisible=bank.Explored=true;
            f.Renderer.MarkDirty();f.Frame();
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Frame();f.Tick(.15f);
            Assert.AreEqual(AnimatedEntityRenderer.BodySortingOrder,f.Body.sortingOrder);
        }

        [Test] public void ConsecutiveMovesBeginAtDisplayedAnchorWithoutRewind()
        {
            using(var f = new Fixture())
            {
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));f.Tick(.04f);var current=f.View.position;
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
                Assert.AreEqual(current,f.View.position);f.Tick(.02f);
                Assert.That(f.View.position.x,Is.GreaterThanOrEqualTo(current.x));f.Tick(.30f);
                Assert.AreEqual(10.5f,f.View.position.x);f.Idle();
            }
        }
        [Test] public void RapidStrideCarriesSpeedAcrossCellsAndReversalStartsAtVisibleFeet()
        {
            using var f = new Fixture();
            var x = f.View.position.x;
            for (int i=0; i<3; i++)
            {
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                f.Frame();
                var before = f.View.position.x;
                f.Tick(.02f);
                float launch = f.View.position.x - before;
                Assert.That(launch, i == 0 ? Is.InRange(.01f,.08f) : Is.InRange(.12f,.30f));
                f.Tick(.08f);
                Assert.That(f.View.position.x, Is.InRange(x+i+.65f, x+i+1));
            }
            var turn = f.View.position;
            Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, -1, 0));
            f.Frame();
            Assert.AreEqual(turn, f.View.position);
            f.Tick(Plant / 3);
            Assert.Less(f.View.position.x, turn.x);
            f.Tick(StrideSeconds - Plant / 3);
            Assert.AreEqual(x+2, f.View.position.x);
            f.Idle();
        }

        [Test] public void DogBoundsAboveItsMovingFeetAndLandsOnTheCommittedTile()
        {
            using var f = new Fixture(sill:true);
            var dog = Actor("walking-dog", "PetDog");
            Assert.True(f.Zone.AddEntity(dog,10,9));
            f.Renderer.MarkCellDirty(10,9,"dog");
            f.Frame();
            var root = f.ActorRoot.transform.Find("Visual_PetDog");
            var body = root.Find("Body");
            var shadow = root.Find("Shadow").GetComponent<SpriteRenderer>();
            var start = root.position;
            Assert.True(MovementSystem.TryMove(dog,f.Zone,1,0));
            Assert.AreEqual((11,9),f.Zone.GetEntityPosition(dog));
            f.Frame();
            f.Tick(BoundSeconds / 2);
            Assert.That(root.position.x-start.x,Is.InRange(.40f,.63f));
            Assert.AreEqual(start.y,root.position.y);
            Assert.That(body.localPosition.y,Is.InRange(.28f,.32f));
            Assert.AreNotEqual(Vector3.one, shadow.transform.localScale);
            f.Tick(BoundSeconds / 2);
            Assert.AreEqual(start.x+1,root.position.x);
            Assert.AreEqual(Vector3.zero,body.localPosition);
            f.Tick(.020f);
            Assert.Less(body.localScale.y,.90f);
            f.Tick(Settle-.020f);
            Assert.AreEqual(Vector3.one,body.localScale);
            Assert.AreEqual(Vector3.one, shadow.transform.localScale);
            Assert.False(shadow.enabled);
            Assert.AreEqual(start.x+1,root.position.x);
        }

        [TestCase(true,1)][TestCase(false,3)]
        public void ForcedRelocationUsesIdleAndSnapsOnlyWhenNonAdjacent(bool adjacent,int distance)
        {
            using(var f = new Fixture())
            {
                var start=f.View.position;f.Zone.MoveEntity(f.Actor,8+distance,9);
                EntityVisualHooks.EmitMoved(f.Actor,f.Zone,8,9,8+distance,9,true);f.Idle();
                if(adjacent){Assert.AreEqual(start,f.View.position);f.Tick(.04f);Assert.That(f.View.position.x,Is.InRange(start.x,start.x+1));}
                f.Tick(.08f);f.Idle();Assert.AreEqual(8.5f+distance,f.View.position.x);
            }
        }
        [Test] public void AttackInterruptsWalkAtActualDestinationWithoutLunge()
        {
            using(var f = new Fixture())
            {
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));f.Tick(.02f);
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Pose(2);
                Assert.AreEqual(9.5f,f.View.position.x);Assert.AreEqual(Vector3.zero,f.Body.transform.localPosition);
                f.Tick(.119f);f.Pose(2);f.Tick(.002f);f.Idle();f.Tick(.04f);f.Idle();
                Assert.False(f.Shadow.enabled);Assert.AreEqual(Color.white,f.Body.color);
            }
        }
        [Test] public void SaintsLaceHoldsTheFanUntilContactEvenWhenNoHpIsLost()
        {
            using var f = new Fixture();
            var target = Actor("warded","MarlbackScrabbler");
            Assert.True(f.Zone.AddEntity(target,9,9));
            f.Frame();
            f.Tick(.01f);
            Assert.True(target.ApplyEffect(new SaintsLaceEffect(),target,f.Zone));
            f.Tick(1.25f);
            var fan = f.ActorRoot.transform.Find("Saint's Lace • fans").GetComponent<MeshFilter>().sharedMesh;
            int full = fan.vertexCount;
            Assert.Greater(full,0);
            EntityVisualHooks.EmitAttack(f.Actor,target,f.Zone);
            CombatSystem.ApplyDamage(target,3,f.Actor,f.Zone);
            Assert.AreEqual(20,target.GetStatValue("Hitpoints"));
            var at = f.Zone.GetEntityCell(target);
            Assert.True(f.Actors.WaitingForVisibleContact(target,at));
            f.Tick(.02f);
            Assert.AreEqual(full,fan.vertexCount);
            f.Tick(.95f);
            Assert.False(f.Actors.WaitingForVisibleContact(target,at));
            f.Tick(.8f);
            Assert.That(fan.vertexCount,Is.InRange(1,full-1));
            // The west fan faced the attacker and was lost.
            Assert.Greater(fan.vertices.Min(p=>p.x),8.3f);
        }

        [Test] public void SaintsLaceFollowsTheDisplayedFeetDuringAStride()
        {
            using var f = new Fixture();
            f.Tick(.01f);
            Assert.True(f.Actor.ApplyEffect(new SaintsLaceEffect(),f.Actor,f.Zone));
            f.Tick(1.5f);
            var fan = f.ActorRoot.transform.Find("Saint's Lace • fans").GetComponent<MeshFilter>().sharedMesh;
            // WeatherPixels keeps a fixed world-sized culling box.
            float Center() => (fan.vertices.Min(p=>p.x)+fan.vertices.Max(p=>p.x))*.5f;
            float start = Center();
            Assert.That(start,Is.EqualTo(8.5f).Within(.1f));
            Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
            f.Tick(.04f);
            Assert.That(Center(),Is.EqualTo(f.View.position.x).Within(.1f));
            f.Tick(.25f);
            Assert.That(Center(),Is.EqualTo(start+1).Within(.1f));
        }

        [Test] public void NativeAcceptedMissShowsAttackButBeforeMeleeAttackVetoDoesNot()
        {
            using(var f = new Fixture())
            {
                var target=Actor("defender","PetDog");target.Statistics["DV"]=new Stat{Name="DV",BaseValue=10000};f.Zone.AddEntity(target,9,9);
                f.Actor.AddPart(new MeleeWeaponPart{BaseDamage="1d2"});int hp=target.GetStat("Hitpoints").Value;
                Assert.True(CombatSystem.PerformMeleeAttack(f.Actor,target,f.Zone,new System.Random(7)));f.Pose(2);
                Assert.AreEqual(hp,target.GetStat("Hitpoints").Value);
                var punch = ToolFieldGuide.ResolveMeleeWeapon(null);
                f.Tick(punch.Duration - .001f);
                Assert.IsTrue(f.Actors.IsMeleeSwingActive, "A miss must finish the return to guard");
                f.Tick(.002f);
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                f.Idle();
                f.Actor.AddPart(new VetoAttack());Assert.False(CombatSystem.PerformMeleeAttack(f.Actor,target,f.Zone,new System.Random(7)));
                Assert.IsFalse(f.Actors.IsMeleeSwingActive);
                f.Idle();
            }
        }
        [Test] public void PositiveNativeDamageShowsHurtWhileZeroDamageDoesNot()
        {
            using(var f = new Fixture())
            {
                CombatSystem.ApplyDamage(f.Actor,0,null,f.Zone);f.Idle();
                CombatSystem.ApplyDamage(f.Actor,1,null,f.Zone);f.Pose(3);f.Tick(.099f);f.Pose(3);
                f.Tick(.002f);f.Idle();Assert.AreEqual(Vector3.zero,f.Body.transform.localPosition);Assert.AreEqual(Color.white,f.Body.color);
            }
        }
        [Test] public void SameFrameRetaliationPreservesAttackThenHurtWithBoundedCompletion()
        {
            using(var f = new Fixture())
            {
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);CombatSystem.ApplyDamage(f.Actor,1,null,f.Zone);
                for(int i=0;i<100;i++)EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
                f.Pose(2);f.Tick(.059f);f.Pose(2);f.Tick(.002f);f.Pose(3);
                f.Tick(.141f);f.Idle();f.Tick(1);f.Idle();Assert.False(f.Shadow.enabled);
            }
        }
        [Test] public void DuplicateAttackDoesNotRestartPoseAndCastingHasNoBorrowedAttackArt()
        {
            using(var f = new Fixture())
            {
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Tick(.1f);
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Tick(.025f);f.Idle();f.Tick(.04f);
                EntityVisualHooks.EmitCast(f.Actor,f.Zone,"unillustrated",8,9,9,9,.16f);f.Idle();f.Tick(.06f);f.Idle();
            }
        }
        [TestCase("hidden")][TestCase("unexplored")][TestCase("render-hidden")][TestCase("foreign-render")]
        [TestCase("identity")][TestCase("removed")][TestCase("replaced")]
        [TestCase("replaced-cell")][TestCase("foreign-cell")][TestCase("foreign-physics")][TestCase("inventory")]
        public void QuietTrackedValidationDropsInvalidBodyAndRestoresVisibleFallback(string fault)
        {
            using(var f = new Fixture())
            {
                f.Quiet();var cell=f.Zone.GetCell(8,9);
                if(fault=="hidden")cell.IsVisible=false;if(fault=="unexplored")cell.Explored=false;
                if(fault=="replaced-cell")f.Zone.Cells[8,9]=new Cell(8,9){ParentZone=f.Zone};
                if(fault=="foreign-cell")cell.ParentZone=new Zone("wrong-cell-owner");
                if(fault=="foreign-physics")f.Actor.GetPart<PhysicsPart>().ParentEntity=new Entity();
                if(fault=="inventory")f.Actor.GetPart<PhysicsPart>().InInventory=new Entity();
                if(fault=="render-hidden")f.Actor.GetPart<RenderPart>().Visible=false;
                if(fault=="foreign-render")f.Actor.GetPart<RenderPart>().ParentEntity=new Entity();
                if(fault=="identity"){f.Actor.Tags.Remove("Player");f.Actor.BlueprintName="UnknownActor";}
                if(fault=="removed")f.Zone.RemoveEntity(f.Actor);
                if(fault=="replaced"){var other=Actor("replacement","Villager");other.GetPart<RenderPart>().RenderLayer=99;f.Zone.AddEntity(other,8,9);}
                // No input/global refresh. Presenter reconciliation itself must schedule bounded fallback.
                f.ClearDirty();f.Tick(.01f);Assert.Zero(f.Actors.ActiveViewCount);Assert.False(f.FullDirty);f.Frame();
                if(fault=="identity"||fault=="replaced")Assert.NotNull(f.Foreground(8,9));
                if(fault=="hidden"||fault=="unexplored"||fault=="removed")Assert.IsNull(f.Foreground(8,9));
            }
        }
        [Test] public void HiddenHooksDoNotReplayAfterReveal()
        {
            using(var f = new Fixture())
            {
                f.Zone.GetCell(8,9).IsVisible=false;
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);
                f.Tick(.01f);Assert.Zero(f.Actors.ActiveViewCount);
                f.Zone.GetCell(8,9).IsVisible=true;f.Renderer.MarkCellDirty(8,9,"reveal");f.Frame();f.Idle();f.Tick(.07f);f.Idle();
            }
        }
        [TestCase("fog")][TestCase("replacement")][TestCase("elapsed")]
        public void NativeDeathCapturesRemovedOwnerButStopsAtVisibilityReplacementOrDeadline(string stop)
        {
            using(var f = new Fixture())
            {
                CombatSystem.ApplyDamage(f.Actor,100,null,f.Zone);Assert.IsNull(f.Zone.GetEntityCell(f.Actor));
                Assert.AreEqual(1,f.Actors.ActiveViewCount);f.Pose(3);f.Tick(.04f);Assert.AreEqual(1,f.Actors.ActiveViewCount);
                if(stop=="fog")f.Zone.GetCell(8,9).IsVisible=false;
                if(stop=="replacement"){var living=Actor("new","Villager");f.Zone.AddEntity(living,8,9);}
                f.Tick(stop=="elapsed"?.3f:.01f);Assert.Zero(f.Actors.ActiveViewCount);
            }
        }
        [Test] public void PauseAndModeTransitionsTwiceClearMotionAndResumeIdle()
        {
            using(var f = new Fixture())
            {
                for(int i=0;i<2;i++)
                {
                    EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Renderer.Paused=true;Assert.Zero(f.Actors.ActiveViewCount);
                    EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);f.Renderer.Paused=false;f.Frame();f.Idle();Assert.False(f.Shadow.enabled);
                    f.Renderer.FlatPixelModeEnabled=false;Assert.Zero(f.Actors.ActiveViewCount);
                    f.Renderer.FlatPixelModeEnabled=true;f.Frame();f.Idle();Assert.False(f.Shadow.enabled);
                }
            }
        }
        [Test] public void ForeignZoneHooksLeaveCurrentPoseAndPositionUnchanged()
        {
            using(var f = new Fixture())
            {
                var foreign=new Zone("foreign");var p=f.View.position;
                EntityVisualHooks.EmitMoved(f.Actor,foreign,8,9,12,15);EntityVisualHooks.EmitAttack(f.Actor,null,foreign);
                EntityVisualHooks.EmitDamage(f.Actor,null,foreign,1,false);EntityVisualHooks.EmitDeath(f.Actor,null,foreign,12,15);
                f.Tick(.1f);f.Idle();Assert.AreEqual(p,f.View.position);
            }
        }
        [Test] public void DestroyingOnlyComponentDestroysItsViewsAndPreservesOtherSubscribers()
        {
            using(var f = new Fixture())
            {
                int calls=0;EntityAttackVisualHandler listener=(_,__,___)=>calls++;EntityVisualHooks.AttackCallback+=listener;
                Object.DestroyImmediate(f.Actors);Assert.Zero(f.ActorRoot.transform.childCount);
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);Assert.AreEqual(1,calls);
                Assert.True(f.Motion!=null,"Borrowed texture survives component disposal.");EntityVisualHooks.AttackCallback-=listener;
            }
        }
        [TestCase("walk")][TestCase("attack")]
        public void CastInterruptsPriorMotionAndPendingReactionWithoutBorrowingMelee(string prior)
        {
            using(var f=new Fixture())
            {
                if(prior=="walk"){Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));f.Tick(.02f);}
                else {EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);}
                var cell=f.Zone.GetEntityCell(f.Actor);
                EntityVisualHooks.EmitCast(f.Actor,f.Zone,"unillustrated",cell.X,cell.Y,cell.X-1,cell.Y,.16f);
                f.Idle();Assert.AreEqual(cell.X+.5f,f.View.position.x);Assert.True(f.Body.flipX);
                f.Tick(.07f);f.Idle();Assert.False(f.Shadow.enabled);
            }
        }
        [Test] public void NativeHorizontalFacingMirrorsAndVerticalMovementKeepsThatOrientation()
        {
            using(var f=new Fixture())
            {
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,-1,0));Assert.True(f.Body.flipX);f.Tick(.1f);
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,0,1));Assert.True(f.Body.flipX);f.Tick(.1f);
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));Assert.False(f.Body.flipX);f.Tick(.1f);
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,0,-1));Assert.False(f.Body.flipX);
            }
        }
        [Test] public void QuietCrowdLeavesRestingTransformsUntouchedAcrossObservationAndAdvance()
        {
            using var f = new Fixture(sill: true);
            var pack = new[] { "PetDog", "MarlbackScrabbler", "MarlbackGleaner" };
            var bodies = new List<Transform> { f.View, f.Body.transform, f.Shadow.transform };
            for (int i = 0; i < pack.Length; i++)
            {
                var actor = Actor("pack-" + i, pack[i]);
                Assert.True(f.Zone.AddEntity(actor, 10 + i, 9));
                Assert.True(f.Actors.ObserveFlatCell(f.Zone, actor, 10 + i, 9));
                var root = f.ActorRoot.transform.Find("Visual_" + pack[i]);
                bodies.Add(root);
                bodies.Add(root.Find("Body"));
                bodies.Add(root.Find("Shadow"));
            }
            f.Actors.AdvancePresentation(.01f);
            foreach (var t in bodies) t.hasChanged = false;
            Assert.True(f.Actors.ObserveFlatCell(f.Zone, f.Actor, 8, 9));
            f.Actors.CompleteFlatCellPass();
            for (int i = 0; i < 8; i++) f.Actors.AdvancePresentation(.01f);
            Assert.AreEqual(4, f.Actors.ActiveViewCount);
            foreach (var t in bodies) Assert.False(t.hasChanged, t.parent.name + "/" + t.name);
            ContactShadow(f);
        }

        [Test] public void QuietCrowdRechecksOwnershipAndRestoresPoseWithinTheSameFrame()
        {
            using var f = new Fixture();
            var dog = Actor("pack-dog", "PetDog");
            Assert.True(f.Zone.AddEntity(dog, 10, 9));
            Assert.True(f.Actors.ObserveFlatCell(f.Zone, dog, 10, 9));
            f.Actors.ReconcileFlatViews();
            dog.BlueprintName = "MarlbackGleaner";
            f.Actors.ReconcileFlatViews();
            Assert.AreEqual(1, f.Actors.ActiveViewCount);
            Assert.True(f.Actors.ObserveFlatCell(f.Zone, dog, 10, 9));
            f.Zone.GetCell(10, 9).IsVisible = false;
            f.Body.color = Color.red;
            f.Body.transform.localPosition = Vector3.right;
            f.Body.sprite = null;
            f.Actors.AdvancePresentation(0);
            Assert.AreEqual(1, f.Actors.ActiveViewCount);
            Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
            Assert.AreEqual(Color.white, f.Body.color);
            f.Idle();
        }

        [Test] public void QuietFramesAllocateNoManagedObjectsAndDoNotDiscoverUnpaintedActors()
        {
            using(var f=new Fixture())
            {
                var other=Actor("quiet-other","PetDog");f.Zone.AddEntity(other,12,9);f.ClearDirty();
                for(int i=0;i<10;i++)f.Actors.AdvancePresentation(.01f);
                long before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<100;i++)f.Actors.AdvancePresentation(.01f);
                long after=GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(before,after,"Steady tracked-view updates must not allocate.");
                Assert.AreEqual(1,f.Actors.ActiveViewCount,"A quiet update must not scan the zone to discover actors.");
                f.Renderer.MarkCellDirty(12,9,"first observed");f.Frame();Assert.AreEqual(2,f.Actors.ActiveViewCount);
            }
        }
        [Test] public void ComponentDisableAndEnableRestoresStaticThenReacquiresIdleWithoutMovement()
        {
            using(var f=new Fixture())
            {
                EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Actors.enabled=false;Assert.Zero(f.Actors.ActiveViewCount);
                f.Frame();Assert.NotNull(f.Foreground(8,9));
                f.Actors.enabled=true;f.Frame();Assert.AreEqual(1,f.Actors.ActiveViewCount);f.Idle();Assert.IsNull(f.Foreground(8,9));
            }
        }
        [Test] public void ZoneTransitionsTwiceDropOldBodiesAndPendingReactions()
        {
            using(var f=new Fixture())
            {
                var foreign=new Zone("ordinary-foreign");
                for(int i=0;i<2;i++)
                {
                    EntityVisualHooks.EmitAttack(f.Actor,null,f.Zone);f.Renderer.SetZone(foreign);Assert.Zero(f.Actors.ActiveViewCount);
                    EntityVisualHooks.EmitDamage(f.Actor,null,f.Zone,1,false);f.Renderer.SetZone(f.Zone);f.Frame();f.Idle();
                    Assert.AreEqual(1,f.Actors.ActiveViewCount);Assert.False(f.Shadow.enabled);
                }
            }
        }

        [TestCase(1, 0, 0f)]
        [TestCase(1, 0, .02f)]
        [TestCase(1, 1, .02f)]
        [TestCase(0, -1, .02f)]
        public void LethalReadoutDoesNotPaintOverOrBeyondADepartingNativeBody(int dx, int dy, float elapsed)
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, dx, dy));
                if (elapsed > 0) f.Tick(elapsed);
                Assert.AreEqual((8 + dx, 9 + dy), f.Zone.GetEntityPosition(f.Actor));
                Assert.True(OverlapsReadoutCell(f, 8, 9), "The real native body must still overlap the departing cell.");
                var victim = DamageReadoutOwner(f, 1);
                int version = f.Zone.EntityVersion;

                f.ReadoutFrame();

                Assert.Zero(f.Readouts.ActiveNumberCount,
                    "All higher same-column lanes cross the disclosed moving body; omit the whole lethal receipt.");
                Assert.Zero(f.GlyphPositions('1').Count);
                Assert.AreEqual(20, f.Actor.GetStatValue("Hitpoints"));
                Assert.Zero(victim.GetStatValue("Hitpoints"));
                Assert.Null(f.Zone.GetEntityCell(victim));
                Assert.AreEqual(version, f.Zone.EntityVersion, "Presentation cannot move an actor or change world ownership.");
                Assert.False(f.Fx.HasBlockingFx);
            }
        }

        [TestCase(StrideSeconds - .001f)]
        [TestCase(StrideSeconds)]
        public void ANewLethalReadoutRemainsVisibleWhenTheNativeBodyNoLongerOverlaps(float elapsed)
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                f.Tick(elapsed);
                Assert.False(OverlapsReadoutCell(f, 8, 9),
                    "Pixel-snapped bounds touching the cell edge must not count as overlap, even just before Walk ends.");
                DamageReadoutOwner(f, 1);
                f.ReadoutFrame();
                CollectionAssert.AreEqual(new[] { new Vector2Int(8, 9) }, f.GlyphPositions('1'));
                Assert.AreEqual(1, f.Readouts.ActiveNumberCount);
            }
        }

        [TestCase("current-cell-hidden")]
        [TestCase("render-hidden")]
        [TestCase("foreign-render")]
        [TestCase("foreign-physics")]
        [TestCase("removed")]
        [TestCase("component-disabled")]
        [TestCase("presentation-hidden")]
        [TestCase("other-zone")]
        public void UnavailableNativeBodiesCannotSuppressAnOtherwiseTruthfulReadout(string fault)
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                Assert.True(OverlapsReadoutCell(f, 8, 9));
                if (fault == "current-cell-hidden") f.Zone.GetCell(9, 9).IsVisible = false;
                if (fault == "render-hidden") f.Actor.GetPart<RenderPart>().Visible = false;
                if (fault == "foreign-render") f.Actor.GetPart<RenderPart>().ParentEntity = new Entity();
                if (fault == "foreign-physics") f.Actor.GetPart<PhysicsPart>().ParentEntity = new Entity();
                if (fault == "removed") f.Zone.RemoveEntity(f.Actor);
                if (fault == "component-disabled") f.Actors.enabled = false;
                if (fault == "presentation-hidden") f.Actors.SetPresentationVisible(false);
                if (fault == "other-zone") f.Actors.SetZone(new Zone("foreign-tween-readout"));
                DamageReadoutOwner(f, 1);

                // Deliberately no actor reconciliation: the provider must reject
                // stale visible views itself, not depend on an earlier cleanup.
                f.ReadoutFrame();

                CollectionAssert.AreEqual(new[] { new Vector2Int(8, 9) }, f.GlyphPositions('1'));
                Assert.AreEqual(1, f.Readouts.ActiveNumberCount);
            }
        }

        [Test] public void MissingNativeMotionKeepsTheLogicalCellReadoutBehavior()
        {
            using (var f = new Fixture(false))
            {
                f.ClearReadouts();
                Assert.Zero(f.Actors.ActiveViewCount);
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                DamageReadoutOwner(f, 1);
                f.ReadoutFrame();
                CollectionAssert.AreEqual(new[] { new Vector2Int(8, 9) }, f.GlyphPositions('1'));
            }
        }

        [Test] public void ForeignMovementHookCannotCreateAVisualReadoutObstruction()
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                f.Tick(StrideSeconds);
                EntityVisualHooks.EmitMoved(f.Actor, new Zone("foreign-motion"), 9, 9, 8, 9);
                Assert.False(OverlapsReadoutCell(f, 8, 9));
                DamageReadoutOwner(f, 1);
                f.ReadoutFrame();
                CollectionAssert.AreEqual(new[] { new Vector2Int(8, 9) }, f.GlyphPositions('1'));
            }
        }

        [Test] public void DifferentMovingActorWithEqualIdStillObstructsTheReadout()
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                var victim = DamageReadoutOwner(f, 1, f.Actor.ID);
                Assert.AreNotSame(f.Actor, victim);
                Assert.AreEqual(f.Actor.ID, victim.ID);
                f.ReadoutFrame();
                Assert.Zero(f.Readouts.ActiveNumberCount);
                Assert.Zero(f.GlyphPositions('1').Count);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MovingRecipientsOwnBodyIsExcludedOnlyFromTheAttributionCorridor(bool compact)
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                f.Readouts.CompactReadouts=compact;
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 0, 1));
                Assert.True(OverlapsReadoutCell(f, 8, 9));
                AsciiFxBus.EmitEventText(f.Zone, f.Actor, "Guard", "&C");
                f.ReadoutFrame();

                // A compact label submits one centred tile. The full font
                // submits five separate letters starting two cells to the left.
                CollectionAssert.AreEqual(new[] { compact ? new Vector2Int(8,8) : new Vector2Int(6,7) }, f.GlyphPositions('G',"Guard"),
                    "The row must not paint over its own body, but the next lane may cross that exact recipient in its corridor.");
                Assert.AreEqual(1, f.Readouts.ActiveEventTextCount);
                Assert.AreEqual(20, f.Actor.GetStatValue("Hitpoints"));
            }
        }

        [Test] public void RetiredTweenObstructedReceiptDoesNotReplayAfterTheActorLeaves()
        {
            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                DamageReadoutOwner(f, 1);
                f.ReadoutFrame();
                Assert.Zero(f.Readouts.ActiveNumberCount);
                f.Tick(StrideSeconds);
                f.ReadoutFrame();
                Assert.Zero(f.GlyphPositions('1').Count, "Completing movement must not resurrect a retired outcome.");

                DamageReadoutOwner(f, 1, "new-readout-owner");
                f.ReadoutFrame();
                CollectionAssert.AreEqual(new[] { new Vector2Int(8, 9) }, f.GlyphPositions('1'),
                    "A genuinely new receipt remains allowed once the visual obstruction has left.");
            }
        }

        [TestCase("queried-cell-hidden")]
        [TestCase("foreign-zone-argument")]
        [TestCase("body-disabled")]
        [TestCase("not-top")]
        public void MovingBodyQueryRejectsUndisclosedOrSuppressedPresentation(string fault)
        {
            using (var f = new Fixture())
            {
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                f.Tick(.05f);
                Assert.True(f.Actors.HasDisclosedMovingBodyAt(f.Zone, 8, 9, null),
                    "The same real partial-overlap setup must obstruct before its authority is revoked.");
                var requestedZone = f.Zone;
                if (fault == "queried-cell-hidden") f.Zone.GetCell(8, 9).IsVisible = false;
                if (fault == "foreign-zone-argument") requestedZone = new Zone(f.Zone.ZoneID);
                if (fault == "body-disabled") f.Body.enabled = false;
                if (fault == "not-top")
                {
                    var replacement = Actor("top-replacement", "Villager");
                    replacement.GetPart<RenderPart>().RenderLayer = 99;
                    Assert.True(f.Zone.AddEntity(replacement, 9, 9));
                }
                Assert.False(f.Actors.HasDisclosedMovingBodyAt(requestedZone, 8, 9, null));
            }
        }

        [Test] public void WarmMovingBodyReadoutQueriesAllocateNothingWhenTheRuntimeCounterWorks()
        {
            long calibrationBefore = GC.GetAllocatedBytesForCurrentThread();
            var calibration = new byte[4096];
            long calibrationAfter = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(calibration);
            if (calibrationAfter <= calibrationBefore)
                Assert.Ignore("This runtime allocation counter does not observe a known allocation; zero cannot prove the query allocates nothing.");

            using (var f = new Fixture())
            {
                f.ClearReadouts();
                Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0));
                f.Tick(.05f);
                Assert.True(f.Actors.HasDisclosedMovingBodyAt(f.Zone, 8, 9, null));
                var recipient = Actor("visible-warm-recipient", "MarlbackScrabbler");
                Assert.True(f.Zone.AddEntity(recipient, 12, 10));
                CombatSystem.ApplyDamage(recipient, 1, null, f.Zone);
                f.ReadoutFrame();
                CollectionAssert.AreEqual(new[] { new Vector2Int(12, 9) }, f.GlyphPositions('1'));
                var readouts = f.Readouts;
                int version = f.Zone.EntityVersion;
                for (int i = 0; i < 20; i++) readouts.Update(0, 0);
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 100; i++) readouts.Update(0, 0);
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.Zero(allocated, "Measure the warmed actual renderer/query, not reflection or test collections.");
                CollectionAssert.AreEqual(new[] { new Vector2Int(12, 9) }, f.GlyphPositions('1'));
                Assert.AreEqual(version, f.Zone.EntityVersion);
                Assert.AreEqual(19, recipient.GetStatValue("Hitpoints"));
            }
        }

        // Contact-shadow RED uses the actual SpriteRenderer already owned by
        // the accepted native view. The ordinary Glade fixture remains unchanged.
        static bool Renders(SpriteRenderer sprite) => sprite != null && sprite.enabled
            && sprite.gameObject.activeInHierarchy && sprite.sprite != null && sprite.color.a > 0;
        static bool ContactShadowOption(AnimatedEntityRenderer renderer, bool? enabled = null)
        {
            var option = typeof(AnimatedEntityRenderer).GetProperty("FlatContactShadowEnabled", I);
            Assert.NotNull(option, "The reversible native contact-shadow option is absent.");
            Assert.True(option.CanRead && option.CanWrite); Assert.AreEqual(typeof(bool), option.PropertyType);
            if (enabled.HasValue) option.SetValue(renderer, enabled.Value);
            return (bool)option.GetValue(renderer);
        }
        static void ContactShadow(Fixture f)
        {
            Assert.True(Renders(f.Shadow), "A disclosed Sill player's existing view must submit its contact shadow.");
            Assert.AreSame(Resources.Load<Sprite>("Sprites/Actors/actor_shadow"), f.Shadow.sprite);
            Assert.AreEqual(new Vector2(10, 4), f.Shadow.sprite.rect.size);
            Assert.AreEqual(new Vector2(5, 2), f.Shadow.sprite.pivot);
            Assert.AreEqual(16, f.Shadow.sprite.pixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, f.Shadow.sprite.texture.filterMode);
            Assert.AreEqual(new Color(0, 0, 0, .18f), f.Shadow.color);
            Assert.AreEqual(new Vector3(1f / 16, 2f / 16, 0), f.Shadow.transform.localPosition);
            Assert.AreEqual(Vector3.one, f.Shadow.transform.localScale);
            Assert.AreSame(f.Body.sharedMaterial, f.Shadow.sharedMaterial);
            Assert.That(f.Shadow.sharedMaterial.shader.name, Does.Not.Contain("Lit-Default"));
            Assert.Less(f.Shadow.sortingOrder, f.Body.sortingOrder);
        }
        static void Inside(Bounds actual, Bounds cell)
        {
            Assert.GreaterOrEqual(actual.min.x, cell.min.x - .0001f);
            Assert.GreaterOrEqual(actual.min.y, cell.min.y - .0001f);
            Assert.LessOrEqual(actual.max.x, cell.max.x + .0001f);
            Assert.LessOrEqual(actual.max.y, cell.max.y + .0001f);
        }

        [TestCase("Grass")] [TestCase("StoneFloor")]
        public void ContactShadow_ActualSillSubmissionFitsDryFootprintWithoutChangingBody(string ground)
        {
            using (var f = new Fixture(sill: true, ground: ground))
            {
                ContactShadow(f); Assert.True(ContactShadowOption(f.Actors)); Inside(f.Shadow.bounds, f.CellBounds(8, 9));
                var view = f.View; var body = f.Body.sprite; var substrate = f.Background(8, 9);
                int count = f.ActorRoot.transform.childCount, version = f.Zone.EntityVersion;
                int hp = f.Actor.GetStatValue("Hitpoints"); string state = f.Zone.TileState.ToSaveString();
                for (int i = 0; i < 8; i++) { f.Tick(.02f); ContactShadow(f); }
                Assert.AreSame(view, f.View); Assert.AreSame(body, f.Body.sprite);
                Assert.AreSame(substrate, f.Background(8, 9)); Assert.IsNull(f.Foreground(8, 9));
                Assert.AreEqual(Color.white, f.Body.color); Assert.AreEqual(count, f.ActorRoot.transform.childCount);
                Assert.AreEqual(1, f.Actors.ActiveViewCount); Assert.AreEqual(version, f.Zone.EntityVersion);
                Assert.AreEqual(hp, f.Actor.GetStatValue("Hitpoints")); Assert.AreEqual(state, f.Zone.TileState.ToSaveString());
                Assert.AreEqual((8, 9), f.Zone.GetEntityPosition(f.Actor));
            }
        }

        [Test] public void ContactShadow_OptionDisablesAndRestoresSameViewAcrossReactions()
        {
            using (var f = new Fixture(sill: true))
            {
                Assert.True(ContactShadowOption(f.Actors)); ContactShadow(f);
                var view = f.View; var body = f.Body.sprite;
                Assert.False(ContactShadowOption(f.Actors, false)); f.Tick(0); Assert.False(Renders(f.Shadow));
                Assert.AreSame(view, f.View); Assert.AreSame(body, f.Body.sprite); Assert.True(Renders(f.Body));
                Assert.True(ContactShadowOption(f.Actors, true)); f.Tick(0); ContactShadow(f);
                EntityVisualHooks.EmitAttack(f.Actor, null, f.Zone); ContactShadow(f); f.Pose(2);
                f.Tick(.13f); ContactShadow(f); f.Idle();
                CombatSystem.ApplyDamage(f.Actor, 1, null, f.Zone); f.Tick(.01f); ContactShadow(f); f.Pose(3);
                f.Tick(.11f); ContactShadow(f); f.Idle(); Assert.AreSame(view, f.View);
            }
        }

        [TestCase("memory")] [TestCase("unexplored")] [TestCase("render-hidden")]
        [TestCase("removed")] [TestCase("death")] [TestCase("presentation-hidden")]
        public void ContactShadow_QuietRevocationNeverLeavesAVisibleOrphan(string fault)
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var shadow = f.Shadow; var cell = f.Zone.GetCell(8, 9);
                f.ClearDirty();
                if (fault == "memory") cell.IsVisible = false;
                if (fault == "unexplored") cell.Explored = false;
                if (fault == "render-hidden") f.Actor.GetPart<RenderPart>().Visible = false;
                if (fault == "removed") Assert.True(f.Zone.RemoveEntity(f.Actor));
                if (fault == "death") CombatSystem.ApplyDamage(f.Actor, 100, null, f.Zone);
                if (fault == "presentation-hidden") f.Actors.SetPresentationVisible(false);
                f.Tick(.01f); Assert.False(Renders(shadow), "No full repaint is needed to retire a shadow.");
            }
        }

        [TestCase("water-pool")] [TestCase("oil")] [TestCase("heat")]
        public void ContactShadow_RealWetOrHazardStateSuppressesOnlyShadeAndDryRecoveryRestoresIt(string state)
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var view = f.View; var body = f.Body.sprite; Entity pool = null;
                if (state == "water-pool") pool = f.AddActual("WaterPuddle", 8, 9);
                if (state == "oil") f.Zone.TileState.WriteCoating(8, 9, "oil", 5);
                if (state == "heat") f.Zone.TileState.AddHeat(8, 9, 20);
                f.Frame(); f.Tick(0); Assert.False(Renders(f.Shadow));
                Assert.True(Renders(f.Body)); Assert.AreSame(view, f.View); Assert.AreSame(body, f.Body.sprite);
                Assert.AreEqual(1, f.Actors.ActiveViewCount); Assert.AreEqual((8, 9), f.Zone.GetEntityPosition(f.Actor));
                if (pool != null)
                {
                    Assert.True(f.Zone.TileState.HasCoating(8, 9, "water"));
                    Assert.AreEqual(120, pool.GetPart<LiquidPoolPart>().Volume);
                    Assert.True(f.Zone.RemoveEntity(pool));
                }
                else Assert.NotNull(f.Hazard(8, 9), "The shade refusal must not remove the independent hazard mark.");
                f.Zone.TileState.Clear(8, 9); f.Frame(); f.Tick(0); ContactShadow(f);
                Assert.AreSame(view, f.View); Assert.AreSame(body, f.Body.sprite);
            }
        }

        [TestCase("hidden")] [TestCase("water")]
        public void ContactShadow_MovingFootprintCannotSpillOntoUndisclosedOrUnsafeDeparture(string fault)
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); Assert.True(MovementSystem.TryMove(f.Actor, f.Zone, 1, 0)); f.Frame();
                f.Tick(.02f); ContactShadow(f);
                Assert.AreEqual((9, 9), f.Zone.GetEntityPosition(f.Actor));
                Assert.True(f.Zone.GetCell(9, 9).IsVisible);
                Assert.Less(f.Shadow.bounds.min.x, f.CellBounds(9, 9).min.x,
                    "The real interpolated mask must overlap the departing cell, not merely its logical destination.");
                Entity pool = null;
                if (fault == "hidden") f.Zone.GetCell(8, 9).IsVisible = false;
                else pool = f.AddActual("WaterPuddle", 8, 9);
                f.Tick(0); Assert.False(Renders(f.Shadow)); Assert.True(Renders(f.Body));
                f.Tick(StrideSeconds - .02f); f.Idle(); ContactShadow(f); Inside(f.Shadow.bounds, f.CellBounds(9, 9));
                Assert.AreEqual((9, 9), f.Zone.GetEntityPosition(f.Actor));
                if (pool != null) Assert.AreEqual(120, pool.GetPart<LiquidPoolPart>().Volume);
            }
        }

        [Test] public void ContactShadow_DisclosedWallReceiverRefusesShadeButHiddenWallCannotRevealItself()
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var body = f.Body.sprite;
                var wall = f.AddActual("StoneWall", 8, 9);
                Assert.AreSame(f.Actor, f.Zone.GetCell(8, 9).GetTopVisibleObject());
                f.Frame(); f.Tick(0); Assert.False(Renders(f.Shadow));
                Assert.True(Renders(f.Body)); Assert.AreSame(body, f.Body.sprite);
                wall.GetPart<RenderPart>().Visible = false;
                f.Tick(0); ContactShadow(f);
                wall.GetPart<RenderPart>().Visible = true;
                f.Tick(0); Assert.False(Renders(f.Shadow));
                Assert.True(f.Zone.RemoveEntity(wall)); f.Tick(0); ContactShadow(f);
                Assert.AreSame(body, f.Body.sprite);
            }
        }

        [Test] public void ContactShadow_PauseAndActualLegacyPoolReuseRestoreEachModesOwnSettings()
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var shadow = f.Shadow;
                f.Renderer.Paused = true; Assert.False(Renders(shadow)); Assert.Zero(f.Actors.ActiveViewCount);
                f.Renderer.Paused = false; f.Frame(); f.Tick(0); ContactShadow(f); Assert.AreSame(shadow, f.Shadow);
                f.Actors.SetFlatPixelMode(false); f.Actors.SyncZone(f.Zone);
                Assert.AreSame(shadow, f.Shadow, "Exercise the recycled view, not an untouched new legacy renderer.");
                Assert.True(Renders(f.Shadow));
                Assert.AreEqual(new Color(.10f, .13f, .11f, .55f), f.Shadow.color);
                Assert.AreEqual(new Vector3(0, .10f, 0), f.Shadow.transform.localPosition);
                Assert.AreEqual(Vector3.one, f.Shadow.transform.localScale);
                Assert.AreSame(f.Body.sharedMaterial, f.Shadow.sharedMaterial);
                f.Actors.SetFlatPixelMode(true); f.Renderer.MarkCellDirty(8, 9, "shadow mode return"); f.Frame(); f.Tick(0);
                ContactShadow(f); Assert.AreSame(shadow, f.Shadow); Assert.AreEqual(1, f.Actors.ActiveViewCount);
            }
        }

        [Test] public void ContactShadow_CurrentSillAndPlayerAdmissionDoesNotExtendToOtherNativeActors()
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var dog = Actor("shadow-dog", "PetDog"); Assert.True(f.Zone.AddEntity(dog, 10, 9));
                f.Renderer.MarkCellDirty(10, 9, "native dog control"); f.Frame(); f.Tick(0);
                var dogView = f.ActorRoot.transform.Find("Visual_PetDog"); Assert.NotNull(dogView);
                Assert.True(Renders(dogView.Find("Body").GetComponent<SpriteRenderer>()));
                Assert.False(Renders(dogView.Find("Shadow").GetComponent<SpriteRenderer>()));
                var shadow = f.Shadow;
                f.Manager.WorldMap.GetPOI(10, 10).Name = "Other village";
                f.Tick(0); Assert.False(Renders(shadow)); Assert.True(Renders(f.Body));
            }
        }

        [Test] public void ContactShadow_MissingBorrowedSpriteKeepsAcceptedBodyAndExistingView()
        {
            using (var f = new Fixture(sill: true))
            {
                ContactShadow(f); var view = f.View; var body = f.Body.sprite;
                typeof(AnimatedEntityRenderer).GetField("_shadowSprite", I).SetValue(f.Actors, null);
                f.Tick(0); Assert.False(Renders(f.Shadow)); Assert.AreSame(view, f.View);
                Assert.True(Renders(f.Body)); Assert.AreSame(body, f.Body.sprite); Assert.AreEqual(1, f.Actors.ActiveViewCount);
            }
        }

        // ════════════════ flat quest cue ════════════════

        static SpriteRenderer[] Cues(Fixture f)
        {
            var layer = (FlatQuestCueLayer)typeof(ZoneRenderer).GetField("_questCueLayer", I).GetValue(f.Renderer);
            Assert.NotNull(layer, "the flat world owns a quest-cue layer");
            layer.Sync(true);
            return layer.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled).ToArray();
        }

        [Test] public void QuestCue_AConcernOwnerIsMarkedAvailableThenActiveAndANeighbourIsNot()
        {
            var prior = (CavesOfOoo.Storylets.StoryletPart.Current, NarrativeStatePart.Current, CavesOfOoo.Storylets.StoryletPart.LocalPlayer);
            try
            {
                CavesOfOoo.Storylets.StoryletRegistry.Reset(); CavesOfOoo.Concerns.ConcernRegistry.LoadAll();
                CavesOfOoo.Storylets.StoryletPart.Current = new CavesOfOoo.Storylets.StoryletPart();
                NarrativeStatePart.Current = new NarrativeStatePart();
                using (var f = new Fixture(sill: true))
                {
                    CavesOfOoo.Storylets.StoryletPart.LocalPlayer = f.Actor;
                    Assert.IsEmpty(Cues(f), "nobody here has anything to ask yet");
                    var keeper = Actor("cue-keeper", "WellKeeper"); Assert.True(f.Zone.AddEntity(keeper, 10, 9));
                    var neighbour = Actor("cue-neighbour", "Villager"); Assert.True(f.Zone.AddEntity(neighbour, 7, 9));
                    var cues = Cues(f);
                    Assert.AreEqual(1, cues.Length, "the owner, not the neighbour");
                    StringAssert.Contains("available", cues[0].sprite.name);
                    Assert.Greater(cues[0].sortingOrder, AnimatedEntityRenderer.BodySortingOrder, "drawn over bodies");

                    Assert.IsNull(CavesOfOoo.Concerns.ConcernConversation.Accept(keeper, f.Actor, "sill.well"));
                    cues = Cues(f);
                    Assert.AreEqual(1, cues.Length); StringAssert.Contains("active", cues[0].sprite.name, "work under way");

                    f.Zone.GetCell(10, 9).IsVisible = false;
                    Assert.IsEmpty(Cues(f), "an unseen owner shows nothing");
                    f.Zone.GetCell(10, 9).IsVisible = true;
                    f.Renderer.Paused = true;
                    Assert.IsEmpty(Cues(f), "fullscreen UI hides cues");
                    f.Renderer.Paused = false;
                    Assert.IsNull(CavesOfOoo.Concerns.ConcernConversation.Refuse(keeper, f.Actor, "sill.well"));
                    Assert.IsEmpty(Cues(f), "a spoken no clears it");
                }
            }
            finally
            {
                CavesOfOoo.Storylets.StoryletPart.Current = prior.Item1; NarrativeStatePart.Current = prior.Item2;
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = prior.Item3;
                CavesOfOoo.Storylets.StoryletRegistry.Reset(); CavesOfOoo.Concerns.ConcernRegistry.Reset();
            }
        }

        static void WithKeeper(Action<Fixture,Entity,FlatQuestCueLayer> verify)
        {
            var prior=(CavesOfOoo.Storylets.StoryletPart.Current,NarrativeStatePart.Current,CavesOfOoo.Storylets.StoryletPart.LocalPlayer);
            try
            {
                CavesOfOoo.Storylets.StoryletRegistry.Reset();CavesOfOoo.Concerns.ConcernRegistry.LoadAll();
                CavesOfOoo.Storylets.StoryletPart.Current=new CavesOfOoo.Storylets.StoryletPart();
                NarrativeStatePart.Current=new NarrativeStatePart();
                using var f=new Fixture(sill:true);
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer=f.Actor;
                var owner=Actor("cue-keeper","WellKeeper");
                Assert.True(f.Zone.AddEntity(owner,10,9));
                var layer=(FlatQuestCueLayer)typeof(ZoneRenderer).GetField("_questCueLayer",I).GetValue(f.Renderer);
                Assert.AreEqual(1,Cues(f).Length);
                verify(f,owner,layer);
            }
            finally
            {
                CavesOfOoo.Storylets.StoryletPart.Current=prior.Item1;
                NarrativeStatePart.Current=prior.Item2;
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer=prior.Item3;
                CavesOfOoo.Storylets.StoryletRegistry.Reset();CavesOfOoo.Concerns.ConcernRegistry.Reset();
            }
        }

        [TestCase("Crate")][TestCase("Dagger")][TestCase("Chair")][TestCase("StoneWall")][TestCase("Villager")]
        public void QuestCue_LeavesTheObjectAboveReadableThenReturns(string bp)
            => WithKeeper((f,owner,layer)=>
            {
                var cue=Cues(f).Single();var head=f.CellBounds(10,9).max.y;
                var original=cue.transform.position;
                Assert.Greater(cue.bounds.min.y,head);
                var obj=f.AddActual(bp,10,8);
                layer.Sync(false);
                Assert.AreEqual(1,layer.ShownCount);
                Assert.LessOrEqual(cue.bounds.max.y,head+.001f);
                Assert.Less(Math.Abs(cue.transform.position.x-original.x),.85f);
                Assert.True(f.Zone.RemoveEntity(obj));
                layer.Sync(false);
                Assert.AreEqual(original,cue.transform.position);
            });

        [TestCase("paused")][TestCase("hidden")][TestCase("removed")][TestCase("covered")]
        [TestCase("invisible")][TestCase("dead")][TestCase("unexplored")]
        public void QuestCue_InvalidOwnersClearBeforeNextQuery(string why)
            => WithKeeper((f,owner,layer)=>
            {
                var cue=Cues(f).Single();
                switch(why)
                {
                    case "paused":f.Renderer.Paused=true;break;
                    case "hidden":f.Zone.GetCell(10,9).IsVisible=false;break;
                    case "unexplored":f.Zone.GetCell(10,9).Explored=false;break;
                    case "removed":Assert.True(f.Zone.RemoveEntity(owner));break;
                    case "covered":f.AddActual("Chair",10,9).GetPart<RenderPart>().RenderLayer=31;break;
                    case "invisible":owner.GetPart<RenderPart>().Visible=false;break;
                    case "dead":owner.GetStat("Hitpoints").BaseValue=0;break;
                }
                layer.Sync(false);
                Assert.False(cue.enabled,why);
                Assert.Zero(layer.ShownCount);
                Assert.IsEmpty(Cues(f));
            });

        [Test] public void QuestCue_NeverConsultsTheUnseenNeighborAndKeepsOwnerOnMove()
            => WithKeeper((f,owner,layer)=>
            {
                var cue=Cues(f).Single();
                f.Zone.GetCell(10,8).IsVisible=false;
                layer.Sync(false);
                var hidden=cue.transform.position;
                Assert.LessOrEqual(cue.bounds.max.y,f.CellBounds(10,9).max.y+.001f);
                f.AddActual("Crate",10,8);
                Assert.AreEqual(hidden,Cues(f).Single().transform.position);
                Assert.True(f.Zone.MoveEntity(owner,12,9));
                layer.Sync(false);
                Assert.AreEqual(f.CellBounds(12,9).center.x,cue.transform.position.x,.001f);
                Assert.Greater(cue.bounds.min.y,f.CellBounds(12,9).max.y);
            });

        [Test] public void QuestCue_WaitsForTheWalkingBodyToClearTheCellAbove()
            => WithKeeper((f,owner,layer)=>
            {
                var pin=Cues(f).Single();var home=pin.transform.position;
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,-1));
                f.Frame();f.Tick(.12f);
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
                f.Frame();f.Tick(.12f);layer.Sync(false);
                var side=pin.transform.position;
                Assert.Less(side.y,home.y);
                Assert.True(MovementSystem.TryMove(f.Actor,f.Zone,1,0));
                f.Frame();f.Tick(.02f);layer.Sync(false);
                Assert.True(f.Actors.HasDisclosedMovingBodyAt(f.Zone,10,8,owner));
                Assert.AreEqual(side,pin.transform.position);
                f.Tick(StrideSeconds - .02f);layer.Sync(false);
                Assert.AreEqual(home,pin.transform.position);
            });

        [Test] public void QuestCue_YieldsToIncomingReadoutWithoutChangingTheDamage()
            => WithKeeper((f,owner,layer)=>
            {
                var cue=Cues(f).Single();var original=cue.transform.position;
                AsciiFxBus.EmitFloatingNumber(f.Zone,owner,7,"&R");
                f.ReadoutFrame();layer.Sync(false);
                Assert.AreEqual(new Vector2Int(10,8),f.GlyphPositions('7').Single());
                Assert.LessOrEqual(cue.bounds.max.y,f.CellBounds(10,9).max.y+.001f);
                f.ClearReadouts();layer.Sync(false);
                Assert.AreEqual(original,cue.transform.position);
            });

        [TestCase(false)][TestCase(true)]
        public void QuestCue_StaysOnMapAtTheNorthEdgeWithBothShouldersBlocked(bool active)
            => WithKeeper((f,owner,layer)=>
            {
                if(active)Assert.IsNull(CavesOfOoo.Concerns.ConcernConversation.Accept(owner,f.Actor,"sill.well"));
                for(int x=9;x<=11;x++)
                {
                    var c=f.Zone.GetCell(x,0);
                    c.Explored=c.IsVisible=true;
                    if(x!=10)f.AddActual("Crate",x,0);
                }
                Assert.True(f.Zone.MoveEntity(owner,10,0));
                var cue=Cues(f).Single();var bounds=f.CellBounds(10,0);
                StringAssert.Contains(active?"active":"available",cue.sprite.name);
                Assert.LessOrEqual(cue.bounds.max.y,bounds.max.y+.001f);
                Assert.LessOrEqual(cue.bounds.max.x,bounds.max.x+.001f);
                Assert.GreaterOrEqual(cue.bounds.min.x,bounds.min.x-.001f);
                Assert.Greater(cue.bounds.min.y,bounds.center.y);
            });

        static Entity DamageReadoutOwner(Fixture f, int hp, string id = "tween-readout-victim")
        {
            var victim = Actor(id, "MarlbackScrabbler");
            victim.GetStat("Hitpoints").BaseValue = hp;
            Assert.True(f.Zone.AddEntity(victim, 8, 10));
            CombatSystem.ApplyDamage(victim, hp, null, f.Zone);
            return victim;
        }

        static bool OverlapsReadoutCell(Fixture f, int x, int y)
        {
            var lo = f.FxTiles.CellToWorld(new Vector3Int(x, Zone.Height - 1 - y, 0));
            var hi = f.FxTiles.CellToWorld(new Vector3Int(x + 1, Zone.Height - y, 0));
            Bounds body = f.Body.bounds;
            return body.max.x > lo.x + .0001f && body.min.x < hi.x - .0001f
                && body.max.y > lo.y + .0001f && body.min.y < hi.y - .0001f;
        }

        sealed class VetoAttack:Part { public override bool HandleEvent(GameEvent e)=>e.ID!="BeforeMeleeAttack"; }
        static Entity Actor(string id,string blueprint)
        {
            var e=new Entity{ID=id,BlueprintName=blueprint};e.Tags["Creature"]="";if(blueprint=="Player")e.Tags["Player"]="";
            e.Statistics["Hitpoints"]=new Stat{Name="Hitpoints",BaseValue=20,Min=0,Max=20};
            e.Statistics["Strength"]=new Stat{Name="Strength",BaseValue=18};e.Statistics["Agility"]=new Stat{Name="Agility",BaseValue=18};
            e.AddPart(new PhysicsPart{Solid=true});e.AddPart(new RenderPart{RenderString=blueprint=="Player"?"@":"d",RenderLayer=20});return e;
        }
        static object Call(object owner,string name,params object[] args)
        {
            var method=owner.GetType().GetMethod(name,I);Assert.NotNull(method,"Missing native motion API: "+name);
            try{return method.Invoke(owner,args);}catch(TargetInvocationException e){throw e.InnerException??e;}
        }
        sealed class NativeGraph:CameraCleanupFixture
        {
            public ZoneRenderer ZoneRenderer=>Renderer;
            public AnimatedEntityRenderer Actors=>Read<AnimatedEntityRenderer>(Renderer,"_entityVisualRenderer");
            public EnvironmentSpriteRenderer Environment=>Read<EnvironmentSpriteRenderer>(Renderer,"_envSpriteRenderer");
            public Tilemap Overlay=>Read<Tilemap>(Environment,"_overlayTilemap");
            public Tilemap Background=>Read<Tilemap>(Renderer,"_bgTilemap");
        }
        sealed class Fixture:IDisposable
        {
            readonly NativeGraph graph;readonly Tilemap overlay,bg;readonly HotbarSaveFixture globals;readonly Action restore;
            readonly DensityLootTestScope content;
            public readonly OverworldZoneManager Manager;
            public readonly GameObject ActorRoot;public readonly AnimatedEntityRenderer Actors;public readonly ZoneRenderer Renderer;
            public readonly Zone Zone;public readonly Entity Actor;public readonly Texture2D Motion;
            public bool FullDirty=>(bool)Field("_fullDirty").GetValue(Renderer);
            public Transform View=>ActorRoot.transform.Find("Visual_Player");
            public SpriteRenderer Body=>View.Find("Body").GetComponent<SpriteRenderer>();
            public SpriteRenderer Shadow=>View.Find("Shadow").GetComponent<SpriteRenderer>();
            public Tilemap FxTiles=>(Tilemap)Field("_fxTilemap").GetValue(Renderer);
            public AsciiFxRenderer Readouts=>(AsciiFxRenderer)Field("_asciiFxRenderer").GetValue(Renderer);
            public WorldFxCoordinator Fx=>(WorldFxCoordinator)Field("_worldFxCoordinator").GetValue(Renderer);
            public Fixture(bool motion=true, bool sill=false, string ground="Grass", string map=null)
            {
                var pump=EntityVisualHooks.PumpCallback;var tool=EntityVisualHooks.ToolCallback;var moved=EntityVisualHooks.MovedCallback;var attack=EntityVisualHooks.AttackCallback;var damage=EntityVisualHooks.DamageCallback;
                var cast=EntityVisualHooks.CastCallback;var death=EntityVisualHooks.DeathCallback;
                var interaction=EntityVisualHooks.InteractionCallback;var selfUse=EntityVisualHooks.SelfUseCallback;
                var cell=ZoneRenderHooks.CellDirtyCallback;var full=ZoneRenderHooks.FullDirtyCallback;
                var bound=typeof(ZoneTileStateSystem).GetField("_boundRenderZone",BindingFlags.Static|BindingFlags.NonPublic);var oldBound=bound.GetValue(null);
                Zone previous=null;Action<int,int> oldChanged=null;Action oldSight=null;
                if(oldBound is WeakReference<Zone> weak&&weak.TryGetTarget(out previous)){oldChanged=previous.TileState.OnCellChanged;oldSight=previous.TileState.OnSightChanged;}
                restore=()=>{EntityVisualHooks.PumpCallback=pump;EntityVisualHooks.ToolCallback=tool;EntityVisualHooks.MovedCallback=moved;EntityVisualHooks.AttackCallback=attack;EntityVisualHooks.DamageCallback=damage;
                    EntityVisualHooks.CastCallback=cast;EntityVisualHooks.DeathCallback=death;
                    EntityVisualHooks.InteractionCallback=interaction;EntityVisualHooks.SelfUseCallback=selfUse;ZoneRenderHooks.CellDirtyCallback=cell;ZoneRenderHooks.FullDirtyCallback=full;
                    bound.SetValue(null,oldBound);if(previous!=null){previous.TileState.OnCellChanged=oldChanged;previous.TileState.OnSightChanged=oldSight;}};
                try
                {
                    if(sill || map!=null)content=new DensityLootTestScope();
                    globals=new HotbarSaveFixture(true,false);EntityVisualHooks.Reset();
                    Zone=new Zone(map ?? (sill?FlatPixelSillEnvelopeCatalog.ZoneID:ReferenceGladePlan.ZoneID));
                    if(sill || map!=null)
                    {
                        Manager=OverworldZoneManager.CreateDetached(content.Factory,64,true);Manager.SetActiveZone(Zone);
                        if(sill) Assert.True(FlatPixelSillEnvelopeCatalog.IsSupportedZone(Zone));
                        else if(BeatingCompositionPlan.IsWildernessZone(map))
                            Assert.True(FlatPixelBeatingMaterialsCatalog.IsSupportedZone(Zone));
                        else if(SoddenCompositionPlan.IsWildernessZone(map))
                            Assert.True(FlatPixelSoddenTravelCatalog.IsSupportedZone(Zone));
                        else Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(Zone));
                    }
                    for(int y=7;y<12;y++)for(int x=6;x<14;x++)
                    {
                        Zone.GetCell(x,y).Explored=Zone.GetCell(x,y).IsVisible=true;
                        if(sill)AddActual(ground,x,y);
                    }
                    Actor=FlatPixelActorMotionTests.Actor("motion-player","Player");Zone.AddEntity(Actor,8,9);
                    graph=new NativeGraph();graph.SetupCameraCleanup();Renderer=graph.ZoneRenderer;
                    var env=graph.Environment;overlay=graph.Overlay;bg=graph.Background;
                    Actors=graph.Actors;ActorRoot=Actors.gameObject;
                    Type catalog=typeof(AnimatedEntityRenderer).Assembly.GetType("CavesOfOoo.Rendering.FlatPixelActorMotionCatalog");Assert.NotNull(catalog,"Compact native motion catalog is absent.");
                    Motion=motion?new Texture2D(256,24):null;
                    object injected=Activator.CreateInstance(catalog,new object[]{Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath),Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.CastResourcePath),Motion});
                    var field=typeof(AnimatedEntityRenderer).GetField("_flatMotionCatalog",I);Assert.NotNull(field,"Renderer has no compact catalog ownership.");field.SetValue(Actors,injected);
                    Field("_flatPixelModeEnabled").SetValue(Renderer,true);
                    Renderer.SetZone(Zone);ZoneRenderHooks.CellDirtyCallback=Renderer.MarkCellDirty;ZoneRenderHooks.FullDirtyCallback=Renderer.MarkDirty;Frame();Assert.True(Renderer.FlatPixelModeActive);Quiet();
                }
                catch{Dispose();throw;}
            }
            public void Frame()=>Call(Renderer,"LateUpdate");
            public void ReadoutFrame()=>Fx.Update(0);
            public void ClearReadouts()=>Fx.CancelAll();
            public List<Vector2Int> GlyphPositions(char glyph,string labelText=null)
            {
                var positions=new List<Vector2Int>();
                var gameplay=CP437TilesetGenerator.GetTile(glyph);var ui=CP437TilesetGenerator.GetUiTile(glyph);
                for(int y=0;y<CavesOfOoo.Core.Zone.Height;y++)for(int x=0;x<CavesOfOoo.Core.Zone.Width;x++)
                {
                    var tile=FxTiles.GetTile(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
                    bool label=Readouts.CompactReadouts && tile is Tile panel && panel.sprite!=null
                        && panel.sprite.texture.name=="Field readouts"
                        && panel.name==(labelText ?? glyph.ToString());
                    if(label || (!Readouts.CompactReadouts && (tile==gameplay || tile==ui)))
                        positions.Add(new Vector2Int(x,y));
                }
                return positions;
            }
            public void Tick(float dt)=>Call(Actors,"AdvancePresentation",dt);
            public void Pose(int index){Assert.NotNull(Body.sprite);Assert.AreSame(Motion,Body.sprite.texture);Assert.AreEqual(new Rect(index*16,0,16,24),Body.sprite.rect);}
            public void Idle(){Assert.NotNull(Body.sprite);Assert.AreNotSame(Motion,Body.sprite.texture);Assert.AreEqual(new Rect(0,0,16,24),Body.sprite.rect);}
            public Matrix4x4 ForegroundTransform(int x,int y)=>overlay.GetTransformMatrix(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
            public Tile Foreground(int x,int y)=>overlay.GetTile<Tile>(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
            public TileBase Background(int x,int y)=>bg.GetTile(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
            public TileBase Hazard(int x,int y)=>((Tilemap)Field("_tileStateTilemap").GetValue(Renderer)).GetTile(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
            public Entity CreateActual(string blueprint) => content.Factory.CreateEntity(blueprint);
            public Entity AddActual(string blueprint,int x,int y)
            {Assert.NotNull(content);var owner=CreateActual(blueprint);Assert.NotNull(owner);Assert.True(Zone.AddEntity(owner,x,y));return owner;}
            public Bounds CellBounds(int x,int y)
            {
                var low=bg.CellToWorld(new Vector3Int(x,CavesOfOoo.Core.Zone.Height-1-y,0));
                var high=bg.CellToWorld(new Vector3Int(x+1,CavesOfOoo.Core.Zone.Height-y,0));
                return new Bounds((low+high)*.5f,high-low);
            }
            public void Quiet(){Assert.False(FullDirty);Assert.Zero(((HashSet<int>)Field("_dirtyCells").GetValue(Renderer)).Count);}
            public void ClearDirty(){Field("_fullDirty").SetValue(Renderer,false);((HashSet<int>)Field("_dirtyCells").GetValue(Renderer)).Clear();}
            static FieldInfo Field(string name)=>typeof(ZoneRenderer).GetField(name,I);
            public void Dispose(){try{graph?.CleanupCameraFixture();if(Motion!=null)Object.DestroyImmediate(Motion);}finally{try{globals?.Dispose();}finally{try{content?.Dispose();}finally{restore?.Invoke();}}}}
        }
    }
}
