using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class TurnbankVisitTests
    {
        private DensityLootTestScope scope;
        private OverworldZoneManager manager;
        private Zone zone;
        private Entity player, previousPlayer, notice;
        private InputHandler input;
        private Cell noticeCell;

        [SetUp]
        public void SetUp()
        {
            previousPlayer = StoryletPart.LocalPlayer;
            scope = new DensityLootTestScope();
            manager = OverworldZoneManager.CreateDetached(scope.Factory, 1, enableExploration: true);
            // Nell's original world has a v2 report identity and edition-zero terrain.
            typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(manager.WorldMap, new object[] { 0 });
            manager.SetActiveZone(manager.Wayhouse.ZoneID);
            zone = manager.ActiveZone;
            notice = zone.GetReadOnlyEntities().Single(e => e.GetProperty(SpreadWayhouseBuilder.RoleKey) == "notice");
            noticeCell = zone.GetEntityCell(notice);
            noticeCell.IsVisible = noticeCell.Explored = true;
            player = new Entity { ID = Guid.NewGuid().ToString("N"), BlueprintName = "Player" };
            player.SetTag("Player");
            player.AddPart(new PhysicsPart());
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 40, Max = 40, Owner = player };
            Assert.IsTrue(zone.AddEntity(player, noticeCell.X + 1, noticeCell.Y));
            StoryletPart.LocalPlayer = player;
            input = new GameObject("Turnbank notice reader").AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
        }

        [TearDown]
        public void TearDown()
        {
            if (input != null) UnityEngine.Object.DestroyImmediate(input.gameObject);
            scope?.Dispose();
            StoryletPart.LocalPlayer = previousPlayer;
        }

        private void Examine(Entity target, Cell cell, bool pile = false)
            => typeof(InputHandler).GetMethod("OpenWorldExamineReader", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(input, new object[] { target, cell, pile });

        private bool Witnessed(Entity reader, string worldKey, string zoneID)
            => (bool)typeof(SpreadWayhousePlan).Assembly.GetType("CavesOfOoo.Core.TurnbankVisit")
                .GetMethod("HasWitnessed", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { reader, worldKey, zoneID });

        [Test]
        public void ReadingRestoredNoticeSurvivesSaveAndDoesNotDependOnTheKeyOrTheCache()
        {
            var world = SpreadWayhousePlan.BindForSave(manager, null);
            var restored = SpreadWayhousePlan.Restore(world);
            typeof(OverworldZoneManager).GetProperty("Wayhouse").SetValue(manager, restored);
            typeof(SpreadWayhousePlan).GetMethod("RestoreInstalledGraph", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(restored, new object[] { manager, world });
            foreach (var owner in zone.GetReadOnlyEntities().Where(e =>
                e.GetProperty(SpreadWayhouseBuilder.RoleKey) == "key-sack" || e.GetProperty(SpreadWayhouseBuilder.RoleKey) == "cache").ToArray())
                zone.RemoveEntity(owner);

            string worldKey = manager.Exploration.WorldKey;
            Assert.IsFalse(Witnessed(player, worldKey, zone.ZoneID));
            Assert.IsNotNull(ExamineDocumentBuilder.BuildWorld(notice, zone, noticeCell, player));
            StringAssert.Contains("Turnbank wayhouse.", notice.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, noticeCell, player));
            Examine(notice, noticeCell, pile: true);
            Assert.IsFalse(Witnessed(player, worldKey, zone.ZoneID), "Neither a preview nor a pile summary identifies the sign.");
            int propertyCount = player.Properties.Count;
            Examine(notice, noticeCell);
            Examine(notice, noticeCell);
            Assert.AreEqual(propertyCount + 1, player.Properties.Count);
            Assert.IsTrue(Witnessed(player, worldKey, zone.ZoneID));

            using var bytes = new MemoryStream();
            SaveGraphSerializer.SaveEntityBody(player, new SaveWriter(bytes));
            bytes.Position = 0;
            var loaded = new Entity();
            SaveGraphSerializer.LoadEntityBody(loaded, new SaveReader(bytes, null));
            Assert.IsTrue(Witnessed(loaded, worldKey, zone.ZoneID));
            Assert.IsFalse(Witnessed(loaded, Guid.NewGuid().ToString("N"), zone.ZoneID));
            Assert.IsFalse(Witnessed(loaded, worldKey, "Overworld.0.0.0"));
        }

        [TestCase("fog")]
        [TestCase("other-reader")]
        [TestCase("changed-inscription")]
        [TestCase("copied-sign")]
        [TestCase("duplicate-at-site")]
        [TestCase("uninstalled")]
        public void IneligibleReadsDoNotGrantFirsthandKnowledge(string kind)
        {
            switch (kind)
            {
                case "fog": noticeCell.IsVisible = false; break;
                case "other-reader": StoryletPart.LocalPlayer = null; break;
                case "changed-inscription": notice.GetPart<ExaminablePart>().Text = "Keep off the grass."; break;
                case "copied-sign":
                case "duplicate-at-site":
                    var copy = scope.Factory.CreateEntity("Signpost");
                    copy.GetPart<ExaminablePart>().Text = notice.GetPart<ExaminablePart>().Text;
                    copy.Properties[SpreadWayhouseBuilder.RoleKey] = "notice";
                    Assert.IsTrue(zone.AddEntity(copy, noticeCell.X + (kind == "copied-sign" ? 1 : 0), noticeCell.Y));
                    notice = copy;
                    noticeCell = zone.GetEntityCell(copy);
                    noticeCell.IsVisible = noticeCell.Explored = true;
                    break;
                case "uninstalled":
                    var selected = SpreadWayhousePlan.Restore(SpreadWayhousePlan.BindForSave(manager, null));
                    typeof(OverworldZoneManager).GetProperty("Wayhouse").SetValue(manager, selected);
                    break;
            }
            Examine(notice, noticeCell);
            Assert.IsFalse(Witnessed(player, manager.Exploration.WorldKey, zone.ZoneID));
        }
    }
}
