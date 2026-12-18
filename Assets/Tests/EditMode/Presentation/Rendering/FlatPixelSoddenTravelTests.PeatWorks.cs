using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        static bool PeatArt(Tile tile) => tile && tile.sprite && tile.sprite.texture.name == "Peat Works relief";

        [TestCase("SariSnake")]
        [TestCase("Reedfrog")]
        public void PeatWorksFallenWildlifeLeavesTheGroundWhenTaken(string species)
        {
            zone=Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var floor=paint.GroundAt(X,Y);
            var remains=Add("CreatureCorpse");
            remains.Properties["SourceID"]="fallen";
            remains.Properties["SourceBlueprint"]=species;
            paint.Dirty(X,Y);paint.Step();
            var body=paint.At(X,Y);
            Assert.True(PeatArt(body));
            Assert.AreSame(remains,View().Owner);
            Assert.AreSame(floor,paint.GroundAt(X,Y));
            remains.Properties.Remove("SourceID");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            remains.Properties["SourceID"]="fallen";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(body,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(remains));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            Assert.AreSame(floor,paint.GroundAt(X,Y));
            Add("MirePool");
            paint.Dirty(X,Y);paint.Step();
            var pool=paint.At(X,Y);
            var fallen=Add("CreatureCorpse");
            fallen.Properties["SourceID"]="second";
            fallen.Properties["SourceBlueprint"]=species;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(fallen,View().Owner);
            Assert.True(View().RepresentedMire);
            Assert.AreSame(pool,paint.GroundAt(X,Y));
            Assert.AreSame(body,paint.At(X,Y));
        }

        [Test] public void PeatWorksClockChangesEvenAtRestAndFirelightNeedsAVisibleSource()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            Add("Grass",X+1,Y);
            var torch = Add("Torch",X+1,Y);
            var light = torch.GetPart<LightSourcePart>();
            light.Enabled = true;
            using var paint = new Paint(world,zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock, WorldClock.DayLengthTicks / 4);
                paint.Step();
                var day = paint.GroundAt(X,Y);
                Assert.True(PeatArt(day));
                Assert.IsNull(paint.DecorationAt(X,Y));
                ticks.SetValue(clock, 3 * WorldClock.DayLengthTicks / 4);
                paint.Step();
                Assert.AreNotSame(day, paint.GroundAt(X,Y));
                Assert.True(PeatArt(paint.DecorationAt(X,Y)), "Visible lamp lights the grass");
                light.Enabled = false;
                paint.Dirty(X+1,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y));
                light.Enabled = true;
                zone.GetCell(X+1,Y).IsVisible = false;
                paint.Dirty(X+1,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y), "A remembered lamp cannot cast light");
                zone.GetCell(X+1,Y).IsVisible = true;
                paint.Dirty(X+1,Y); paint.Step();
                Assert.True(PeatArt(paint.DecorationAt(X,Y)));
                ticks.SetValue(clock, WorldClock.DayLengthTicks * 5 / 4);
                paint.Step();
                Assert.AreSame(day,paint.GroundAt(X,Y));
                Assert.IsNull(paint.DecorationAt(X,Y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [Test] public void PeatWorksUsesActualLightStrengthAndMovesItsShadowWithThePlayer()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass"); Add("Grass",X+1,Y);
            var player = Add("Player");
            using var paint = new Paint(world,zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock,3*WorldClock.DayLengthTicks/4);
                paint.Step();
                var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                var layer = (Tilemap)Read(env,"_flatGroundDecorationTilemap");
                var neighbor = new Vector3Int(X+1,Zone.Height-1-Y,0);
                var light = player.GetPart<LightSourcePart>();
                Assert.True(PeatArt(paint.DecorationAt(X+1,Y)));
                Assert.AreEqual(light.Intensity,layer.GetColor(neighbor).a,.01f);
                var lit = paint.DecorationAt(X,Y);
                light.Enabled = false;
                paint.Dirty(X,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X+1,Y));
                Assert.True(PeatArt(paint.DecorationAt(X,Y)), "Contact shadow remains");
                Assert.AreNotSame(lit,paint.DecorationAt(X,Y));
                Assert.True(zone.RemoveEntity(player));
                paint.Dirty(X,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test] public void PeatWorksKeepsTheWalkwayUnderAnOccupant()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass"); Add("Duckboard");
            using var paint = new Paint(world,zone);
            paint.Step();
            var board = paint.At(X,Y);
            Assert.True(PeatArt(board));
            var cover = Add("Dagger"); cover.GetPart<RenderPart>().RenderLayer = 100;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(board,paint.DecorationAt(X,Y));
            Assert.AreSame(cover,View().Owner);
            Assert.True(zone.RemoveEntity(cover));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));
            Assert.AreSame(board,paint.At(X,Y));
        }

        [TestCase("Grass")]
        [TestCase("StoneFloor")]
        [TestCase("Duckboard")]
        [TestCase("Reeds")]
        [TestCase("DeadTree")]
        [TestCase("PeatBank")]
        [TestCase("MirePool")]
        [TestCase("StoneWall")]
        public void PeatWorksOnlyPaintsVisibleMaterials(string name)
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            var entity = Add(name);
            bool blocks = zone.GetCell(X,Y).BlocksMovement();
            using var paint = new Paint(world, zone);
            paint.Step();
            var tile = name == "Grass" || name == "StoneFloor" ? paint.GroundAt(X,Y) : paint.At(X,Y);
            Assert.True(PeatArt(tile), name);
            Assert.AreEqual(new Vector2(16,24), tile.sprite.rect.size);
            Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
            Assert.AreEqual(FilterMode.Point, tile.sprite.texture.filterMode);
            Assert.AreEqual(blocks, zone.GetCell(X,Y).BlocksMovement());
            Assert.AreSame(zone.GetCell(X,Y), zone.GetEntityCell(entity));
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            Assert.False(PeatArt(paint.GroundAt(X,Y)) || PeatArt(paint.At(X,Y)));
        }

        [Test] public void PeatWorksNeverLeaksABranchOrCoversTheTraveler()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass"); Add("Grass",X,Y+1);
            var snag = Add("DeadTree",X,Y+1);
            using var paint = new Paint(world, zone);
            paint.Step();
            Assert.True(PeatArt(paint.DecorationAt(X,Y)));
            var player = Add("Player"); player.GetPart<RenderPart>().RenderLayer = 100;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(player, View().Owner);
            var traveler = paint.At(X,Y);
            Assert.True(PeatArt(traveler));
            Assert.AreNotSame(traveler,paint.DecorationAt(X,Y));
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var layer = (Tilemap)Read(env,"_flatGroundDecorationTilemap");
            Assert.True(PeatArt(paint.DecorationAt(X,Y)));
            Assert.Less(layer.GetColor(new Vector3Int(X,Zone.Height-1-Y,0)).a,.4f);
            zone.GetCell(X,Y+1).IsVisible = false;
            paint.Dirty(X,Y+1); paint.Step();
            Assert.AreSame(traveler,paint.At(X,Y));
            Assert.AreNotSame(traveler,paint.DecorationAt(X,Y));
            Assert.True(zone.RemoveEntity(player));
            zone.GetCell(X,Y+1).IsVisible = false;
            paint.Dirty(X,Y+1);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));
            zone.GetCell(X,Y+1).IsVisible = true;
            paint.Dirty(X,Y+1);paint.Step();
            Assert.True(PeatArt(paint.DecorationAt(X,Y)));
            Assert.True(zone.RemoveEntity(snag));
            paint.Dirty(X,Y+1);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));
        }

        [Test] public void PeatWorksPreservesMireUnderfootAndRelinquishesMixedCoating()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            var pool = Add("MirePool");
            using var paint = new Paint(world, zone);
            paint.Step();
            var bare = paint.At(X,Y);
            Assert.True(PeatArt(bare));
            var cover = Add("Dagger"); cover.GetPart<RenderPart>().RenderLayer = 100;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(bare, paint.GroundAt(X,Y));
            Assert.False(PeatArt(paint.At(X,Y)));
            Assert.True(zone.RemoveEntity(cover));
            pool.GetPart<LiquidPoolPart>().Volume = 0;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(bare,paint.At(X,Y));
            Assert.True(PeatArt(paint.At(X,Y)));
            zone.TileState.WriteCoating(X,Y,"water",8);
            paint.Dirty(X,Y);paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
        }

        [Test] public void CausewayUsesARegionalDeckOverItsOwnGrass()
        {
            UseOrdinaryTravelAtlas();
            Add("Grass");Add("Duckboard");
            using var paint = new Paint(world,zone);
            paint.Step();BoardTile(paint.At(X,Y),0);
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
        }
    }
}
