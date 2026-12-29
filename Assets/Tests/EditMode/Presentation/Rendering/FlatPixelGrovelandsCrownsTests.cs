using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        [Test] public void GroveVenomPileKeepsTheRightArtAfterPickupAndInFog()
        {
            Add("Grass");
            var gland = Add("VenomGland");
            var remains = Add("CreatureCorpse");
            remains.Properties["SourceBlueprint"] = "SariSnake";
            remains.Properties["SourceID"] = "dead-snake";
            var atlas = Resources.Load<Texture2D>(Rendering.FlatPixelAftermathCatalog.ResourcePath);
            Assert.NotNull(atlas);

            void Check(Entity subject, int frame)
            {
                var shown = View();
                Assert.AreSame(subject, shown.Owner);
                Assert.True(shown.NativeForeground, subject.BlueprintName);
                var sprite = shown.ForegroundTile.sprite;
                Assert.AreSame(atlas, sprite.texture);
                Assert.AreEqual(16 * frame, sprite.rect.x);
                Assert.True(world.TryGetPresentationSubjectSprite(zone, subject, X, Y, out var portrait, out _));
                Assert.AreSame(sprite, portrait);
            }

            Check(gland, 2);
            Assert.True(zone.RemoveEntity(gland));
            Check(remains, 1);
            zone.GetCell(X, Y).IsVisible = false;
            Assert.AreNotSame(remains, View().Owner);
            zone.GetCell(X, Y).IsVisible = true;
            Assert.True(zone.RemoveEntity(remains));
            Assert.AreEqual("Grass", View().Owner.BlueprintName);
        }

        static Tile LeafAt(Paint paint, int x, int y)
        {
            var map=paint.Renderer.transform.parent.Find("Foreground branches")?.GetComponent<Tilemap>();
            return map?.GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y,0));
        }

        static void Breeze(Tile tile)
        {
            Assert.IsTrue(tile && tile.sprite && tile.sprite.texture.name=="Peat Works relief");
            var data=new TileAnimationData();
            Assert.IsTrue(tile.GetTileAnimationData(Vector3Int.zero,null,ref data),"The foliage should move.");
            Assert.AreSame(tile.sprite.texture,data.animatedSprites[1].texture);
            Assert.AreEqual(3,data.animatedSprites.Distinct().Count());
        }

        [Test] public void GroveWindMovesTheCrownButLeavesTheTrunkAndWalkersAlone()
        {
            for(int dx=-1;dx<=1;dx++)
            for(int dy=-1;dy<=0;dy++) Add("Grass",X+dx,Y+dy);
            var tree=Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            var root=paint.At(X,Y);
            var top=LeafAt(paint,X,Y-1);
            Breeze(top);
            var data=new TileAnimationData();
            Assert.False(root.GetTileAnimationData(Vector3Int.zero,null,ref data));
            paint.Step();
            Assert.AreSame(top,LeafAt(paint,X,Y-1));
            // Losing the west wing must also round off the exposed center,
            // without shrinking the tree below its northern cell.
            var wall=Add("VineWall",X-1,Y-1);
            paint.Dirty(X-1,Y-1);paint.Step();
            Assert.IsNull(LeafAt(paint,X-1,Y-1));
            var rounded=LeafAt(paint,X,Y-1);
            Breeze(rounded);
            Assert.AreNotSame(top,rounded);
            Assert.AreSame(root,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(wall));
            paint.Dirty(X-1,Y-1);paint.Step();
            Assert.AreSame(top,LeafAt(paint,X,Y-1));
            var enemy=Add("SariSnake",X,Y-1);
            paint.Dirty(X,Y-1); paint.Step();
            Assert.AreSame(top,LeafAt(paint,X,Y-1));
            Assert.AreSame(enemy,View(X,Y-1).Owner);
            Assert.AreSame(root,paint.At(X,Y));
            Breeze(LeafAt(paint,X,Y-1));
            var leaves=paint.Renderer.transform.parent.Find("Foreground branches").GetComponent<Tilemap>();
            var cell=new Vector3Int(X,Zone.Height-Y,0);
            Assert.Greater(leaves.GetColor(cell).a,.8f,"Creatures still have cover");
            Assert.True(zone.RemoveEntity(enemy));
            var player=Add("Player",X,Y-1);
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(top,LeafAt(paint,X,Y-1));
            Assert.Less(leaves.GetColor(cell).a,.25f,"Keep the player's outline clear");
            Assert.True(zone.RemoveEntity(player));
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreEqual(1f,leaves.GetColor(cell).a);
            Assert.AreSame(root,paint.At(X,Y));
            Assert.AreSame(top,LeafAt(paint,X,Y-1));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(LeafAt(paint,X,Y-1),"An unseen tree cannot lend a branch.");
            zone.GetCell(X,Y).IsVisible=true;
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y);paint.Step();
            for(int dx=-1;dx<=1;dx++) Assert.IsNull(LeafAt(paint,X+dx,Y-1));
        }

        [Test] public void GroveWindMovesIntoTheGapWhenOneOfTwoTreesFalls()
        {
            for(int dx=-1;dx<=3;dx++)
            for(int dy=-1;dy<=0;dy++)Add("Grass",X+dx,Y+dy);
            var left=Add("Tree");
            var right=Add("Tree",X+2,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var conflict=LeafAt(paint,X+1,Y-1);
            var east=LeafAt(paint,X+2,Y-1);
            var west=LeafAt(paint,X,Y-1);
            Assert.True(zone.RemoveEntity(left));paint.Dirty(X,Y);paint.Step();
            bool lostWest=conflict!=LeafAt(paint,X+1,Y-1);
            Assert.AreEqual(lostWest,east!=LeafAt(paint,X+2,Y-1));
            Assert.True(zone.AddEntity(left,X,Y));paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(conflict,LeafAt(paint,X+1,Y-1));
            Assert.AreSame(east,LeafAt(paint,X+2,Y-1));
            Assert.True(zone.RemoveEntity(right));paint.Dirty(X+2,Y);paint.Step();
            Assert.AreEqual(!lostWest,west!=LeafAt(paint,X,Y-1));
            Assert.AreEqual(!lostWest,conflict!=LeafAt(paint,X+1,Y-1));
        }

        [Test] public void GroveSummerTreeKeepsItsFruitAndShadeWhenFogHidesTheCrown()
        {
            var prior=TurnManager.Active;
            try
            {
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++) Add("Grass",X+dx,Y+dy);
                var tree=Add("Tree");
                tree.AddPart(new FruitingBoughPart {RootX=X,RootY=Y,Grove=zone.ZoneID});
                // Paint creates its own saved turn manager. Set summer after setup.
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                clock.AdvanceClock(RegionalWeather.WindowTicks*RegionalWeather.WindowsPerSeason);
                var compact=View().ForegroundTile;
                Assert.IsTrue(ShadePart.CoversFromAbove(zone,zone.GetCell(X,Y+1)));
                paint.Step();
                var tall=paint.At(X,Y);
                var shade=paint.GroundAt(X,Y+1);
                Assert.AreNotSame(compact,tall);
                Assert.IsNotNull(LeafAt(paint,X,Y-1));
                zone.GetCell(X,Y-1).IsVisible=false;
                paint.Dirty(X,Y-1);paint.Step();
                Assert.AreSame(compact,paint.At(X,Y));
                Assert.IsNull(LeafAt(paint,X-1,Y-1));
                Assert.AreSame(shade,paint.GroundAt(X,Y+1));
                zone.GetCell(X,Y-1).IsVisible=true;
                paint.Dirty(X,Y-1);paint.Step();
                Assert.AreSame(tall,paint.At(X,Y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [TestCase("PeatBog","water")]
        [TestCase("BrinePool","brine")]
        public void GrovePuddlesJoinAcrossRealShallowsAndRespectMixedLiquids(string name,string liquid)
        {
            for(int x=X;x<=X+1;x++)
            {
                Add("Grass",x,Y); Add(name,x,Y);
                zone.TileState.WriteCoating(x,Y,liquid,10);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var left=paint.GroundAt(X,Y);
            Assert.AreEqual("Peat Works relief",left?.sprite?.texture?.name);
            Assert.AreNotSame(left,paint.GroundAt(X+1,Y));
            Assert.IsNull(paint.MarkAt(X,Y));
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            var isolated=paint.GroundAt(X,Y);
            Assert.AreNotSame(left,isolated);
            zone.TileState.WriteCoating(X,Y,liquid=="water"?"brine":"water",10);
            paint.Dirty(X,Y);paint.Step();
            // Bare soil behind a mixture is on the same relief atlas as the pool.
            Assert.AreNotSame(isolated,paint.GroundAt(X,Y));
            Assert.IsNotNull(paint.MarkAt(X,Y));
        }
    }
}
