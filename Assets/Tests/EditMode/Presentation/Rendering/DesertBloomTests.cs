using System.Reflection;
using UnityEngine.Tilemaps;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesertBloomTests : FiftyWorldFixture
    {
        const int W=RegionalWeather.WindowTicks, Year=W*RegionalWeather.CycleWindows;
        const string Site="Overworld.17.13.0";
        OverworldZoneManager world;
        Entity bush;
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Static;
        const BindingFlags Instance=BindingFlags.NonPublic|BindingFlags.Instance;
        static MethodInfo Shoot(string method)=>typeof(RainShootPart).GetMethod(method,Hidden);
        int x,y;
        InventoryAction[] Tips() => CellMenu(x,y).Where(a=>a.Name=="PickRainShoot").ToArray();
        InventoryAction Tip()
        {
            var actions=Tips();
            Assert.AreEqual(1,actions.Length,"Standing beside an intact saltbriar");
            return actions[0];
        }
        [SetUp] public void Enter()
        {
            world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(Site);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            foreach(var cell in Zone.Cells)cell.IsVisible=cell.Explored=true;
            bush=Zone.GetReadOnlyEntities().First(o=>o.BlueprintName=="Saltbriar");
            var at=Zone.GetEntityCell(bush);
            x=at.X;y=at.Y;
            Assert.True(Zone.AddEntity(Actor,x,y+1));
        }

        [Test] public void MenuSeparatesClippingFromRemovingTheWholePlant()
        {
            Clock.AdvanceClock(Year+3*W);
            var cut=CellMenu(x,y).Single(a=>a.Command=="Harvest");
            Assert.That(cut.Display,Does.Contain("whole"));
            Assert.That(cut.Hint,Does.Contain("removes"));
            Assert.That(Tip().Hint,Does.Contain("sprig"));
        }

        [Test] public void HarvestWithoutClippingAlsoSurvivesUnload()
        {
            Assert.True(Act(bush,"Harvest"));
            var retention=typeof(RainShootPart).Assembly.GetType("CavesOfOoo.Core.BeatingWildGround",true);
            Assert.True((bool)retention.GetMethod("Retain",Hidden).Invoke(null,new object[]{world,Site}));
            world.UnloadZone(Site);
            Assert.AreSame(Zone,world.GetZone(Site));
            Assert.False(Zone.GetCell(x,y).Objects.Any(o=>o.BlueprintName=="Saltbriar"));
        }

        [Test] public void UnseenOrTransplantedRootsNeverOfferTheirOriginalPicking()
        {
            var key=Tip().Command;
            var origin=Zone.GetCell(x,y);
            Assert.True(Zone.MoveEntity(bush,x,y+1));
            Assert.False(Act(bush,key));
            Assert.True(Zone.MoveEntity(bush,x,y));
            var soil=origin.Objects.Single(o=>o.BlueprintName=="Sand");
            Assert.True(Zone.RemoveEntity(soil));
            Assert.False(Act(bush,key));Assert.IsEmpty(Tips());
            Assert.True(Zone.AddEntity(Factory.CreateEntity("Sand"),x,y));
            Assert.False(Act(bush,key));Assert.IsEmpty(Tips());
            Assert.AreEqual(0,Count("SaltbriarSprig"));
        }

        [Test] public void NoBloomAtTheTenthFireOrInAnAuthoredVillage()
        {
            foreach(string id in new[]{OverworldZoneManager.TenthFireZoneID,WorldMap.StartingZoneID})
            {
                var site=world.GetZone(id);
                var shrub=Factory.CreateEntity("Saltbriar");
                Assert.True(site.AddEntity(shrub,7,7));
                Shoot("Bind").Invoke(null,new object[]{world,site});
                Assert.IsEmpty(site.GetReadOnlyEntitiesWithPart<RainShootPart>());
            }
        }

        [Test] public void NaturalSecondRainAndClockAloneDriveEveryAnimationStage()
        {
            using var art=new FlatPixelGreyboxCatalog();
            var type=typeof(FlatPixelGreyboxCatalog).Assembly.GetType("CavesOfOoo.Rendering.BeatingRelief",true);
            var relief=(System.IDisposable)System.Activator.CreateInstance(type,Instance,null,new object[]{null},null);
            try
            {
                type.GetMethod("Begin",Instance).Invoke(relief,new object[]{Zone,true});
                Assert.True(art.TryResolvePresentation(Zone,x,y,out var frame));
                Assert.AreSame(bush,frame.Owner);
                Tile Portrait()=>(Tile)type.GetMethod("Portrait",Instance).Invoke(relief,new object[]{Zone,x,y,frame});
                var tender=Portrait();
                Assert.AreEqual("SeasonalStandTile",tender.GetType().Name);
                Assert.AreSame(tender,Portrait());
                Clock.AdvanceClock(Year);
                var buds=Portrait();
                Assert.AreNotSame(tender,buds);
                Clock.AdvanceClock(3*W);
                var flower=Portrait();
                Assert.NotNull(flower);
                var anim=new TileAnimationData();
                Assert.True(flower.GetTileAnimationData(default,null,ref anim));
                Assert.Greater(anim.animatedSprites.Distinct().Count(),1);
                Assert.AreNotSame(buds,flower);
                Assert.AreSame(tender.sprite.texture,flower.sprite.texture);
                Clock.AdvanceClock(W);
                var ripe=Portrait();
                Assert.AreNotSame(flower,ripe);
                Assert.True(Act(bush,Tip().Command));
                var bare=Portrait();
                Assert.AreNotSame(ripe,bare);Assert.False(bare.GetTileAnimationData(default,null,ref anim));
                Zone.GetCell(x,y).IsVisible=false;
                Assert.AreNotSame(bare,Portrait());
                relief.Dispose();relief=null;
                Assert.True(flower==null && tender==null && bare==null);
            }
            finally {relief?.Dispose();}
        }

        [Test] public void AnotherShowerDoesNotMakeAnUnpickedFruitLastForever()
        {
            Clock.AdvanceClock(Year+5*W);
            var key=Tip().Command;
            Assert.That(Tip().Display,Does.Contain("ember-fruit"));
            Clock.AdvanceClock(W);
            Assert.IsEmpty(Tips());Assert.False(Act(bush,key));
            Assert.True(Act(bush,"Harvest"));
            Assert.AreEqual(0,Count("EmberFruit"));
        }

        [Test] public void RainFrequencyAndBasinVariation()
        {
            var rare=(System.Func<int,int,int,int,bool>)Shoot("BloomYear").CreateDelegate(typeof(System.Func<int,int,int,int,bool>));
            int blooms=0;
            for(int seed=0;seed<256;seed++)
            {
                Assert.AreEqual(2,RegionalWeather.CountRainWindows(seed,BiomeType.Beating,0,RegionalWeather.WindowsPerSeason));
                for(int year=1;year<=8;year++)
                    if(rare(seed,17,13,year))blooms++;
            }
            Assert.That(blooms,Is.InRange(260,430));
        }

        [Test] public void ClipKeepsTheRootButDoesNotRefillWithTheSecondShower()
        {
            Assert.True(RegionalWeather.IsRainWindow(65,BiomeType.Beating,0));
            var row=Tip();
            Assert.That(row.Display,Does.Contain("sprig"));
            Assert.True(ChooseRow(row,x,y));
            Assert.AreEqual(1,Count("SaltbriarSprig"));
            Assert.False(Act(bush,row.Command));
            Clock.AdvanceClock(3*W);
            Assert.IsEmpty(Tips());
            Assert.True(Act(bush,"Harvest"));
            Assert.IsNull(Zone.GetEntityCell(bush));
            Assert.That(Count("SaltbriarSprig"),Is.InRange(2,3));
            Assert.IsEmpty(Tips());
        }

        [Test] public void NoActionInDryGapOrAfterSeasonAndNoBankingMissedYears()
        {
            Clock.AdvanceClock(2*W);Assert.IsEmpty(Tips());
            Clock.AdvanceClock(W);var old=Tip();
            Clock.AdvanceClock(Year/4);Assert.IsEmpty(Tips());
            Clock.AdvanceClock(Year*8-Year/4);
            Assert.False(Act(bush,old.Command));Assert.True(Act(bush,Tip().Command));
            Assert.IsEmpty(Tips());Assert.AreEqual(1,Count("SaltbriarSprig"));
        }

        [TestCase(false)][TestCase(true)]
        public void LeaveTheFlowersForOneRealHeatingIngredient(bool clip)
        {
            Clock.AdvanceClock(Year+3*W);
            var flowers=Tip();
            Assert.That(flowers.Hint,Does.Contain("ember-fruit"));
            if(clip)Assert.True(Act(bush,flowers.Command));
            Clock.AdvanceClock(W);
            Assert.False(Act(bush,flowers.Command));
            if(!clip)
            {
                var fruit=Tip();
                Assert.That(fruit.Display,Does.Contain("ember-fruit"));
                Assert.True(ChooseRow(fruit,x,y));
                Assert.AreEqual("heat:1, sweet:1",Pack.Objects.Single(o=>o.BlueprintName=="EmberFruit").GetPart<ReagentPart>().PropertiesRaw);
            }
            Assert.AreEqual(clip?1:0,Count("SaltbriarSprig"));
            Assert.AreEqual(clip?0:1,Count("EmberFruit"));
            Assert.IsEmpty(Tips());
        }

        [Test] public void NoStalePicksThroughFogOrAfterMovingOrCuttingDownThePlant()
        {
            var row=Tip();
            var at=Zone.GetCell(x,y);at.IsVisible=false;Assert.False(Act(bush,row.Command));
            at.IsVisible=true;
            var hp=bush.GetPart<DestructiblePart>();
            hp.HP=0;Assert.False(Act(bush,row.Command));hp.HP=hp.MaxHP;
            Pack.MaxWeight=Pack.GetCarriedWeight();
            Assert.True(Tip().IsDisabled);Assert.False(Act(bush,row.Command));
            Pack.MaxWeight+=10;
            Assert.True(Act(bush,"Harvest"));Assert.False(Act(bush,row.Command));
        }

        [Test] public void CancellingAtThePackRestoresTheSameBud()
        {
            var key=Tip().Command;
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)bush);ev.SetParameter("Command",key);
                ev.SetParameter("InventoryTransaction",(object)tx);bush.FireEvent(ev);
                Assert.True(ev.Handled);Assert.AreEqual(1,Count("SaltbriarSprig"));Assert.IsEmpty(Tips());
            }
            finally {ev.Release();tx.Rollback();}
            Assert.AreEqual(0,Count("SaltbriarSprig"));Assert.AreEqual(key,Tip().Command);
        }
    }
}
