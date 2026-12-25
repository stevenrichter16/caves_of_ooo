using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadSatchelTests
    {
        [Test]
        public void FieldSatchelFollowsTheVisibleBagOnPickupAndDrop()
        {
            using var f = new SpawnRing3DIntegrationFixture("Overworld.12.10.0");
            var bag = f.Add("FieldSatchel");
            var cell = f.Zone.GetEntityCell(bag);
            f.Approach(bag);
            var mark = bag.GetPart<RenderPart>();
            mark.DisplayName = "Nell's field satchel";
            var style = SpreadNativeStyle3DLibrary.Load();
            var presenter = (SpawnRing3DPresenter)f.Presenter;
            var recipe = SpawnRing3DRecipes.Resolve(f.Zone, bag, f.Library.Definition);
            Assert.IsNull(recipe.Failure);
            Assert.True(recipe.Transient);
            Assert.False(recipe.Batched);
            Assert.AreSame(bag, recipe.Owner);
            Assert.AreEqual("ring-sack", recipe.ModelId);
            var entry = style.ForOwner(f.Zone, recipe);
            Assert.AreSame(style.Find("ring-sack"), entry);
            f.Refresh();
            Assert.True(presenter.TryGetApprovedStyle(bag, out var proof), proof.Failure);
            Assert.AreSame(entry.Mesh, proof.SubmittedMesh);
            var body = f.View(bag);
            Assert.True(SpawnRing3DIntegrationFixture.Drawn(body));

            cell.IsVisible = false;
            f.Refresh(f.Dirty(bag));
            Assert.False(f.Rendered(bag));
            Assert.False(presenter.TryGetApprovedStyle(bag, out _));
            SpawnRing3DIntegrationFixture.Hidden(body);
            cell.IsVisible = true;
            f.Refresh(f.Dirty(bag));
            Assert.True(presenter.TryGetApprovedStyle(bag, out _));

            var dirty = f.Dirty(bag);
            Assert.True(InventorySystem.Pickup(f.Player, bag, f.Zone));
            Assert.AreSame(f.Player, bag.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(style.ForOwner(f.Zone, recipe));
            f.Refresh(dirty);
            Assert.False(f.Rendered(bag));
            SpawnRing3DIntegrationFixture.Hidden(body);
            Assert.True(InventorySystem.Drop(f.Player, bag, f.Zone));
            f.Refresh(f.Dirty(bag));
            Assert.True(presenter.TryGetApprovedStyle(bag, out var second), second.Failure);
            Assert.AreSame(entry.Mesh, second.SubmittedMesh);
            Assert.AreEqual("Nell's field satchel", mark.DisplayName);
        }

        [TestCase("static sack")]
        [TestCase("fixed")]
        [TestCase("hidden")]
        [TestCase("carried")]
        [TestCase("wrong model")]
        [TestCase("wrong glyph")]
        [TestCase("different zone")]
        [TestCase("foreign part")]
        [TestCase("creature")]
        [TestCase("wrong position")]
        [TestCase("old failure")]
        public void OnlyTheCurrentFloorBagUsesThePortableAlias(string change)
        {
            using var f = new SpawnRing3DIntegrationFixture("Overworld.12.10.0");
            var bag = f.Add(change == "static sack" ? "Sack" : "FieldSatchel");
            var cell = f.Zone.GetEntityCell(bag);
            var at = Village3DProjection.CellCentre(cell.X, cell.Y);
            var style = SpreadNativeStyle3DLibrary.Load();
            var physics = bag.GetPart<PhysicsPart>();
            string model = "ring-sack";
            switch (change)
            {
                case "static sack": physics.Takeable = true; bag.SetTag("Item"); break;
                case "fixed": physics.Takeable = false; break;
                case "hidden": bag.GetPart<RenderPart>().Visible = false; break;
                case "carried": physics.InInventory = f.Player; break;
                case "wrong model": model = "ring-chest"; break;
                case "wrong glyph": bag.GetPart<RenderPart>().RenderString = "X"; break;
                case "different zone": f.Manager.WorldMap.Tiles[12, 10] = BiomeType.Sodden; break;
                case "foreign part": bag.GetPart<ContainerLoadPart>().ParentEntity = f.Player; break;
                case "creature": bag.SetTag("Creature"); break;
                case "wrong position": at.x += 1; break;
                case "old failure":
                    var refused = new SpawnRing3DRecipe(bag, null, null, at, false, false, "native-render-hidden");
                    Assert.AreEqual(refused.Failure, SpreadPortableWorldRecipes.Refine(f.Zone, bag, refused).Failure);
                    return;
            }
            var forged = new SpawnRing3DRecipe(bag, model, null, at, true, false);
            Assert.IsNull(style.ForOwner(f.Zone, forged));
            if (change is "wrong model" or "wrong position" or "static sack") return;
            Assert.IsNull(SpawnRing3DRecipes.Resolve(f.Zone, bag, f.Library.Definition).ModelId);
        }
    }
}
