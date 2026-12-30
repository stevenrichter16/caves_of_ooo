using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(65),TestCase(-123)]
        public void TreadMeetsOnlyTheUsedLandingsAndCanBeNarrowerThanOneCell(int seed)
        {
            const int w=Zone.Width*16, h=Zone.Height*24;
            var map=WorldGenerator.Generate(seed);
            var atlas=new GrovelandsAtlas(map);
            var wear=new byte[w*h];
            int wild=0, thin=0, broad=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                if (!atlas.At(x,y).Current) continue;
                var p=GrovelandsCompositionPlan.Create(WorldMap.ToZoneID(x,y),seed,Formation.None,atlas);
                System.Array.Clear(wear,0,wear.Length);
                GroveImprint.WalkTrails(p,wear);
                int used=0;
                foreach (var e in new[]{p.West,p.North,p.South,p.East})
                {
                    bool across=e.X==0 || e.X==Zone.Width-1;
                    int u=e.X==0 ? 0 : e.X==Zone.Width-1 ? w-1 : e.X*16+8;
                    int v=e.Y==0 ? 0 : e.Y==Zone.Height-1 ? h-1 : e.Y*24+12;
                    int center=u+v*w;
                    int span=0;
                    for(int j=-48;j<=48;j++)
                        if (wear[center+j*(across ? w : 1)]>=178) span++;
                    if (e.Use==GrovelandsCompositionPlan.Traffic.None)
                    {
                        Assert.Zero(span,p.ZoneID);
                        continue;
                    }
                    used++;
                    Assert.GreaterOrEqual((int)wear[center],245,p.ZoneID);
                    if (e.Use==GrovelandsCompositionPlan.Traffic.Trace)
                    {
                        Assert.That(span,Is.InRange(8,15),p.ZoneID);
                        thin++;
                    }
                    if (e.Use==GrovelandsCompositionPlan.Traffic.Cart)
                    {
                        Assert.Greater(span,32,p.ZoneID);
                        broad++;
                    }
                }
                if (used==0 && GroveImprint.LocalUse(p)==GrovelandsCompositionPlan.Traffic.None)
                {
                    Assert.False(wear.Any(value=>value!=0),p.ZoneID);
                    wild++;
                }
            }
            Assert.Positive(wild);
            Assert.Positive(thin);
            Assert.Positive(broad);
        }

        [TestCase("Overworld.0.5.0",false)] // No trail
        [TestCase("Overworld.1.1.0",true)]  // Worn only inside the clearing
        [TestCase("Overworld.7.4.0",true)]  // Outside the shelves
        public void LocalWearStaysOffTheBordersAndReusesTheFloorTexture(string id,bool worn)
        {
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            Reveal(zone);
            var p=GrovelandsCompositionPlan.ForFloor(zone,manager.WorldSeed);
            Assert.True(p.Site.Current);
            const int width=Zone.Width*16,height=Zone.Height*24;
            var wear=new byte[width*height];
            GroveImprint.WalkTrails(p,wear);
            Assert.AreEqual(worn,wear.Any(value=>value>=178));
            for(int i=0;i<width;i++)
            {
                Assert.Zero((int)wear[i]);
                Assert.Zero((int)wear[wear.Length-1-i]);
            }
            for(int i=0;i<height;i++)
            {
                Assert.Zero((int)wear[i*width]);
                Assert.Zero((int)wear[i*width+width-1]);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var relief=(PeatWorksRelief)Read(env,"_peatWorks");
            var plate=relief.FloorPrint.Texture;
            var version=plate.updateCount;
            paint.Dirty(p.FocalX,p.FocalY);
            paint.Step();
            Assert.AreSame(plate,relief.FloorPrint.Texture);
            Assert.AreEqual(version,plate.updateCount);
        }

        [Test]
        public void GroveSoilHoldsStillAcrossStepsAndYieldsToWaterAndFog()
        {
            zone=Attach("Overworld.6.5.0");
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var relief=(PeatWorksRelief)Read(env,"_peatWorks");
            var plate=relief.FloorPrint.Texture;
            Assert.IsInstanceOf<ForestFloorTile>(paint.GroundAt(X,Y));
            Assert.AreEqual(16*Zone.Width,plate.width);
            Assert.AreEqual(24*Zone.Height,plate.height);
            Assert.AreEqual(FilterMode.Point,plate.filterMode);
            var version=plate.updateCount;
            const int slot=(Zone.Height-1-Y)*Zone.Width+X;
            byte Profile()=>((Color32[])Read(env,"windArt"))[slot].r;
            Assert.AreEqual(17,Profile(),"Moving grass above registered duff");
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(plate,relief.FloorPrint.Texture);
            Assert.AreEqual(version,plate.updateCount);
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            paint.Dirty(X,Y);paint.Step();
            Assert.Less(Profile(),16);
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.Zero(Profile());
            Assert.AreEqual(version,plate.updateCount);
        }

        [Test]
        public void GroveBankShowsOnlyTheDisclosedLowRoadWalker()
        {
            var previous=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                zone=manager.GetZone("Overworld.5.6.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                var ground=zone.Cells.Cast<Cell>().First(c=>ArchwayArt.BehindBank(c) && !c.BlocksMovement());
                var bank=zone.GetCell(ground.X,ground.Y+1);
                var deck=zone.GetCell(ground.X,ground.Y+1,WalkLevel.Upper);
                deck.Explored=deck.IsVisible=true;
                var player=Add("Player",ground.X,ground.Y);
                using var paint=new Paint(world,zone);
                paint.Step();
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                var material=(Material)Read(env,"groveBank");
                Assert.True(material);
                Vector4 Focus()
                {
                    env.FocusGrove(zone,player,null);
                    return material.GetVector("_Feet");
                }
                Assert.AreEqual(new Vector4(ground.X*16+8,(Zone.Height-1-ground.Y)*24,0,0),Focus());
                bank.IsVisible=false;
                Assert.Less(Focus().x,0);
                bank.IsVisible=true;
                ground.IsVisible=false;
                Assert.Less(Focus().x,0);
                ground.IsVisible=true;
                Assert.Greater(Focus().x,0);
                Assert.True(zone.RemoveEntity(player));
                Assert.Less(Focus().x,0);
                Assert.True(zone.AddEntity(player,deck.X,deck.Y,WalkLevel.Upper));
                Assert.Less(Focus().x,0);
            }
            finally { ArchwayArt.PlatformSetting=previous; }
        }

        [TestCase("Overworld.7.3.0","GroveRedGrowth")]
        [TestCase("Overworld.6.2.0","CompostRow")]
        public void GroveUpperGrowthStaysBeneathPassingActorsUntilRemovedOrHidden(string id,string blueprint)
        {
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            Reveal(zone);
            foreach (var c in zone.UpperCells) c.Explored=c.IsVisible=true;
            var plant=zone.GetReadOnlyEntities().First(e=>e.BlueprintName==blueprint &&
                zone.LevelOf(e)==WalkLevel.Upper && zone.GetEntityCell(e).GetTopVisibleObject()==e);
            var deck=zone.GetEntityCell(plant);
            var pos=new Vector3Int(deck.X,Zone.Height-1-deck.Y,0);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var objects=(Tilemap)Read(env,"upperObjects");
            var sprite=objects.GetSprite(pos);
            Assert.True(sprite);
            var player=content.Factory.CreateEntity("Player");
            env.SetFlatActorObserver((_,e,x,y)=>e==player);
            Assert.True(zone.AddEntity(player,deck.X,deck.Y,WalkLevel.Upper));
            Assert.AreSame(player,deck.GetTopVisibleObject());
            Sprite Refresh()
            {
                paint.Dirty(deck.X,deck.Y);
                paint.Step();
                return objects.GetSprite(pos);
            }
            Assert.AreSame(sprite,Refresh());
            deck.IsVisible=false;
            Assert.IsNull(Refresh());
            deck.IsVisible=true;
            Assert.AreSame(sprite,Refresh());
            Assert.True(zone.RemoveEntity(plant));
            Assert.IsNull(Refresh());
        }

        [Test]
        public void GroveWorkshopLeavesOnlyTheAnvilAfterPickup()
        {
            zone=Attach("Overworld.5.6.0");
            Add("Grass");
            Add("Grass",X+1,Y);
            Add("Grass",X+1,Y+1);
            var iron=Add("SmithAnvil");
            var hammer=Add("Warhammer",X+1,Y);
            var user=Add("Player",X+1,Y+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var block=paint.At(X,Y);
            var tool=paint.At(X+1,Y);
            Assert.NotNull(block);
            Assert.NotNull(tool);
            Assert.AreNotSame(block,tool);
            Assert.AreSame(block.sprite,relief.ResidentPortrait(zone,iron,X,Y,world));
            Assert.AreSame(tool.sprite,relief.ResidentPortrait(zone,hammer,X+1,Y,world));
            Assert.True(zone.GetCell(X,Y).BlocksMovement());
            Assert.False(zone.GetCell(X+1,Y).BlocksMovement());
            Assert.True(InventorySystem.Pickup(user,hammer,zone));
            paint.Dirty(X+1,Y);
            paint.Step();
            Assert.AreSame(block,paint.At(X,Y));
            Assert.AreNotSame(tool,paint.At(X+1,Y));
            Assert.IsNull(relief.ResidentPortrait(zone,hammer,X+1,Y,world));
            Assert.IsNull(zone.GetEntityCell(hammer));
        }

        [TestCase("Bedroll")]
        [TestCase("WaysiteNoteGatherer1")]
        [TestCase("WaysiteNoteGatherer2")]
        public void GroveCampUsesTheSameObjectForInspectionAndPickup(string blueprint)
        {
            zone=Attach("Overworld.5.0.0");
            Add("Grass");
            var thing=Add(blueprint);
            using var paint=new Paint(world,zone);
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var body=paint.At(X,Y);
            Assert.NotNull(body);
            Assert.AreSame(body.sprite,relief.ResidentPortrait(zone,thing,X,Y,world));
            Assert.True(zone.RemoveEntity(thing));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            Assert.IsNull(relief.ResidentPortrait(zone,thing,X,Y,world));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroveElderPlacementUsesBankClearanceAndIgnoresLooseBaskets(bool bank)
        {
            zone=Attach("Overworld.5.0.0");
            var tree=Add("Tree",6,9);
            Add("WovenBasket",6,8);
            if (bank)
            {
                var layout=new UpperLevelLayout();
                Assert.True(layout.TryAddSurface(8,8,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(8,9,8,8));
                Assert.True(zone.TryInstallUpperLevel(layout));
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            Assert.AreEqual(!bank,relief.HasElderSite);
            Assert.Contains(tree,zone.GetCell(6,9).Objects);
        }

        [Test]
        public void GroveSpringCanopiesDifferButNeverPutShadowInFog()
        {
            using var soil=new GroveImprint();
            var reference=GrovelandsCompositionPlan.Create("Overworld.6.3.0",65);
            soil.Prepare(reference,-1);
            byte At(int dx)=>soil.Canopy[(Zone.Height-1-reference.FocalY)*Zone.Width+reference.FocalX+dx];
            Assert.Greater(At(-8),At(2));
            var previous=soil.Canopy;
            reference=GrovelandsCompositionPlan.Create("Overworld.6.4.0",65);
            soil.Prepare(reference,-1);
            Assert.AreNotSame(previous,soil.Canopy);
            Assert.Less(At(-8),80);
            reference=GrovelandsCompositionPlan.Create("Overworld.6.5.0",65);
            soil.Prepare(reference,-1);
            Assert.Greater(At(12),At(1)+100);
            zone=Attach(reference.ZoneID);
            zone.GetCell(reference.FocalX+12,reference.FocalY).IsVisible=false;
            using var paint=new Paint(world,zone);
            paint.Step();
            var sky=paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth=(Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Assert.AreEqual(default(Color32),(Color32)depth.GetPixel(reference.FocalX+12,Zone.Height-1-reference.FocalY));
        }
    }
}
