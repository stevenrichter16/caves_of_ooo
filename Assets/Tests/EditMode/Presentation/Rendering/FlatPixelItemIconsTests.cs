using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Glyph → pixel, items (Docs/GLYPH-TO-PIXEL-REPLACEMENT.md): items lying on the ground draw
    /// with their 16x24 icon from the generated atlas (ArtSource/Live16x24/item-icons) outside
    /// opening zones. Carried and worn readers use the same icons. Dedicated art keeps its owners.
    /// </summary>
    public sealed class FlatPixelItemIconsTests
    {
        static EntityFactory factory;
        OverworldZoneManager manager;
        FlatPixelGreyboxCatalog world;
        Zone zone;

        [System.Serializable] sealed class Row { public string Blueprint; public int Frame; public string Glyph; public string Color; }
        [System.Serializable] sealed class FileData { public int Columns; public int FrameHeight; public Row[] Icons; }
        static FileData Index() => JsonUtility.FromJson<FileData>(Resources.Load<TextAsset>(FlatPixelWildFaunaCatalog.ItemIndexResourcePath).text);

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(t => t.text));
        }
        [SetUp] public void Setup()
        {
            manager = OverworldZoneManager.CreateDetached(factory, 64); world = new FlatPixelGreyboxCatalog();
            zone = manager.GetZone("Overworld.11.6.0"); manager.SetActiveZone(zone);
            for (int y = 0; y < Zone.Height; y++) for (int x = 0; x < Zone.Width; x++) { var c = zone.GetCell(x, y); c.Explored = true; c.IsVisible = true; }
        }
        [TearDown] public void Cleanup() { world?.Dispose(); }

        Entity Drop(string blueprint)
        {
            var e = factory.CreateEntity(blueprint);
            for (int y = 3; y < Zone.Height - 3; y++) for (int x = 3; x < Zone.Width - 3; x++)
            {
                var c = zone.GetCell(x, y);
                if (c.BlocksMovement() || c.Objects.Any(o => !o.HasTag("Terrain"))) continue;
                if (zone.AddEntity(e, x, y)) return e;
            }
            Assert.Fail("no room for " + blueprint); return null;
        }
        bool Native(Entity e, out FlatPixelGreyboxCell v)
        {
            var (x, y) = zone.GetEntityPosition(e);
            return world.TryResolvePresentation(zone, x, y, out v) && ReferenceEquals(v.Owner, e) && v.NativeForeground;
        }

        [TestCase("Antidote")] [TestCase("Battleaxe")] [TestCase("Codex01")] [TestCase("ChainMail")]
        [TestCase("AbsentmintSeed")] [TestCase("IceLanceGrimoire")] [TestCase("RawMeat")] [TestCase("SealedLetter")]
        [TestCase("PeatlanternCup")] [TestCase("Starapple")]
        public void AnItemOnTheGroundDrawsItsIcon(string blueprint)
        {
            var row = Index().Icons.Single(r => r.Blueprint == blueprint);
            var e = Drop(blueprint);
            Assert.True(Native(e, out var v), blueprint + " has an icon");
            Assert.AreSame(Resources.Load<Texture2D>(FlatPixelWildFaunaCatalog.ItemAtlasResourcePath), v.ForegroundTile.sprite.texture);
            var atlas = v.ForegroundTile.sprite.texture; int columns = Index().Columns, h = Index().FrameHeight, rows = atlas.height / h;
            Assert.AreEqual(new Rect(row.Frame % columns * 16, (rows - 1 - row.Frame / columns) * h, 16, h), v.ForegroundTile.sprite.rect, "its own frame");
            var (x, y) = zone.GetEntityPosition(e);
            Assert.True(world.TryGetPresentationSubjectSprite(zone, e, x, y, out var portrait, out _));
            Assert.AreSame(atlas, portrait.texture, "the reader shows the same icon");
            Assert.AreEqual(v.ForegroundTile.sprite.rect, portrait.rect);
        }

        [Test] public void ARecolouredItemKeepsItsGlyph()
        {
            var e = Drop("Antidote"); e.GetPart<RenderPart>().ColorString = "&R";
            Assert.False(Native(e, out _), "counter-check: not the canonical owner");
        }

        [Test] public void DeliveringTheRegisterKeepsItsIconUnderHollinAndInExamine()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var vault = manager.GetZone(SealedLibraryBuilder.ZoneID);
            var register = vault.GetAllEntities().Single(e => e.ID == StillleafArchive.RegisterId);
            zone = manager.GetZone(StillleafArchiveContent.QuillholdZoneId);
            manager.SetActiveZone(zone);
            var hollin = zone.GetAllEntities().Single(e => e.ID == StillleafArchiveContent.SearcherId);
            var desk = zone.GetEntityCell(hollin);
            var beside = Enumerable.Range(0, 8).Select(d => zone.GetCellInDirection(desk.X, desk.Y, d))
                .First(c => c != null && !c.BlocksMovement());
            var player = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player, beside.X, beside.Y));
            SettlementRuntime.ActiveZone = zone;
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = player;
            PlayerReputation.Set(StillleafCustody.RecensionFaction, 0);
            desk.Explored = desk.IsVisible = true;
            Assert.True(vault.RemoveEntity(register));
            Assert.True(player.GetPart<InventoryPart>().AddObject(register));
            Assert.True(ReaderIcon(player, register, out var original));

            Assert.True(StillleafArchiveContent.TryConversation(hollin, player, "deliver"));
            Assert.AreSame(desk, zone.GetEntityCell(register));
            Assert.False(register.GetPart<PhysicsPart>().Takeable);
            Assert.True(world.TryResolvePresentation(zone, desk.X, desk.Y, out var shared));
            Assert.AreSame(hollin, shared.Owner);
            Assert.True(world.TryGetPresentationSubjectSprite(zone, register, desk.X, desk.Y, out var sealedBook, out _));
            Assert.AreSame(original.texture, sealedBook.texture, "Sealing the register should keep its book icon.");
            Assert.AreEqual(original.rect, sealedBook.rect);

            Assert.True(zone.RemoveEntity(hollin));
            Assert.True(Native(register, out var exposed));
            Assert.AreSame(sealedBook, exposed.ForegroundTile.sprite);
            desk.IsVisible = false;
            Assert.False(Native(register, out _));
            desk.IsVisible = true;
            register.RemovePart(register.GetPart<StillleafRegisterPart>());
            Assert.False(Native(register, out _), "A fixed item with only the same name and ID gets no exception.");
        }

        // ════════════════ in a pack, or worn ════════════════

        Entity Holder()
        {
            var holder = factory.CreateEntity("Apothecary");
            for (int y = 3; y < Zone.Height - 3; y++) for (int x = 3; x < Zone.Width - 3; x++)
            {
                var c = zone.GetCell(x, y);
                if (c.BlocksMovement() || c.Objects.Any(o => !o.HasTag("Terrain"))) continue;
                if (zone.AddEntity(holder, x, y)) return holder;
            }
            Assert.Fail("no room"); return null;
        }
        bool ReaderIcon(Entity holder, Entity item, out Sprite portrait)
        {
            var (x, y) = zone.GetEntityPosition(holder);
            return world.TryGetPresentationSubjectSprite(zone, item, x, y, out portrait, out _) && portrait != null
                && portrait.texture == Resources.Load<Texture2D>(FlatPixelWildFaunaCatalog.ItemAtlasResourcePath);
        }

        [TestCase("Antidote")] [TestCase("PeatlanternCup")] [TestCase("Starapple")]
        public void AnItemInAPackShowsItsIconInTheReader(string blueprint)
        {
            var holder = Holder(); var item = factory.CreateEntity(blueprint);
            Assert.True(holder.GetPart<InventoryPart>().AddObject(item));
            Assert.AreSame(holder, item.GetPart<PhysicsPart>().InInventory);
            Assert.True(ReaderIcon(holder, item, out var portrait), "the ledger portrait uses the item atlas");
            var row = Index().Icons.Single(r => r.Blueprint == blueprint); var atlas = portrait.texture;
            int h = Index().FrameHeight;
            Assert.AreEqual(new Rect(row.Frame % Index().Columns * 16, (atlas.height / h - 1 - row.Frame / Index().Columns) * h, 16, h), portrait.rect);
        }
        [TestCase("valid")] [TestCase("foreign-assembly")] [TestCase("duplicate-assembly")]
        [TestCase("unknown-haft")] [TestCase("legacy")]
        public void ARealMalletRefitUsesTheSameCompleteHammerInPackGroundAndReader(string condition)
        {
            var holder=Holder();var pack=holder.GetPart<InventoryPart>();
            Entity Carry(string name) { var item=factory.CreateEntity(name);Assert.True(pack.AddObject(item));return pack.Objects.First(e=>e.BlueprintName==name); }
            Assert.True(WeaponForgingService.TryForge(holder,factory,Carry("SteelBladeComponent"),Carry("OakHaftComponent"),Carry("LeatherBindingComponent"),out var weapon,out var reason),reason);
            var head=Carry("PeatMalletHeadComponent");
            Assert.True(WeaponForgingService.TryReforge(holder,factory,weapon,head,out _,out reason),reason);
            var assembly=weapon.GetPart<WeaponAssemblyPart>();
            if(condition=="foreign-assembly")assembly.ParentEntity=holder;
            if(condition=="duplicate-assembly")weapon.AddPart(new WeaponAssemblyPart{BladeBlueprint=assembly.BladeBlueprint,HaftBlueprint=assembly.HaftBlueprint,BindingBlueprint=assembly.BindingBlueprint});
            if(condition=="unknown-haft")assembly.HaftBlueprint="UnknownHaft";
            if(condition=="legacy")weapon.RemovePart(assembly);
            var row=Index().Icons.Single(r=>r.Blueprint==(condition=="valid"?"CounterweightMaul":"ForgedWeapon"));
            void Frame(Sprite sprite) { int h=Index().FrameHeight;Assert.AreEqual(new Rect(row.Frame%Index().Columns*16,(sprite.texture.height/h-1-row.Frame/Index().Columns)*h,16,h),sprite.rect); }
            Assert.True(ReaderIcon(holder,weapon,out var portrait));Frame(portrait);
            Assert.True(pack.RemoveObject(weapon));var cell=zone.GetEntityCell(holder);Assert.True(zone.AddEntity(weapon,cell.X,cell.Y+1));
            using(var wild=new FlatPixelWildFaunaCatalog()) { Assert.True(wild.TryResolve(zone,weapon,out var tile));Frame(tile.sprite); }
            Assert.True(world.TryGetPresentationSubjectSprite(zone,weapon,cell.X,cell.Y+1,out portrait,out _));Frame(portrait);
            if(condition=="valid")
            {
                Assert.True(zone.RemoveEntity(weapon));Assert.True(pack.AddObject(weapon));
                Assert.True(WeaponForgingService.TryReforge(holder,factory,weapon,Carry("SteelBladeComponent"),out _,out reason),reason);
                row=Index().Icons.Single(r=>r.Blueprint=="ForgedWeapon");Assert.True(ReaderIcon(holder,weapon,out portrait));Frame(portrait);
            }
        }

        [TestCase("valid")] [TestCase("foreign-assembly")] [TestCase("duplicate-assembly")]
        [TestCase("unknown-haft")] [TestCase("unknown-binding")] [TestCase("legacy")] [TestCase("steel-control")]
        public void ACanonicalCinderhookAssemblyShowsACompleteAxeAcrossPackGroundAndReader(string condition)
        {
            var holder=Holder();var pack=holder.GetPart<InventoryPart>();
            Entity Carry(string name){var item=factory.CreateEntity(name);Assert.True(pack.AddObject(item));return pack.Objects.First(e=>e.BlueprintName==name);}
            Assert.True(WeaponForgingService.TryForge(holder,factory,Carry(condition=="steel-control"?"SteelBladeComponent":"CinderhookAxeHeadComponent"),Carry("FieldHaftComponent"),Carry("LeatherBindingComponent"),out var weapon,out var reason),reason);
            var assembly=weapon.GetPart<WeaponAssemblyPart>();
            if(condition=="foreign-assembly")assembly.ParentEntity=holder;
            if(condition=="duplicate-assembly")weapon.AddPart(new WeaponAssemblyPart{BladeBlueprint=assembly.BladeBlueprint,HaftBlueprint=assembly.HaftBlueprint,BindingBlueprint=assembly.BindingBlueprint});
            if(condition=="unknown-haft")assembly.HaftBlueprint="UnknownHaft";
            if(condition=="unknown-binding")assembly.BindingBlueprint="UnknownBinding";
            if(condition=="legacy")weapon.RemovePart(assembly);
            var row=Index().Icons.Single(r=>r.Blueprint=="ForgedWeapon");
            void Frame(Sprite sprite)
            {
                if(condition=="valid"){Assert.AreSame(Resources.Load<Texture2D>(FlatPixelIncidentalEquipmentCatalog.HatchetResourcePath),sprite.texture);Assert.AreEqual(new Rect(0,0,16,24),sprite.rect);}
                else{int h=Index().FrameHeight;Assert.AreSame(Resources.Load<Texture2D>(FlatPixelWildFaunaCatalog.ItemAtlasResourcePath),sprite.texture);Assert.AreEqual(new Rect(row.Frame%Index().Columns*16,(sprite.texture.height/h-1-row.Frame/Index().Columns)*h,16,h),sprite.rect);}
            }
            var heldCell=zone.GetEntityCell(holder);Assert.True(world.TryGetPresentationSubjectSprite(zone,weapon,heldCell.X,heldCell.Y,out var portrait,out _));Frame(portrait);
            Assert.True(pack.RemoveObject(weapon));var cell=zone.GetEntityCell(holder);Assert.True(zone.AddEntity(weapon,cell.X,cell.Y+1));
            using(var wild=new FlatPixelWildFaunaCatalog()){Assert.True(wild.TryResolve(zone,weapon,out var tile));Frame(tile.sprite);}
            Assert.True(world.TryGetPresentationSubjectSprite(zone,weapon,cell.X,cell.Y+1,out portrait,out _));Frame(portrait);
        }

        [Test] public void InjectedNullArtNeverBorrowsACompleteAxeImplicitly()
        {
            var holder=Holder();var pack=holder.GetPart<InventoryPart>();
            Entity Carry(string name){var item=factory.CreateEntity(name);Assert.True(pack.AddObject(item));return pack.Objects.First(e=>e.BlueprintName==name);}
            Assert.True(WeaponForgingService.TryForge(holder,factory,Carry("CinderhookAxeHeadComponent"),Carry("FieldHaftComponent"),Carry("LeatherBindingComponent"),out var weapon,out var reason),reason);
            using(var wild=new FlatPixelWildFaunaCatalog(null,null,null,null,null))
            {
                Assert.False(wild.TryResolvePortableItem(weapon,out _));
                Assert.True(pack.RemoveObject(weapon));var cell=zone.GetEntityCell(holder);Assert.True(zone.AddEntity(weapon,cell.X,cell.Y+1));Assert.False(wild.TryResolve(zone,weapon,out _));
            }
        }

        [Test] public void WornArmourShowsItsIconInTheReader()
        {
            var holder = Holder(); var mail = factory.CreateEntity("ChainMail");
            var pack = holder.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(mail));
            var body = holder.GetPart<Body>().GetParts().First(p => p.Type == "Body");
            Assert.True(pack.EquipToBodyPart(mail, body));
            Assume.That(mail.GetPart<PhysicsPart>().Equipped, Is.SameAs(holder));
            Assert.True(ReaderIcon(holder, mail, out _));
        }

        [Test] public void ARecolouredCarriedItemKeepsItsGlyph()
        {
            var holder = Holder(); var item = factory.CreateEntity("Antidote");
            Assert.True(holder.GetPart<InventoryPart>().AddObject(item));
            item.GetPart<RenderPart>().ColorString = "&R";
            Assert.False(ReaderIcon(holder, item, out _), "counter-check: not the canonical item");
        }

        [Test] public void AnItemLyingInAZoneNeverTakesThePackRoute()
        {
            var e = Drop("Antidote");
            using (var wild = new FlatPixelWildFaunaCatalog())
                Assert.False(wild.TryResolvePortableItem(e, out _), "the floor's reader follows the floor's cell, even in opening zones");
        }

        [Test] public void EveryIndexedItemIsARealItemInsideTheAtlas()
        {
            var index = Index(); var atlas = Resources.Load<Texture2D>(FlatPixelWildFaunaCatalog.ItemAtlasResourcePath);
            Assert.NotNull(atlas); Assert.Greater(index.Icons.Length, 200);
            Assert.AreEqual(24, index.FrameHeight, "items stand in the game's 16x24 cell, resting on the floor");
            int frames = (atlas.width / 16) * (atlas.height / index.FrameHeight);
            Assert.AreEqual(index.Icons.Length, index.Icons.Select(r => r.Frame).Distinct().Count(), "one frame each");
            foreach (var r in index.Icons)
            {
                Assert.True(factory.Blueprints.ContainsKey(r.Blueprint), r.Blueprint);
                Assert.Less(r.Frame, frames, r.Blueprint);
                var render = factory.CreateEntity(r.Blueprint).GetPart<RenderPart>();
                Assert.AreEqual(r.Glyph, render.RenderString, r.Blueprint); Assert.AreEqual(r.Color, render.ColorString, r.Blueprint);
            }
        }

        [Test] public void ItemsWithApprovedArtAreNeverIndexed()
        {
            string dir = Path.Combine(Application.dataPath, "Scripts/Presentation/Rendering");
            // Match make_item_icons.py. A fallback lamp and local windfall still need portable icons.
            var localUses = new[]
            {
                ("FlatPixelFallbackCatalog.Fixtures.cs", "PeatlanternCup"),
                ("FlatPixelGrovelandsMaterialsCatalog.Windfall.cs", "Starapple")
            };
            var named = (from path in Directory.GetFiles(dir, "FlatPixel*.cs")
                         let file = Path.GetFileName(path)
                         where file != "FlatPixelWildFaunaCatalog.cs"
                         from Match match in Regex.Matches(File.ReadAllText(path), "\"([A-Z][A-Za-z0-9]+)\"")
                         let name = match.Groups[1].Value
                         where !localUses.Contains((file, name))
                         select name).ToHashSet();
            var overlap = Index().Icons.Select(r => r.Blueprint).Where(named.Contains).ToList();
            CollectionAssert.IsEmpty(overlap, "approved art keeps its owners");
        }
    }
}
