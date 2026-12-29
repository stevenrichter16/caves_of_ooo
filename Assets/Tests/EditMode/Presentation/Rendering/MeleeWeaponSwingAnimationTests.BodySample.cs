using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase(16, 24, 1, false)]
        [TestCase(16, 16, 1, false)]
        [TestCase(16, 24, 2, false)]
        [TestCase(32, 48, 1, false)]
        [TestCase(21, 13, 2, false)]
        [TestCase(16, 24, 2, true)]
        public void BodySampleTracksOccupiedPixelsInsideReplacementSheet(int w, int h, int density, bool gpu)
        {
            int width = w * density, height = h * density;
            var atlas = new Texture2D(width * 2, height * 2, TextureFormat.RGBA32, false);
            Sprite sprite = null;
            using var body = new BodySample();
            try
            {
                // The other three frames are solid, so an accidental full-sheet
                // read or a misplaced origin would change all four bounds.
                var pixels = new Color32[atlas.width * atlas.height];
                for (int y = 0; y < atlas.height; y++)
                for (int x = 0; x < atlas.width; x++)
                {
                    int u = (x - width) / density, v = (y - height) / density;
                    pixels[y * atlas.width + x] = x < width || y < height ? new Color32(255, 0, 0, 255)
                        : u == 2 && v == 3 ? new Color32(0, 255, 0, 255)
                        : u == w - 4 && v == h - 2 ? new Color32(0, 0, 255, 255)
                        : v == 0 ? new Color32(0, 0, 0, 64) : default;
                }
                atlas.SetPixels32(pixels);
                atlas.Apply(false, gpu);
                sprite = Sprite.Create(atlas, new Rect(width, height, width, height),
                    new Vector2(.25f, .5f), 16 * density, 0, SpriteMeshType.FullRect);
                if (gpu && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    Assert.False(body.Read(sprite));
                    return;
                }

                var previous = RenderTexture.active;
                Assert.True(body.Read(sprite));
                Assert.AreSame(previous, RenderTexture.active);
                Assert.AreEqual(new Vector2(w / 4f, h / 2f), body.Pivot);
                Assert.AreEqual((w, h), (body.Width, body.Height));
                Assert.AreEqual((2, w - 4, 3, h - 2), (body.Left, body.Right, body.Foot, body.Crown));
                Assert.AreEqual(255, body.Pixel(2, 3).g);
                Assert.AreEqual(255, body.Pixel(w - 4, h - 2).b);
                Assert.Zero(body.Pixel(w, 0).a);
                Assert.Zero(body.Pixel(-1, 0).a);
                Assert.Zero(body.Pixel(0, h).a);
                Assert.Zero(body.Pixel(0, -1).a);
                Assert.AreEqual(!gpu, atlas.isReadable);
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(atlas);
            }
        }

        [TestCase(16, 24, 1)]
        [TestCase(16, 24, 2)]
        [TestCase(32, 48, 1)]
        public void BodySampleCutKeepsMissingFeetAndCustomJoints(int w, int h, int density)
        {
            var atlas = new Texture2D(w * density, h * density, TextureFormat.RGBA32, false);
            Sprite sprite = null;
            try
            {
                var pixels = new Color32[atlas.width * atlas.height];
                for (int i = 0; i < pixels.Length; ++i)
                    pixels[i] = new Color32((byte)(i / atlas.width < 4 * density ? 255 : 0), 50, 70, 255);
                atlas.SetPixels32(pixels);
                atlas.Apply();
                sprite = Sprite.Create(atlas, new Rect(0, 0, atlas.width, atlas.height),
                    new Vector2(.375f, .25f), 16 * density, 0, SpriteMeshType.FullRect);
                BodySample.SetLandmarks(sprite, .25f, .52f);
                using var frame = new BodySample();
                using var mask = new LimbSilhouette();
                var cut = mask.Cut(sprite, LimbRegion.Feet);
                Assert.NotNull(cut);
                Assert.True(frame.Read(cut.sprite));
                Assert.AreEqual((.25f, .52f), (frame.Hip, frame.Shoulder));
                Assert.AreEqual(new Vector2(.375f * w, .25f * h), frame.Pivot);
                Assert.AreEqual(0, frame.Foot);
                Assert.Less(frame.Crown, h - 4);
                Assert.Zero(frame.Pixel(w / 2, 0).r);
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(atlas);
            }
        }

        [Test]
        public void BodySampleLandmarksFollowArtworkAndResetAcrossFrames()
        {
            using var body = new BodySample();
            var atlas = new Texture2D(48, 24, TextureFormat.RGBA32, false);
            Sprite first = null, second = null, empty = null;
            try
            {
                var pixels = new Color32[48 * 24];
                for (int i = 0; i < pixels.Length; i++)
                    if (i % 48 < 32) pixels[i] = new Color32(255, 255, 255, 255);
                atlas.SetPixels32(pixels);
                atlas.Apply();
                Sprite Frame(int x) => Sprite.Create(atlas, new Rect(x, 0, 16, 24),
                    new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
                first = Frame(0);
                second = Frame(16);
                empty = Frame(32);
                Assert.True(body.Read(first));
                Assert.AreEqual((.36f, .64f), (body.Hip, body.Shoulder));
                BodySample.SetLandmarks(first, .25f, .50f);
                Assert.True(body.Read(first));
                Assert.AreEqual((.25f, .50f), (body.Hip, body.Shoulder));
                Assert.True(body.Read(second));
                Assert.AreEqual((.36f, .64f), (body.Hip, body.Shoulder));
                Assert.False(body.Read(empty));
                Assert.Zero(body.Pixel(3, 6).a);
                Assert.True(body.Read(first));
                Assert.AreEqual((.25f, .50f), (body.Hip, body.Shoulder));
                Assert.False(body.Read(null));
                Assert.Zero(body.Pixel(3, 6).a);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(empty);
                Object.DestroyImmediate(atlas);
            }
        }
    }
}
