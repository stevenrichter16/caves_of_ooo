using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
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
        InventoryAction Strand()=>CellMenu(X,Y).SingleOrDefault(r=>r.Name=="UntangleCord");

        [Test] public void GreenBoughHasRealLimitsAndDoesNotExposeAHiddenTree()
        {
            Stand();
            var here=Zone.GetEntityCell(Actor);
            Assert.False(ShadePart.CoversFromAbove(Zone,here));
            Clock.AdvanceClock(Span);
            Assert.True(ShadePart.CoversFromAbove(Zone,here));
            Assert.True(ShadePart.Covers(Zone,Zone.GetCell(X-1,Y-1)));
            Assert.False(ShadePart.CoversFromAbove(Zone,Zone.GetCell(X-2,Y)));
            bool Announced()=>LookQueryService.BuildSnapshot(Actor,Zone,X,Y+1).DetailLines.Any(l=>l.Contains("leaves"));
            Assert.True(Announced());
            Zone.GetEntityCell(tree).IsVisible=false;
            Assert.True(ShadePart.CoversFromAbove(Zone,here));
            Assert.False(Announced());
            Zone.GetEntityCell(tree).IsVisible=true;
            Clock.AdvanceClock(Span);
            Assert.False(ShadePart.CoversFromAbove(Zone,here));
            Assert.NotNull(Offer());
        }

        [Test] public void SummerShelterEndsWithTheLastLivingCrown()
        {
            Stand(); Clock.AdvanceClock(Span);
            var here=Zone.GetEntityCell(Actor);
            Assert.True(ShadePart.CoversFromAbove(Zone,here));
            tree.GetPart<DestructiblePart>().HP=0;
            Assert.False(ShadePart.CoversFromAbove(Zone,here));
            tree.GetPart<DestructiblePart>().HP=30;
            Assert.True(Zone.RemoveEntity(tree));
            Assert.False(ShadePart.Covers(Zone,here));
            Assert.IsFalse(LookQueryService.BuildSnapshot(Actor,Zone,X,Y+1).DetailLines.Any(l=>l.Contains("leaves")));
        }

        [Test] public void LeavesMaskFreshVisualSearchButNotAnAlertSnakeOrADirectLook()
        {
            Stand();
            var snake=Place("SariSnake",X-5,Y+1);
            var brain=snake.GetPart<BrainPart>();
            brain.PersonalEnemies.Add(Actor);
            Entity Search()=>AIHelpers.FindNearestHostileCached(snake,Zone,9,brain);
            Assert.AreSame(Actor,Search());
            Clock.AdvanceClock(Span);
            Assert.True(AIHelpers.HasLineOfSight(Zone,X-5,Y+1,X,Y+1));
            Assert.IsNull(Search(),"a cached spring scan should lose a concealed stranger");
            Assert.True(AIHelpers.TryGetVisibleTargetCell(snake,Actor,Zone,9,out _));
            brain.Target=Actor;
            Assert.AreSame(Actor,Search());
            brain.Target=null;
            Assert.True(Zone.MoveEntity(snake,X-3,Y+1));
            Assert.AreSame(Actor,Search());
            Assert.True(Zone.MoveEntity(snake,X-4,Y+1));
            Assert.IsNull(Search());
            Assert.True(Zone.MoveEntity(Actor,X,Y+2));
            Assert.AreSame(Actor,Search());
        }

        [Test] public void RainAndRenderedCanopyAgreeAcrossVisibilityChanges()
        {
            Stand(); Clock.AdvanceClock(Span);
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
            var project=typeof(FruitingBoughPart).Assembly.GetType("CavesOfOoo.Core.LeafCover").GetMethod("Project",flags);
            var rain=typeof(FlatPixelGrovelandsMaterialsCatalog).Assembly.GetType("CavesOfOoo.Rendering.RegionalRain").GetMethod("SurfaceAt",flags);
            var slices=new byte[Zone.Width*Zone.Height];
            void Check(bool covered)
            {
                project.Invoke(null,new object[]{Zone,slices});
                var here=Zone.GetEntityCell(Actor);
                Assert.AreEqual(covered,slices[here.Y*Zone.Width+here.X]!=0);
                Assert.AreEqual(covered,rain.Invoke(null,new object[]{Zone,here}).ToString()=="Hidden");
            }
            Check(true);
            Assert.AreEqual(5,slices[Y*Zone.Width+X]);
            Zone.GetEntityCell(tree).IsVisible=false; Check(false);
            Zone.GetEntityCell(tree).IsVisible=true; Check(true);
            Assert.True(Zone.RemoveEntity(tree)); Check(false);
        }

        [Test] public void FreshLeavesDeflectAnAlreadyMarkedDiveAndPreventAnother()
        {
            Stand();
            var bird=Place("SkySari",X-5,Y+1);
            var dive=bird.GetPart<StoopPart>();
            var rng=new System.Random(65);
            Assert.True(dive.TryAct(Actor,Zone,rng,true));
            var hp=Actor.GetStat("Hitpoints");
            int before=hp.Value;
            Clock.AdvanceClock(Span);
            Assert.False(dive.Shadows(Zone,X,Y+1));
            for(int n=0;n<=dive.ShadowTurns && dive.IsAloft;n++)dive.AdvancePending(Zone,rng);
            Assert.False(dive.IsAloft);
            Assert.AreEqual(before,hp.Value);
            dive.Cooldown=0;
            Assert.False(dive.TryAct(Actor,Zone,rng,true));
            Assert.True(Zone.MoveEntity(Actor,X,Y+2));
            Assert.True(dive.TryAct(Actor,Zone,rng,true));
        }

        [Test] public void SummerLeavesDoNotMuffleSound()
        {
            Stand(); Clock.AdvanceClock(Span);
            var snake=Place("SariSnake",X-5,Y+1);
            snake.GetPart<BrainPart>().PersonalEnemies.Add(Actor);
            snake.AddPart(new HuntsBySoundPart());
            Assert.IsNull(AIHelpers.FindNearestHostile(snake,Zone,8));
            Noise.Mark(Actor);
            Assert.AreSame(Actor,AIHelpers.FindNearestHostile(snake,Zone,8));
        }

        [Test] public void APlainSummerTreePublishesItsRootForTheNeighborPass()
        {
            Stand(); Clock.AdvanceClock(Span); Carry("Hatchet");
            var cut=typeof(HarvestablePart).GetMethod("MarksPlantRemoval",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            bool Local(Entity target)=>(bool)cut.Invoke(target.GetPart<HarvestablePart>(),new object[]{Zone});
            Assert.False(Local(Zone.GetCell(X+1,Y).Objects.Single(o=>o.BlueprintName=="Tree")));
            Assert.True(Local(tree));
            var previous=ZoneRenderHooks.CellDirtyCallback;
            bool marked=false;
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,source)=>marked|=x==X && y==Y && source=="Harvested";
                Assert.True(Act(tree,"Harvest"));
                Assert.True(marked); Assert.IsNull(Zone.GetEntityCell(tree));
                Assert.False(ShadePart.CoversFromAbove(Zone,Zone.GetEntityCell(Actor)));
            }
            finally {ZoneRenderHooks.CellDirtyCallback=previous;}
        }

        [Test] public void ATreeThatEmitsLightStillRequestsFullLighting()
        {
            Stand(); Clock.AdvanceClock(Span);
            tree.AddPart(new LightSourcePart());
            var cut=typeof(HarvestablePart).GetMethod("MarksPlantRemoval",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            Assert.False((bool)cut.Invoke(tree.GetPart<HarvestablePart>(),new object[]{Zone}));
        }

        [Test] public void BareForkClaimsOnlyAnActionWhoseChangedCellsWerePublished()
        {
            Stand(); Clock.AdvanceClock(2*Span);
            var previous=ZoneRenderHooks.CellDirtyCallback;
            var marked=new System.Collections.Generic.List<Cell>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,source)=>
                {
                    if(source is "Nest cord taken" or "Fruit picked" or "Fallen fruit")marked.Add(Zone.GetCell(x,y));
                };
                var apple=Offer();
                Assert.True(ChooseRow(apple,X,Y));
                CollectionAssert.AreEqual(new[]{Zone.GetCell(X,Y),Zone.GetEntityCell(Fruit())},marked);
                marked.Clear();
                Clock.AdvanceClock(Span);
                var cord=Strand();
                Assert.True(ChooseRow(cord,X,Y));Assert.False(Act(tree,cord.Command));
                CollectionAssert.AreEqual(new[]{Zone.GetCell(X,Y)},marked);
                var owner=tree.Parts.OfType<IMarksActionCells>().Single();
                Assert.True(owner.OwnsInventoryReceipt(apple.Command));
                Assert.True(owner.OwnsInventoryReceipt(cord.Command));
                Assert.False(owner.OwnsInventoryReceipt("Harvest"));
                Assert.False(owner.OwnsInventoryReceipt("Break"));
            }
            finally {ZoneRenderHooks.CellDirtyCallback=previous;}
        }

        [Test] public void BareForkShowsOneLooseCordWithoutConsumingTheNextCrop()
        {
            Stand();
            Assert.IsNull(Strand());
            Clock.AdvanceClock(2*Span);
            Assert.IsNull(Strand()); Assert.NotNull(Offer());
            Clock.AdvanceClock(Span);
            var strand=Strand(); Assert.NotNull(strand);
            Assert.IsNull(Offer());
            using var art=new FlatPixelGreyboxCatalog();
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var before));
            Assert.True(ChooseRow(strand,X,Y));
            Assert.AreEqual(1,Count("KnotflaxCord"));
            Assert.False(Act(tree,strand.Command));
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var after));
            Assert.AreNotSame(before.ForegroundTile,after.ForegroundTile);
            Assert.AreSame(before.ForegroundTile.sprite.texture,after.ForegroundTile.sprite.texture);
            Assert.AreSame(tree,after.Owner);Assert.IsNull(Strand());
            SaveGraphSerializer.RebuildLoadedWorld(new GameSessionState{ZoneManager=world,Player=Actor,TurnManager=Clock});
            Assert.IsNull(Strand());
            Clock.AdvanceClock(3*Span);
            Assert.NotNull(Offer());Assert.True(ChooseRow(Offer(),X,Y));
            Clock.AdvanceClock(Span);
            Assert.IsNull(Strand());Assert.AreEqual(1,Count("KnotflaxCord"));
        }

        [TestCase("bandage","KnotflaxBandage")]
        [TestCase("braid_binding","PlainCordBindingComponent")]
        public void BareForkCordFeedsTheOrdinaryRecipesOnlyOnce(string recipe,string output)
        {
            Stand();Clock.AdvanceClock(3*Span);
            Assert.True(ChooseRow(Strand(),X,Y));
            var cord=Pack.Objects.Single(o=>o.BlueprintName=="KnotflaxCord");
            Assert.True(Act(cord,"PrepareRecipe|"+recipe));
            Assert.AreEqual(0,Count("KnotflaxCord"));Assert.AreEqual(1,Count(output));
            Assert.IsNull(Strand());
            Clock.AdvanceClock(4*Span);
            Assert.IsNull(Strand());Assert.AreEqual(0,Count("KnotflaxCord"));
        }

        [Test] public void BareForkNeedsAnUnchangedDisclosedTreeAndTheSameWinter()
        {
            Stand(); Clock.AdvanceClock(3*Span);
            var row=Strand(); Assert.NotNull(row);
            var cell=Zone.GetCell(X,Y);
            cell.IsVisible=false;Assert.IsNull(Strand());Assert.False(Act(tree,row.Command));
            cell.IsVisible=true;tree.SetTag("Owned");
            Assert.IsNull(Strand());Assert.False(Act(tree,row.Command));tree.Tags.Remove("Owned");
            tree.GetPart<ThermalPart>().Temperature=600;
            Assert.IsNull(Strand());tree.GetPart<ThermalPart>().Temperature=22;
            Assert.NotNull(Strand());
            Clock.AdvanceClock(Span);Assert.IsNull(Strand());
            Clock.AdvanceClock(3*Span);Assert.NotNull(Strand());
            Assert.False(Act(tree,row.Command));Assert.Zero(Count("KnotflaxCord"));
            Assert.True(Zone.RemoveEntity(tree));Assert.IsNull(Strand());
            Assert.False(Act(tree,row.Command));Assert.Zero(Count("KnotflaxCord"));
        }

        [Test] public void BareForkFullPackOrInterruptedTransferLeavesTheLashing()
        {
            Stand();Clock.AdvanceClock(3*Span);
            var row=Strand();Assert.NotNull(row);
            Pack.MaxWeight=0;Assert.True(Strand().IsDisabled);Assert.False(Act(tree,row.Command));
            Pack.MaxWeight=200;
            var tx=new InventoryTransaction();var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Item",(object)tree);
                ev.SetParameter("Zone",(object)Zone);ev.SetParameter("Command",row.Command);
                ev.SetParameter("InventoryTransaction",(object)tx);
                tree.FireEvent(ev); Assert.True(ev.Handled);Assert.IsNull(Strand());
            }
            finally{ev.Release();tx.Rollback();}
            Assert.Zero(Count("KnotflaxCord")); Assert.AreEqual(row.Command,Strand()?.Command);
            Assert.True(ChooseRow(Strand(),X,Y)); Assert.AreEqual(1,Count("KnotflaxCord"));
        }

        [Test] public void BareForkDoesNotRevealAFindInAProtectedSite()
        {
            Stand(OverworldZoneManager.WovenDollZoneID);Clock.AdvanceClock(3*Span);
            Assert.IsNull(Strand());Assert.False(tree.HasPart<FruitingBoughPart>());
        }

        Entity Moth(int x,int y)
        {
            var visitor=Place("GroveLanternMoth",x,y);
            var brain=visitor.GetPart<BrainPart>();
            brain.CurrentZone=Zone;
            brain.Rng=new System.Random(65);
            Clock.AddEntity(visitor);
            return visitor;
        }

        void WaitForVisitor()
        {
            if(!Clock.IsRegistered(Actor)) Clock.AddEntity(Actor);
            if(Clock.WaitingForInput) Clock.EndTurn(Actor,Zone);
            Assert.AreSame(Actor,Clock.ProcessUntilPlayerTurn());
        }

        [Test] public void AVisitingMothApproachesThenSipsOnceWithoutTakingTheMeal()
        {
            Stand(); Clock.AdvanceClock(2*Span);
            Assert.True(ChooseRow(Offer(),X,Y));
            var fruit=Fruit();
            var moth=Moth(X+3,Y+1);
            WaitForVisitor();
            Assert.AreEqual(1,SpatialQuery.Distance(Zone,moth,fruit),"one step to the windfall");
            Assert.IsFalse(fruit.GetPart<WindfallJuicePart>().Sipped);
            WaitForVisitor();
            Assert.IsTrue(fruit.GetPart<WindfallJuicePart>().Sipped,"left wing dust on the apple");
            Assert.AreSame(fruit,Fruit());
            Assert.IsTrue(fruit.HasPart<FoodPart>());
        }

        bool JuiceVisible(WindfallJuicePart juice) =>
            juice.DescribeState(new DescribeContext{Owner=juice.ParentEntity,Viewer=Actor,Zone=Zone,
                Cell=Zone.GetEntityCell(juice.ParentEntity)})?.Contains("juice")==true;

        WindfallJuicePart DropFruit()
        {
            Stand(); Clock.AdvanceClock(2*Span);
            Assert.True(ChooseRow(Offer(),X,Y));
            return Fruit().GetPart<WindfallJuicePart>();
        }

        [Test] public void TakingTheAppleFirstCancelsTheVisitEvenIfDroppedBackOnTheSameGrass()
        {
            var juice=DropFruit();
            var apple=Fruit();
            var moth=Moth(X+3,Y+1);
            WaitForVisitor();
            Assert.AreEqual(1,SpatialQuery.Distance(Zone,moth,apple));
            Assert.IsTrue(Zone.MoveEntity(Actor,X+1,Y+1));
            var pickup=new PickupCommand(apple);
            var tx=new InventoryTransaction();
            Assert.True(pickup.Execute(new InventoryContext(Actor,Zone),tx).Success);
            tx.Rollback();
            Assert.True(JuiceVisible(juice),"rollback");
            Assert.True(InventorySystem.Pickup(Actor,apple,Zone));
            Assert.True(juice.Taken);Assert.False(juice.Sipped);
            WaitForVisitor();
            Assert.True(Pack.Objects.Contains(apple));Assert.IsFalse(juice.Sipped);
            Assert.True(InventorySystem.Drop(Actor,apple,Zone));
            Assert.True(Zone.MoveEntity(Actor,X,Y+1));
            Assert.False(JuiceVisible(juice)); Assert.AreSame(apple,Fruit());
            WaitForVisitor();Assert.False(juice.Sipped);
        }

        [TestCase("owned")]
        [TestCase("expired")]
        [TestCase("burning")]
        [TestCase("staying")]
        [TestCase("interrupted")]
        [TestCase("threat")]
        [TestCase("wall")]
        [TestCase("blind")]
        public void NoSipWhenTheFoodOrAnimalIsUnavailable(string reason)
        {
            var juice=DropFruit();
            var moth=Moth(X+2,Y+1);
            var brain=moth.GetPart<BrainPart>();
            switch(reason)
            {
                case "owned":Fruit().Properties["OwnerID"]="buyer";break;
                case "expired":Clock.AdvanceClock(4*Span);break;
                case "burning":Fruit().GetPart<ThermalPart>().Temperature=700;break;
                case "staying":brain.Stay(X+2,Y+1);break;
                case "interrupted": Assert.True(Zone.RemoveEntity(Fruit()));break;
                case "threat":brain.SetPersonallyHostile(Actor,false);break;
                case "wall":
                    Assert.IsTrue(Zone.MoveEntity(moth,X+3,Y+1));
                    Place("VineWall",X+2,Y+1);break;
                case "blind":brain.SightRadius=0;break;
            }
            WaitForVisitor();
            Assert.IsFalse(juice.Sipped);
            if(reason=="threat")Assert.AreSame(Actor,brain.Target);
            if(reason=="wall") Assert.Greater(SpatialQuery.Distance(Zone,moth,Fruit()),1);
        }

        [Test] public void TwoVisitorsShareOneDropAndAHiddenFeedingIsSilent()
        {
            var juice=DropFruit();
            var apple=Fruit();
            Moth(X+2,Y+1); Moth(X+1,Y+2);
            var c=Zone.GetEntityCell(apple);
            var view=new DescribeContext{Owner=apple,Viewer=Actor,Zone=Zone,Cell=c};
            StringAssert.Contains("juice",juice.DescribeState(view));
            c.IsVisible=false;
            int Visits()=>MessageLog.GetMessages().Count(m=>m.Contains("lantern-moth sips"));
            int before=Visits();
            WaitForVisitor();
            Assert.True(juice.Sipped);Assert.AreEqual(before,Visits());
            Assert.IsNull(juice.DescribeState(view));
            c.IsVisible=true;
            StringAssert.Contains("wing dust",juice.DescribeState(view));
            WaitForVisitor();
            Assert.AreEqual(before,Visits());
        }

        [Test] public void ASecondGatheringOffersANewAppleWithoutRefillingLastYears()
        {
            var old=DropFruit();
            Clock.AdvanceClock(4*Span);
            Assert.False(JuiceVisible(old));
            Assert.True(ChooseRow(Offer(),X,Y));
            var apples=Zone.GetReadOnlyEntitiesWithPart<WindfallJuicePart>();
            Assert.AreEqual(2,apples.Count);
            Assert.AreEqual(1,apples.Count(a=>JuiceVisible(a.GetPart<WindfallJuicePart>())));
        }

        [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)]
        [TestCase(-1,0)]                    [TestCase(1,0)]
        [TestCase(-1,1)]  [TestCase(0,1)]   [TestCase(1,1)]
        public void TheWingbeatAndFruitChangeTogetherFromEveryDirection(int dx,int dy)
        {
            var juice=DropFruit();
            Assert.True(Zone.MoveEntity(Actor,X-2,Y+2));
            foreach(var trunk in Zone.GetReadOnlyEntities().Where(o=>o.BlueprintName=="Tree").ToArray())
                Assert.True(Zone.RemoveEntity(trunk));
            int mx=X+1+dx,my=Y+1+dy;
            var moth=Moth(mx,my);
            using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw(int x,int y,Entity who)
            {
                Assert.True(art.TryResolvePresentation(Zone,x,y,out var view));
                Assert.AreSame(who,view.Owner);Assert.True(view.NativeForeground);
                return view.ForegroundTile;
            }
            var wings=Draw(mx,my,moth);var bead=Draw(X+1,Y+1,Fruit());
            double before=UnityEngine.Time.realtimeSinceStartupAsDouble;
            WaitForVisitor();Assert.IsTrue(juice.Sipped);
            double after=UnityEngine.Time.realtimeSinceStartupAsDouble;
            var sipping=Draw(mx,my,moth);
            Assert.AreNotSame(wings,sipping);
            Assert.AreSame(wings.sprite.texture,sipping.sprite.texture);
            Assert.AreEqual(((1+dy)*3+1-dx)*24,sipping.sprite.rect.y);
            Assert.AreEqual(1-dx,(int)sipping.sprite.rect.y/24%3);
            var falling=Draw(X+1,Y+1,Fruit());
            Assert.AreNotSame(bead,falling);
            Assert.True(((SeasonalStandTile)falling).once && ((SeasonalStandTile)sipping).once);
            int tick=WorldClock.CurrentTick;
            var marks=new System.Collections.Generic.List<(int,int)>();
            void Mark(int x,int y,string reason)=>marks.Add((x,y));
            System.Action<int,int,string> mark=Mark;
            for(int i=0;i<10;i++) art.ReconcileLanternVisits(Zone,mark,before+.849);
            long allocated=System.GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<100;i++) art.ReconcileLanternVisits(Zone,mark,before+.849);
            long bytes=System.GC.GetAllocatedBytesForCurrentThread()-allocated;
            Assert.Zero(bytes);
            Assert.IsEmpty(marks);
            art.ReconcileLanternVisits(Zone,Mark,after+.85);
            CollectionAssert.AreEquivalent(new[]{(mx,my),(X+1,Y+1)},marks);
            marks.Clear();
            // Resolve again within the real-time visit window. The retired
            // pair must stay at rest through repeated paints of the same cells.
            for(int i=0;i<2;i++)
            {
                Assert.AreSame(wings,Draw(mx,my,moth));
                Assert.False(((SeasonalStandTile)wings).once);
                Assert.AreEqual(14f,((SeasonalStandTile)wings).speed);
                Assert.AreEqual(96f,wings.sprite.rect.y);
                Assert.AreEqual("GroveLanternMoth-Grove",FieldBehaviorArt.Sheet(moth,wings.sprite));
                var settled=Draw(X+1,Y+1,Fruit());
                Assert.IsNotInstanceOf<SeasonalStandTile>(settled);
                Assert.AreSame(falling.sprite,settled.sprite);
                art.ReconcileObservedOwners(Zone,Mark);
            }
            Assert.IsEmpty(marks);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
            Assert.True(juice.Sipped && juice.OnGround(Zone));
        }

        [TestCase("hidden visitor")]
        [TestCase("hidden apple")]
        [TestCase("covered apple")]
        [TestCase("new occupant")]
        [TestCase("zone change")]
        public void AVisitEndsAtLostSightOrOwnershipAndCannotResumeOnReturn(string reason)
        {
            var juice=DropFruit();
            var moth=Moth(X+2,Y+1);
            var at=Zone.GetEntityCell(moth);
            var meal=Zone.GetEntityCell(Fruit());
            using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw(Cell c)
            {
                Assert.True(art.TryResolvePresentation(Zone,c.X,c.Y,out var view));
                return view.ForegroundTile;
            }
            var hover=Draw(at);
            Draw(meal);
            WaitForVisitor();
            Assert.True(juice.Sipped);
            Assert.AreNotSame(hover,Draw(at));
            Assert.True(((SeasonalStandTile)Draw(meal)).once);
            var marks=new System.Collections.Generic.List<(int,int)>();
            void Mark(int x,int y,string reason)=>marks.Add((x,y));
            Entity other=null;
            if(reason=="hidden visitor") at.IsVisible=false;
            if(reason=="hidden apple") meal.IsVisible=false;
            if(reason=="covered apple") Assert.True(Zone.MoveEntity(Actor,meal.X,meal.Y));
            if(reason=="new occupant")
            {
                Assert.True(Zone.MoveEntity(moth,at.X,at.Y+1));
                other=Place("GroveLanternMoth",at.X,at.Y);
            }
            art.ReconcileObservedOwners(reason=="zone change" ? new Zone(Wood) : Zone,Mark);
            if(reason=="zone change") Assert.IsEmpty(marks);
            else
            {
                var visible=reason is "hidden apple" or "covered apple" ? at : meal;
                CollectionAssert.AreEqual(new[]{(visible.X,visible.Y)},marks);
            }
            if(reason=="hidden visitor") at.IsVisible=true;
            if(reason=="hidden apple") meal.IsVisible=true;
            if(reason=="covered apple") Assert.True(Zone.MoveEntity(Actor,X,Y+1));
            if(other!=null)
            {
                Assert.True(Zone.RemoveEntity(other));
                Assert.True(Zone.MoveEntity(moth,at.X,at.Y));
            }
            Assert.AreSame(hover,Draw(at));
            Assert.IsNotInstanceOf<SeasonalStandTile>(Draw(meal));
        }

        [Test] public void TheBeadDriesInStillnessAndDustDoesNotAdvertiseHiddenFood()
        {
            var juice=DropFruit();
            using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw()
            {
                Assert.True(art.TryResolvePresentation(Zone,X+1,Y+1,out var view));
                Assert.AreSame(Fruit(),view.Owner);Assert.True(view.NativeForeground);
                return view.ForegroundTile;
            }
            var fresh=Draw();Assert.AreSame(fresh,Draw());
            Clock.AdvanceClock(Span);var dry=Draw();
            Assert.AreNotSame(fresh,dry);Assert.AreSame(fresh.sprite.texture,dry.sprite.texture);
            juice.Sipped=true;
            var marked=Draw();Assert.AreNotSame(marked,dry);Assert.AreSame(marked,Draw());
            Zone.GetCell(X+1,Y+1).IsVisible=false;
            if(art.TryResolvePresentation(Zone,X+1,Y+1,out var fog))
            {
                Assert.AreNotSame(marked,fog.ForegroundTile);
                Assert.AreNotSame(Fruit(),fog.Owner);
            }
        }

        [Test] public void TheVisitorWillNotSipAcrossAClosedCornerOrOffAnOccupiedTile()
        {
            var juice=DropFruit();
            var moth=Moth(X+2,Y+2);
            Place("VineWall",X+1,Y+2);Place("VineWall",X+2,Y+1);
            WaitForVisitor(); Assert.False(juice.Sipped);
            Assert.True(Zone.MoveEntity(Actor,X+1,Y+1));
            Assert.True(Zone.MoveEntity(moth,X,Y+1));
            WaitForVisitor(); Assert.False(juice.Sipped);
        }

        [Test] public void NoWingDustOnOrdinaryFoodAndNoLureFromAnOwnedDrop()
        {
            Stand(); Clock.AdvanceClock(2*Span);
            var apple=Place("Starapple",X+1,Y+1);
            Moth(X+2,Y+1);WaitForVisitor();
            Assert.False(apple.HasPart<WindfallJuicePart>());
            Assert.AreSame(apple,Fruit());
        }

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
