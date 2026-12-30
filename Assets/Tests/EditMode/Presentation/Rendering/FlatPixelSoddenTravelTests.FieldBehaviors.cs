using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Viper", "Live16x24/north-works", 96, 80)]
        [TestCase("Scorpion", "Live16x24/Wildlife/Bodies/wild_scorpion", 0, 16)]
        public void WildlifeUsesOnlyTheRegisteredRestingCell(string id, string path, int rest, int other)
        {
            var owner = Add(id);
            var texture = Resources.Load<Texture2D>("Sprites/" + path);
            Assert.NotNull(texture);
            string Match(int x, int h)
            {
                var sprite = Sprite.Create(texture, new Rect(x, 0, 16, h),
                    new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
                try { return FieldBehaviorArt.Sheet(owner, sprite); }
                finally { Object.DestroyImmediate(sprite); }
            }
            Assert.AreEqual(id, Match(rest, 24));
            Assert.IsNull(Match(other, 24));
            Assert.IsNull(Match(rest, 16));
        }

        [TestCase("Magpie", "Live16x24/north-works", 80)]
        [TestCase("Scorpion", "Environment/scorpion_sand", 0)]
        public void WildlifeLegacyBodiesKeepTheirOwnRestAndBlink(string id, string path, int x)
        {
            var owner = Add(id);
            var texture = Resources.Load<Texture2D>("Sprites/" + path);
            var source = Sprite.Create(texture, new Rect(x, 0, 16, 24), Vector2.one * .5f, 16);
            try
            {
                Assert.IsNull(FieldBehaviorArt.Sheet(owner, source));
                using var blink = new FlatBlinkAtlas(false);
                Assert.GreaterOrEqual(blink.Identify(source), 0);
            }
            finally { Object.DestroyImmediate(source); }
        }

        [TestCase("ReedbackGrazer", "11.3")]
        [TestCase("Furrowstalker", "11.3")]
        [TestCase("GinFrog", "16.8")]
        [TestCase("Riverwarden", "16.8")]
        [TestCase("PrickleBrowGecko", "2.3")]
        [TestCase("BrittleHound", "16.13")]
        [TestCase("SimaSteward", "2.3")]
        [TestCase("GroveLanternMoth", "6.5")]
        [TestCase("CaveBat", "2.3")]
        [TestCase("GiantSpider", "6.5")]
        [TestCase("Viper", "16.13")]
        [TestCase("Viper", "11.3")]
        [TestCase("SariSnake", "2.3")]
        [TestCase("SariSnake", "11.3")]
        [TestCase("Scorpion", "16.13")]
        [TestCase("Magpie", "11.3")]
        [TestCase("Reedfrog", "2.3")]
        [TestCase("Reedfrog", "16.8")]
        public void WildIdlesPerformAllTenWithoutTimeOrMovement(string id, string address)
        {
            zone = Attach("Overworld." + address + ".0");
            Add("Grass");
            if (id == "Riverwarden") Add("WaterPuddle");
            var actor = Add(id);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var advance = typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions", I);
            var original = paint.At(X,Y);
            var before = original.sprite.texture.updateCount;
            int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
            var saw = new bool[10];
            int count = 0, last = -1;
            for (int i = 0; i < 1800 && count < 10; i++)
            {
                advance.Invoke(env, new object[] { i + 100000 });
                var tile = paint.At(X,Y);
                if (tile == original) continue;
                Assert.AreEqual(32, tile.sprite.rect.width, id);
                Assert.AreEqual(new Vector2(16,16), tile.sprite.pivot);
                Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
                int frame = int.Parse(tile.name.Split(' ')[^1]);
                if (frame%36 == 0)
                {
                    Assert.False(saw[frame/36], "Repeated before every behavior played");
                    saw[frame/36] = true;
                    ++count;
                }
                else Assert.AreEqual(last+1,frame,"Dropped pose");
                last = frame;
            }
            Assert.AreEqual(10,count,original.sprite.texture.name);
            Assert.AreEqual(before,original.sprite.texture.updateCount);
            Assert.AreEqual(clock,WorldClock.CurrentTick);
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreSame(zone.GetCell(X,Y),zone.GetEntityCell(actor));
        }

        [Test]
        public void WildIdlesReturnToHoverOnTheSubmittedGridBeforeTheNextTurn()
        {
            zone=Attach("Overworld.6.5.0");
            Add("Grass"); Add("Grass",X+1,Y);
            var moth=Add("GroveLanternMoth");
            var fruit=Add("Starapple",X+1,Y);
            var juice=new WindfallJuicePart { Grove=zone.ZoneID, X=X+1, Y=Y, Year=1 };
            fruit.AddPart(juice);
            using var paint=new Paint(world,zone);
            paint.Step();
            var hover=(SeasonalStandTile)paint.At(X,Y);
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var advance=typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions",I);
            var watch=((FieldBehaviorArt)Read(env,"fieldArt")).Observe(moth);
            int step=100000, tick=WorldClock.CurrentTick;
            void Advance()=>advance.Invoke(env,new object[]{++step});
            for(int i=0;i<100 && paint.At(X,Y)==hover;i++) Advance();
            Assert.AreEqual("GroveLanternMoth-Grove",paint.At(X,Y).sprite.texture.name);
            for(int i=0;i<8;i++) Advance();

            // Isolate submission here. GrovelandsWindfallTests drives the real
            // turn and Fed event for each direction using the same catalog.
            juice.Sipped=true;
            var art=Read(world,"_grovelandsMaterialsArt");
            art.GetType().GetMethod("Feeding",I).Invoke(art,new object[]{moth,fruit});
            paint.Dirty(X,Y); paint.Dirty(X+1,Y); paint.Step();
            Assert.True(((SeasonalStandTile)paint.At(X,Y)).once);
            Assert.True(((SeasonalStandTile)paint.At(X+1,Y)).once);
            Assert.AreEqual(-1,watch.Sample(zone.GetCell(X,Y),step+10,0,false),
                "A sip interrupts an idle even inside the twelve-step repaint tolerance.");
            world.ReconcileLanternVisits(zone,paint.Renderer.MarkCellDirty,Time.realtimeSinceStartupAsDouble+.85);
            Assert.False(paint.FullDirty);
            paint.Step();
            Assert.AreSame(hover,paint.At(X,Y));
            Assert.IsNotInstanceOf<SeasonalStandTile>(paint.At(X+1,Y));
            Assert.AreEqual("Lantern dust on fruit",paint.At(X+1,Y).sprite.texture.name);
            for(int i=0;i<100 && paint.At(X,Y)==hover;i++) Advance();
            Assert.AreEqual("GroveLanternMoth-Grove",paint.At(X,Y).sprite.texture.name);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [Test]
        public void WildIdlesYieldToRealFeedingThreatsAndLostSight()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            var animal = Add("Furrowstalker");
            var food = Add("RawMeat",X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            typeof(EnvironmentSpriteRenderer).GetMethod("OnEnable",I).Invoke(env,null);
            var original = paint.At(X,Y);
            int step = 100000;
            void Advance(float t = 0)
            {
                typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceWildlife",I).Invoke(env,new object[]{t});
                typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions",I).Invoke(env,new object[]{++step});
            }
            void WaitForIdle()
            {
                for (int i=0; i<100 && paint.At(X,Y)==original; ++i) Advance();
                Assert.AreEqual("Furrowstalker",paint.At(X,Y).sprite.texture.name);
            }
            WaitForIdle();
            EntityVisualHooks.EmitInteraction(animal,food,zone);
            Advance(.18f);
            Assert.AreEqual("Wildlife pose",paint.At(X,Y).sprite.texture.name);
            Advance(.9f);
            Assert.AreSame(original,paint.At(X,Y));
            WaitForIdle();
            animal.GetPart<BrainPart>().InConversation = true;
            Advance();
            Assert.AreSame(original,paint.At(X,Y));
            animal.GetPart<BrainPart>().InConversation = false;
            WaitForIdle();
            zone.GetCell(X,Y).IsVisible=false;
            Advance();
            zone.GetCell(X,Y).IsVisible=true;
            Advance();
            Assert.AreSame(original,paint.At(X,Y));
        }

        [Test]
        public void WildIdlesKeepDivesOutOfTheDryBank()
        {
            var cell = zone.GetCell(X,Y);
            var watch = new FieldBehaviorArt.Watch(Add("Riverwarden"));
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int t=0;t<1600;++t)
            {
                int frame = watch.Sample(cell,t,0,true);
                if (frame >= 0) seen.Add(frame/36);
            }
            CollectionAssert.AreEquivalent(new[]{0,3,4,5,7,9},seen);
            Assert.AreEqual(-1, watch.Sample(cell,1600,0,false));
        }

        [TestCase("ReedbackGrazer")]
        [TestCase("ReedbackGrazer-Field")]
        [TestCase("ReedbackGrazer-Field-Night")]
        [TestCase("GinFrog")]
        [TestCase("GinFrog-Marsh")]
        [TestCase("GinFrog-Marsh-Night")]
        [TestCase("GroveLanternMoth")]
        [TestCase("GroveLanternMoth-Grove")]
        [TestCase("CaveBat")]
        [TestCase("Furrowstalker")]
        [TestCase("PrickleBrowGecko")]
        [TestCase("BrittleHound")]
        [TestCase("SimaSteward")]
        [TestCase("Riverwarden")]
        [TestCase("GiantSpider")]
        [TestCase("Viper")]
        [TestCase("Viper-Field")]
        [TestCase("Viper-Field-Night")]
        [TestCase("SariSnake")]
        [TestCase("SariSnake-Field")]
        [TestCase("Scorpion")]
        [TestCase("Magpie")]
        [TestCase("Reedfrog")]
        [TestCase("Reedfrog-Marsh")]
        [TestCase("Reedfrog-Marsh-Night")]
        public void WildIdlesMatchAtTheLoopSeam(string sheet)
        {
            using var art = new FieldBehaviorArt();
            var first = art.Pose(sheet,0);
            Assert.NotNull(first, sheet);
            Assert.AreSame(first,art.Pose(sheet,0));
            var texture = first.sprite.texture;
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Color32[] Drawing(int frame)
            {
                var rect = art.Pose(sheet,frame).sprite.rect;
                var pixels = texture.GetPixels((int)rect.x,(int)rect.y,32,32);
                var image = new Color32[pixels.Length];
                for (int p=0;p<pixels.Length;++p)
                    if (pixels[p].a>0) image[p]=pixels[p];
                return image;
            }
            var rest = Drawing(0);
            for (int row=0;row<10;++row)
            {
                CollectionAssert.AreEqual(rest,Drawing(row*36));
                CollectionAssert.AreEqual(rest,Drawing(row*36+35));
                CollectionAssert.AreNotEqual(rest,Drawing(row*36+18));
            }
        }
    }
}
