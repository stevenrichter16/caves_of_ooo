using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("ReedbackGrazer", "12.11", 1, -1, 0)]
        [TestCase("ReedbackGrazer", "12.11", 9, -1, 1)]
        [TestCase("Riverwarden", "16.8", 3, -1, 3)]
        [TestCase("Furrowstalker", "11.3", 3, 1, 0)]
        [TestCase("PrickleBrowGecko", "2.3", 4, -1, 1)]
        [TestCase("PrickleBrowGecko", "2.3", 5, 1, 2)]
        public void WildlifeSpaceKeepsTheSameGestureWhenANeighborSharesItsReach(
            string species, string address, int study, int side, int strip)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (species == "Riverwarden") Add("WaterPuddle");
            var animal = Add(species);
            var neighbor = Add(species, X + side);
            using var paint = new Paint(world, zone);
            paint.Step();
            var rest = paint.At(X, Y);
            var sample = WildlifeSampler(paint);
            var snapshot = SavedAnimal(animal);
            var adjacent = SavedAnimal(neighbor);
            var ground = zone.TileState.ToSaveString();
            int tick = WorldClock.CurrentTick, version = zone.EntityVersion, step = 100000;
            string stripName = species == "ReedbackGrazer" ? "ReedbackGrazer-Herd" : "CloseQuarters";
            var shortSheet = Resources.Load<Texture2D>("Sprites/Live16x24/Wildlife/Context/" + stripName);
            Assert.NotNull(shortSheet);
            Assert.AreEqual(FilterMode.Point, shortSheet.filterMode);
            Assert.AreEqual(1, shortSheet.mipmapCount);

            animal.SetIntProperty("WildlifeStudy", study);
            var firstCycle = new Tile[36];
            for (int i = 0; i < 72; ++i)
            {
                sample(++step);
                var tile = paint.At(X, Y);
                Assert.AreSame(shortSheet, tile.sprite.texture);
                Assert.AreEqual("Study " + species + " " + ((study - 1)*36 + i%36), tile.name);
                Assert.AreEqual(strip*36 + i%36, WildlifeIndex(tile));
                Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
                if (i == 0 || i == 35) WildlifeRestMatches(rest.sprite, tile.sprite);
                if (i < 36) firstCycle[i] = tile;
                else Assert.AreSame(firstCycle[i%36], tile);
            }
            animal.SetIntProperty("WildlifeStudy", 0, removeIfZero: true);
            sample(++step);
            Assert.AreSame(rest, paint.At(X, Y));

            // Match the renderer to an independent open-space observer with
            // the same per-owner stride and no forced gesture.
            var reference = new FieldBehaviorArt.Watch(animal);
            var here = zone.GetCell(X, Y);
            Assert.AreEqual(-1, reference.Sample(here, step, 0, false));
            int reached = 0;
            int total = 0;
            for (int i = 0; i < 1800 && total < 360; ++i)
            {
                sample(++step);
                int index = reference.Sample(here, step, 0, false);
                var tile = paint.At(X, Y);
                if (index < 0)
                {
                    Assert.AreSame(rest, tile);
                    continue;
                }
                ++total;
                Assert.AreEqual("Study " + species + " " + index, tile.name);
                if (index / 36 == study - 1)
                {
                    Assert.AreSame(firstCycle[index%36], tile);
                    ++reached;
                }
            }
            Assert.AreEqual(360, total);
            Assert.AreEqual(36, reached);
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreEqual(version, zone.EntityVersion);
            Assert.AreEqual(ground, zone.TileState.ToSaveString());
            CollectionAssert.AreEqual(snapshot, SavedAnimal(animal));
            CollectionAssert.AreEqual(adjacent, SavedAnimal(neighbor));
        }

        [Test]
        public void WildlifeSpaceHonorsCellBoundsAndReleasesOnlyGeneratedResources()
        {
            var art = new FieldBehaviorArt();
            var compact = art.Pose("Furrowstalker", 90, 0, 0);
            var dusk = art.Pose("GinFrog-Marsh-Night", 17, 10);
            var group = art.Pose("ReedbackGrazer-Field", 12, 0, FieldBehaviorArt.Herd);
            var glow = art.Pose("ReedbackGrazer-Field", 12, 6, FieldBehaviorArt.Herd);
            var source = group.sprite.texture;
            var twilight = glow.sprite.texture;
            var nod = art.Pose("ReedbackGrazer-Field", 301, 6, FieldBehaviorArt.Herd).sprite;
            var imported = compact.sprite.texture;
            var mixed = dusk.sprite.texture;
            var first = compact.sprite;
            var second = dusk.sprite;
            try
            {
                Assert.AreEqual(TextureFormat.RGBA32, imported.format);
                var rgba = imported.GetPixelData<Color32>(0);
                for (int i = 0; i < rgba.Length; ++i)
                {
                    if (rgba[i].a == 0) continue;
                    int x = i % imported.width % 32;
                    int y = i / imported.width % 32;
                    if (x < 8 || x >= 24 || y < 4 || y >= 28)
                        Assert.Fail($"Pixel outside the 16×24 cell at {x},{y} in strip {i / imported.width / 64}");
                }
            }
            finally { art.Dispose(); }
            art.Dispose();
            Assert.False(compact || first || dusk || second || mixed);
            Assert.False(group || glow || twilight || nod);
            Assert.True(imported && source);
        }

        [TestCase("Riverwarden", 3, -1, 3, 5, 5)]
        [TestCase("Riverwarden", 3, -1, 3, 8, 36)]
        [TestCase("Riverwarden", 3, -1, 3, 16, 36)]
        [TestCase("Riverwarden", 3, -1, 3, 17, 20)]
        [TestCase("Riverwarden", 3, -1, 3, 25, 25)]
        [TestCase("Furrowstalker", 3, 1, 0, 18, 18)]
        [TestCase("Furrowstalker", 3, 1, 0, 22, 30)]
        [TestCase("PrickleBrowGecko", 4, -1, 1, 2, 2)]
        [TestCase("PrickleBrowGecko", 4, -1, 1, 3, 36)]
        [TestCase("PrickleBrowGecko", 4, -1, 1, 11, 36)]
        [TestCase("PrickleBrowGecko", 4, -1, 1, 24, 36)]
        [TestCase("PrickleBrowGecko", 5, 1, 2, 16, 36)]
        [TestCase("PrickleBrowGecko", 5, 1, 2, 19, 27)]
        [TestCase("PrickleBrowGecko", 5, -1, 2, 12, 12)]
        public void WildlifeSpaceAbsorbsALateArrivalWithoutRestartingTheHunt(
            string species, int study, int side, int strip, int when, int resume)
        {
            var animal = Add(species);
            var observer = new FieldBehaviorArt.Watch(animal);
            var here = zone.GetCell(X, Y);
            var other = Add("Player", X + side);
            var there = zone.GetCell(X + side, Y);
            there.IsVisible = false;
            int offset = (study - 1) * 36;
            for (int phase = 0; phase < 72; ++phase)
            {
                if (phase == when) there.IsVisible = true;
                if (phase == when + 2) zone.RemoveEntity(other);
                int index = observer.Sample(here, 500 + phase, study, false);
                Assert.AreEqual(offset + phase % 36, index);
                bool busy = phase >= when && phase < 36;
                Assert.AreEqual(busy ? strip : -1, observer.CloseRow(species, ref index));
                int planted = strip == 0 ? 30 : resume == 20 ? 20 : 35;
                int visible = busy && phase < resume ? planted : phase % 36;
                Assert.AreEqual(offset + visible, index);
            }
        }

        [TestCase("PrickleBrowGecko", 4, -1, 1, 2, 36, 35)]
        [TestCase("PrickleBrowGecko", 5, 1, 2, 17, 27, 35)]
        [TestCase("Riverwarden", 3, -1, 3, 16, 20, 20)]
        public void WildlifeSpaceRemembersAContactWhenAnotherActorArrivesInTheSamePose(
            string species, int study, int side, int strip, int contact, int resume, int planted)
        {
            var watcher = new FieldBehaviorArt.Watch(Add(species));
            var here = zone.GetCell(X, Y);
            int offset = (study - 1) * 36;
            for (int i = 0; i <= contact; ++i)
            {
                int index = watcher.Sample(here, 100 + i, study, false);
                Assert.AreEqual(-1, watcher.CloseRow(species, ref index));
                Assert.AreEqual(offset + i, index);
            }
            Add("Player", X + side);
            // The first repaint repeats the body step that showed the catch.
            for (int i = contact; i < 36; ++i)
            {
                int index = watcher.Sample(here, 100 + i, study, false);
                Assert.AreEqual(strip, watcher.CloseRow(species, ref index));
                Assert.AreEqual(offset + (i < resume ? planted : i), index);
            }
        }

        [TestCase("ReedbackGrazer", 1, -1, FieldBehaviorArt.Herd)]
        [TestCase("ReedbackGrazer", 9, -1, FieldBehaviorArt.Herd)]
        [TestCase("Riverwarden", 3, -1, 3)]
        [TestCase("Furrowstalker", 3, 1, 0)]
        [TestCase("PrickleBrowGecko", 4, -1, 1)]
        [TestCase("PrickleBrowGecko", 5, 1, 2)]
        [TestCase("PrickleBrowGecko", 5, -1, 2)]
        public void WildlifeSpaceAnticipatesOnlyAnApproachItCanSee(
            string species, int study, int side, int strip)
        {
            var observer = new FieldBehaviorArt.Watch(Add(species));
            var here = zone.GetCell(X, Y);
            Add("Player", X + 2 * side);
            var there = zone.GetCell(X + 2 * side, Y);
            there.IsVisible = false;
            int index = observer.Sample(here, 100, study, false);
            Assert.AreEqual(-1, observer.CloseRow(species, ref index));
            there.IsVisible = true;
            index = observer.Sample(here, 101, study, false);
            Assert.AreEqual(strip, observer.CloseRow(species, ref index));
            Assert.AreEqual((study - 1) * 36 + 1, index);
        }

        [TestCase("Furrowstalker", 3, 1, 0)]
        [TestCase("PrickleBrowGecko", 4, -1, 1)]
        [TestCase("PrickleBrowGecko", 5, 1, 2)]
        [TestCase("PrickleBrowGecko", 5, -1, 2)]
        [TestCase("Riverwarden", 3, -1, 3)]
        [TestCase("ReedbackGrazer", 1, -1, FieldBehaviorArt.Herd)]
        [TestCase("ReedbackGrazer-Field", 1, 1, FieldBehaviorArt.Herd)]
        [TestCase("ReedbackGrazer-Field-Night", 1, 1, FieldBehaviorArt.Herd)]
        public void WildlifeSpaceKeepsTheWholeReachOnOneStepPlayerApproaches(
            string sheet, int study, int side, int strip)
        {
            var actor = Add(sheet.StartsWith("ReedbackGrazer") ? "ReedbackGrazer" : sheet);
            var watcher = new FieldBehaviorArt.Watch(actor);
            var here = zone.GetCell(X, Y);
            var landing = zone.GetCell(X + side, Y);
            int step = 400;
            for (int dy = -1; dy <= 1; dy += 2)
            for (int dx = -1; dx <= 1; ++dx)
            {
                var from = zone.GetCell(landing.X + dx, Y + dy);
                var player = Add("Player", from.X, from.Y);
                Assert.AreSame(landing, zone.StepDestination(from, landing.X, Y));
                Assert.True(zone.CanPlaceFootprint(player, landing.X, Y));
                watcher.Break();
                for (int phase = 0; phase <= 36; ++phase)
                {
                    if (phase == 14) Assert.True(zone.MoveEntity(player, landing.X, Y));
                    if (phase == 16) zone.RemoveEntity(player);
                    int frame = watcher.Sample(here, ++step, study, false);
                    Assert.AreEqual(phase < 36 ? strip : -1, watcher.CloseRow(sheet, ref frame));
                    Assert.AreEqual((study - 1) * 36 + phase % 36, frame);
                }
            }
        }

        [Test]
        public void WildlifeSpaceOffRowForecastUsesOnlyVisibleOpenPlayerPaths()
        {
            var watcher = new FieldBehaviorArt.Watch(Add("Furrowstalker"));
            var here = zone.GetCell(X, Y);
            var from = zone.GetCell(X + 1, Y - 1);
            var landing = zone.GetCell(X + 1, Y);
            int step = 400;
            void Check(int expected, bool reset = true)
            {
                if (reset) watcher.Break();
                int frame = watcher.Sample(here, ++step, 3, false);
                Assert.AreEqual(expected, watcher.CloseRow("Furrowstalker", ref frame));
            }
            var peer = Add("Furrowstalker", from.X, from.Y);
            Check(-1);
            zone.RemoveEntity(peer);
            var player = Add("Player", from.X, from.Y);
            from.IsVisible = false; Check(-1);
            from.IsVisible = true; from.Explored = false; Check(-1);
            from.Explored = true; player.GetPart<RenderPart>().Visible = false; Check(-1);
            player.GetPart<RenderPart>().Visible = true;
            landing.IsVisible = false; Check(-1);
            landing.IsVisible = true; landing.Explored = false; Check(-1);
            landing.Explored = true;
            var tree = Add("Tree", landing.X, Y);
            Check(-1);
            tree.GetPart<RenderPart>().Visible = false;
            Check(-1, false); // No mid-gesture redirect for a potential move.
            Check(0); // An undisclosed blocker must not alter the preview.
            zone.RemoveEntity(tree);
            Check(0);
            Assert.True(zone.MoveEntity(player, X - 1, Y - 1)); Check(-1);
            Assert.True(zone.MoveEntity(player, X + 3, Y - 1)); Check(-1);
            Assert.True(zone.MoveEntity(player, X + 1, Y - 2)); Check(-1);
            Assert.True(zone.MoveEntity(player, X + 1, Y - 1));
            var visit = new FieldBehaviorArt.Watch(Add("ReedbackGrazer", X, Y - 2));
            int nod = visit.Sample(zone.GetCell(X, Y - 2), ++step, 9, false);
            Assert.AreEqual(-1, visit.CloseRow("ReedbackGrazer-Field", ref nod));
        }

        [TestCase("ReedbackGrazer", -1, 0, 0, 9)]
        [TestCase("ReedbackGrazer-Field", 1, 0, 0, 9)]
        [TestCase("ReedbackGrazer-Field", 1, 9, 13, 9)]
        [TestCase("ReedbackGrazer-Field-Night", 1, 11, 0, 9)]
        [TestCase("ReedbackGrazer-Field-Night", 1, 20, 13, 9)]
        [TestCase("ReedbackGrazer", -1, 0, 8, 1)]
        [TestCase("ReedbackGrazer", -1, 0, 6, 1)]
        [TestCase("ReedbackGrazer", -1, 0, 7, 1)]
        [TestCase("ReedbackGrazer-Field", 1, 0, 0, 1)]
        [TestCase("ReedbackGrazer-Field", 1, 9, 13, 1)]
        [TestCase("ReedbackGrazer-Field-Night", 1, 10, 18, 1)]
        [TestCase("ReedbackGrazer-Field-Night", 1, 20, 24, 1)]
        public void WildlifeSpaceKeepsTheGrazerInsideItsCell(
            string sheet, int side, int light, int arrival, int study)
        {
            var watcher = new FieldBehaviorArt.Watch(Add("ReedbackGrazer"));
            Add("ReedbackGrazer", X - side);
            Add("ReedbackGrazer", X + 3 * side);
            var here = zone.GetCell(X, Y);
            var visitor = Add("Player", X + side);
            var there = zone.GetCell(X + side, Y);
            there.IsVisible = false;
            using var art = new FieldBehaviorArt();
            int first = (study - 1) * FieldBehaviorArt.Frames;
            for (int phase = 0; phase < 72; ++phase)
            {
                int index = watcher.Sample(here, 100 + phase, study, false);
                Assert.AreEqual(first + phase % 36, index);
                if (phase == arrival)
                {
                    Assert.AreEqual(-1, watcher.CloseRow(sheet, ref index));
                    there.IsVisible = true;
                }
                if (phase == arrival + 1) zone.RemoveEntity(visitor);
                int row = watcher.CloseRow(sheet, ref index);
                bool busy = phase >= arrival && phase < 36;
                int visible = phase % 36;
                if (busy && study == 1 && arrival is > 0 and < 20)
                    visible = arrival < 7 ? 35 : System.Math.Min(35, 20 + phase - arrival);
                Assert.AreEqual(first + visible, index);
                Assert.AreEqual(busy ? FieldBehaviorArt.Herd : -1, row);
                var full = art.Pose(sheet, index, light);
                var page = full.sprite.texture;
                uint before = page.updateCount;
                var shown = art.Pose(sheet, index, light, row);
                Assert.AreEqual(before, page.updateCount);
                Assert.AreEqual(full.name, shown.name);
                Assert.AreEqual(full.sprite.pivot, shown.sprite.pivot);
                Assert.AreEqual(16, shown.sprite.pixelsPerUnit);
                Assert.AreSame(shown, art.Pose(sheet, index, light, row));
                if (!busy)
                {
                    Assert.AreSame(full, shown);
                    continue;
                }
                Assert.AreEqual((study == 1 ? 0 : 36) + visible, WildlifeIndex(shown));
                Assert.AreEqual(sheet + "-Herd", shown.sprite.texture.name);
                Assert.AreEqual(FilterMode.Point, shown.sprite.texture.filterMode);
                Assert.AreEqual(1, shown.sprite.texture.mipmapCount);
                var narrowed = shown.sprite.texture.GetPixelData<Color32>(0);
                var open = page.GetPixelData<Color32>(0);
                var frame = shown.sprite.rect;
                for (int y = 0; y < 32; ++y)
                for (int x = 0; x < 32; ++x)
                {
                    int At(Rect r) => ((int)r.y + y) * page.width + (int)r.x + x;
                    var c = narrowed[At(frame)];
                    if (c.a > 0 && (x < 8 || x >= 24 || y < 4 || y >= 28))
                        Assert.Fail($"Herd pose spills at ({x},{y}) on {phase}");
                    // SpriteImportPostprocessor dilates RGB under zero alpha
                    // from neighboring cels. Match opacity and every visible bit.
                    var source = open[At(full.sprite.rect)];
                    if (study == 9 && c.a == 255 && !c.Equals(source))
                        Assert.Fail($"Adult shifted under the visitor at ({x},{y}) on {phase}");
                    if ((visible == 0 || visible == 35) &&
                        (c.a != source.a || (c.a != 0 && !c.Equals(source))))
                        Assert.Fail($"Rest changed at ({x},{y}) on {phase}");
                }
            }
        }

        [TestCase("ReedbackGrazer", 1, -1, FieldBehaviorArt.Herd)]
        [TestCase("ReedbackGrazer", 9, -1, FieldBehaviorArt.Herd)]
        [TestCase("Riverwarden", 3, -1, 3)]
        [TestCase("Furrowstalker", 3, 1, 0)]
        [TestCase("PrickleBrowGecko", 4, -1, 1)]
        [TestCase("PrickleBrowGecko", 5, 1, 2)]
        public void WildlifeSpaceChecksOnlyVisibleNeighborsOnTheRelevantSide(
            string species, int study, int side, int strip)
        {
            var animal = Add(species);
            var here = zone.GetCell(X, Y);
            var there = zone.GetCell(X + side, Y);
            var observer = new FieldBehaviorArt.Watch(animal);
            if (study != 5) Add(species, X - side);
            Add("Grass", X + side);
            int step = 10000;
            void Check(int expected, int interval = 1)
            {
                int index = observer.Sample(here, step += interval, study, false);
                Assert.AreEqual(expected, observer.CloseRow(species, ref index));
            }

            Check(-1);
            var other = Add("Player", X + side);
            Check(strip, 8); // The actor arrived mid-gesture.
            observer.Break();
            Check(strip);
            there.IsVisible = false;
            Check(strip, 3);
            observer.Break();
            Check(-1);
            there.IsVisible = true;
            there.Explored = false;
            observer.Break();
            Check(-1);
            there.Explored = true;
            other.GetPart<RenderPart>().Visible = false;
            observer.Break();
            Check(-1);
            other.GetPart<RenderPart>().Visible = true;
            Check(strip, 50);
            zone.RemoveEntity(other);
            Check(strip, 4);
            // A skipped first pose still has to sample the new clearance.
            Check(strip, 12);
            Check(strip, 11);
            Check(-1, 12);
        }
    }
}
