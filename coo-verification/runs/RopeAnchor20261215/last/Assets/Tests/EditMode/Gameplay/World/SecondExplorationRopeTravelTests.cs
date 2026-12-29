using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SecondExplorationRopeTravelTests : SecondExplorationFixture
    {
        private const string UpperZoneId = "Overworld.2.7.1";
        private const string LowerZoneId = "Overworld.2.7.2";
        private const int LandingX = 23;
        private const int LandingY = 18;
        private const string RigCommand = "RigRopeShortcut";
        private const string Cord = "KnotflaxCord";
        private const string LegacyInstructions = "Two knotflax cord will rig a reciprocal rope to the corresponding lower terrace. "
            + "First visit both existing levels and confirm their landings; then use the ordinary stair controls at the installed line.";

        [TestCase("open")]
        [TestCase("blocked")]
        [TestCase("missing")]
        [TestCase("disconnected")]
        public void RiggedRopeNeverDivertsToCloserOrdinaryStairs(string state)
        {
            var (lower, top, foot, manager) = MakeLandings();
            var upper = Zone;
            const int farX = 38, farY = 14;
            Assert.True(lower.MoveEntity(foot, farX, farY));
            top.GetPart<RopeShortcutPart>().OtherX = foot.GetPart<RopeShortcutPart>().X = farX;
            top.GetPart<RopeShortcutPart>().OtherY = foot.GetPart<RopeShortcutPart>().Y = farY;
            Place("StairsDown", farX + 1, farY);
            Assert.True(lower.AddEntity(Factory.CreateEntity("StairsUp"), LandingX + 1, LandingY));
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(top, RigCommand));
            Assert.True(upper.MoveEntity(Actor, LandingX, LandingY));
            if (state == "blocked") foot.SetTag("ExcludeZoneArrival");
            if (state == "missing") Assert.True(lower.RemoveEntity(foot));
            if (state == "disconnected") manager.RemoveConnection(manager.GetConnections(UpperZoneId).First());

            var down = ZoneTransitionSystem.TransitionPlayerVertical(Actor, upper, true, LandingX, LandingY, manager);
            if (state != "open")
            {
                Assert.False(down.Success);
                StringAssert.Contains("rope", down.ErrorReason);
                Assert.That(upper.GetEntityPosition(Actor), Is.EqualTo((LandingX, LandingY)));
                Assert.IsNull(lower.GetEntityCell(Actor));
                return;
            }
            Assert.True(down.Success);
            Assert.That((down.NewPlayerX, down.NewPlayerY), Is.EqualTo((farX, farY)));
            manager.SetActiveZone(lower);
            var up = ZoneTransitionSystem.TransitionPlayerVertical(Actor, lower, false, farX, farY, manager);
            Assert.True(up.Success);
            Assert.That((up.NewPlayerX, up.NewPlayerY), Is.EqualTo((LandingX, LandingY)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OrdinaryStairsCannotBorrowTheRopesReturn(bool ordinaryReturn)
        {
            var (lower, top, _, manager) = MakeLandings();
            Place("StairsDown", LandingX + 1, LandingY);
            if (ordinaryReturn) Assert.True(lower.AddEntity(Factory.CreateEntity("StairsUp"), 40, 10));
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(top, RigCommand));
            Assert.True(Zone.MoveEntity(Actor, LandingX + 1, LandingY));
            var down = ZoneTransitionSystem.TransitionPlayerVertical(Actor, Zone, true, LandingX + 1, LandingY, manager);
            Assert.That(down.Success, Is.EqualTo(ordinaryReturn));
            if (ordinaryReturn) Assert.That((down.NewPlayerX, down.NewPlayerY), Is.EqualTo((40, 10)));
            else Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((LandingX + 1, LandingY)));
        }

        [Test]
        public void MarkerFreeVerticalTravelKeepsItsNormalSearch()
        {
            var (lower, top, _, manager) = MakeLandings();
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(top, RigCommand));
            Assert.True(lower.AddEntity(Factory.CreateEntity("StairsUp"), 40, 10));
            var down = ZoneTransitionSystem.TransitionPlayerVertical(Actor, Zone, true, LandingX - 1, LandingY, manager);
            Assert.True(down.Success);
            Assert.That((down.NewPlayerX, down.NewPlayerY), Is.EqualTo((LandingX, LandingY)));
        }

        private sealed class InterruptRig : Part
        {
            public System.Action Interrupt;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Interrupt();
                return true;
            }
        }

        [TestCase("remove landing", true)]
        [TestCase("remove landing", false)]
        [TestCase("break connection", true)]
        [TestCase("hide pin", false)]
        [TestCase("leave", true)]
        public void ChangedLandingBeforeCommitRefundsBothLengths(string change, bool pack)
        {
            var (lower, anchor, other, manager) = MakeLandings();
            var first = Carry(Cord);
            var second = Factory.CreateEntity(Cord);
            second.GetPart<RenderPart>().DisplayName = "other cord";
            Assert.True(Pack.AddObject(second));
            var row = Actions(second).Single(a => a.Name == RigCommand);
            bool called = false;
            Actor.AddPart(new InterruptRig { Interrupt = () =>
            {
                called = true;
                if (change == "remove landing") lower.RemoveEntity(other);
                if (change == "break connection") manager.RemoveConnection(manager.GetConnections(UpperZoneId).First());
                if (change == "hide pin") anchor.GetPart<RenderPart>().Visible = false;
                if (change == "leave") Zone.MoveEntity(Actor, 5, 5);
            } });
            Assert.False(pack ? Act(second, row.Command) : Act(anchor, RigCommand));
            Assert.True(called);
            foreach (var item in new[] { first, second })
            {
                Assert.That(Pack.Objects, Does.Contain(item));
                Assert.That(Units(item), Is.EqualTo(1));
                Assert.AreSame(Actor, item.GetPart<PhysicsPart>().InInventory);
            }
            Assert.That(manager.GetConnections(UpperZoneId), Is.Empty);
            Assert.That(manager.GetConnections(LowerZoneId), Is.Empty);
            Assert.False(anchor.HasPart<StairsDownPart>() || other.HasPart<StairsUpPart>());
            Assert.False(anchor.GetPart<RopeShortcutPart>().Installed || other.GetPart<RopeShortcutPart>().Installed);
        }

        [Test]
        public void DirectRigRequiresLocalDisclosureEvenWhenHoldingBothCords()
        {
            var (_, anchor, _, _) = MakeLandings();
            var spool = Carry(Cord);
            spool.GetPart<StackerPart>().StackCount = 2;
            var cell = Zone.GetEntityCell(anchor);
            var quoted = CellMenu(cell.X, cell.Y).Single(a => a.Name == RigCommand);
            cell.IsVisible = false;
            Assert.False(CellMenu(cell.X, cell.Y).Any(a => a.Name == RigCommand));
            Assert.False(ChooseRow(quoted, cell.X, cell.Y));
            Assert.That(Units(spool), Is.EqualTo(2));
        }

        [Test]
        public void CordQuoteCannotChangeTheSelectedStackOrItsCompanion()
        {
            var (_, anchor, _, _) = MakeLandings();
            var first = Carry(Cord);
            var second = Factory.CreateEntity(Cord);
            second.GetPart<RenderPart>().DisplayName = "my cord";
            Assert.True(Pack.AddObject(second));
            var row = Actions(second).Single(a => a.Name == RigCommand);
            Assert.False(Act(first, row.Command));
            Assert.True(Pack.RemoveObject(first));
            var other = Carry(Cord);
            Assert.False(Act(second, row.Command));
            Assert.That(Units(second) + Units(other), Is.EqualTo(2));
            Assert.True(Act(second, Actions(second).Single(a => a.Name == RigCommand).Command));
            Assert.False(Pack.Objects.Contains(second) || Pack.Objects.Contains(other));
            Assert.True(anchor.GetPart<RopeShortcutPart>().Installed);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void CutAnchorOnLedgeExplainsWhyExtraCordCannotHelp(int count)
        {
            var anchor = Place("RopeAnchor");
            var ledge = Place("DescentLedge");
            var cord = count > 0 ? Carry(Cord) : null;
            if (cord != null) cord.GetPart<StackerPart>().StackCount = count;
            var cell = Zone.GetEntityCell(anchor);
            string saved = anchor.GetPart<ExaminablePart>().Text;
            string description = ReadAnchor(Zone, anchor);
            StringAssert.Contains("no matching landing", description);
            StringAssert.Contains("stairs", description);
            Assert.That(anchor.GetPart<ExaminablePart>().Text, Is.EqualTo(saved));
            foreach (var menu in new[] { WorldInteractionSystem.GatherCellActions(anchor, cell, Actor),
                WorldInteractionSystem.BuildPileSummaryActions(cell, Actor) })
            {
                var row = menu.Single(a => a.Name == RigCommand);
                Assert.True(row.IsDisabled);
                StringAssert.Contains("no matching landing", row.Display);
                StringAssert.Contains("stairs", row.DisabledReason);
            }
            Assert.False(WorldInteractionSystem.GatherCellActions(ledge, cell, Actor).Any(a => a.Name == RigCommand));
            Assert.False(Act(anchor, RigCommand));
            if (cord != null)
            {
                var row = Actions(cord).Single(a => a.Name == RigCommand);
                Assert.True(row.IsDisabled);
                StringAssert.Contains("east", row.Display);
                Assert.That(Units(cord), Is.EqualTo(count));
                anchor.GetPart<RenderPart>().Visible = false;
                Assert.False(Actions(cord).Any(a => a.Name == RigCommand));
                Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, Actor).Any(a => a.Name == RigCommand));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneCordShowsTheActualShortfallFromEitherLandingAndPack(bool fromBelow)
        {
            var (lower, upper, bottom, manager) = MakeLandings();
            if (fromBelow) StandBy(lower, manager);
            var anchor = fromBelow ? bottom : upper;
            var cord = Carry(Cord);
            var cell = Zone.GetEntityCell(anchor);
            var text = ReadAnchor(Zone, anchor);
            StringAssert.Contains("1 more", text);
            StringAssert.Contains("mature knotflax", text);
            foreach (var row in new[] { Actions(cord).Single(a => a.Name == RigCommand),
                CellMenu(cell.X, cell.Y).Single(a => a.Name == RigCommand),
                WorldInteractionSystem.BuildPileSummaryActions(cell, Actor).Single(a => a.Name == RigCommand) })
            {
                Assert.True(row.IsDisabled);
                StringAssert.Contains("1 more", row.DisabledReason);
                StringAssert.Contains("mature knotflax", row.Hint);
            }
            Assert.That(Units(cord), Is.EqualTo(1));
            Assert.False(Act(anchor, RigCommand));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void ReadyPairedAnchorUsesOnePaymentFromPackOrLedge(bool fromBelow, bool fromPack)
        {
            var (lower, upper, bottom, manager) = MakeLandings();
            if (fromBelow) StandBy(lower, manager);
            var anchor = fromBelow ? bottom : upper;
            var cell = Zone.GetEntityCell(anchor);
            cell.IsVisible = cell.Explored = true;
            Place("DescentLedge", cell.X, cell.Y);
            var spare = Carry(Cord);
            spare.GetPart<StackerPart>().StackCount = 3;
            var picked = Factory.CreateEntity(Cord);
            picked.GetPart<RenderPart>().DisplayName = "my cord";
            Assert.True(Pack.AddObject(picked));
            Assert.That(Pack.Objects, Does.Contain(picked));
            var row = Actions(picked).Single(a => a.Name == RigCommand);
            Assert.False(row.IsDisabled);
            var pile = WorldInteractionSystem.BuildPileSummaryActions(cell, Actor).Single(a => a.Name == RigCommand);
            Assert.AreSame(anchor, pile.Via);
            Assert.That(CellMenu(cell.X, cell.Y).Count(a => a.Name == RigCommand), Is.EqualTo(1));
            Assert.True(fromPack ? Act(picked, row.Command) : ChooseRow(pile, cell.X, cell.Y));
            Assert.That(Pack.Objects.Contains(picked), Is.EqualTo(!fromPack));
            Assert.That(Units(spare), Is.EqualTo(fromPack ? 2 : 1));
            Assert.True(upper.GetPart<RopeShortcutPart>().Installed && bottom.GetPart<RopeShortcutPart>().Installed);
            Assert.False(Actions(spare).Any(a => a.Name == RigCommand));
            Assert.False(Act(spare, row.Command));
            Assert.That(Units(spare), Is.EqualTo(fromPack ? 2 : 1));
        }

        [Test]
        public void CordCannotPreviewThroughFogOrSpendAtAChangedLanding()
        {
            var (lower, anchor, other, manager) = MakeLandings();
            var cell = Zone.GetEntityCell(anchor);
            var cord = Carry(Cord);
            cord.GetPart<StackerPart>().StackCount = 2;
            cell.IsVisible = cell.Explored = true;
            var row = Actions(cord).Single(a => a.Name == RigCommand);
            cell.IsVisible = false;
            Assert.False(Actions(cord).Any(a => a.Name == RigCommand));
            Assert.False(Act(cord, row.Command));
            cell.IsVisible = true;
            Assert.True(lower.RemoveEntity(other));
            Assert.False(Act(cord, row.Command));
            Assert.True(Actions(cord).Single(a => a.Name == RigCommand).IsDisabled);
            Assert.That(Units(cord), Is.EqualTo(2));
            Assert.False(anchor.GetPart<RopeShortcutPart>().Installed);
        }

        [Test]
        public void CordDefersToUnvisitedLandingBeforeSuggestingHarvest()
        {
            var (_, anchor, _, manager) = MakeLandings(false);
            var cord = Carry(Cord);
            ReadAnchor(Zone, anchor);
            var row = Actions(cord).Single(a => a.Name == RigCommand);
            Assert.True(row.IsDisabled);
            StringAssert.Contains("ordinary stairs", row.DisabledReason);
            Assert.That(manager.CachedZones.Keys, Is.EquivalentTo(new[] { UpperZoneId }));
        }

        [Test]
        public void UnvisitedFarLandingPointsToOrdinaryStairsWithoutLoadingIt()
        {
            var (_, upperAnchor, _, manager) = MakeLandings(lowerVisited: false);
            var examine = upperAnchor.GetPart<ExaminablePart>();
            string flavor = examine.Text + "\nSomeone scratched an arrow into the pin.";
            string saved = examine.Text = flavor + "\n" + LegacyInstructions;
            int tick = Clock.TickCount;

            string description = ReadAnchor(Zone, upperAnchor);

            Assert.That(description, Does.Contain(flavor));
            Assert.That(description, Does.Not.Contain(LegacyInstructions));
            Assert.That(description, Does.Contain("ordinary stairs").IgnoreCase);
            Assert.That(examine.Text, Is.EqualTo(saved));
            Assert.That(manager.CachedZones.Keys, Is.EquivalentTo(new[] { UpperZoneId }));
            Assert.That(manager.ActiveZone, Is.SameAs(Zone));
            Assert.That(manager.GetConnections(UpperZoneId), Is.Empty);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void LowerLandingRigMenuRequiresTwoUsableCarriedCord(int carried)
        {
            var (lower, _, lowerAnchor, manager) = MakeLandings();
            StandBy(lower, manager);
            var loose = Place(Cord, LandingX - 1, LandingY + 1);
            loose.GetPart<StackerPart>().StackCount = 2;
            if (carried == 1)
                Carry(Cord);
            var unusable = Factory.CreateEntity(Cord);
            unusable.GetPart<StackerPart>().StackCount = 2;
            unusable.GetPart<RenderPart>().DisplayName = "frayed cord";
            Assert.True(Pack.AddObject(unusable));
            unusable.GetPart<PhysicsPart>().Takeable = false;

            string description = ReadAnchor(lower, lowerAnchor);
            Assert.That(description, Does.Contain("knotflax cord").IgnoreCase);
            Assert.That(description, Does.Contain("need two").IgnoreCase);
            var disabled = CellMenu(LandingX, LandingY).Single(action => action.Name == RigCommand);
            Assert.That(disabled.IsDisabled, Is.True);
            Assert.That(disabled.Command, Does.StartWith(InventoryAction.DisabledCommandPrefix));
            Assert.That(disabled.DisabledReason, Does.Contain("cord").IgnoreCase);
            Assert.False(Act(lowerAnchor, RigCommand));
            Assert.That(manager.GetConnections(LowerZoneId), Is.Empty);
            Assert.That(Units(loose), Is.EqualTo(2));
            Assert.That(Units(unusable), Is.EqualTo(2));
            Assert.That(Pack.Objects.Where(item => item.BlueprintName == Cord && item != unusable).Sum(Units), Is.EqualTo(carried));

            for (int i = carried; i < 2; i++)
                Carry(Cord);
            var ready = CellMenu(LandingX, LandingY).Single(action => action.Name == RigCommand);
            Assert.That(ready.IsDisabled, Is.False);
            Assert.That(ready.Command, Is.EqualTo(RigCommand));
            Assert.True(ChooseRow(ready, LandingX, LandingY));
            Assert.That(Units(loose), Is.EqualTo(2));
            Assert.That(Units(unusable), Is.EqualTo(2));
            Assert.That(Pack.Objects.Where(item => item.BlueprintName == Cord), Is.EquivalentTo(new[] { unusable }));
        }

        [Test]
        public void LocalClimbIsOfferedOnlyForAConnectedRopeInItsOwnDirection()
        {
            var (lower, upperAnchor, lowerAnchor, manager) = MakeLandings();
            var upper = Zone;
            var top = upper.GetCell(LandingX, LandingY);
            var bottom = lower.GetCell(LandingX, LandingY);
            top.IsVisible = top.Explored = bottom.IsVisible = bottom.Explored = true;
            List<InventoryAction> Rows(Entity owner, Cell cell)
                => WorldInteractionSystem.GatherCellActions(owner, cell, Actor);
            Assert.False(Rows(upperAnchor, top).Any(a => a.Name == "DescendStairs"));
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(upperAnchor, RigCommand));
            var beside = Rows(upperAnchor, top).Single(a => a.Name == "DescendStairs");
            Assert.True(beside.IsDisabled);
            StringAssert.Contains("rope", beside.Display);
            Assert.True(upper.MoveEntity(Actor, LandingX, LandingY));
            Assert.True(Rows(upperAnchor, top).Any(a => a.Display == "climb down the rope" && !a.IsDisabled));
            Assert.True(ZoneTransitionSystem.TransitionPlayerVertical(Actor, upper, true, LandingX, LandingY, manager).Success);
            manager.SetActiveZone(lower);
            Zone = SettlementRuntime.ActiveZone = lower;
            Assert.True(Rows(lowerAnchor, bottom).Any(a => a.Display == "climb up the rope" && !a.IsDisabled));
            manager.RemoveConnection(manager.GetConnections(UpperZoneId).Single(c => c.SourceZoneID == UpperZoneId));
            Assert.False(Rows(lowerAnchor, bottom).Any(a => a.Name == "AscendStairs"));
        }

        [Test]
        public void ExistingTaggedStairsCannotDivertTheInstalledRopeRoundTrip()
        {
            var (lower, upperAnchor, lowerAnchor, manager) = MakeLandings();
            var upper = Zone;
            var oldDown = Place("StairsDown", 40, 10);
            var oldUp = Factory.CreateEntity("StairsUp");
            Assert.True(lower.AddEntity(oldUp, 40, 10));
            Assert.True(oldDown.HasTag("StairsDown"));
            Assert.True(oldUp.HasTag("StairsUp"));
            var upperExamine = upperAnchor.GetPart<ExaminablePart>();
            var lowerExamine = lowerAnchor.GetPart<ExaminablePart>();
            string upperSaved = upperExamine.Text += "\n" + LegacyInstructions;
            string lowerSaved = lowerExamine.Text += "\n" + LegacyInstructions;
            var spool = Carry(Cord);
            spool.GetPart<StackerPart>().StackCount = 3;

            Assert.True(Act(upperAnchor, RigCommand));
            Assert.False(Act(upperAnchor, RigCommand));
            Assert.That(Pack.Objects, Does.Contain(spool));
            Assert.That(Units(spool), Is.EqualTo(1));
            string upperDescription = ReadAnchor(upper, upperAnchor);
            Assert.That(upperDescription, Does.Contain("descend").IgnoreCase);
            Assert.That(upperDescription, Does.Not.Contain(LegacyInstructions));
            Assert.That(upperExamine.Text, Is.EqualTo(upperSaved));
            Assert.True(upper.MoveEntity(Actor, LandingX, LandingY));

            var down = ZoneTransitionSystem.TransitionPlayerVertical(Actor, upper, true, LandingX, LandingY, manager);
            Assert.True(down.Success);
            Assert.That(down.NewZone, Is.SameAs(lower));
            Assert.That((down.NewPlayerX, down.NewPlayerY), Is.EqualTo((LandingX, LandingY)),
                "The existing distant staircase must not capture the rope landing.");

            manager.SetActiveZone(lower);
            Zone = SettlementRuntime.ActiveZone = lower;
            Assert.True(lower.MoveEntity(Actor, LandingX - 1, LandingY));
            string lowerDescription = ReadAnchor(lower, lowerAnchor);
            Assert.That(lowerDescription, Does.Contain("climb").IgnoreCase);
            Assert.That(lowerDescription, Does.Not.Contain(LegacyInstructions));
            Assert.That(lowerExamine.Text, Is.EqualTo(lowerSaved));
            Assert.True(lower.MoveEntity(Actor, LandingX, LandingY));

            var up = ZoneTransitionSystem.TransitionPlayerVertical(Actor, lower, false, LandingX, LandingY, manager);
            Assert.True(up.Success);
            Assert.That(up.NewZone, Is.SameAs(upper));
            Assert.That((up.NewPlayerX, up.NewPlayerY), Is.EqualTo((LandingX, LandingY)));
            Assert.NotNull(upper.GetEntityCell(oldDown));
            Assert.NotNull(lower.GetEntityCell(oldUp));
            Assert.That(Units(spool), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InstalledReadoutWithholdsDirectionWhenReciprocalAuthorityChanges(bool differentWorld)
        {
            var (lower, upperAnchor, lowerAnchor, manager) = MakeLandings();
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(upperAnchor, RigCommand));
            Assert.That(ReadAnchor(Zone, upperAnchor), Does.Contain("descend").IgnoreCase);
            if (differentWorld)
            {
                var otherWorld = OverworldZoneManager.CreateDetached(Factory, 128);
                otherWorld.SetActiveZone(lower);
                Assert.That(manager.CachedZones[LowerZoneId], Is.SameAs(lower));
            }
            else
            {
                var reverse = manager.GetConnections(LowerZoneId).Single(route => route.SourceZoneID == LowerZoneId);
                manager.RemoveConnection(reverse);
                manager.RegisterConnection(new ZoneConnection
                {
                    SourceZoneID = LowerZoneId,
                    SourceX = LandingX,
                    SourceY = LandingY,
                    TargetZoneID = UpperZoneId,
                    TargetX = LandingX + 1,
                    TargetY = LandingY,
                    Type = "StairsUp"
                });
            }

            Assert.That(ReadAnchor(Zone, upperAnchor), Does.Not.Contain("descend").IgnoreCase);
            Assert.True(upperAnchor.GetPart<RopeShortcutPart>().Installed);
            Assert.True(lowerAnchor.GetPart<RopeShortcutPart>().Installed);
        }

        private (Zone Lower, Entity UpperAnchor, Entity LowerAnchor, OverworldZoneManager Manager) MakeLandings(bool lowerVisited = true)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = SettlementRuntime.ActiveZone = new Zone(UpperZoneId);
            Assert.True(Zone.AddEntity(Actor, LandingX - 1, LandingY));
            var upperAnchor = AddAnchor(Zone, LowerZoneId, down: true);
            var lower = new Zone(LowerZoneId);
            var lowerAnchor = AddAnchor(lower, UpperZoneId, down: false);
            var worlds = new Dictionary<string, Zone> { { UpperZoneId, Zone } };
            if (lowerVisited)
                worlds.Add(LowerZoneId, lower);
            var manager = OverworldZoneManager.CreateDetached(Factory, 64);
            manager.ReplaceLoadedState(worlds, UpperZoneId, new Dictionary<string, List<ZoneConnection>>());
            return (lower, upperAnchor, lowerAnchor, manager);
        }

        private Entity AddAnchor(Zone zone, string otherZoneId, bool down)
        {
            var anchor = Factory.CreateEntity("RopeAnchor");
            Assert.True(zone.AddEntity(anchor, LandingX, LandingY));
            var landing = zone.GetEntityCell(anchor);
            landing.IsVisible = landing.Explored = true;
            anchor.AddPart(new RopeShortcutPart
            {
                ZoneID = zone.ZoneID,
                OtherZoneID = otherZoneId,
                X = LandingX,
                Y = LandingY,
                OtherX = LandingX,
                OtherY = LandingY,
                Down = down
            });
            return anchor;
        }

        private void StandBy(Zone zone, OverworldZoneManager manager)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = SettlementRuntime.ActiveZone = zone;
            manager.SetActiveZone(zone);
            Assert.True(zone.AddEntity(Actor, LandingX - 1, LandingY));
        }

        private string ReadAnchor(Zone zone, Entity anchor)
        {
            var cell = zone.GetEntityCell(anchor);
            cell.Explored = cell.IsVisible = true;
            var document = ExamineDocumentBuilder.BuildWorld(anchor, zone, cell, Actor);
            Assert.That(document, Is.Not.Null);
            return document.ToPlainText();
        }
    }
}
