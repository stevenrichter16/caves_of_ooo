using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldOfViewBoundsTests
    {
        private const int Right = Zone.Width - 1;
        private const int Bottom = Zone.Height - 1;

        [TestCase(false)]
        [TestCase(true)]
        public void OpeningChangesSightAtThePhysicalCellEvenWhenTheAnchorIsEmpty(bool offset)
        {
            var zone = new Zone("SightAperture");
            var panel = MultiCellSpatialTests.Body(offset ? "1,0;1,1" : null);
            var door = new DoorPart();
            panel.AddPart(door);
            Assert.True(zone.AddEntity(panel, offset ? 10 : 11, 10));
            var hinge = zone.GetCell(11, 10);
            var beyond = zone.GetCell(12, 10);
            Check(false);
            Check(true);
            Check(false);
            Assert.True(beyond.Explored, "Closing the door keeps the previously seen floor");
            Assert.True(zone.RemoveEntity(panel));
            FieldOfView.Compute(zone, 8, 10, 999);
            Assert.False(hinge.IsWall());
            Assert.True(beyond.IsVisible);

            void Check(bool open)
            {
                door.IsOpen = open;
                FieldOfView.Compute(zone, 8, 10, 999);
                Assert.False(zone.GetCell(10, 10).IsWall(), "An anchor alone casts no shadow");
                Assert.AreEqual(!open, hinge.IsWall());
                Assert.True(hinge.IsVisible);
                Assert.AreEqual(open, beyond.IsVisible);
            }
        }

        [TestCase(40, 12, 0)]
        [TestCase(40, 12, 1)]
        [TestCase(40, 12, 12)]
        [TestCase(40, 12, 999)]
        [TestCase(0, 0, 999)]
        [TestCase(Right, 0, 83)]
        [TestCase(0, Bottom, 82)]
        [TestCase(Right, Bottom, 79)]
        [TestCase(0, 12, 80)]
        [TestCase(Right, 12, 80)]
        [TestCase(40, 0, 24)]
        [TestCase(40, Bottom, 25)]
        [TestCase(-1, 12, 81)]
        [TestCase(Zone.Width, 12, 81)]
        [TestCase(40, -1, 26)]
        [TestCase(40, Zone.Height, 26)]
        [TestCase(-2, -3, 84)]
        public void MatchesUnclippedMasks(int cx, int cy, int radius)
        {
            var zone = new Zone("FovBounds");
            var layout = new UpperLevelLayout();
            for (int x = 10; x <= 12; x++)
                Assert.True(layout.TryAddSurface(x, 10, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(layout));

            var opaque = new bool[Zone.Width, Zone.Height];
            CheckMasks();

            // Repeat with interrupted sight lines in every octant.
            for (int x = 0; x < Zone.Width; x++)
            for (int y = 0; y < Zone.Height; y++)
            {
                int pattern = (x * 13 + y * 29 + x * y) % 37;
                if (pattern > 2) continue;
                opaque[x, y] = true;
                if (pattern == 0)
                    zone.TileState.WriteCloud(x, y, "smoke", 3);
                else
                {
                    var wall = new Entity();
                    wall.SetTag("Wall");
                    Assert.True(zone.AddEntity(wall, x, y));
                }
            }
            CheckMasks();

            void CheckMasks()
            {
                var expected = UnclippedMask(cx, cy, radius, opaque);
                // Seed old sight and different exploration histories on each floor.
                for (int x = 0; x < Zone.Width; x++)
                for (int y = 0; y < Zone.Height; y++)
                {
                    var cell = zone.GetCell(x, y);
                    cell.IsVisible = true;
                    cell.Explored = (x + y) % 2 == 0;
                    var deck = zone.GetCell(x, y, WalkLevel.Upper);
                    if (deck == null) continue;
                    deck.IsVisible = true;
                    deck.Explored = !cell.Explored;
                }

                // A composition survey can cast from many prospective
                // positions. Neither floor should remember those visits.
                var survey = new FieldOfView.Survey(zone);
                survey.From(5, 4, 999);
                var observed = survey.From(cx, cy, radius);
                for (int i = 0; i < observed.Length; i++)
                {
                    int x = i % Zone.Width, y = i / Zone.Width;
                    var cell = zone.GetCell(x, y);
                    if (observed[i] != expected[x, y] || !cell.IsVisible || cell.Explored != ((x + y) % 2 == 0))
                        Assert.Fail($"Survey changed sight or ground memory at ({x}, {y})");
                    var deck = zone.GetCell(x, y, WalkLevel.Upper);
                    if (deck != null && (!deck.IsVisible || deck.Explored == cell.Explored))
                        Assert.Fail($"Survey changed upper memory at ({x}, {y})");
                }

                FieldOfView.Compute(zone, cx, cy, radius);
                for (int x = 0; x < Zone.Width; x++)
                for (int y = 0; y < Zone.Height; y++)
                {
                    bool visible = expected[x, y];
                    bool explored = (x + y) % 2 == 0;
                    var cell = zone.GetCell(x, y);
                    if (cell.IsVisible != visible || cell.Explored != (explored || visible))
                        Assert.Fail($"Ground mask changed at ({x}, {y})");
                    var deck = zone.GetCell(x, y, WalkLevel.Upper);
                    if (deck != null && (deck.IsVisible != visible || deck.Explored != (!explored || visible)))
                        Assert.Fail($"Deck mask changed at ({x}, {y})");
                }
            }
        }

        // Reference shadowcaster scans all the way to the radius, as before
        // row clipping. Use signed axes independently of the production tables.
        private static bool[,] UnclippedMask(int cx, int cy, int radius, bool[,] opaque)
        {
            var visible = new bool[Zone.Width, Zone.Height];
            if (cx >= 0 && cx <= Right && cy >= 0 && cy <= Bottom)
                visible[cx, cy] = true;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Scan(sx, sy, true, 1, 1f, 0f);
                Scan(sx, sy, false, 1, 1f, 0f);
            }
            return visible;

            void Scan(int sx, int sy, bool horizontal, int row, float start, float end)
            {
                if (start < end) return;
                for (int j = row; j <= radius; j++)
                {
                    bool blocked = false;
                    float next = start;
                    for (int i = j; i >= 0; i--)
                    {
                        int x = cx + sx * (horizontal ? j : i);
                        int y = cy + sy * (horizontal ? i : j);
                        if (x < 0 || x > Right || y < 0 || y > Bottom) continue;
                        float near = (i - .5f) / (j + .5f);
                        float far = (i + .5f) / (j - .5f);
                        if (near > start) continue;
                        if (far < end) break;
                        if (i * i + j * j <= radius * radius) visible[x, y] = true;
                        if (opaque[x, y])
                        {
                            if (!blocked && j < radius) Scan(sx, sy, horizontal, j + 1, start, far);
                            blocked = true;
                            next = near;
                        }
                        else if (blocked)
                        {
                            start = next;
                            blocked = false;
                        }
                    }
                    if (blocked) break;
                }
            }
        }
    }
}
