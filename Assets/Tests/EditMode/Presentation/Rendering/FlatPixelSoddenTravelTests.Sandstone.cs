using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("StoneGolem", true)]
        [TestCase("StoneGolem", false)]
        [TestCase("Player", false)]
        public void SurfaceWaterLeavesTheDisclosedBodyReadable(string kind, bool damagedArmor)
        {
            EnterWoodland();
            zone = Attach("Overworld.16.5.3");
            Add("LimestoneFloor");
            Add("LimestoneFloor", X + 1, Y);
            var actor = Add(kind);
            using var paint = new Paint(world, zone);
            var position = new UnityEngine.Vector3Int(X, Zone.Height - 1 - Y, 0);
            var marks = (Tilemap)Read(paint.Renderer, "_tileStateTilemap");
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer, "_envSpriteRenderer");
            var overlay = (Tilemap)Read(env, "_overlayTilemap");
            paint.Step();
            var plain = paint.At(X, Y);
            if (kind == "StoneGolem") StringAssert.Contains("stone_golem", plain.name);
            if (damagedArmor) Assert.True(actor.ForceApplyEffect(new ShatterArmorEffect(), null, zone));
            Assert.True(actor.ForceApplyEffect(new WetEffect(), null, zone));
            paint.Dirty(X, Y);
            paint.Step();
            var body = paint.At(X, Y);
            var before = overlay.GetColor(position);
            var ground = paint.GroundAt(X, Y);
            Assert.NotNull(body);
            Assert.AreSame(actor, View().Owner);
            zone.TileState.WriteCoating(X, Y, "water", 6);
            string saved = zone.TileState.ToSaveString();
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(actor, View().Owner);
            Assert.AreSame(body, paint.At(X, Y));
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
            var matrix = marks.GetTransformMatrix(position);
            if (kind == "StoneGolem") Assert.AreEqual("Flat world glyph " + (int)'G', body.name);
            Assert.Greater(matrix.m00, 0f);
            Assert.Greater(matrix.m11, 0f);
            Assert.AreSame(ground, paint.GroundAt(X, Y));
            Assert.AreEqual(before, overlay.GetColor(position));
            Assert.AreEqual(saved, zone.TileState.ToSaveString());
            // The tilde has ink from y = 0 through y = 4 above center
            // on the 16 px/unit atlas. Keep that ink under the letter.
            Assert.GreaterOrEqual(matrix.m13 * 16, -12);
            Assert.LessOrEqual(matrix.m13 * 16 + 4 * matrix.m11, -8);

            Assert.True(zone.MoveEntity(actor, X + 1, Y));
            paint.Dirty(X, Y);
            paint.Dirty(X + 1, Y);
            paint.Step();
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
            Assert.AreEqual(UnityEngine.Matrix4x4.identity, marks.GetTransformMatrix(position));
            Assert.True(zone.TileState.RemoveCoating(X, Y, "water"));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.IsNull(paint.Mark);
        }

        [TestCase(1, "SandstoneFloor")]
        [TestCase(3, "LimestoneFloor")]
        [TestCase(5, "ShaleFloor")]
        public void SplashDoesNotReplaceTheRockUnderfoot(int depth, string kind)
        {
            EnterWoodland();
            zone = Attach("Overworld.16.5." + depth);
            var floor = Add(kind);
            using var paint = new Paint(world, zone);
            paint.Step();
            var ground = paint.GroundAt(X, Y);
            Assert.NotNull(ground);
            zone.TileState.WriteCoating(X, Y, "water", 6);
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
            Assert.AreSame(ground, paint.GroundAt(X, Y), "a splash is a layer over the floor");
            Assert.IsNull(paint.At(X, Y), "no fallback floor punctuation over the water");

            floor.GetPart<RenderPart>().BackgroundColor = "^R";
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreNotSame(ground, paint.GroundAt(X, Y), "respect custom surfaces");
            Assert.True(zone.RemoveEntity(floor));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreNotSame(ground, paint.GroundAt(X, Y), "no floor means no rock");
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
        }

        [TestCase("hidden")] [TestCase("out of sight")] [TestCase("never seen")]
        public void WaterNeverIdentifiesAnUnseenBody(string condition)
        {
            EnterWoodland();
            zone = Attach("Overworld.16.5.3");
            Add("LimestoneFloor");
            zone.TileState.WriteCoating(X, Y, "water", 6);
            var actor = Add("StoneGolem");
            using var paint = new Paint(world, zone);
            var marks = (Tilemap)Read(paint.Renderer, "_tileStateTilemap");
            paint.Step();
            if (condition == "hidden") actor.GetPart<RenderPart>().Visible = false;
            else if (condition == "out of sight") zone.GetCell(X, Y).IsVisible = false;
            else zone.GetCell(X, Y).Explored = false;
            paint.Dirty(X, Y);
            paint.Step();
            if (condition != "hidden")
            {
                Assert.IsNull(paint.Mark);
                return;
            }
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
            Assert.AreEqual(UnityEngine.Matrix4x4.identity, marks.GetTransformMatrix(new UnityEngine.Vector3Int(X, Zone.Height - 1 - Y, 0)));
            var submitted = paint.GroundAt(X, Y);
            Assert.True(zone.RemoveEntity(actor));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(submitted, paint.GroundAt(X, Y));
        }

        [TestCase("oil")] [TestCase("ice")] [TestCase("charge")]
        [TestCase("permanent")] [TestCase("mixed")] [TestCase("pool")]
        public void SplashPreservesOtherGroundRules(string condition)
        {
            EnterWoodland();
            zone = Attach("Overworld.16.5.3");
            Add("LimestoneFloor");
            Add("StoneGolem");
            using var paint = new Paint(world, zone);
            paint.Step();
            var floor = paint.GroundAt(X, Y);
            var marks = (Tilemap)Read(paint.Renderer, "_tileStateTilemap");
            var pos = new UnityEngine.Vector3Int(X, Zone.Height - 1 - Y, 0);
            if (condition == "pool") Add("WaterPuddle");
            zone.TileState.WriteCoating(X, Y, condition is "oil" or "ice" ? condition : "water",
                condition is "permanent" or "pool" ? ZoneTileState.Permanent : 6);
            if (condition == "charge") zone.TileState.AddCharge(X, Y, 1);
            if (condition == "mixed") zone.TileState.WriteCoating(X, Y, "oil", 3);
            string before = zone.TileState.ToSaveString();
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreNotSame(floor, paint.GroundAt(X, Y));
            Assert.AreEqual(before, zone.TileState.ToSaveString());
            if (condition == "pool")
            {
                StringAssert.StartsWith("Underbank pool ", paint.GroundAt(X, Y).name);
                Assert.IsNull(paint.Mark, "a real pool already depicts its own water");
                return;
            }
            Assert.AreSame(CP437TilesetGenerator.GetTile('~'), paint.Mark);
            Assert.Less(marks.GetTransformMatrix(pos).m13, 0);
            if (condition != "charge") return;
            Assert.True(zone.TileState.RemoveCoating(X, Y, "water"));
            zone.TileState.AddCharge(X, Y, 2);
            paint.Dirty(X, Y);
            paint.Step();
            Assert.AreSame(CP437TilesetGenerator.GetTile('*'), paint.Mark);
            Assert.AreEqual(UnityEngine.Matrix4x4.identity, marks.GetTransformMatrix(pos));
        }

        void UnderWoodland()
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.1");
            Assert.True(FlatPixelShallowCavesCatalog.IsSupportedZone(zone));
        }

        [TestCase("Wall")] [TestCase("SandstoneWall")]
        [TestCase("Rubble")] [TestCase("Stalagmite")] [TestCase("GlowQuartzVein")]
        [TestCase("StairsDown")] [TestCase("StairsUp")]
        public void SandstoneSubjectHasTheSameBodyInExamineAndOnTheFloor(string blueprint)
        {
            UnderWoodland();
            if(blueprint!="SandstoneWall") Add("SandstoneFloor");
            var thing=Add(blueprint);
            var source=View();
            Assert.AreSame(thing,source.Owner);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var frame=paint.At(X,Y);
            Assert.AreNotSame(source.ForegroundTile,frame);
            StringAssert.StartsWith("Underbank ",frame.sprite.name);
            Assert.True(env.TryGetFlatSubjectSprite(zone,thing,X,Y,out var sprite,out _));
            Assert.AreSame(frame.sprite,sprite);
            Assert.AreEqual(source.BlocksMovement,View().BlocksMovement);
            Assert.True(zone.RemoveEntity(thing));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
            // Detached subjects can still have a generic item portrait.
            if(env.TryGetFlatSubjectSprite(zone,thing,X,Y,out var detached,out _))
                Assert.AreNotSame(frame.sprite,detached);
        }

        [TestCase("LimestoneWall")] [TestCase("Rubble")] [TestCase("Stalagmite")]
        [TestCase("StairsDown")] [TestCase("StairsUp")] [TestCase("OreCache")]
        public void LimestoneImagesAgreeInTheCaveAndOnExamine(string blueprint)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5.3");
            if(blueprint!="LimestoneWall") Add("LimestoneFloor");
            var thing=Add(blueprint);
            var source=View();
            Assert.AreSame(thing,source.Owner);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var frame=paint.At(X,Y);
            Assert.AreNotSame(source.ForegroundTile,frame);
            Assert.True(env.TryGetFlatSubjectSprite(zone,thing,X,Y,out var sprite,out _));
            Assert.AreSame(frame.sprite,sprite);
            Assert.AreEqual(source.BlocksMovement,View().BlocksMovement);
        }

        [TestCase(3)] [TestCase(4)]
        public void LimestoneDistinguishesAllStagesWithoutUploadingMist(int depth)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5."+depth);
            var rock=Add("LimestoneWall").GetPart<DestructiblePart>();
            Add("LimestoneFloor",X,Y+1);
            Add("Player",X,Y+1);
            var floor=View(X,Y+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var stages=new System.Collections.Generic.HashSet<Tile>();
            var uploads=EnvironmentSpriteRenderer.Perf.FogUploads;
            foreach(int hp in new[]{35,34,25,17,8,3})
            {
                rock.HP=hp;
                paint.Dirty(X,Y);paint.Step();
                Assert.True(stages.Add(paint.At(X,Y)),"Repeated wall at "+hp);
                Assert.AreEqual(uploads,EnvironmentSpriteRenderer.Perf.FogUploads);
            }
            Assert.AreNotSame(floor.GroundTile,paint.GroundAt(X,Y+1));
            Assert.AreNotSame(floor.ForegroundTile,paint.At(X,Y+1));
            Assert.NotNull(paint.DecorationAt(X,Y+1));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y+1));
        }

        [TestCase("Wall")] [TestCase("SandstoneWall")] [TestCase("LimestoneWall")]
        public void SandstoneCracksClearAndNeighborsCloseAfterBreaking(string kind)
        {
            UnderWoodland();
            if (kind=="LimestoneWall") zone=Attach("Overworld.16.5.3");
            var wall=Add(kind);
            var health=wall.GetPart<DestructiblePart>();
            var side=Add(kind,X+1,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var good=paint.At(X,Y);
            var joined=paint.At(X+1,Y);
            health.HP=health.MaxHP/2;
            paint.Dirty(X,Y);paint.Step();
            var cracked=paint.At(X,Y);
            Assert.AreNotSame(good,cracked);
            health.HP=1;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(cracked,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            var memory=paint.At(X,Y);
            var end=paint.At(X+1,Y);
            Assert.AreNotSame(joined,end);
            health.HP=health.MaxHP;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(memory,paint.At(X,Y));
            Assert.AreSame(end,paint.At(X+1,Y));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(good,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(wall));Add("Rubble");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(end,paint.At(X+1,Y));
            Assert.AreSame(side,View(X+1,Y).Owner);
            Assert.False(View().BlocksMovement);
        }

        [TestCase("Wall")] [TestCase("SandstoneWall")]
        public void SandstoneActualStrikesRepaintWithoutWalking(string kind)
        {
            UnderWoodland();
            var wall=Add(kind);
            var hp=wall.GetPart<DestructiblePart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var good=paint.At(X,Y);
            DestructionSystem.Damage(wall,1,null,zone);
            paint.Step();
            var cracked=paint.At(X,Y);
            Assert.AreNotSame(good,cracked,"first chip must show before the player moves");
            DestructionSystem.Damage(wall,hp.HP+hp.Hardness-1,null,zone);
            paint.Step();
            Assert.AreEqual(1,hp.HP);
            Assert.AreNotSame(cracked,paint.At(X,Y));
            Assert.AreNotSame(good,paint.At(X,Y));
        }

        [Test] public void SandstoneChestKeepsTheDisguiseAndHidesLocksAndContents()
        {
            UnderWoodland();
            var ordinary=Add("Chest");
            Add("LockedChest",X+1,Y);
            Add("MimicChest",X+2,Y);
            var ore=Add("OreCache",X+3,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var box=paint.At(X,Y);
            Assert.AreNotSame(View().ForegroundTile,box);
            Assert.AreSame(box,paint.At(X+1,Y));
            Assert.AreSame(box,paint.At(X+2,Y));
            Assert.AreNotSame(box,paint.At(X+3,Y));
            Assert.AreNotSame(View(X+3,Y).ForegroundTile,paint.At(X+3,Y));
            Assert.AreSame(ore,View(X+3,Y).Owner);
            Assert.True(ordinary.GetPart<ContainerPart>().AddItem(content.Factory.CreateEntity("Sack")));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(box,paint.At(X,Y));
        }

        [TestCase("Wall",40,30,20,10,4)]
        [TestCase("SandstoneWall",30,22,15,7,3)]
        public void SandstoneEveryDamageBandRepaintsOnlyAfterItIsReached(
            string kind,int full,int threeQuarters,int half,int quarter,int tenth)
        {
            UnderWoodland();
            var wall=Add(kind);
            var hp=wall.GetPart<DestructiblePart>();
            Assert.AreEqual(full,hp.MaxHP);
            using var paint=new Paint(world,zone);
            paint.Step();
            var stages=new System.Collections.Generic.HashSet<Tile> {paint.At(X,Y)};
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var last=paint.At(X,Y);
            for(int remaining=full-1;remaining>0;remaining--)
            {
                DestructionSystem.Damage(wall,1,null,zone);
                paint.Step();
                Assert.AreEqual(remaining,hp.HP);
                var current=paint.At(X,Y);
                if(remaining==full-1 || remaining==threeQuarters || remaining==half
                    || remaining==quarter || remaining==tenth)
                {
                    Assert.IsTrue(stages.Add(current),kind+" has no distinct stage at "+remaining);
                    Assert.True(env.TryGetFlatSubjectSprite(zone,wall,X,Y,out var sprite,out _));
                    Assert.AreSame(current.sprite,sprite);
                }
                else Assert.AreSame(last,current);
                Assert.True(zone.GetCell(X,Y).BlocksMovement());
                last=current;
            }
            Assert.AreEqual(6,stages.Count);
            hp.HP=full;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(last,paint.At(X,Y));
        }

        [Test] public void SandstoneCaveWalkHasAStableFloorAndNoCoverLeak()
        {
            UnderWoodland();
            Add("SandstoneFloor");var stair=Add("StairsUp");
            Add("SandstoneFloor",X+1,Y);
            var walker=Add("Player",X+1,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var floor=paint.GroundAt(X,Y);
            var step=paint.At(X,Y);
            Assert.AreNotSame(View().GroundTile,floor);
            Assert.AreNotSame(View(X+1,Y).ForegroundTile,paint.At(X+1,Y));
            Assert.True(zone.MoveEntity(walker,X,Y));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(walker,View().Owner);
            Assert.AreNotSame(step,paint.At(X,Y));
            Assert.AreSame(floor,paint.GroundAt(X,Y));
            Assert.True(zone.MoveEntity(walker,X+1,Y));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(stair,View().Owner);
            Assert.AreSame(step,paint.At(X,Y));
            zone.TileState.AddCharge(X,Y,1);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(floor,paint.GroundAt(X,Y));
            Assert.NotNull(paint.Mark);
        }

        [TestCase("Wall")] [TestCase("Stalagmite")] [TestCase("GlowQuartzVein")]
        public void SandstoneDoesNotBorrowHiddenOrCustomFaces(string kind)
        {
            UnderWoodland();
            Add("SandstoneFloor");
            var thing=Add(kind);
            var render=thing.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var body=paint.At(X,Y);
            render.VisualID="someone else's face";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(View().ForegroundTile,paint.At(X,Y));
            Assert.AreNotSame(body,paint.At(X,Y));
            render.VisualID=null;
            render.Visible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            Assert.IsNull(paint.DecorationAt(X,Y));
        }

        [TestCase(1,"Sandstone")] [TestCase(3,"Limestone")] [TestCase(4,"Limestone")]
        public void SandstoneShadeRespectsSightAndOtherBiomes(int depth,string stone)
        {
            EnterWoodland();
            zone=Attach("Overworld.16.5."+depth);
            Add(stone+"Floor");
            var wall=Add(stone+"Wall",X,Y-1);
            using(var paint=new Paint(world,zone))
            {
                paint.Step();
                Assert.NotNull(paint.DecorationAt(X,Y));
                var render=wall.GetPart<RenderPart>();
                render.VisualID="custom";
                paint.Dirty(X,Y-1);paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y));
                render.VisualID=null;
                paint.Dirty(X,Y-1);paint.Step();
                Assert.NotNull(paint.DecorationAt(X,Y));
                zone.GetCell(X,Y-1).IsVisible=false;
                paint.Dirty(X,Y-1);paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y));
            }
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=Attach("Overworld.0.9."+depth);
            Assert.AreNotEqual(BiomeType.Sodden,manager.WorldMap.GetBiome(0,9));
            Add(stone+"Floor");Add("StairsUp");
            using var away=new Paint(world,zone);
            away.Step();
            Assert.AreSame(View().GroundTile,away.GroundAt(X,Y));
            Assert.AreSame(View().ForegroundTile,away.At(X,Y));
        }

        [Test] public void SandstoneRubbleIsVariedAndTheVeinNeverSurvivesHarvestOrFog()
        {
            UnderWoodland();
            var vein=Add("GlowQuartzVein");
            for (int i=1;i<=8;i++) Add("Rubble",X+i,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var body=paint.At(X,Y);
            var piles=new System.Collections.Generic.HashSet<Tile>();
            for(int i=1;i<=8;i++) piles.Add(paint.At(X+i,Y));
            Assert.GreaterOrEqual(piles.Count,3);
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            cell.Explored=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.At(X,Y));
            cell.IsVisible=cell.Explored=true;
            vein.GetPart<HarvestablePart>().Harvested=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(View().ForegroundTile,paint.At(X,Y));
        }
    }
}
