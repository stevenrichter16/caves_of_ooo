using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class ScouredCampTests : FiftyWorldFixture
    {
        const int Window=RegionalWeather.WindowTicks, Year=Window*RegionalWeather.CycleWindows;
        const int Shower=Year+41*Window;
        const string Basin="Overworld.17.13.0";
        OverworldZoneManager world;
        Entity jar;
        int x,y;

        [SetUp] public void Visit()
        {
            world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(Basin);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells)c.IsVisible=c.Explored=true;
            jar=Zone.GetReadOnlyEntities().First(o=>o.GetIntProperty("BeatingTrace")==5);
            var at=Zone.GetEntityCell(jar);
            x=at.X;y=at.Y;
            Assert.True(Zone.AddEntity(Actor,x-1,y+1));
            Assert.True(RegionalWeather.At(65,BiomeType.Beating,Shower,1).Raining);
        }

        InventoryAction[] Finds()=>CellMenu(x,y).Where(a=>a.Name=="RecoverBuriedFlask").ToArray();
        InventoryAction Find()
        {
            var rows=Finds();
            Assert.AreEqual(1,rows.Length,"One physical flask under the sherds");
            return rows[0];
        }

        [Test] public void FirstDryWindOffersEarlyRecoveryAndLaterWindNeedsNoTool()
        {
            Assert.IsEmpty(Finds());
            Clock.AdvanceClock(Shower);
            Assert.IsEmpty(Finds());
            Clock.AdvanceClock(Window);
            Assert.True(Find().IsDisabled);
            Assert.That(Find().Display,Does.Contain("scrap"));
            Clock.AdvanceClock(Window);
            var take=Find();
            Assert.False(take.IsDisabled);
            Assert.True(ChooseRow(take,x,y));
            var flask=Pack.Objects.Single(o=>o.BlueprintName=="TonicFlask").GetPart<LiquidVesselPart>();
            Assert.AreEqual(4,flask.Capacity);Assert.AreEqual(0,flask.Volume);
            Assert.IsEmpty(Finds());
            Assert.False(Act(jar,take.Command));
            Clock.AdvanceClock(Year);
            world.UnloadZone(Basin);
            Assert.AreSame(Zone,world.GetZone(Basin));
            Assert.IsEmpty(Finds());Assert.AreEqual(1,Count("TonicFlask"));
        }

        [Test] public void EarlyScrapeSpendsTheSameFindAndKeepsTheScraper()
        {
            Carry("Scraper");
            Clock.AdvanceClock(Shower+Window);
            var row=Find();
            Assert.True(ChooseRow(row,x,y));
            Clock.AdvanceClock(Window);
            Assert.IsEmpty(Finds());
            Assert.AreEqual(1,Count("Scraper"));Assert.AreEqual(1,Count("TonicFlask"));
        }

        [Test] public void NoRecoveryFromStaleOfferNewSandHiddenGroundOrFullPack()
        {
            Carry("Scraper");
            Clock.AdvanceClock(Shower+Window);
            var early=Find();
            Clock.AdvanceClock(Window);
            Assert.False(Act(jar,early.Command));
            var key=Find().Command;
            var at=Zone.GetCell(x,y);
            at.IsVisible=false;Assert.False(Act(jar,key));at.IsVisible=true;
            Pack.MaxWeight=Pack.GetCarriedWeight();
            Assert.True(Find().IsDisabled);Assert.False(Act(jar,key));
            Pack.MaxWeight+=10;
            var floor=at.Objects.Single(o=>o.BlueprintName=="Sand");
            Assert.True(Zone.RemoveEntity(floor));Place("Sand",x,y);
            Assert.IsEmpty(Finds());Assert.False(Act(jar,key));Assert.AreEqual(0,Count("TonicFlask"));
        }

        [Test] public void RecoveryCannotFollowAMovedJarOrUseAReplacedScraper()
        {
            var tool=Carry("Scraper");
            Clock.AdvanceClock(Shower+Window);
            string key=Find().Command;
            Assert.True(Pack.RemoveObject(tool));
            Assert.True(Find().IsDisabled);Assert.False(Act(jar,key));
            Carry("Scraper");
            Assert.False(Act(jar,key));
            string fresh=Find().Command;
            Assert.True(Zone.MoveEntity(jar,x-1,y));
            Assert.False(Act(jar,fresh));
            Assert.AreEqual(0,Count("TonicFlask"));
        }

        [Test] public void OldCampIsNotRebuiltAfterRemovalOfTheSherds()
        {
            Clock.AdvanceClock(Shower+2*Window);
            Assert.True(ChooseRow(Find(),x,y));
            Assert.True(Zone.RemoveEntity(jar));
            var retention=typeof(ScouredCampPart).Assembly.GetType("CavesOfOoo.Core.BeatingWildGround",true);
            var method=retention.GetMethod("Retain",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.True((bool)method.Invoke(null,new object[]{world,Basin}));
            world.UnloadZone(Basin);
            Assert.AreSame(Zone,world.GetZone(Basin));
            Assert.IsEmpty(Finds());
        }

        [Test] public void RainBuriesAnUntakenFlaskAndNextYearsSandCanBeDeeper()
        {
            Clock.AdvanceClock(Shower-Window);
            var prior=Find();
            Clock.AdvanceClock(Window);
            Assert.IsEmpty(Finds());Assert.False(Act(jar,prior.Command));
            Clock.AdvanceClock(2*Window);
            Assert.False(Find().IsDisabled);
            Clock.AdvanceClock(Year);
            Assert.True(Find().IsDisabled);
            Clock.AdvanceClock(Window);
            Assert.False(Find().IsDisabled);
        }

        [Test] public void NoWindfallAtAnIsolatedJarOrTheTenthFire()
        {
            var bind=typeof(ScouredCampPart).GetMethod("Bind",BindingFlags.Static|BindingFlags.NonPublic);
            var other=Place("Rubble",x-1,y+2);
            other.SetIntProperty("BeatingTrace",5);
            bind.Invoke(null,new object[]{world,Zone});
            Assert.False(other.HasPart<ScouredCampPart>());
            Assert.AreEqual(1,Zone.GetReadOnlyEntitiesWithPart<ScouredCampPart>().Count);
            var protectedSite=world.GetZone(OverworldZoneManager.TenthFireZoneID);
            bind.Invoke(null,new object[]{world,protectedSite});
            Assert.IsEmpty(protectedSite.GetReadOnlyEntitiesWithPart<ScouredCampPart>());
        }

        [Test] public void RollbackReturnsTheFlaskToTheSameDrift()
        {
            Clock.AdvanceClock(Shower+2*Window);
            string key=Find().Command;
            var tx=new InventoryTransaction();
            var e=GameEvent.New("InventoryAction");
            try
            {
                e.SetParameter("Actor",(object)Actor);e.SetParameter("Zone",(object)Zone);
                e.SetParameter("Item",(object)jar);e.SetParameter("Command",key);
                e.SetParameter("InventoryTransaction",(object)tx);jar.FireEvent(e);
                Assert.True(e.Handled);Assert.AreEqual(1,Count("TonicFlask"));Assert.IsEmpty(Finds());
            }
            finally {e.Release();tx.Rollback();}
            Assert.AreEqual(0,Count("TonicFlask"));Assert.AreEqual(key,Find().Command);
        }

        [Test] public void OneCachedSheetShowsStopperThenVesselThenEmptyHollow()
        {
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            using var art=new FlatPixelGreyboxCatalog();
            var type=typeof(FlatPixelGreyboxCatalog).Assembly.GetType("CavesOfOoo.Rendering.BeatingRelief",true);
            using var relief=(System.IDisposable)System.Activator.CreateInstance(type,flags,null,new object[]{null},null);
            type.GetMethod("Begin",flags).Invoke(relief,new object[]{Zone,true});
            Assert.True(art.TryResolvePresentation(Zone,x,y,out var frame));
            Assert.AreSame(jar,frame.Owner);
            Tile Portrait()=>(Tile)type.GetMethod("Portrait",flags).Invoke(relief,new object[]{Zone,x,y,frame});
            var ordinary=Portrait();
            Clock.AdvanceClock(Shower+Window);
            var early=Portrait();
            Assert.AreNotSame(ordinary,early);
            Assert.AreSame(early,Portrait());
            var anim=new TileAnimationData();
            Assert.True(early.GetTileAnimationData(default,null,ref anim));
            Assert.Greater(anim.animatedSprites.Distinct().Count(),2);
            Clock.AdvanceClock(Window);
            var open=Portrait();
            Assert.AreNotSame(early,open);
            Assert.True(ChooseRow(Find(),x,y));
            var empty=Portrait();
            Assert.AreNotSame(empty,open);
            Assert.AreNotSame(ordinary,empty);
            Assert.AreSame(open.sprite.texture,empty.sprite.texture);
        }
    }
}
