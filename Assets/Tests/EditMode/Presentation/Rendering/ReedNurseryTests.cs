using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class ReedNurseryTests : FiftyWorldFixture
    {
        int X;
        const int Y=9;
        const string Works=SoddenDistrictPlan.WorksZoneID;
        const int Window=RegionalWeather.WindowTicks;
        const int Year=RegionalWeather.CycleWindows*Window;
        OverworldZoneManager world;
        HaulingContentScope scope;
        Entity reeds;

        void Reach()
        {
            scope=new HaulingContentScope();
            scope.Seed(2);
            world=OverworldZoneManager.CreateDetached(scope.Factory,2,true);
            world.SetActiveZone(Works);
            Clock=new TurnManager();
            X=Enumerable.Range(7,29).Last(x=>world.ActiveZone.GetCell(x,Y).Objects.Any(o=>o.BlueprintName=="Reeds")
                && world.ActiveZone.GetCell(x,Y-1).Objects.Any(o=>o.BlueprintName=="MirePool"));
            Assert.True(Zone.TryTransferEntityTo(Actor,world.ActiveZone,X+1,Y));
            Zone=world.ActiveZone;
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells)c.IsVisible=c.Explored=true;
            reeds=Zone.GetCell(X,Y).Objects.Single(o=>o.BlueprintName=="Reeds");
        }

        [TearDown] public void ClearWorks()=>scope?.Dispose();
        InventoryAction Cut()=>CellMenu(X,Y).SingleOrDefault(row=>row.Name=="CutRushes");
        void At(int tick)=>Clock.AdvanceClock(tick-Clock.TickCount);

        [Test] public void CutDryTopsForOneHandfulOrLeaveTheClutch()
        {
            Reach();
            At(6*Window+5);
            var row=Cut();
            Assert.NotNull(row,string.Join(",",CellMenu(X,Y).Select(a=>a.Display)));
            Assert.That(row.Display,Does.Contain("kindling"));
            Assert.That(row.Hint,Does.Contain("frog"));
            Assert.True(ChooseRow(row,X,Y));
            Assert.False(Act(reeds,row.Command));
            Assert.AreEqual(1,Count("BrushKindling"));
            Assert.IsNull(Cut());
            world.UnloadZone(Works);Assert.AreSame(Zone,world.GetZone(Works));world.SetActiveZone(Zone);
            Assert.IsNull(Cut());
            At(Year+6*Window);
            Assert.False(Act(reeds,row.Command));
            Assert.NotNull(Cut());
        }

        ReedNurseryPart Nursery=>reeds.GetPart<ReedNurseryPart>();
        ReedNurseryPart.Brood Stage=>Nursery.Stage(Zone,WorldClock.CurrentTick);
        Entity[] Frogs=>Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Reedfrog").ToArray();
        void Settle()=>ReedNurseryPart.OnPlayerTurnEnd(Zone,Clock);
        void StepAside()=>Assert.True(Zone.AddEntity(Actor,40,12));

        [Test] public void APassiveWandererAvoidsTheMireWithoutGainingImmunity()
        {
            Reach();StepAside();
            var frog=scope.Factory.CreateEntity("Reedfrog");
            Assert.True(Zone.AddEntity(frog,X,Y));
            var brain=frog.GetPart<BrainPart>();
            Assert.True(brain.Passive);
            Assert.Greater(TerrainNavigationWeight.ForStep(Zone,X,Y-1,frog),0);
            bool sampledMire=false;
            for(int seed=0;seed<64;seed++)
            {
                brain.Passive=false;
                var other=AIHelpers.RandomPassableDirection(frog,Zone,new System.Random(seed));
                sampledMire|=other==(0,-1);
                brain.Passive=true;
                var (dx,dy)=AIHelpers.RandomPassableDirection(frog,Zone,new System.Random(seed));
                Assert.AreNotEqual((0,0),(dx,dy));
                Assert.Zero(TerrainNavigationWeight.ForStep(Zone,X+dx,Y+dy,frog));
            }
            Assert.True(sampledMire);
            Assert.Greater(TerrainNavigationWeight.ForStep(Zone,X,Y-1,frog),0);
        }

        [Test]
        public void ABandfrogKnowsTheBankButMireStillBurns()
        {
            Reach();
            StepAside();
            var frog = scope.Factory.CreateEntity("Bandfrog");
            Assert.True(Zone.AddEntity(frog, X, Y));
            Assert.False(frog.GetPart<BrainPart>().Passive);
            Assert.True(frog.HasPart<CausticSkinPart>());
            Assert.Greater(TerrainNavigationWeight.ForStep(Zone, X, Y-1, frog), 0);
            for (int seed = 0; seed < 64; seed++)
            {
                var (dx, dy) = AIHelpers.RandomPassableDirection(frog, Zone, new System.Random(seed));
                Assert.AreNotEqual((0, 0), (dx, dy));
                Assert.Zero(TerrainNavigationWeight.ForStep(Zone, X+dx, Y+dy, frog));
            }

            // A safe choice while wandering offers no protection on contact.
            int hp = frog.GetStatValue("Hitpoints");
            Assert.True(MovementSystem.TryMove(frog, Zone, 0, -1));
            var coat = frog.GetEffect<LiquidCoveredEffect>();
            Assert.AreEqual("bog-mire", coat?.LiquidId);
            coat.OnTurnStart(frog, null);
            Assert.AreEqual(hp-1, frog.GetStatValue("Hitpoints"));
        }

        [Test] public void WetWindowsLeadToAnActualWanderingAnimalAndNeverPayTwice()
        {
            Reach();
            Assert.AreEqual(2,Zone.GetReadOnlyEntitiesWithPart<ReedNurseryPart>().Count);
            At(2*Window);Assert.AreEqual(ReedNurseryPart.Brood.Eggs,Stage);
            var row=Cut();Assert.NotNull(row);
            At(7*Window);Assert.AreEqual(ReedNurseryPart.Brood.Tails,Stage);
            Assert.False(Act(reeds,row.Command));
            Settle();Assert.AreEqual(0,Frogs.Length);
            StepAside();At(13*Window);Assert.AreEqual(ReedNurseryPart.Brood.Ready,Stage);
            Assert.AreEqual(0,Frogs.Length,"reading the bed must not spawn");
            Settle();
            Assert.AreEqual(ReedNurseryPart.Brood.Open,Stage);
            Assert.AreEqual(2,Frogs.Length);
            foreach(var frog in Frogs)
            {
                Assert.True(Clock.IsRegistered(frog));
                var brain=frog.GetPart<BrainPart>();
                Assert.AreSame(Zone,brain.CurrentZone,"the turn scheduler alone cannot make the frog move");
                Assert.NotNull(brain.Rng);
                Assert.True(brain.HasStartingCell);
                Assert.True(frog.GetPart<BrainPart>().Wanders && frog.GetPart<BrainPart>().Passive);
                Assert.NotNull(frog.GetPart<CorpsePart>());
                var at=Zone.GetEntityCell(frog);
                Assert.False(at.IsInterior || PlacementCheck.Hazard(Zone,at));
                Assert.AreEqual(Y,at.Y);
                Assert.False(at.Objects.Any(o=>o.BlueprintName=="Duckboard" || o.BlueprintName=="MirePool"));
            }
            var original=Frogs;
            Settle();CollectionAssert.AreEquivalent(original,Frogs);
            foreach(var frog in original){Clock.RemoveEntity(frog);Assert.True(Zone.RemoveEntity(frog));}
            world.UnloadZone(Works);world.SetActiveZone(Works);Assert.AreSame(Zone,world.ActiveZone);
            Settle();Assert.Zero(Frogs.Length);
            At(Year+13*Window);Settle();Assert.AreEqual(2,Frogs.Length);
            At(2*Year+13*Window);Settle();Assert.AreEqual(2,Frogs.Length,"no crowding in an older year");
        }

        [Test] public void DoNotDisplaceTravelerOrStockAndDoNotCatchUpOffSeason()
        {
            Reach();
            var left=Place("BrushKindling",X-1,Y);
            At(13*Window);Settle();
            Assert.AreEqual(ReedNurseryPart.Brood.Ready,Stage);
            Assert.AreSame(Zone.GetCell(X-1,Y),Zone.GetEntityCell(left));
            Assert.AreSame(Zone.GetCell(X+1,Y),Zone.GetEntityCell(Actor));
            Assert.False(Frogs.Any(o=>Zone.GetEntityCell(o).X>=X-1));
            At(RegionalWeather.WindowsPerSeason*Window);StepAside();Settle();
            Assert.AreEqual(ReedNurseryPart.Brood.None,Stage);
            Assert.False(Frogs.Any(o=>Zone.GetEntityCell(o).X>=X-1));
        }

        [Test] public void CancelOrOverloadLeavesAClutchThatCanStillHatch()
        {
            Reach();At(6*Window);
            var row=Cut();Assert.NotNull(row);
            Pack.MaxWeight=0;Assert.True(Cut().IsDisabled);
            Assert.False(Act(reeds,row.Command));Pack.MaxWeight=200;
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)reeds);ev.SetParameter("Command",row.Command);
                ev.SetParameter("InventoryTransaction",(object)tx);reeds.FireEvent(ev);
                Assert.True(ev.Handled);Assert.IsNull(Cut());
            }
            finally{ev.Release();tx.Rollback();}
            Assert.Zero(Count("BrushKindling"));
            Assert.AreEqual(row.Command,Cut().Command);
            StepAside();At(13*Window);Settle();
            Assert.AreEqual(ReedNurseryPart.Brood.Open,Stage);
        }

        [Test] public void NoLiveInformationAcrossFogAndNoHarvestOverChangedMire()
        {
            Reach();At(6*Window);
            var row=Cut();
            var poolCell=Zone.GetCell(X,Y-1);
            var pool=poolCell.Objects.Single(e=>e.BlueprintName=="MirePool");
            var liquid=pool.GetPart<LiquidPoolPart>();
            foreach(var cell in new[]{poolCell,Zone.GetCell(X,Y)})
            {
                cell.IsVisible=false;
                Assert.AreEqual(ReedNurseryPart.Brood.None,Stage);
                Assert.False(Act(reeds,row.Command));
                cell.IsVisible=true;
                Assert.NotNull(Cut());
            }
            liquid.Volume=0;Assert.IsNull(Cut());liquid.Volume=60;
            liquid.LiquidId="water";Assert.IsNull(Cut());liquid.LiquidId="bog-mire";
            Zone.TileState.RemoveCoating(X,Y-1,"bog-mire");Assert.IsNull(Cut());
            Zone.TileState.WriteCoating(X,Y-1,"bog-mire",ZoneTileState.Permanent);
            Assert.NotNull(Cut());
            pool.SetTag("Owned");Assert.IsNull(Cut());
            Assert.False(Act(reeds,row.Command));
            StepAside();At(13*Window);Settle();
            Assert.Zero(Nursery.LastYear);Assert.AreEqual(0,Count("BrushKindling"));
        }

        [Test] public void AHiddenShoreStillHatchesAndClearingTheReedsStopsTheNextBrood()
        {
            Reach();StepAside();
            var brood=Nursery;
            foreach(var c in Zone.Cells)c.IsVisible=false;
            At(13*Window);Settle();
            Assert.AreEqual(ReedNurseryPart.Brood.None,Stage);
            Assert.AreEqual(1,brood.LastYear);
            Assert.True(Zone.RemoveEntity(reeds));At(Year+13*Window);Settle();
            Assert.AreEqual(1,brood.LastYear);
        }

        [Test] public void CellsKeepTheirCachedFramesAndReturnToPlainReeds()
        {
            Reach();
            using var flat=new FlatPixelGreyboxCatalog();
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief");
            using var relief=(System.IDisposable)System.Activator.CreateInstance(type,true);
            var paint=type.GetMethod("Paint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Tile Face()
            {
                if(!flat.TryResolvePresentation(Zone,X,Y,out var view) || view.Remembered)return null;
                var args=new object[]{ Zone,X,Y,view,view.GroundTile,view.ForegroundTile,view.GroundDecorationTile,null };
                paint.Invoke(relief,args);
                return (Tile)args[5];
            }
            At(2*Window);var eggs=Face();Assert.NotNull(eggs);Assert.AreSame(eggs,Face());
            At(7*Window);var tails=Face();Assert.AreNotSame(eggs,tails);
            Assert.True(ChooseRow(Cut(),X,Y));
            var stubble=Face();Assert.AreNotSame(tails,stubble);
            At(13*Window);Settle();Assert.True(Nursery.Cut);Assert.AreSame(stubble,Face());
            At(17*Window);var bare=Face();Assert.AreNotSame(stubble,bare);
            At(Year+2*Window);Assert.AreSame(eggs,Face());
            Zone.GetCell(X,Y-1).IsVisible=false;Assert.AreSame(bare,Face());
            Zone.GetCell(X,Y).IsVisible=false;Assert.AreNotSame(eggs,Face());
        }
    }
}
