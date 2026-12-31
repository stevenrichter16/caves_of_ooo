using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using UnityEngine;
using Perf = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void FlatStepKeepsRenewingMireBehindFogUntilSightReturns(bool remembered,bool queriedSight)
        {
            zone=Attach("Overworld.19.2.0");
            foreach (var cell in zone.Cells) cell.IsVisible=cell.Explored=false;
            var player=Add("Player");
            const int radius=4, x=X+radius+1, key=Y*Zone.Width+x;
            Add("Grass",x,Y);
            var pool=Add("MirePool",x,Y);
            var shore=zone.GetCell(x,Y);
            shore.Explored=remembered;
            pool.GetPart<TileStateSourcePart>().Seed(zone,x,Y);
            using var paint=new Paint(world,zone);
            var renderer=paint.Renderer;
            renderer.PlayerEntity=player;
            renderer.FovRadius=radius;
            paint.Step();
            Assert.False(shore.IsVisible);
            Assert.AreEqual(remembered,shore.Explored);
            var dirty=(System.Collections.Generic.HashSet<int>)Read(renderer,"_dirtyCells");
            var first=(paint.At(x,Y),paint.GroundAt(x,Y),paint.MarkAt(x,Y));
            zone.TileState.Tick();
            pool.GetPart<TileStateSourcePart>().Seed(zone,x,Y);
            renderer.MarkCellDirty(x,Y,"TileState");
            Assert.False(dirty.Contains(key),"A renewal under unchanged fog has no pixels to submit");
            Assert.True(FlatPixelSoddenTravelCatalog.IsSoleLiveMire(zone.TileState.Get(x,Y)));
            paint.Step();
            Assert.AreEqual(first,(paint.At(x,Y),paint.GroundAt(x,Y),paint.MarkAt(x,Y)));
            paint.Dirty(x,Y);
            renderer.MarkCellDirty(x,Y,"TileState");
            Assert.True(dirty.Contains(key),"An independent edit must survive a renewal");
            paint.Step();
            zone.TileState.AddCharge(x,Y,15);
            renderer.MarkCellDirty(x,Y,"TileState");
            Assert.True(dirty.Contains(key),"A reaction is not plain water");
            paint.Step();
            Assert.IsNull(paint.MarkAt(x,Y));
            Assert.True(MovementSystem.TryMove(player,zone,1,0));
            if (queriedSight) FieldOfView.Compute(zone,X+1,Y,radius);
            paint.Step();
            Assert.True(shore.IsVisible);
            Assert.NotNull(paint.MarkAt(x,Y),"Live charge on first disclosure");
            var after=(paint.At(x,Y),paint.GroundAt(x,Y),paint.MarkAt(x,Y));
            renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(after,(paint.At(x,Y),paint.GroundAt(x,Y),paint.MarkAt(x,Y)));
        }

        [Test]
        public void FlatStepChecksActualFenLayersEvenOnAQuietSquare()
        {
            zone=Attach("Overworld.19.2.0");
            var g=Add("Grass");
            var cell=zone.GetCell(X,Y);
            void Check(Entity expected)
            {
                Assert.True(FlatPixelSoddenTravelCatalog.StillFenOwner(cell,out var current));
                Assert.AreSame(expected,current);
                Assert.AreSame(FlatPixelGreyboxCatalog.VisibleOwner(zone,cell),current);
            }
            void Reject()=>Assert.False(FlatPixelSoddenTravelCatalog.StillFenOwner(cell,out _));
            Check(g);
            var pool=Add("MirePool");
            var front=pool.GetPart<RenderPart>();
            var floor=g.GetPart<RenderPart>();
            Check(pool);
            floor.RenderLayer=front.RenderLayer;
            Check(pool);
            floor.RenderLayer++;
            Check(g);
            floor.RenderLayer--;
            var observer=new PaintCountPart();
            pool.AddPart(observer);
            Reject();
            pool.RemovePart(observer);
            Check(pool);
            pool.SetTag("Corpse");
            Reject();
            pool.Tags.Remove("Corpse");
            var body=pool.GetPart<PhysicsPart>();
            body.Takeable=true;
            Reject();
            body.Takeable=false;
            front.Visible=false;
            Reject();
            front.Visible=true;
            Check(pool);
            g.SetTag("Item");
            Reject();
            g.Tags.Remove("Item");
            g.AddPart(observer);
            Reject();
            g.RemovePart(observer);
            Check(pool);
            Add("Reedfrog");
            Reject();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatStepMatchesFullPaintAcrossBothSightEdgesAndKeepsQueuedHazard(bool queriedSight)
        {
            zone = Attach("Overworld.0.8.0");
            foreach (var cell in zone.Cells) cell.IsVisible = cell.Explored = false;
            var player = Add("Player");
            const int radius = 7, behind = X - radius, ahead = X + radius + 1;
            zone.TileState.AddHeat(behind, Y, 25);
            zone.TileState.AddHeat(ahead, Y, 25);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = radius;
            paint.Step();
            Assert.NotNull(paint.MarkAt(behind, Y));
            Assert.False(zone.GetCell(ahead, Y).Explored);
            Assert.IsNull(paint.MarkAt(ahead, Y));

            long full = Perf.FullPasses, incremental = Perf.IncrementalPasses;
            zone.TileState.AddHeat(X, Y + 4, 25);
            paint.Dirty(X, Y + 4);
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            // A gameplay query can refresh sight before the canvas catches up.
            if (queriedSight) FieldOfView.Compute(zone, X + 1, Y, radius);
            paint.Step();
            Assert.AreEqual(full, Perf.FullPasses);
            Assert.AreEqual(incremental + 1, Perf.IncrementalPasses);
            Assert.True(zone.GetCell(behind, Y).Explored);
            Assert.False(zone.GetCell(behind, Y).IsVisible);
            Assert.IsNull(paint.MarkAt(behind, Y));
            Assert.True(zone.GetCell(ahead, Y).IsVisible);
            Assert.NotNull(paint.MarkAt(ahead, Y));
            Assert.NotNull(paint.MarkAt(X, Y + 4));

            object Sample(int x, int y) => (paint.GroundAt(x, y), paint.At(x, y), paint.MarkAt(x, y),
                paint.Renderer.BgTilemap.GetColor(new Vector3Int(x, Zone.Height - 1 - y, 0)));
            object[] Snapshot() => new[] { Sample(behind, Y), Sample(ahead, Y), Sample(X, Y),
                Sample(X + 1, Y), Sample(X, Y + 4) };
            var stepped = Snapshot();
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(full + 1, Perf.FullPasses);
            CollectionAssert.AreEqual(stepped, Snapshot());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatStepFenSightKeepsSoftFogBesideAPlainFloor(bool queriedSight)
        {
            zone=Attach("Overworld.15.2.0");
            const int radius=4, left=X-radius, right=X+radius+1;
            for (int y=Y-radius-1;y<=Y+radius+1;y++)
            for (int x=left-1;x<=right+1;x++) Add("Grass",x,y);
            foreach (var cell in zone.Cells) cell.IsVisible=cell.Explored=false;
            var player=Add("Player");
            Add("Reeds",right-1,Y);
            var water=Add("MirePool",left+1,Y);
            water.GetPart<TileStateSourcePart>().Seed(zone,left+1,Y);
            using var paint=new Paint(world,zone);
            var renderer=paint.Renderer;
            renderer.PlayerEntity=player;
            renderer.FovRadius=radius;
            paint.Step();
            var env=renderer.GetComponent<EnvironmentSpriteRenderer>();
            byte[] Fog()=>((PeatWorksFog)Read(env,"_activeFog")).Veil.GetRawTextureData();
            object Sample(int x)=>(paint.GroundAt(x,Y),paint.At(x,Y),paint.MarkAt(x,Y),
                paint.BranchAt(x,Y),paint.DecorationAt(x,Y));
            object[] Snapshot()=>new[]{Sample(left),Sample(left+1),Sample(right-1),Sample(right)};
            foreach (int dx in new[]{1,-1})
            {
                long full=Perf.FullPasses;
                byte[] prior=Fog();
                Assert.True(MovementSystem.TryMove(player,zone,dx,0));
                if (queriedSight) FieldOfView.Compute(zone,zone.GetEntityCell(player).X,Y,radius);
                paint.Step();
                Assert.AreEqual(full,Perf.FullPasses);
                var walked=Snapshot();
                byte[] fog=Fog();
                Assert.AreEqual(dx>0,zone.GetCell(right,Y).IsVisible);
                Assert.AreEqual(dx<0,zone.GetCell(left,Y).IsVisible);
                Assert.False(System.Linq.Enumerable.SequenceEqual(prior,fog));
                renderer.MarkDirty();
                paint.Step();
                CollectionAssert.AreEqual(walked,Snapshot());
                Assert.True(System.Linq.Enumerable.SequenceEqual(fog,Fog()),"All nine samples of the sight edge");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatStepFenFootfallDistinguishesALoneBodyAndAnIndependentChange(bool flooded)
        {
            zone=Attach("Overworld.15.2.0");
            for (int x=X-1;x<=X+6;x++)
            {
                Add("Grass",x);
                if (flooded) zone.TileState.WriteCoating(x,Y,"water",ZoneTileState.Permanent);
            }
            var player=Add("Player");
            var frog=Add("Reedfrog",X+3);
            using var paint=new Paint(world,zone);
            var renderer=paint.Renderer;
            renderer.PlayerEntity=player;
            renderer.FovRadius=10;
            paint.Step();
            var env=renderer.GetComponent<EnvironmentSpriteRenderer>();
            int Key(int dx)=>Y*Zone.Width+X+dx;
            bool Stays(int dx)=>env.StepStaysLocal(zone,Key(dx));
            Assert.False(Stays(0),"The traveler carries a light");
            Assert.True(Stays(3),"One frog and no other source");
            Assert.True(Stays(4),"Unoccupied grass");

            var landing=zone.GetCell(X+4,Y);
            landing.IsVisible=false;
            Assert.False(Stays(4));
            landing.IsVisible=true;
            var extra=Add("Dagger",X+4);
            Assert.False(Stays(4));
            Assert.True(zone.RemoveEntity(extra));
            var torch=new LightSourcePart();
            frog.AddPart(torch);
            Assert.False(Stays(3));
            frog.RemovePart(torch);
            Assert.True(Stays(3));

            Assert.True(MovementSystem.TryMove(frog,zone,1,0));
            Assert.True(Stays(3),"The same bed after departure");
            Assert.True(Stays(4),"Only the visitor changed");
            var keys=(System.Collections.Generic.HashSet<int>)Read(renderer,"_footsteps");
            CollectionAssert.IsSupersetOf(keys,new[]{Key(3),Key(4)});
            paint.Dirty(X+4,Y);
            Assert.False(keys.Contains(Key(4)),"Never swallow the second dirty reason");
            paint.Dirty(X+5,Y);
            renderer.MarkCellDirty(X+5,Y,"Move.New");
            Assert.False(keys.Contains(Key(5)),"Never swallow the first dirty reason");
            zone.TileState.AddHeat(X+5,Y,20);
            Assert.False(Stays(5));
            Assert.True(MovementSystem.TryMove(player,zone,1,0));
            paint.Step();
            Assert.AreEqual(0,keys.Count);
            Assert.NotNull(paint.MarkAt(X+5,Y));
            object Sample(int dx)=>(paint.GroundAt(X+dx,Y),paint.At(X+dx,Y),paint.MarkAt(X+dx,Y),
                paint.BranchAt(X+dx,Y),paint.DecorationAt(X+dx,Y));
            object[] Snapshot()=>new[]{Sample(2),Sample(3),Sample(4),Sample(5)};
            var stepped=Snapshot();
            renderer.MarkDirty();
            paint.Step();
            CollectionAssert.AreEqual(stepped,Snapshot());
        }

        [TestCase("Grass")]
        [TestCase("MirePool")]
        [TestCase("Duckboard")]
        public void FlatStepFenReleaseMatchesFullForegroundAndBackingAfterAChange(string surface)
        {
            zone=Attach("Overworld.19.2.0");
            foreach (var cell in zone.Cells) cell.IsVisible=cell.Explored=false;
            for(int x=X-4;x<=X+5;x++)
            {
                Add("Grass",x);
                if (surface!="Grass" && x!=X) Add(surface,x);
            }
            var player=Add("Player");
            var frog=Add("Reedfrog",X-2);
            var removed=Add("Dagger",X-4);
            using var paint=new Paint(world,zone);
            var renderer=paint.Renderer;
            renderer.PlayerEntity=player;
            renderer.FovRadius=4;
            paint.Step();
            var env=renderer.GetComponent<EnvironmentSpriteRenderer>();
            Assert.True(env.PaintingFen);
            var main=(Tilemap)Read(renderer,"_tilemap");
            var bg=renderer.BgTilemap;
            var passes=Perf.IncrementalPasses;
            Assert.True(zone.RemoveEntity(removed));
            Assert.True(zone.MoveEntity(frog,X-3,Y));
            paint.Dirty(X-4,Y);
            paint.Dirty(X-3,Y);
            paint.Dirty(X-2,Y);
            Assert.True(MovementSystem.TryMove(player,zone,1,0));
            paint.Step();
            Assert.AreEqual(passes+1,Perf.IncrementalPasses);
            Assert.False(zone.GetCell(X-4,Y).IsVisible);
            Assert.True(zone.GetCell(X+5,Y).IsVisible);
            object[] Release()
            {
                env.ReleaseAllClaims();
                var values=new object[10];
                for(int i=0;i<10;i++)
                {
                    var p=new Vector3Int(X-4+i,Zone.Height-1-Y,0);
                    values[i]=(main.GetTile(p),main.GetColor(p),bg.GetTile(p),bg.GetColor(p));
                }
                return values;
            }
            var stepped=Release();
            renderer.MarkDirty();
            paint.Step();
            CollectionAssert.AreEqual(Release(),stepped);
        }

        [Test]
        public void FlatStepReleaseDoesNotRestoreTheVacatedPlayerOrAnOldItem()
        {
            zone = Attach("Overworld.0.8.0");
            var player = Add("Player");
            var item = Add("Dagger", X - 4);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = 4;
            paint.Step();
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer, "_envSpriteRenderer");
            var main = (Tilemap)Read(paint.Renderer, "_tilemap");
            Assert.NotNull(paint.At(X - 4, Y));

            zone.RemoveEntity(item);
            paint.Dirty(X - 4, Y);
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            paint.Step();
            Assert.False(zone.GetCell(X - 4, Y).IsVisible);
            env.ReleaseAllClaims();
            foreach (var x in new[] { X - 4, X, X + 1 })
            {
                var pos = new Vector3Int(x, Zone.Height - 1 - Y, 0);
                var actual = main.GetTile(pos);
                main.SetTile(pos, null);
                paint.Renderer.RefreshCell(x, Y);
                Assert.AreSame(main.GetTile(pos), actual, $"Released foreground at {x}");
            }
        }

        sealed class PaintCountPart : Part
        {
            internal int Count;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Render") Count++;
                return true;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatStepRetainsOnlyQuietUntintedBedsAndStillPaintsNewMarks(bool flooded)
        {
            zone = Attach("Overworld.17.8.0");
            var player = Add("Player");
            var light = player.GetPart<LightSourcePart>();
            light.Radius = 8;
            light.Enabled = true;
            int x = X + 5;
            var grass = Add("Grass", x);
            if (flooded) zone.TileState.WriteCoating(x, Y, "water", ZoneTileState.Permanent);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Step();
            var environment = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var bed = zone.GetCell(x, Y);
            Assert.True(environment.RetainsBed(bed, grass, Y * Zone.Width + x));
            var pos = new Vector3Int(x, Zone.Height - 1 - Y, 0);
            object Sample() => (paint.GroundAt(x, Y), paint.At(x, Y), paint.MarkAt(x, Y),
                paint.Renderer.BgTilemap.GetColor(pos), paint.DecorationAt(x, Y));
            var prior = Sample();
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            paint.Step();
            Assert.AreEqual(prior, Sample());

            var observer = new PaintCountPart();
            grass.AddPart(observer);
            Assert.False(environment.RetainsBed(bed, grass, Y * Zone.Width + x));
            Assert.True(MovementSystem.TryMove(player, zone, -1, 0));
            paint.Step();
            Assert.AreEqual(1, observer.Count);
            grass.RemovePart(observer);
            zone.TileState.AddHeat(x, Y, 25);
            Assert.False(environment.RetainsBed(bed, grass, Y * Zone.Width + x));
            paint.Dirty(x, Y);
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            paint.Step();
            var stepped = Sample();
            Assert.NotNull(paint.MarkAt(x, Y));
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(stepped, Sample());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FlatStepLeavesOrdinaryReedsInPlaceButFollowsTheirLivingState(bool wet)
        {
            zone = Attach("Overworld.14.2.0");
            var player = Add("Player");
            var light = player.GetPart<LightSourcePart>();
            light.Radius = 8;
            light.Enabled = true;
            const int x = X + 5;
            var grass = Add("Grass", x);
            var rush = Add("Reeds", x);
            if (wet) zone.TileState.WriteCoating(x,Y,"water",ZoneTileState.Permanent);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var bed = zone.GetCell(x,Y);
            bool Quiet() => env.RetainsBed(bed,rush,Y*Zone.Width+x);
            var pos = new Vector3Int(x,Zone.Height-1-Y,0);
            object Sample() => (paint.GroundAt(x,Y), paint.At(x,Y), paint.MarkAt(x,Y),
                paint.Renderer.BgTilemap.GetColor(pos), paint.DecorationAt(x,Y));
            Assert.True(Quiet(), "ordinary reed bed");
            var first = Sample();
            Assert.True(MovementSystem.TryMove(player, zone, 1,0));
            paint.Step();
            Assert.AreEqual(first,Sample());

            var listener = new PaintCountPart();
            grass.AddPart(listener);
            Assert.False(Quiet());
            grass.RemovePart(listener);
            rush.AddPart(listener);
            Assert.False(Quiet());
            Assert.True(MovementSystem.TryMove(player, zone, -1,0));
            paint.Step();
            Assert.AreEqual(1,listener.Count);
            rush.RemovePart(listener);
            paint.Dirty(x,Y);
            paint.Step();
            Assert.True(Quiet());
            rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey, 1);
            Assert.False(Quiet(), "reed profile");
            paint.Dirty(x,Y);
            paint.Step();
            Assert.True(Quiet());
            var nursery = new ReedNurseryPart();
            rush.AddPart(nursery);
            Assert.False(Quiet(), "nursery");
            rush.RemovePart(nursery);
            bed.IsVisible=false;
            Assert.False(Quiet());
            bed.IsVisible=true;
            zone.TileState.AddHeat(x,Y,25);
            Assert.False(Quiet(), "hazard");
            paint.Dirty(x,Y);
            Assert.True(MovementSystem.TryMove(player,zone,1,0));
            paint.Step();
            var after=Sample();
            Assert.NotNull(paint.MarkAt(x,Y));
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(after,Sample());
        }

        [Test]
        public void FlatStepMovingLightRepaintsStationaryOwnersBeyondTheStep()
        {
            zone = Attach("Overworld.6.5.0");
            var player = Add("Player");
            player.AddPart(new LightSourcePart { Radius = 5, LightColor = "&R", Intensity = 1f });
            var lit = new PaintCountPart();
            var unlit = new PaintCountPart();
            Add("Dagger", X + 4).AddPart(lit);
            Add("Dagger", X + 9).AddPart(unlit);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Step();
            Assert.Positive(lit.Count);
            Assert.Positive(unlit.Count);
            lit.Count = unlit.Count = 0;
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            paint.Step();
            Assert.AreEqual(1, lit.Count);
            Assert.Zero(unlit.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FlatStepNeverDowngradesUnrelatedFullRequest(bool fullFirst)
        {
            zone = Attach("Overworld.0.8.0");
            var player = Add("Player");
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Step();
            long full = Perf.FullPasses, incremental = Perf.IncrementalPasses;
            if (fullFirst) paint.Renderer.MarkDirty("World.DeclaredAction");
            Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
            if (!fullFirst) paint.Renderer.MarkDirty("World.DeclaredAction");
            paint.Step();
            Assert.AreEqual(full + 1, Perf.FullPasses);
            Assert.AreEqual(incremental, Perf.IncrementalPasses);
        }
    }
}
