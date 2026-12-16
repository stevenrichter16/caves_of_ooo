using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    /// <summary>Real inventory state, retained graphics, and existing input transitions.
    /// CPU ownership/layout assertions do not prove GPU color, pointer feel, or Deck play.</summary>
    public sealed class InventoryLedgerViewTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [TestCase(false)] [TestCase(true)]
        public void SelectedLongActionKeepsItsProductsLossAndPaymentVisibleBeforeSelection(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var item = r.Carry("DriedMeat"); r.Open(); r.Select(item);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
                const string quote = "Reclaim: 1 -> 1 recovered iron blank + 1 salvaged timber; shaped workmanship and old fastening lost (1 action, pack)";
                display.Actions = new List<InventoryAction> { new InventoryAction("preview", quote, "preview_only") };
                Call(r.UI, "OpenItemActionPopup", display);
                var popup = Get(r.UI, "_itemActionPopup"); var actions = (IList)Get(popup, "Actions");
                int selected = Enumerable.Range(0, actions.Count).Single(i => (string)Get(actions[i], "Command") == "preview_only");
                Set(popup, "CursorIndex", selected); Call(r.UI, "Render"); RequireView(r);
                var full = VisibleLabels(r).Where(t => Normal(t.Content).Contains(Normal(quote))).ToList();
                Assert.That(full, Has.Count.EqualTo(1), "The player must see the complete retained quote before committing, rather than a clipped row alone.");
                AssertTextFits(full[0]);
                Assert.False(r.UI.ConsumePendingEverydayTurn()); Assert.True(r.Pack.Contains(item));
            }
        }

        [Test]
        public void SelectedActionHintShowsCostAndClearsWhenChoiceChanges()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("GlowQuartz", 2);
                r.Open(); r.Select(item);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
                const string torchLabel = "Crack quartz with torch";
                const string torchHint = "Consumes 1 fuel from the lit torch. Leaves 6 fuel.";
                const string handLabel = "Crack quartz by hand";
                const string handHint = "Uses one mineral. The light lasts 30 turns.";
                display.Actions = new List<InventoryAction>
                {
                    new InventoryAction("torch preview", torchLabel, "torch_preview") { Hint = torchHint },
                    new InventoryAction("hand preview", handLabel, "hand_preview") { Hint = handHint }
                };
                display.Actions.AddRange(Enumerable.Range(0, 9).Select(i =>
                    new InventoryAction("extra" + i, "Other choice " + i, "extra_" + i)));
                Call(r.UI, "OpenItemActionPopup", display);
                var popup = Get(r.UI, "_itemActionPopup");
                var actions = (IList)Get(popup, "Actions");

                string Select(string command)
                {
                    Set(popup, "CursorIndex", Enumerable.Range(0, actions.Count)
                        .Single(i => (string)Get(actions[i], "Command") == command));
                    Call(r.UI, "Render"); RequireView(r);
                    return VisibleText(r);
                }

                Assert.That(Select("torch_preview"), Does.Contain(Normal(torchLabel)).And.Contain(Normal(torchHint))
                    .And.Not.Contain(Normal(handHint)));
                var hits = (IEnumerable)Get(r.UI, "_ledgerHits");
                Assert.That(hits.Cast<object>().Count(h => Get(h, "Kind").ToString() == "PopupRow"), Is.EqualTo(9),
                    "A one-line hint fits below the ordinary nine choices.");
                Assert.That(Select("hand_preview"), Does.Contain(Normal(handLabel)).And.Contain(Normal(handHint))
                    .And.Not.Contain(Normal(torchHint)));
                Assert.That(Select("drop"), Does.Not.Contain(Normal(torchHint)).And.Not.Contain(Normal(handHint)));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                Assert.True(r.Pack.Contains(item));
                Assert.AreEqual(2, item.GetPart<StackerPart>().StackCount);
            }
        }

        [Test]
        public void SelectedFourLineQuoteKeepsItsPriceAndSeparateHintVisible()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("DriedMeat");
                r.Open(); r.Select(item);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
                const string price = "Price: 7 drams and 2 lengths of timber.";
                const string quote = "Recover the usable fastenings from this worn field kit.\n"
                    + "The worker will return one iron blank and a salvage offcut.\n"
                    + "The old handles and their finish will be lost in the work.\n" + price;
                const string hint = "Collect the pieces from the tray after this action.";
                display.Actions = new List<InventoryAction>
                {
                    new InventoryAction("reclaim quote", quote, "reclaim_preview") { Hint = hint }
                };
                Call(r.UI, "OpenItemActionPopup", display);
                var popup = Get(r.UI, "_itemActionPopup");
                var actions = (IList)Get(popup, "Actions");
                Set(popup, "CursorIndex", Enumerable.Range(0, actions.Count)
                    .Single(i => (string)Get(actions[i], "Command") == "reclaim_preview"));
                Call(r.UI, "Render"); RequireView(r);

                var labels = VisibleLabels(r);
                var quoteLabel = labels.Single(t => Normal(t.Content).Contains(Normal(quote)));
                var hintLabel = labels.Single(t => Normal(t.Content).Contains(Normal(hint)));
                StringAssert.Contains(price, quoteLabel.Content);
                AssertTextFits(quoteLabel);
                AssertTextFits(hintLabel);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void ActionPreviewKeepsShortRowsStableAndScrollsToTheRealLaterChoice()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("DriedMeat"); r.Open(); r.Select(item);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
                display.Actions = Enumerable.Range(0, 11).Select(i => new InventoryAction("p" + i,
                    i == 0 ? new string('x', 70) : i == 10 ? new string('z', 400) : "choice " + i, "preview_" + i)).ToList();
                Call(r.UI, "OpenItemActionPopup", display);
                var popup = Get(r.UI, "_itemActionPopup"); var actions = (IList)Get(popup, "Actions");
                Action<int> select = index => { Set(popup, "CursorIndex", Enumerable.Range(0, actions.Count).Single(i => (string)Get(actions[i], "Command") == "preview_" + index)); Call(r.UI, "Render"); RequireView(r); };
                select(0);
                var boundary = VisibleLabels(r).Single(t => t.Content == new string('x', 70));
                AssertTextFits(boundary); // The letter prefix makes this otherwise short label clip.
                float previewHeight = boundary.rectTransform.rect.height;
                select(1);
                Assert.False(VisibleLabels(r).Any(t => t.Content == new string('x', 70)), "Changing the selection must clear the old preview.");
                var shortPreview = VisibleLabels(r).Single(t => t.Content == "choice 1");
                Assert.AreEqual(previewHeight, shortPreview.rectTransform.rect.height);
                select(10);
                var overflow = VisibleLabels(r).Single(t => t.Content.Contains('\n') && t.Content.StartsWith("zzz"));
                Assert.That(overflow.Content, Does.EndWith("..."), "Preview overflow must be announced, not silently clipped or claimed complete.");
                AssertTextFits(overflow);
                var hits = (IEnumerable)Get(r.UI, "_ledgerHits");
                Assert.True(hits.Cast<object>().Any(h => Get(h, "Kind").ToString() == "PopupRow" && (int)Get(h, "Index") == (int)Get(popup, "CursorIndex")), "The scrolled row must still target its original action index.");
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void KeyboardPrefixAloneCanRequireAnActionPreview()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("DriedMeat"); r.Open(); r.Select(item);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
                string text = new string('x', 70);
                display.Actions = new List<InventoryAction> { new InventoryAction("boundary", text, "boundary_only") };
                Call(r.UI, "OpenItemActionPopup", display);
                var popup = Get(r.UI, "_itemActionPopup"); var actions = (IList)Get(popup, "Actions");
                Set(popup, "CursorIndex", Enumerable.Range(0, actions.Count).Single(i => (string)Get(actions[i], "Command") == "boundary_only"));
                Call(r.UI, "Render"); RequireView(r);
                var preview = VisibleLabels(r).Single(t => t.Content == text);
                AssertTextFits(preview); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void OpenAndCloseOwnExactlyOneCameraBoundViewAndReturnTheSameWorld(bool flat)
        {
            using (var r = new Rig(flat))
            {
                Assert.IsEmpty(r.UI.GetComponentsInChildren<Canvas>(false));
                var item = r.Carry("HealingTonic");
                var origin = r.Zone.GetEntityCell(r.Player);
                Canvas first = null;
                for (int pass = 0; pass < 2; pass++)
                {
                    r.Open();
                    var canvas = RequireView(r);
                    if (first == null) first = canvas;
                    else Assert.AreSame(first, canvas, "Reopen reuses one retained view rather than leaking another painter.");
                    Assert.AreEqual(RenderMode.ScreenSpaceCamera, canvas.renderMode);
                    Assert.AreSame(r.Camera, canvas.worldCamera);
                    Assert.AreEqual(0, canvas.gameObject.layer);
                    Assert.That(r.Camera.cullingMask & (1 << canvas.gameObject.layer), Is.Not.Zero);
                    Assert.Zero(r.PopupCamera.cullingMask & (1 << canvas.gameObject.layer));
                    Assert.Greater(canvas.planeDistance, r.Camera.nearClipPlane);
                    Assert.Less(canvas.planeDistance, r.Camera.farClipPlane);
                    Assert.True(r.Renderer.Paused);
                    Assert.AreEqual(new Rect(0, 0, 1, 1), r.Camera.rect);
                    foreach (string tab in new[] { "Equipment", "Inventory", "Tinkering", "Abilities", "Crafting" })
                        Assert.That(VisibleText(r), Does.Contain(tab.ToUpperInvariant()), "All five existing modes stay discoverable.");
                    Assert.Zero(r.Main.GetUsedTilesCount(), "Do not retain a duplicate legacy inventory behind the Canvas.");
                    Call(r.Renderer, "LateUpdate");
                    Assert.Zero(r.Main.GetUsedTilesCount(), "The first paused frame must not restore displaced world glyphs.");
                    r.UI.Close(); Call(r.Input, "CloseInventory");
                    Assert.False(canvas.isActiveAndEnabled);
                    Assert.False(r.Renderer.Paused);
                    Assert.AreEqual(flat ? 1.5f : 1f, r.Main.layoutGrid.cellSize.y);
                    Assert.AreSame(flat ? r.Main : null, r.Follow.WorldTilemap);
                    Assert.AreSame(origin, r.Zone.GetEntityCell(r.Player));
                    Assert.True(r.Pack.Contains(item));
                    Assert.IsNull(r.UI.ConsumePendingThrowRequest());
                    Assert.False(r.UI.ConsumePendingEverydayTurn());
                }
            }
        }

        [TestCase(1)] [TestCase(5)] [TestCase(10000000)]
        public void PackQuantityAndWeightAreSeparateVisibleColumnsFromTheActualItem(int count)
        {
            using (var r = new Rig())
            {
                // Stress numeric column capacity independently of the player's
                // carry limit; this is a display fixture, not a gameplay grant.
                if (count > 5) r.Pack.MaxWeight = -1;
                var food = r.Carry("DriedMeat", count);
                r.Open(); r.Select(food);
                var canvas = RequireView(r);
                var display = InventoryScreenData.Build(r.Player).Categories.SelectMany(c => c.Items).Single(i => i.Item == food);
                var labels = VisibleLabels(r);
                var quantityHeader = labels.Where(t => Normal(t.Content) == "QTY").OrderBy(t => Bounds(canvas, t).xMin).First();
                var weightHeader = labels.Where(t => Normal(t.Content) == "WT").OrderBy(t => Bounds(canvas, t).xMin).First();
                Rect quantity = Bounds(canvas, quantityHeader), weight = Bounds(canvas, weightHeader);
                var name = labels.FirstOrDefault(t => Normal(t.Content) == Normal(food.GetPart<RenderPart>().DisplayName)
                    && Bounds(canvas, t).xMin < quantity.xMin);
                Assert.NotNull(name, "The exact owner has a visible name without a duplicate generated quantity suffix.");
                Rect row = Bounds(canvas, name);
                string quantityText = count == 10000000 ? "~10M" : display.StackCount.ToString();
                string weightText = display.Weight >= 1000000 ? "~" + display.Weight / 1000000 + "M" : display.Weight.ToString();
                var quantityCell = labels.SingleOrDefault(t => Normal(t.Content) == quantityText
                    && SameRow(canvas, name, t) && Bounds(canvas, t).center.x >= quantity.xMin
                    && Bounds(canvas, t).center.x < weight.xMin);
                var weightCell = labels.SingleOrDefault(t => Normal(t.Content) == Normal(weightText)
                    && SameRow(canvas, name, t) && Bounds(canvas, t).center.x >= weight.xMin);
                Assert.NotNull(quantityCell); Assert.NotNull(weightCell);
                StringAssert.Contains("QUANTITY " + count, VisibleText(r));
                StringAssert.Contains("WEIGHT " + display.Weight + " LB", VisibleText(r));
                Assert.LessOrEqual(row.xMax, Bounds(canvas, quantityCell).xMin);
                Assert.LessOrEqual(Bounds(canvas, quantityCell).xMax, Bounds(canvas, weightCell).xMin);
                AssertTextFits(name); AssertTextFits(quantityCell); AssertTextFits(weightCell);
                Assert.AreEqual(count, food.GetPart<StackerPart>().StackCount);
                Assert.True(r.Pack.Contains(food));
            }
        }

        [TestCase("LongSword", "2d12+3", 0, 0, "DAMAGE: 2D12+3 PER PENETRATION.")]
        [TestCase("LeatherArmor", null, 3, -1, "ARMOR VALUE (AV): +3. DODGE VALUE (DV): -1.")]
        [TestCase("Buckler", null, 1, 1, "ARMOR VALUE (AV): +1. DODGE VALUE (DV): +1.")]
        [TestCase("LeatherArmor", null, 0, 0, "ARMOR VALUE (AV): +0. DODGE VALUE (DV): +0.")]
        [TestCase("LeatherArmor", null, -2, 12, "ARMOR VALUE (AV): -2. DODGE VALUE (DV): +12.")]
        [TestCase("DriedMeat", null, 0, 0, "EAT ONE UNIT.")]
        public void SelectedPackDetailsShowCurrentWeaponDamageOrArmorDefenseWithoutClipping(
            string blueprint, string damage, int av, int dv, string expected)
        {
            using (var r = new Rig())
            {
                var item = r.Carry(blueprint);
                if (damage != null) item.GetPart<MeleeWeaponPart>().BaseDamage = damage;
                if (item.GetPart<ArmorPart>() is ArmorPart armor) { armor.AV = av; armor.DV = dv; }
                r.Open(); r.Select(item);
                var canvas = RequireView(r); var labels = VisibleLabels(r);
                Assert.False(labels.Any(t => Normal(t.Content) == "WORN"));
                var metric = labels.Single(t => Normal(t.Content).Contains(expected));
                var weightHeader = labels.Where(t => Normal(t.Content) == "WT").OrderBy(t => Bounds(canvas, t).xMin).First();
                Assert.Greater(Bounds(canvas, metric).xMin, Bounds(canvas, weightHeader).xMax, "Combat facts are in the selected-item pane.");
                AssertTextFits(metric);
                Assert.False(labels.Any(t => t.Content == "[E]"));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void PackToolsShowLiveContentsBeforeTheirUseInstructions(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var skin = r.Factory.CreateEntity("Waterskin");
                var water = skin.GetPart<WaterskinPart>();
                water.Charges = 2;
                Assert.That(r.Pack.AddObject(skin), Is.True);
                r.Open(); r.Select(skin);
                RequireView(r);
                string current = water.Charges + "/" + water.Capacity;
                var overview = VisibleLabels(r).Single(label => label.Content.StartsWith(current + "\n", StringComparison.Ordinal));
                Assert.That(overview.Content, Does.Contain("fill"));
                AssertTextFits(overview);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void ASecondaryCookingGuideDoesNotReplaceThePacksEatingAndHealingFacts(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var raw = r.Carry("LakePerch");
                r.Open(); r.Select(raw);
                RequireView(r);
                var overview = VisibleLabels(r).Single(label => label.Content.Contains("Eat one unit."));
                Assert.That(overview.Content, Does.Contain("Heals 2d4 HP."));
                Assert.That(Normal(overview.Content), Does.Contain("NO USABLE FIRE WITHIN REACH").IgnoreCase);
                Assert.That(overview.Content, Does.Not.Contain("burning object"));
                AssertTextFits(overview);
            }
        }

        [TestCase("HandPump", false)] [TestCase("HandPump", true)]
        [TestCase("Dagger", false)] [TestCase("Dagger", true)]
        public void PackOverviewShowsRepairBesideTheSelectedItemWithoutReplacingItsUses(string blueprint, bool flat)
        {
            using (var r = new Rig(flat))
            {
                var sound = r.Factory.CreateEntity(blueprint);
                Assert.True(r.Pack.AddObject(sound));
                var damaged = r.Factory.CreateEntity(blueprint);
                damaged.GetPart<RenderPart>().DisplayName = "damaged test item";
                Assert.True(damaged.ApplyEffect(new BrokenEffect()));
                Assert.True(r.Pack.AddObject(damaged));
                r.Open(); r.Select(damaged);
                RequireView(r);
                var labels = VisibleLabels(r);
                AssertTextFits(labels.Single(label => label.Content == "Needs repair"));
                string use = blueprint == "Dagger" ? "per penetration" : "visible pool";
                Assert.That(labels.Any(label => Normal(label.Content).IndexOf(use, StringComparison.OrdinalIgnoreCase) >= 0), Is.True);
                var full = r.UI.SelectedDecisionPresentation(out _, includeAllDetails: true);
                Assert.That(full.Sections.Count(section => section.Heading == "Needs repair"), Is.EqualTo(1));
                Assert.That(full.Facts.Any(fact => fact.Label == "Repair"), Is.False);
                if (blueprint == "Dagger")
                    Assert.That(full.Sections.Single(section => section.Heading == "Needs repair").Text, Does.Contain("1 steel blade"));
                r.Select(sound);
                Assert.That(VisibleLabels(r).Any(label => label.Content == "Needs repair"), Is.False);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void NarrowPackKeepsTheRepairNoticeClearOfBrowseControls()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("Dagger");
                Assert.True(item.ApplyEffect(new BrokenEffect()));
                r.Open(); r.Select(item);
                for (int i = 0; i < 4; i++) Call(r.UI, "ChangeDenseTextScale", 1);
                var canvas = RequireView(r);
                Assert.That(((InventoryPackLayout)Get(r.UI, "_denseLayout")).HasDetails, Is.False);
                var labels = VisibleLabels(r);
                var notice = labels.Single(label => label.Content == "Needs repair");
                var grouping = labels.Single(label => label.Content == "Grouped" || label.Content == "Singles");
                Assert.That(Bounds(canvas, notice).Overlaps(Bounds(canvas, grouping)), Is.False);
                AssertTextFits(notice);
                Call(r.Input, "OpenInventoryDetailsReader");
                Assert.That(r.Reader.Document.Sections.Single(section => section.Heading == "Needs repair").Text,
                    Does.Contain("1 steel blade"));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void EquippedMarkerFollowsWeightAndIsAbsentForUnequippedItems(bool equipped)
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("LongSword");
                if (equipped) Assert.True(r.Pack.EquipToBodyPart(sword, r.Player.GetPart<Body>().GetParts().First(p => p.Type == "Hand")));
                r.Open(); r.Select(sword);
                var canvas = RequireView(r); var labels = VisibleLabels(r);
                var qtyHeader = labels.Where(t => Normal(t.Content) == "QTY").OrderBy(t => Bounds(canvas, t).xMin).First();
                var wtHeader = labels.Where(t => Normal(t.Content) == "WT").OrderBy(t => Bounds(canvas, t).xMin).First();
                var name = labels.First(t => Normal(t.Content) == Normal(sword.GetDisplayName()) && Bounds(canvas, t).xMin < Bounds(canvas, qtyHeader).xMin);
                var weight = labels.Single(t => SameRow(canvas, name, t) && Normal(t.Content) == InventoryPart.GetItemWeight(sword).ToString()
                    && Bounds(canvas, t).center.x >= Bounds(canvas, wtHeader).xMin);
                var markers = labels.Where(t => t.Content == "[E]" && SameRow(canvas, name, t)).ToList();
                Assert.AreEqual(equipped ? 1 : 0, markers.Count);
                // Shared row edges can differ by one projection ULP in camera space.
                if (equipped) { Assert.GreaterOrEqual(Bounds(canvas, markers[0]).xMin + .1f, Bounds(canvas, weight).xMax); AssertTextFits(markers[0]); }
                Assert.AreEqual(equipped, sword.GetPart<PhysicsPart>().Equipped == r.Player);
            }
        }

        [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void SecondaryModesHaveTheirOwnRetainedContentWithoutLegacyTilePainting(int panel)
        {
            using (var r = new Rig())
            {
                var food = r.Carry("DriedMeat", 3);
                if (r.Player.GetPart<ActivatedAbilitiesPart>() == null) r.Player.AddPart(new ActivatedAbilitiesPart());
                r.Open(); Set(r.UI, "_panel", panel); Call(r.UI, "Render"); RequireView(r);
                string text = VisibleText(r);
                if (panel == 2)
                {
                    StringAssert.Contains("RECIPES", text);
                    StringAssert.Contains("COST", text);
                }
                else if (panel == 3)
                {
                    StringAssert.Contains("HOTBAR", text);
                    foreach (char key in "1234567890")
                        Assert.That(text.Contains("[" + key + "]") || text.Contains("SLOT " + key),
                            Is.True, "All ten actual hotbar slots need an identifiable row: " + key);
                }
                else
                {
                    StringAssert.Contains("FORGE", text);
                    StringAssert.Contains("BREW", text);
                    StringAssert.Contains("RESULT", text);
                }
                Assert.Zero(r.Main.GetUsedTilesCount(), "A secondary mode cannot secretly retain the old tile painter.");
                Assert.AreEqual(panel, Get(r.UI, "_panel"));
                Assert.AreEqual(3, food.GetPart<StackerPart>().StackCount);
                Assert.True(r.Pack.Contains(food));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false, 0)]
        [TestCase(true, 1)]
        public void ArmorByLocationShowsTheSelectedHandWithoutHidingSwingRoles(bool flat, int side)
        {
            using (var r = new Rig(flat))
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                var item = r.Carry("Buckler");
                Assert.True(InventorySystem.Equip(r.Player, item, hands[side]));
                r.Open();
                var canvas = RequireView(r);
                var labels = VisibleLabels(r);
                var line = labels.Single(t => t.Content.StartsWith("HP "));
                StringAssert.Contains("DV " + CombatSystem.GetDV(r.Player), line.Content);
                StringAssert.Contains("AV by location 0-1", line.Content);
                AssertTextFits(line);
                foreach (var part in r.Player.GetPart<Body>().GetParts())
                {
                    var name = labels.FirstOrDefault(t => t.Content == part.GetDisplayName());
                    if (name == null) continue;
                    var bounds = Bounds(canvas, name);
                    var nearby = labels.Where(t => t.Content.StartsWith("AV ") && SameRow(canvas, t, name)
                        && Bounds(canvas, t).xMin >= bounds.xMax
                        && Bounds(canvas, t).xMin - bounds.xMax < 25).ToList();
                    if (part.Abstract || part.TargetWeight <= 0) Assert.IsEmpty(nearby, name.Content);
                    else
                    {
                        Assert.AreEqual(1, nearby.Count, name.Content);
                        Assert.AreEqual(part == hands[side] ? "AV 1" : "AV 0", nearby[0].Content, name.Content);
                        AssertTextFits(nearby[0]); AssertTextFits(name);
                    }
                }
                Assert.AreEqual(1, labels.Count(t => t.Content == "AV 1"));
                Assert.AreEqual(6, labels.Count(t => t.Content == "AV 0"));
                StringAssert.Contains("FIST (MAIN SWING)", VisibleText(r));
                StringAssert.Contains("FIST (15% TO SWING)", VisibleText(r));
                Assert.That(SidebarStateBuilder.Build(r.Player, r.Zone, null).VitalLines,
                    Does.Contain("AV 0-1 | DV " + CombatSystem.GetDV(r.Player)));
                Call(r.Input, "OpenPlayerStatusReader");
                StringAssert.Contains("AV: 0-1", (string)Get(r.Reader, "_message"));
                StringAssert.Contains("AV varies by hit location.", (string)Get(r.Reader, "_message"));
                Assert.AreSame(item, hands[side].Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(2)]
        [TestCase(12)]
        public void ArmorByLocationRefreshesNaturalArmorShatterAndRemoval(int naturalAV)
        {
            using (var r = new Rig())
            {
                var hide = r.Player.GetPart<ArmorPart>();
                if (hide == null) { hide = new ArmorPart(); r.Player.AddPart(hide); }
                hide.AV = naturalAV;
                var cap = r.Carry("LeatherCap");
                cap.GetPart<ArmorPart>().AV = 4;
                Assert.True(InventorySystem.Equip(r.Player, cap));
                r.Open(); RequireView(r);
                StringAssert.Contains($"AV BY LOCATION {naturalAV}-{naturalAV + 4}", VisibleText(r));
                Assert.True(VisibleLabels(r).Any(t => t.Content == $"AV {naturalAV + 4}"));
                foreach (var text in VisibleLabels(r).Where(t => t.Content.StartsWith("HP ") || t.Content.StartsWith("AV ")))
                    AssertTextFits(text);
                Assert.True(r.Player.ApplyEffect(new ShatterArmorEffect()));
                Call(r.UI, "Rebuild"); Call(r.UI, "Render"); RequireView(r);
                StringAssert.Contains($"AV BY LOCATION {naturalAV - 2}-{naturalAV + 2}", VisibleText(r));
                Assert.True(VisibleLabels(r).Any(t => t.Content == $"AV {naturalAV + 2}"));
                Assert.True(InventorySystem.UnequipItem(r.Player, cap));
                Call(r.UI, "Rebuild"); Call(r.UI, "Render"); RequireView(r);
                Assert.That(VisibleLabels(r).Single(t => t.Content.StartsWith("HP ")).Content, Does.EndWith($"AV by location {naturalAV - 2}"));
                Assert.False(VisibleLabels(r).Any(t => t.Content == $"AV {naturalAV + 2}"));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(null)]
        [TestCase("Torch")]
        [TestCase("Buckler")]
        public void HandCardsDistinguishAnOpeningFistFromAnExtraSwing(string left)
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                if (left != null) Assert.True(r.Pack.EquipToBodyPart(r.Carry(left), hands[0]));
                var item = r.Carry("Dagger");
                Assert.True(r.Pack.EquipToBodyPart(item, hands[1]));
                r.Open(); RequireView(r);
                StringAssert.Contains("FIST (MAIN SWING)", VisibleText(r));
                StringAssert.Contains("15% TO SWING", VisibleText(r));
                Assert.AreSame(item, hands[1].Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(-30, 0)]
        [TestCase(7, 22)]
        [TestCase(150, 100)]
        public void HandCardsUseTheWearersActualSwingChance(int bonus, int shown)
        {
            using (var r = new Rig())
            {
                r.Player.Statistics["MultiWeaponSkillBonus"] = new Stat { Owner = r.Player,
                    Name = "MultiWeaponSkillBonus", BaseValue = bonus, Min = -200, Max = 200 };
                r.Open(); RequireView(r);
                StringAssert.Contains($"FIST ({shown}% TO SWING)", VisibleText(r));
                Assert.True(r.Player.GetPart<Body>().GetPartsByType("Hand").All(h => h.Equipped == null));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChoosingAHandShowsWhichSwingWillUseTheGearBeforeCommitting(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                var light = r.Carry("Torch");
                Assert.True(r.Pack.EquipToBodyPart(light, hands[0]));
                var item = r.Carry("Dagger");
                r.Open(); RequireView(r);
                Set(r.UI, "_equipmentGearItem", item);
                Call(r.UI, "ActivateEquipmentGear");
                StringAssert.Contains("RIGHT HAND - 15% TO SWING", VisibleText(r));
                StringAssert.Contains("NO EQUIPMENT WILL BE REMOVED", VisibleText(r));
                Call(r.UI, "OpenBodyPartPicker");
                StringAssert.Contains("LEFT HAND - MAIN SWING", VisibleText(r));
                StringAssert.Contains("RIGHT HAND - 15% TO SWING", VisibleText(r));
                Call(r.UI, "ChooseManualEquipmentPlacement", item, hands[0]);
                StringAssert.Contains("LEFT HAND - MAIN SWING", VisibleText(r));
                StringAssert.Contains("WILL UNEQUIP", VisibleText(r));
                Assert.AreSame(light, hands[0].Equipped);
                Assert.IsNull(hands[1].Equipped);
                Assert.True(r.Pack.Objects.Contains(item));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ASecondHandSupportingTheSameItemGetsNoPhantomSwing(int first)
        {
            using (var r = new Rig())
            {
                var hands = r.Player.GetPart<Body>().GetPartsByType("Hand");
                var item = r.Carry("Greatsword");
                Assert.True(InventorySystem.Equip(r.Player, item, hands[first]));
                r.Open(); RequireView(r);
                string text = VisibleText(r);
                StringAssert.Contains("SUPPORT ONLY", text);
                StringAssert.Contains("MAIN SWING", text);
                StringAssert.DoesNotContain("TO SWING", text);
                StringAssert.DoesNotContain("FIST (", text);
                Assert.AreSame(item, hands[1 - first].Equipped);
                Assert.AreSame(item, StartingBuildService.PrimaryHandWeapon(r.Player));
            }
        }

        [Test]
        public void ActualBodyHandsAndEquippedOwnersRemainSeparateInTheEquipmentRail()
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("LongSword"); var shield = r.Carry("Buckler");
                var hands = r.Player.GetPart<Body>().GetParts().Where(p => p.Type == "Hand").ToList();
                Assert.AreEqual(2, hands.Count, "Use the actual authored Player body.");
                Assert.True(r.Pack.EquipToBodyPart(sword, hands[0]));
                Assert.True(r.Pack.EquipToBodyPart(shield, hands[1]));
                r.Open(); RequireView(r);
                var slots = InventoryScreenData.Build(r.Player).Equipment.Where(s => s.EquippedItem == sword || s.EquippedItem == shield).ToList();
                Assert.AreEqual(2, slots.Count); Assert.AreNotEqual(slots[0].BodyPartName, slots[1].BodyPartName);
                string text = VisibleText(r);
                foreach (var slot in slots)
                {
                    StringAssert.Contains(slot.BodyPartName.ToUpperInvariant(), text);
                    StringAssert.Contains(slot.ItemName.ToUpperInvariant(), text);
                }
                Assert.AreSame(r.Player, sword.GetPart<PhysicsPart>().Equipped);
                Assert.AreSame(r.Player, shield.GetPart<PhysicsPart>().Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        sealed class SectionCaptureNote : IItemEnhancement
        {
            public override string Name => "SectionCaptureNote";
            public int Calls;
            public override string GetEffectDescription() { Calls++; return "A conditional inspection note."; }
        }

        [Test]
        public void StructuredOverviewRepaintsAndTextControlsDoNotRecaptureDescriptionProviders()
        {
            using (var r = new Rig())
            {
                var item = r.Carry("Dagger"); var note = new SectionCaptureNote(); item.AddPart(note);
                r.Open(); r.Select(item); RequireView(r);
                int before = note.Calls; Assert.Greater(before, 0);
                for (int i = 0; i < 3; i++) Call(r.UI, "Render");
                Call(r.UI, "ChangeDenseTextScale", 1); Call(r.UI, "ChangeDenseTextScale", -1);
                Call(r.UI, "BeginInventorySearch");
                Set(r.UI, "_inventorySearchActive", false); Call(r.UI, "SetInventoryQuery", "");
                Assert.AreEqual(before, note.Calls, "Painting/layout/search must use the retained capture.");
                var document = r.UI.SelectedDecisionPresentation(out string text);
                Assert.NotNull(document); Assert.AreEqual(before + 1, note.Calls, "An explicit read captures once.");
                StringAssert.Contains("A conditional inspection note.", text);
                Assert.True(r.Pack.Contains(item)); Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void HybridEquipmentOverviewUsesDistinctHeadersForBothStatFamilies(bool flat)
        {
            using (var r = new Rig(flat))
            {
                var item = r.Carry("Dagger");
                item.AddPart(new ArmorPart { AV = 2, DV = 1 });
                Assert.True(InventorySystem.Equip(r.Player, item));
                r.Open(); Set(r.UI, "_panel", 0);
                var slots = InventoryScreenData.Build(r.Player).Equipment;
                Set(r.UI, "_equipCursorIndex", slots.FindIndex(slot => slot.EquippedItem == item));
                Call(r.UI, "Render"); RequireView(r);
                var labels = VisibleLabels(r);
                var combat = labels.Single(label => label.Content == "COMBAT");
                var protection = labels.Single(label => label.Content == "PROTECTION");
                var damage = labels.Single(label => label.Content.Contains("per penetration"));
                Assert.AreNotEqual(combat.color, damage.color); Assert.AreEqual(combat.color, protection.color);
                AssertTextFits(combat); AssertTextFits(protection); AssertTextFits(damage);
                Assert.True(labels.Any(label => label.Content.Contains("Armor value (AV): +2.\nDodge value (DV): +1.")));
                Assert.False(labels.Any(label => label.Content.Contains("Full details")));
                Assert.AreSame(r.Player, item.GetPart<PhysicsPart>().Equipped);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void EquipmentRowsAndSelectedPaneShowOwnedStatsAndElementalEffects()
        {
            using (var r = new Rig(false))
            {
                var sword = r.Carry("FlamingSword");
                var cloak = r.Carry("ColdwardCloak");
                var torch = r.Carry("Torch");
                r.Open();

                void Highlight(Entity item)
                {
                    Set(r.UI, "_equipmentGearFocus", true);
                    Set(r.UI, "_equipmentGearItem", item);
                    Call(r.UI, "Render");
                    RequireView(r);
                }
                string PanelText() => string.Join("\n", VisibleLabels(r).Select(label => label.Content));

                Highlight(sword);
                string swordText = PanelText();
                StringAssert.Contains("DMG 1d8  PEN +2", swordText);
                StringAssert.Contains("AV +0  DV -1", swordText);
                StringAssert.Contains("Damage: 1d8 per penetration.\nHit bonus: +0.\nPenetration bonus: +2.", swordText);
                StringAssert.Contains("Damage type: heat.", swordText);
                StringAssert.Contains("ON DAMAGING HITS (TARGET MAY RESIST) 30%: SET ABLAZE", Normal(swordText));
                Assert.False(VisibleLabels(r).Any(label => label.Content == "Fits"));

                Highlight(cloak);
                string cloakText = PanelText();
                StringAssert.Contains("Armor value (AV): +0.\nDodge value (DV): -1.", cloakText);
                StringAssert.Contains("Cold resistance +50", cloakText);
                StringAssert.DoesNotContain("Set ablaze", cloakText);

                Highlight(torch);
                string torchText = PanelText();
                StringAssert.Contains("FLAME AND FUEL", torchText);
                StringAssert.Contains("50/50", torchText);
                StringAssert.Contains("about 167 turns", torchText);
                StringAssert.Contains("no light", torchText);
                StringAssert.Contains("hand or pack", torchText);
                StringAssert.DoesNotContain("Cold resistance +50", torchText);
                var full = r.UI.SelectedDecisionPresentation(out _, includeAllDetails: true);
                Assert.That(full.Sections.Any(section => section.Heading == "Field use"
                    && section.Text.Contains("Costs one fuel and one action.")));
                Assert.That(full.Sections.Any(section => section.Heading == "Equipment comparison"));
                Assert.That(new[] { sword, cloak, torch }.All(item => r.Pack.Contains(item)));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase("Torch", "50/50", "167 turns")]
        [TestCase("WickrushCandle", "24/24", "48 turns")]
        public void LitPortableLightsFitTheEquipmentPanel(string blueprint, string amount, string duration)
        {
            using (var r = new Rig(false))
            {
                // Candles have no stack counter. Use the actual shipped item unchanged.
                var item = r.Factory.CreateEntity(blueprint);
                Assert.True(r.Pack.AddObject(item));
                item.GetPart<LightSourcePart>().Enabled = true;
                item.GetPart<ThermalPart>().Temperature = 450f;
                r.Open();
                Set(r.UI, "_equipmentGearFocus", true);
                Set(r.UI, "_equipmentGearItem", item);
                Call(r.UI, "Render");
                RequireView(r);
                var labels = VisibleLabels(r);
                string visible = string.Join("\n", labels.Select(label => label.Content));
                StringAssert.Contains(amount, visible);
                StringAssert.Contains(duration, visible);
                StringAssert.Contains("no light", visible);
                StringAssert.Contains("hand or pack", visible);
                AssertTextFits(labels.Single(label => label.Content.Contains(amount)));
            }
        }

        [Test]
        public void CompactGearDetailsShowBuiltInAndTemporaryColdProtection()
        {
            using (var r = new Rig(false))
            {
                var cloak = r.Carry("ColdwardCloak");
                cloak.AddPart(new EnhancementSteeped { Kind = "cold" });
                r.Open();
                Set(r.UI, "_equipmentGearFocus", true);
                Set(r.UI, "_equipmentGearItem", cloak);
                Call(r.UI, "Render");
                RequireView(r);

                var labels = VisibleLabels(r);
                AssertTextFits(labels.Single(label => label.Content == "Cold resistance +50"));
                var coat = labels.Single(label => label.Content.StartsWith("+35 cold resistance.", StringComparison.Ordinal));
                AssertTextFits(coat);
                StringAssert.Contains("100 WORN TURNS LEFT. BLUNTS FREEZING.", Normal(coat.Content));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void EquipmentKeepsFourteenGearRowsVisibleAndScrollsTheRest()
        {
            using (var r = new Rig(false))
            {
                for (int index = 1; index <= 15; index++)
                    r.Carry("Dagger").GetPart<RenderPart>().DisplayName = $"Spare blade {index:00}";

                r.Open();
                RequireView(r);
                var visible = VisibleLabels(r);
                Assert.That(visible.Count(label => label.Content.StartsWith("Spare blade ", StringComparison.Ordinal)), Is.EqualTo(13));
                Assert.That(visible.Any(label => label.Content == "1-14 / 16 rows"));
                Assert.That(visible.Any(label => label.Content == "Spare blade 13"));
                Assert.That(visible.Any(label => label.Content == "Spare blade 14"), Is.False);

                Call(r.UI, "MoveEquipmentGear", 1, 14);
                Call(r.UI, "Render");
                visible = VisibleLabels(r);
                Assert.That(visible.Any(label => label.Content == "3-16 / 16 rows"));
                Assert.That(visible.Any(label => label.Content == "Spare blade 15"));
                Assert.That(visible.Any(label => label.Content.Contains("Full details")), Is.False);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void SelectedDetailsShowTheFullActualNameAndRefreshItsExistingCombatFacts()
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("LongSword"); r.Carry("Dagger");
                sword.GetPart<RenderPart>().DisplayName = "a weathered long sword with a carefully repaired grip";
                var weapon = sword.GetPart<MeleeWeaponPart>(); weapon.BaseDamage = "3d2+1";
                r.Open(); r.Select(sword); RequireView(r);
                string before = r.UI.SelectedDecisionDetails();
                StringAssert.Contains("3d2+1", before, "Precondition: the existing decision authority supplies this actual stat.");
                Assert.That(VisibleText(r), Does.Contain("3D2+1"));
                var title = VisibleLabels(r).FirstOrDefault(t => Normal(t.Content) == Normal(sword.GetDisplayName()));
                Assert.NotNull(title, "Full selected names belong in details even when a list row needs shortening.");
                AssertTextFits(title);
                weapon.BaseDamage = "1d4";
                Call(r.UI, "Rebuild"); Call(r.UI, "Render");
                StringAssert.Contains("1D4", VisibleText(r));
                StringAssert.DoesNotContain("3D2+1", VisibleText(r));
                Assert.AreSame(sword, Get(r.UI.SelectedDecisionPresentation(out var detailText), "Subject"));
                StringAssert.Contains("1d4", detailText);
                Assert.True(r.Pack.Contains(sword));
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [Test]
        public void DecisionReaderSuspendsTheViewThenReturnsToTheExactSelectedOwner()
        {
            using (var r = new Rig())
            {
                var sword = r.Carry("LongSword"); r.Carry("DriedMeat", 3);
                r.Open(); r.Select(sword); var canvas = RequireView(r);
                int row = (int)Get(r.UI, "_cursorIndex");
                string details = r.UI.SelectedDecisionDetails();
                Call(r.Input, "OpenInventoryDetailsReader");
                Assert.True(r.Reader.IsOpen); Assert.AreSame(sword, Get(r.Reader.Document, "Subject"));
                Assert.False(canvas.isActiveAndEnabled, "The decision reader explicitly suspends the inventory view.");
                r.Reader.Close(); Call(r.Input, "CloseAnnouncement");
                Assert.AreSame(canvas, RequireView(r));
                Assert.AreEqual(row, Get(r.UI, "_cursorIndex"));
                Assert.AreEqual(1, Get(r.UI, "_panel"));
                Assert.AreEqual(details, r.UI.SelectedDecisionDetails());
                Assert.False(r.PopupCamera.enabled); Assert.True(r.Renderer.Paused);
                Assert.Zero(r.Main.GetUsedTilesCount());
                Assert.True(r.Pack.Contains(sword));
            }
        }

        [Test]
        public void QueuedExamineKeepsTheSameInventoryBelowTheHigherDepthPopupCamera()
        {
            using (var r = new Rig())
            {
                var tonic = r.Carry("HealingTonic"); r.Open(); r.Select(tonic);
                var canvas = RequireView(r); string before = VisibleText(r);
                var document = ExamineDocumentBuilder.BuildInventory(tonic, r.Player);
                Assert.NotNull(document);
                MessageLog.AddPresentedAnnouncement(document.ToPlainText(), document);
                Assert.True((bool)Call(r.Input, "TryOpenAnnouncement"));
                Assert.True(canvas.isActiveAndEnabled); Assert.True(r.PopupCamera.enabled);
                Assert.Greater(r.PopupCamera.depth, r.Camera.depth);
                Assert.AreEqual(CameraClearFlags.Depth, r.PopupCamera.clearFlags);
                Assert.AreSame(document, r.Reader.Document);
                Assert.AreEqual(before, VisibleText(r));
                Assert.Zero(r.Main.GetUsedTilesCount());
                r.Reader.Close(); Call(r.Input, "CloseAnnouncement");
                Assert.AreSame(canvas, RequireView(r)); Assert.AreEqual(before, VisibleText(r));
                Assert.False(r.PopupCamera.enabled); Assert.True(r.Pack.Contains(tonic));
            }
        }

        [Test]
        public void F2StatusReaderPreservesEveryActualStatBeforeCurrentEffectsAndRefreshes()
        {
            using (var r = new Rig())
            {
                // Raw AV is not authoritative defense; the reader must retain the
                // same computed AV/DV as InventoryScreenData, plus arbitrary real stats.
                var armor = r.Player.GetPart<ArmorPart>();
                if (armor == null) { armor = new ArmorPart(); r.Player.AddPart(armor); }
                armor.AV = 3; armor.DV = 2;
                r.Player.Statistics["AV"] = new Stat { Owner = r.Player, Name = "AV", BaseValue = 99, Max = 999 };
                r.Player.Statistics["DV"] = new Stat { Owner = r.Player, Name = "DV", BaseValue = 1, Max = 999 };
                var extra = new Stat { Owner = r.Player, Name = "ZetaCraft", BaseValue = 42, Max = 999 };
                r.Player.Statistics[extra.Name] = extra;
                var effect = new HeartFlameEffect(2, 9);
                Assert.True(r.Player.ApplyEffect(effect));
                r.Open();
                for (int pass = 0; pass < 2; pass++)
                {
                    var expected = InventoryScreenData.Build(r.Player).PlayerStats;
                    Assert.AreEqual("3", expected.Single(stat => stat.Name == "AV").Value);
                    Assert.AreNotEqual(r.Player.Statistics["DV"].Value.ToString(), expected.Single(stat => stat.Name == "DV").Value);
                    Call(r.Input, "OpenPlayerStatusReader");
                    Assert.True(r.Reader.IsOpen, "Exercise the actual inventory F2 reader path.");
                    string text = (string)Get(r.Reader, "_message");
                    Assert.NotNull(text);
                    int effectsStart = text.IndexOf("Current effects", StringComparison.Ordinal);
                    Assert.GreaterOrEqual(effectsStart, 0, "Existing effect details remain available after the complete stat list.");
                    string statText = text.Substring(0, effectsStart);
                    foreach (var stat in expected)
                    {
                        string name = System.Text.RegularExpressions.Regex.Escape(stat.Name);
                        string label = System.Text.RegularExpressions.Regex.Escape(stat.Label);
                        string value = System.Text.RegularExpressions.Regex.Escape(stat.Value);
                        Assert.True(System.Text.RegularExpressions.Regex.IsMatch(statText,
                            @"(?im)^\s*(?:" + name + "|" + label + @")\s*:\s*" + value + @"\s*$"),
                            "F2 must preserve the actual stat and paired value before effects: " + stat.Name + " = " + stat.Value);
                    }
                    StringAssert.Contains(EffectDescriber.Describe(effect), text);
                    Assert.AreEqual(pass == 0 ? 2 : 1, effect.ChargesRemaining);
                    Assert.AreEqual(9, effect.Duration);
                    Assert.False(r.UI.ConsumePendingEverydayTurn());
                    r.Reader.Close(); Call(r.Input, "CloseAnnouncement");
                    Assert.True(r.UI.IsOpen);
                    extra.BaseValue = 43; effect.ChargesRemaining = 1;
                }
            }
        }

        [TestCase("current")] [TestCase("closed")] [TestCase("changed-owner")]
        public void NativeCharacterStatusCommandCrossesInputHandlerAndReturnsToItsInventoryOwner(string context)
        {
            // Native device events drive the real inventory command menu. Private
            // dispatcher calls supply the EditMode frame boundary; no physical Deck claim.
            var inputScope = new InputTestFixture();
            var contextField = typeof(NativeGamepadInput).GetField("context", BindingFlags.Static | BindingFlags.NonPublic);
            var oldContext = (GamepadInputContext)contextField.GetValue(null);
            inputScope.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
                var keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                void Frame(GamepadState buttons, params Key[] keys)
                {
                    InputSystem.QueueStateEvent(pad, buttons);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                    InputSystem.Update(); InputHelper.GetKey(KeyCode.None);
                }
                Frame(new GamepadState()); NativeGamepadInput.SetContext(GamepadInputContext.Menu); Frame(new GamepadState());
                using (var r = new Rig())
                {
                    var sword = r.Carry("LongSword");
                    r.Player.Statistics["MettleAudit"] = new Stat { Owner = r.Player, Name = "MettleAudit", BaseValue = 42, Max = 99 };
                    var effect = new HeartFlameEffect(2, 9); Assert.True(r.Player.ApplyEffect(effect));
                    r.Open(); r.Select(sword); var canvas = RequireView(r);
                    int selected = (int)Get(r.UI, "_cursorIndex"); int tick = TurnManager.Active?.TickCount ?? 0;
                    var expected = InventoryScreenData.Build(r.Player).PlayerStats;
                    Frame(new GamepadState().WithButton(GamepadButton.West)); r.UI.HandleInput();
                    Assert.True((bool)Get(r.UI, "_ledgerCommandsOpen"));
                    var commands = (IList)Get(r.UI, "_ledgerCommands"); int command = -1;
                    for (int i = 0; i < commands.Count; i++) if ((string)Get(commands[i], "Label") == "Character status") command = i;
                    Assert.GreaterOrEqual(command, 0, "Discover the real offered command rather than calling its callback.");
                    for (int i = 0; i < command; i++)
                    {
                        Frame(new GamepadState()); Frame(new GamepadState().WithButton(GamepadButton.DpadDown)); r.UI.HandleInput();
                    }
                    Assert.AreEqual(command, Get(r.UI, "_ledgerCommandIndex"));
                    Frame(new GamepadState()); Frame(new GamepadState().WithButton(GamepadButton.South)); r.UI.HandleInput();
                    Assert.True((bool)Get(r.UI, "_ledgerStatusRequested"));
                    Assert.False((bool)Get(r.UI, "_ledgerCommandsOpen")); Assert.False(r.Reader.IsOpen);
                    Frame(new GamepadState());
                    if (context == "closed") r.UI.Close();
                    else if (context == "changed-owner") r.Input.PlayerEntity = r.Factory.CreateEntity("Player");
                    Call(r.Input, "HandleInventoryInput");
                    Assert.False(r.UI.ConsumeStatusRequest(), "The pending request is consumed once or cleared on close.");
                    if (context != "current")
                    {
                        Assert.False(r.Reader.IsOpen); Assert.False(MessageLog.HasPendingAnnouncement);
                        Assert.IsNull(Get(r.Input, "_decisionReaderActor"));
                        r.Input.PlayerEntity = r.Player;
                        if (!r.UI.IsOpen) { r.Open(); r.Select(sword); }
                        Call(r.Input, "HandleInventoryInput");
                        Assert.False(r.Reader.IsOpen, "Repairing context cannot resurrect an invalidated request.");
                    }
                    else
                    {
                        Assert.True(r.Reader.IsOpen); Assert.True(r.PopupCamera.enabled);
                        Assert.False(canvas.isActiveAndEnabled, "The same F1/F2 reader suspension must hide the old inventory canvas.");
                        Assert.IsEmpty(VisibleLabels(r)); Assert.Zero(r.Main.GetUsedTilesCount());
                        string text = (string)Get(r.Reader, "_message");
                        int effectsStart = text.IndexOf("Current effects", StringComparison.Ordinal); Assert.GreaterOrEqual(effectsStart, 0);
                        string stats = text.Substring(0, effectsStart);
                        foreach (var stat in expected)
                        {
                            string name = System.Text.RegularExpressions.Regex.Escape(stat.Name ?? stat.Label);
                            string value = System.Text.RegularExpressions.Regex.Escape(stat.Value);
                            Assert.True(System.Text.RegularExpressions.Regex.IsMatch(stats, @"(?m)^\s*" + name + @"\s*:\s*" + value + @"\s*$"),
                                "Retain the complete current stat/value pair: " + stat.Name + " = " + stat.Value);
                        }
                        StringAssert.Contains(EffectDescriber.Describe(effect), text);
                        Frame(new GamepadState(), Key.Escape); Call(r.Input, "HandleAnnouncementInput"); Frame(new GamepadState());
                        Assert.False(r.Reader.IsOpen); Assert.False(r.PopupCamera.enabled); Assert.AreSame(canvas, RequireView(r));
                        Assert.AreEqual("InventoryOpen", Get(r.Input, "_inputState").ToString());
                        Assert.AreEqual(1, Get(r.UI, "_panel")); Assert.AreEqual(selected, Get(r.UI, "_cursorIndex"));
                        Assert.AreSame(sword, Get(r.UI.SelectedDecisionPresentation(out _), "Subject"));
                        Assert.True(r.Renderer.Paused); Assert.Zero(r.Main.GetUsedTilesCount());
                    }
                    Assert.True(r.Pack.Contains(sword)); Assert.AreEqual(2, effect.ChargesRemaining); Assert.AreEqual(9, effect.Duration);
                    Assert.AreEqual(tick, TurnManager.Active?.TickCount ?? 0); Assert.False(r.UI.ConsumePendingEverydayTurn());
                    Assert.IsNull(r.UI.ConsumePendingThrowRequest());
                }
            }
            finally { NativeGamepadInput.SetContext(oldContext); inputScope.TearDown(); }
        }

        static Canvas RequireView(Rig r)
        {
            Canvas.ForceUpdateCanvases();
            var canvases = r.UI.GetComponentsInChildren<Canvas>(true).Where(c => c.isActiveAndEnabled).ToArray();
            Assert.AreEqual(1, canvases.Length, "An open inventory must own one visible retained ledger Canvas.");
            Assert.IsNotEmpty(VisibleLabels(r), "A blank Canvas is not an inventory view.");
            return canvases[0];
        }
        static List<SkillScreenText> VisibleLabels(Rig r) => r.UI.GetComponentsInChildren<SkillScreenText>(true)
            .Where(t => t.isActiveAndEnabled && !string.IsNullOrWhiteSpace(t.Content)).ToList();
        static string VisibleText(Rig r) => Normal(string.Join("\n", VisibleLabels(r).Select(t => t.Content)));
        static string Normal(string value) => string.Join(" ", (value ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        static Rect Bounds(Canvas canvas, SkillScreenText label)
        {
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, label.rectTransform);
            return Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
        }
        static bool SameRow(Canvas c, SkillScreenText a, SkillScreenText b)
            => Mathf.Abs(Bounds(c, a).center.y - Bounds(c, b).center.y) <= 3f;
        static void AssertTextFits(SkillScreenText label)
        {
            string[] lines = label.Content.Split('\n');
            Assert.Greater(label.GlyphHeight, 0f);
            Assert.LessOrEqual(lines.Max(line => line.Length) * label.GlyphHeight * .5f, label.rectTransform.rect.width + .1f,
                "The text component must not silently clip the asserted content.");
            Assert.LessOrEqual(lines.Length * label.GlyphHeight + (lines.Length - 1) * 4f, label.rectTransform.rect.height + .1f);
        }
        static object Get(object owner, string field) => owner.GetType().GetField(field, Members)?.GetValue(owner) ?? owner.GetType().GetProperty(field, Members)?.GetValue(owner);
        static void Set(object owner, string field, object value) => owner.GetType().GetField(field, Members).SetValue(owner, value);
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method, Members).Invoke(owner, args);

        sealed class Rig : IDisposable
        {
            readonly GameObject root = new GameObject("Inventory ledger test");
            readonly List<GameObject> detached = new List<GameObject>();
            readonly List<Camera> borrowedCameras = new List<Camera>();
            readonly List<MessageLog.Entry> oldLog = MessageLog.GetAllEntries();
            readonly List<string> oldAnnouncements = MessageLog.GetPendingAnnouncementsSnapshot();
            readonly int oldFlash = MessageLog.FlashStamp, oldSerial = MessageLog.NextSerialValue;
            readonly int oldEquipmentVersion = EquipmentChangeBus.GlobalVersion;
            readonly long oldRevision = MessageLog.Revision, oldGeneration = MessageLog.HistoryGeneration;
            readonly Action<string> oldMessage = MessageLog.OnMessage;
            readonly Func<int> oldTick = MessageLog.TickProvider;
            readonly object origins = typeof(MessageLog).GetField("AnnouncementOrigins", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            readonly Array oldOrigins;
            readonly FieldInfo boundRenderZone = typeof(ZoneTileStateSystem).GetField("_boundRenderZone", BindingFlags.Static | BindingFlags.NonPublic);
            readonly object oldBoundRenderZone;
            readonly Zone previousBoundZone;
            readonly Action<int, int> previousCellChanged;
            readonly Action previousSightChanged;
            readonly Action<int, int, string> oldCellDirty = ZoneRenderHooks.CellDirtyCallback;
            readonly Action<string> oldFullDirty = ZoneRenderHooks.FullDirtyCallback;
            readonly RenderTexture display;
            public readonly Camera Camera, PopupCamera;
            public readonly CameraFollow Follow;
            public readonly Tilemap Main;
            public readonly ZoneRenderer Renderer;
            public readonly InventoryUI UI;
            public readonly AnnouncementUI Reader;
            public readonly InputHandler Input;
            public readonly EntityFactory Factory;
            public readonly Entity Player;
            public readonly Zone Zone;
            public InventoryPart Pack => Player.GetPart<InventoryPart>();
            public Rig(bool flat = true)
            {
                oldBoundRenderZone = boundRenderZone.GetValue(null);
                if (oldBoundRenderZone is WeakReference<Zone> weak && weak.TryGetTarget(out previousBoundZone))
                {
                    previousCellChanged = previousBoundZone.TileState.OnCellChanged;
                    previousSightChanged = previousBoundZone.TileState.OnSightChanged;
                }
                oldOrigins = (Array)origins.GetType().GetMethod("ToArray").Invoke(origins, null);
                MessageLog.OnMessage = null; MessageLog.TickProvider = null; MessageLog.Clear();
                foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (camera.CompareTag("MainCamera")) { borrowedCameras.Add(camera); camera.tag = "Untagged"; }
                var cameraHost = Child("Main camera"); cameraHost.tag = "MainCamera";
                Camera = cameraHost.AddComponent<Camera>(); Camera.orthographic = true;
                Camera.depth = -1; Camera.cullingMask = ((1 << 8) | (1 << 0));
                display = new RenderTexture(1280, 800, 0); Camera.targetTexture = display; Camera.aspect = 1.6f;
                Camera.transform.position = new Vector3(40, 22.5f, -10);
                PopupCamera = Child("Popup camera").AddComponent<Camera>(); PopupCamera.orthographic = true;
                PopupCamera.depth = 0; PopupCamera.cullingMask = (1 << 10); PopupCamera.enabled = false;
                var grid = Child("World grid"); grid.AddComponent<Grid>();
                var world = Child("World tilemap"); world.transform.SetParent(grid.transform, false);
                Main = world.AddComponent<Tilemap>(); world.AddComponent<TilemapRenderer>();
                Renderer = world.AddComponent<ZoneRenderer>();
                if (Renderer.CenteredPopupBgTilemap == null) Call(Renderer, "Awake");
                foreach (string field in new[] { "_fineWaterGridTransform", "_sidebarGridTransform", "_hotbarGridTransform", "_popupOverlayGridTransform" })
                { var t = Get(Renderer, field) as Transform; if (t != null) detached.Add(t.gameObject); }
                Renderer.SetPopupOverlayCamera(PopupCamera);
                Factory = new EntityFactory(); Factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
                Player = Factory.CreateEntity("Player"); Zone = new Zone(ReferenceGladePlan.ZoneID);
                Assert.True(Zone.AddEntity(Player, 10, 10));
                Zone.GetCell(10, 10).Explored = Zone.GetCell(10, 10).IsVisible = true;
                Renderer.PlayerEntity = Player; Renderer.SetZone(Zone);
                Follow = cameraHost.AddComponent<CameraFollow>(); Follow.Player = Player; Follow.CurrentZone = Zone;
                Follow.PopupOverlayCamera = PopupCamera;
                if (flat) { Renderer.BindFlatPixelCamera(Follow); Renderer.FlatPixelModeEnabled = true; }
                Follow.SnapToPlayer();
                var controls = Child("UI controls");
                UI = controls.AddComponent<InventoryUI>(); UI.Tilemap = Main; UI.EntityFactory = Factory;
                Reader = controls.AddComponent<AnnouncementUI>(); Reader.Tilemap = Renderer.CenteredPopupFgTilemap;
                Reader.BgTilemap = Renderer.CenteredPopupBgTilemap; Reader.PopupCamera = PopupCamera;
                Input = controls.AddComponent<InputHandler>(); Input.PlayerEntity = Player; Input.CurrentZone = Zone;
                Input.ZoneRenderer = Renderer; Input.CameraFollow = Follow; Input.InventoryUI = UI; Input.AnnouncementUI = Reader;
            }
            public Entity Carry(string blueprint, int count = 1)
            {
                var item = Factory.CreateEntity(blueprint); Assert.NotNull(item);
                item.GetPart<StackerPart>().StackCount = count;
                Assert.True(Pack.AddObject(item)); return item;
            }
            public void Open() => Call(Input, "OpenInventory");
            public void Select(Entity item)
            {
                Set(UI, "_panel", 1); Call(UI, "Rebuild");
                var rows = (IList)Get(UI, "_rows"); int selected = -1;
                for (int i = 0; i < rows.Count; i++)
                    if (Get(rows[i], "Item") is InventoryScreenData.ItemDisplay displayItem && displayItem.Item == item) selected = i;
                Assert.GreaterOrEqual(selected, 0); Set(UI, "_cursorIndex", selected); Call(UI, "Render");
            }
            GameObject Child(string name) { var child = new GameObject(name); child.transform.SetParent(root.transform, false); return child; }
            public void Dispose()
            {
                Reader.Close(); UI.Close(); Camera.targetTexture = null;
                Object.DestroyImmediate(root);
                foreach (var host in detached) if (host != null) Object.DestroyImmediate(host);
                Object.DestroyImmediate(display);
                ZoneRenderHooks.CellDirtyCallback = oldCellDirty; ZoneRenderHooks.FullDirtyCallback = oldFullDirty;
                boundRenderZone.SetValue(null, oldBoundRenderZone);
                if (previousBoundZone != null)
                {
                    previousBoundZone.TileState.OnCellChanged = previousCellChanged;
                    previousBoundZone.TileState.OnSightChanged = previousSightChanged;
                }
                MessageLog.Restore(oldLog, oldAnnouncements, oldFlash, oldSerial);
                origins.GetType().GetMethod("Clear").Invoke(origins, null);
                foreach (object origin in oldOrigins) origins.GetType().GetMethod("Enqueue").Invoke(origins, new[] { origin });
                typeof(MessageLog).GetProperty("Revision").SetValue(null, oldRevision);
                typeof(MessageLog).GetProperty("HistoryGeneration").SetValue(null, oldGeneration);
                MessageLog.OnMessage = oldMessage; MessageLog.TickProvider = oldTick;
                typeof(EquipmentChangeBus).GetProperty("GlobalVersion").SetValue(null, oldEquipmentVersion);
                foreach (var camera in borrowedCameras) if (camera != null) camera.tag = "MainCamera";
            }
        }
    }
}
