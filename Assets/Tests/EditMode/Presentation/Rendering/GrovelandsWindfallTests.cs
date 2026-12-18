using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GrovelandsWindfallTests : FiftyWorldFixture
    {
        const string Wood="Overworld.1.1.0";
        const int X=55, Y=9;
        static int Span => RegionalWeather.WindowTicks*RegionalWeather.WindowsPerSeason;
        Entity tree;
        OverworldZoneManager world;
        void Stand(string id=Wood)
        {
            world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=new Zone(id);
            SettlementRuntime.ActiveZone=Zone;
            for(int x=X-2;x<=X+3;x++)
            for(int y=Y-2;y<=Y+3;y++)
            {
                Place("Grass",x,y);
                Zone.GetCell(x,y).Explored=Zone.GetCell(x,y).IsVisible=true;
            }
            tree=Place("Tree",X,Y);
            Place("Tree",X+1,Y);
            Assert.True(Zone.AddEntity(Actor,X,Y+1));
            world.SetActiveZone(Zone);
        }
        InventoryAction Offer() => CellMenu(X,Y).SingleOrDefault(r=>r.Command?.StartsWith("ShakeBough|")==true);
        Entity Fruit() => Zone.GetReadOnlyEntities().SingleOrDefault(o=>o.BlueprintName=="Starapple");

        [Test] public void SameTreeBearsOnceInGatheringWithoutPackSpaceOrAnAxe()
        {
            Stand();
            var wood=tree.GetPart<HarvestablePart>();
            Assert.IsNull(Offer());
            Clock.AdvanceClock(2*Span-1); Assert.IsNull(Offer());
            Clock.AdvanceClock(1);
            Pack.MaxWeight=0;
            var offer=Offer();Assert.NotNull(offer);
            StringAssert.Contains("starapple",offer.Display);
            Assert.IsTrue(ChooseRow(offer,X,Y));
            var fruit=Fruit(); Assert.NotNull(fruit);
            Assert.IsTrue(fruit.HasPart<FoodPart>() && fruit.HasPart<CookablePart>());
            Assert.That(Zone.GetEntityCell(fruit),Is.SameAs(Zone.GetCell(X+1,Y+1)));
            Assert.IsNull(Offer()); Assert.IsFalse(Act(tree,offer.Command));
            Assert.AreSame(wood,tree.GetPart<HarvestablePart>());Assert.IsFalse(wood.Harvested);
            Assert.IsTrue(Zone.RemoveEntity(fruit));
            world.UnloadZone(Wood);
            Assert.AreSame(Zone,world.GetZone(Wood));world.SetActiveZone(Zone);
            Assert.IsNull(Offer());
            Clock.AdvanceClock(Span);Assert.IsNull(Offer());
            Clock.AdvanceClock(3*Span);
            Assert.IsFalse(Act(tree,offer.Command));
            Assert.NotNull(Offer());
            Assert.IsNull(Fruit(),"No idle catch-up piles.");
        }

        [Test] public void ChangedLandingDoesNotSpendOrSilentlyRetargetAQuote()
        {
            Stand();Clock.AdvanceClock(2*Span);
            var quote=Offer();Assert.IsNotNull(quote);
            var obstacle=Place("Rock",X+1,Y+1);
            Assert.IsFalse(Act(tree,quote.Command));
            Assert.IsNull(Fruit());Assert.IsTrue(Zone.RemoveEntity(obstacle));
            Assert.NotNull(Offer());
            var cell=Zone.GetCell(X,Y);
            cell.IsVisible=false; Assert.IsFalse(Act(tree,quote.Command));cell.IsVisible=true;
            tree.GetPart<ThermalPart>().Temperature=600;
            Assert.IsFalse(Act(tree,quote.Command));tree.GetPart<ThermalPart>().Temperature=22;
            Assert.True(Zone.MoveEntity(Actor,X-2,Y+2));Assert.IsFalse(Act(tree,quote.Command));
            Assert.True(Zone.MoveEntity(Actor,X,Y+1)); Assert.NotNull(Offer());
            Clock.AdvanceClock(Span);
            Assert.IsFalse(Act(tree,quote.Command));Assert.IsNull(Fruit());
        }

        [Test] public void AFailedTransactionRestoresTheBranchAndRemovesTheExactFruit()
        {
            Stand();Clock.AdvanceClock(2*Span);
            var quote=Offer();Assert.NotNull(quote);
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Item",(object)tree);
                ev.SetParameter("Zone",(object)Zone);ev.SetParameter("Command",quote.Command);
                ev.SetParameter("InventoryTransaction",(object)tx);
                tree.FireEvent(ev);
                Assert.True(ev.Handled);Assert.NotNull(Fruit());Assert.IsNull(Offer());
            }
            finally {ev.Release();tx.Rollback();}
            Assert.IsNull(Fruit());Assert.AreEqual(quote.Command,Offer()?.Command);
        }

        [Test] public void NoFruitInSpecialSitesOrOnUnselectedTrees()
        {
            Stand(OverworldZoneManager.WovenDollZoneID);
            Clock.AdvanceClock(2*Span);
            Assert.IsNull(Offer());
        }

        [Test] public void BlockedFallHasAnExplanationAndOpeningOneSpaceRestoresTheAction()
        {
            Stand();Clock.AdvanceClock(2*Span);
            Assert.IsFalse(Zone.GetCell(X+1,Y).Objects.Any(o=>o.HasPart<FruitingBoughPart>()));
            var quote=Offer();Assert.NotNull(quote);
            var obstacle=Place("Rock",X+1,Y+1);
            var replacement=Offer();
            Assert.NotNull(replacement);Assert.AreNotEqual(quote.Command,replacement.Command);
            Assert.IsFalse(Act(tree,quote.Command));
            Place("Rock",X-1,Y+1);Place("Rock",X-1,Y);
            Assert.True(CellMenu(X,Y).Any(r=>r.IsDisabled && r.DisabledReason.Contains("clear patch")));
            Assert.IsNull(Offer());Assert.IsNull(Fruit());
            Assert.True(Zone.RemoveEntity(obstacle));
            Assert.True(ChooseRow(Offer(),X,Y));
            Assert.AreSame(Zone.GetCell(X+1,Y+1),Zone.GetEntityCell(Fruit()));
        }

        [Test] public void PreWindfallGroveAlreadyOnScreenUpgradesAfterSavedCellsAreResolved()
        {
            Stand();
            tree.RemovePart(tree.GetPart<FruitingBoughPart>());
            Clock.AdvanceClock(2*Span);
            Assert.IsNull(Offer());
            var state=new GameSessionState {ZoneManager=world,Player=Actor,TurnManager=Clock};
            SaveGraphSerializer.RebuildLoadedWorld(state);
            Assert.NotNull(Offer());
            var branch=tree.GetPart<FruitingBoughPart>();
            SaveGraphSerializer.RebuildLoadedWorld(state);
            Assert.AreSame(branch,tree.GetPart<FruitingBoughPart>());
            Assert.True(ChooseRow(Offer(),X,Y));
            SaveGraphSerializer.RebuildLoadedWorld(state);
            Assert.IsNull(Offer());Assert.NotNull(Fruit());
        }

        [Test] public void AVisibleCrownChangesShapeAndThePickedTreeKeepsItsTrunk()
        {
            Stand();
            using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw()
            {
                Assert.True(art.TryResolvePresentation(Zone,X,Y,out var view));
                Assert.AreSame(tree,view.Owner);Assert.True(view.NativeForeground);
                return view.ForegroundTile;
            }
            var blossom=Draw();
            Clock.AdvanceClock(Span);var leaves=Draw();
            Clock.AdvanceClock(Span);var ripe=Draw();
            Assert.AreEqual(3,new[]{blossom,leaves,ripe}.Distinct().Count());
            Assert.IsTrue(ChooseRow(Offer(),X,Y));var bare=Draw();
            Assert.AreNotSame(ripe,bare);Assert.AreSame(bare,Draw());
            Assert.AreSame(bare.sprite.texture,ripe.sprite.texture);
            Assert.True(art.TryResolvePresentation(Zone,X+1,Y+1,out var apple));
            Assert.AreSame(Fruit(),apple.Owner);Assert.True(apple.NativeForeground);
            Zone.GetCell(X,Y).IsVisible=false;
            if(art.TryResolvePresentation(Zone,X,Y,out var fog))
                Assert.AreNotSame(tree,fog.Owner);
            Clock.AdvanceClock(Span);Zone.GetCell(X,Y).IsVisible=true;
            Assert.AreNotSame(bare,Draw());
        }
    }
}
