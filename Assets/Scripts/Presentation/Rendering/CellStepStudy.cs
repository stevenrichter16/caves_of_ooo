#if UNITY_EDITOR
using System;
using System.IO;
using CavesOfOoo.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // A presentation study. No scene loads, simulation hooks or changes to game defaults.
    public static class CellStepStudy
    {
        const int W = 224, H = 126, Scale = 4, Fps = 60, Frames = 5 * Fps;
        const float Repeat = .12f;
        enum Style { Current, Linear, Brake, Plant, Bound, Flow }
        static readonly string[] Titles = {
            "Current", "Even glide", "Soft stop", "Planted step", "Light bound", "Continuous stride"
        };
        // Two taps, seven repeats, turn, seven repeats and two taps back.
        static readonly float[] Commands = {
            .30f, .83f, 1.34f, 1.46f, 1.58f, 1.70f, 1.82f, 1.94f, 2.06f,
            2.80f, 2.92f, 3.04f, 3.16f, 3.28f, 3.40f, 3.52f, 4.02f, 4.48f
        };

        // Integral of a constant-speed step with matching acceleration and braking ramps.
        // At the repeat rate the outgoing and incoming ramps sum to constant velocity.
        // Each contribution begins only when its own movement command is received.
        static float Flow(float age, float ramp)
        {
            if (age <= 0) return 0;
            if (age >= Repeat + ramp) return 1;
            if (age < ramp) return age * age / (2 * ramp * Repeat);
            if (age <= Repeat) return (age - ramp * .5f) / Repeat;
            float tail = Repeat + ramp - age;
            return 1 - tail * tail / (2 * ramp * Repeat);
        }

        static float Travel(Style mode, float age)
        {
            float duration = mode switch {
                Style.Current => .10f, Style.Linear => .15f, Style.Brake => .22f,
                Style.Plant => .20f, _ => .18f
            };
            float u = Mathf.Clamp01(age / duration);
            return mode switch {
                Style.Current => Mathf.SmoothStep(0, 1, u),
                Style.Linear => u,
                Style.Brake => u * (2 - u),
                Style.Plant => u - .08f * Mathf.Sin(u * 2 * Mathf.PI),
                Style.Bound => Flow(age, Repeat),
                _ => Flow(age, .06f)
            };
        }

        // Retarget from the drawn position, or overlap short ramps for the last two styles.
        static float Sample(Style mode, float time, out float walk, out float running)
        {
            float start = 0, goal = 0, last = -1, sum = 0;
            running = 0;
            for (int i = 0; i < Commands.Length && Commands[i] <= time; i++)
            {
                float at = Commands[i];
                start = Mathf.Lerp(start, goal, Travel(mode, at - last));
                int direction = i < 9 ? 1 : -1;
                goal += direction;
                sum += direction * Travel(mode, time - at);
                running = at - last > Repeat + .001f ? 0 :
                    Mathf.Clamp01((time - at) / Repeat + running);
                last = at;
            }
            float age = time - last;
            walk = Travel(mode, age);
            float x = mode == Style.Flow || mode == Style.Bound ? sum : Mathf.Lerp(start, goal, walk);
            if (mode == Style.Current) x = Mathf.Round(x * 16) / 16;
            if (x < -.001f || x > 9.001f || (age >= .25f && Mathf.Abs(x - goal) > .001f))
                throw new InvalidOperationException("The visual position did not settle on its cell.");
            return x;
        }

        sealed class Walker
        {
            public readonly EntityVisualAsset Art;
            public readonly SpriteRenderer Body, Shadow;
            public readonly int Lane;
            public Walker(EntityVisualAsset art, SpriteRenderer body, SpriteRenderer shadow, int lane)
            {
                Art = art;
                Body = body;
                Shadow = shadow;
                Lane = lane;
            }

            public void Pose(Style mode, float time)
            {
                float pos = Sample(mode, time, out float step, out float running);
                bool returning = time >= 2.58f && time < 4.88f;
                bool west = returning ^ (Lane == 0);
                float x = 40 + 16 * (Lane == 0 ? 9 - pos : pos);
                float y = 74 - 24 * Lane;
                float phase = Mathf.Repeat(returning ? 9 - pos : pos, 1);
                float arc = Mathf.Sin(Mathf.PI * phase);
                bool animal = Lane == 2;
                float lift = 0;
                int stride = step < .5f ? 0 : 1;
                if (mode == Style.Plant)
                {
                    lift = (animal ? 1.25f : 1) * arc * arc;
                    stride = phase > .32f && phase < .74f ? 1 : 0;
                }
                if (mode == Style.Bound)
                {
                    // Shorter bounds once the next command arrives, with the shadow still on the path.
                    lift = (animal ? 4.8f : 3.2f) * (1 - .46f * running) * 4 * phase * (1 - phase);
                    stride = phase < .15f || phase > .78f ? 1 : 0;
                }
                if (mode == Style.Flow)
                {
                    stride = phase > .28f && phase < .75f ? 1 : 0;
                    // Peat Works' close-foot pose lowers the torso by one whole art pixel.
                    // Carry the torso through that swap, leaving a small smooth rise.
                    lift = animal ? .65f * arc : stride + .25f * arc * arc;
                }
                bool walking = step < .99999f;
                if (!walking) lift = 0;
                Body.sprite = Art.GetFrame(walking ? EntityVisualState.Walk : EntityVisualState.Idle,
                    west ? EntityVisualFacing.West : EntityVisualFacing.East, walking ? stride : 0);
                Body.flipX = west;
                Body.transform.position = At(x, y + lift);
                Shadow.transform.position = At(x, y + 1);
                Shadow.transform.localScale = new Vector3((animal ? 1.15f : 1) - lift * .07f, 1, 1);
                Shadow.color = new Color(.04f, .03f, .02f, .48f - .05f * lift);
            }
        }

        // Keep texture pixels intact, moving the entire sprite by quarter-pixel increments.
        static Vector3 At(float x, float y) => new Vector3(Mathf.Round(x * Scale), Mathf.Round(y * Scale), 0) / (16 * Scale);

        [MenuItem("Caves Of Ooo/Studies/Capture cell movement")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("This study uses a preview scene in Edit Mode.");
            string dir = "Library/CellStepStudy/" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            Directory.CreateDirectory(dir);
            var active = RenderTexture.active;
            var preview = EditorSceneManager.NewPreviewScene();
            using var people = new PeatWorksFigures();
            using var animals = new FlatPixelActorMotionCatalog();
            using var terrain = new PeatWorksPalette();
            var screen = new RenderTexture(W * Scale, H * Scale, 24) { filterMode = FilterMode.Point };
            var frame = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
            var shadow = new Texture2D(12, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int j = 0; j < 4; j++)
            for (int i = 0; i < 12; i++)
                shadow.SetPixel(i, j, (j == 0 || j == 3) && (i < 2 || i >= 10) ? Color.clear : Color.white);
            shadow.Apply();
            var oval = Sprite.Create(shadow, new Rect(0, 0, 12, 4), new Vector2(.5f, .5f), 16);
            var paper = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default"));
            GameObject Make(string name)
            {
                var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(go, preview);
                return go;
            }
            SpriteRenderer Layer(string name, int order, Sprite image = null)
            {
                var sprite = Make(name).AddComponent<SpriteRenderer>();
                sprite.sharedMaterial = paper;
                sprite.sortingOrder = order;
                sprite.sprite = image;
                return sprite;
            }
            try
            {
                var camera = Make("Step camera").AddComponent<Camera>();
                camera.enabled = false;
                camera.scene = preview;
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
                camera.orthographic = true;
                camera.orthographicSize = H / 32f;
                camera.aspect = (float)W / H;
                camera.transform.position = At(W / 2, H / 2) + Vector3.back * 10;
                camera.allowHDR = camera.allowMSAA = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = screen;
                terrain.SetLight(4);
                var rng = new System.Random(9);
                void Tile(int x, int y, int index, int layer)
                {
                    var sprite = Layer("Ground", layer, terrain.Get(index).sprite);
                    sprite.transform.position = At(8 + 16 * x, 12 + 24 * y);
                    sprite.color = new Color(.83f, .87f, .91f);
                }
                int Ground(int x, int y) => x < 2 || x > 12 || y == 0 || y > 4 ? 0 :
                    y == 1 || y == 4 || x == 2 || x == 12 ? 1 : 2;
                for (int y = 0; y < 6; y++)
                for (int x = 0; x < 14; x++)
                {
                    int corners = Ground(x, y + 1) + 3 * Ground(x + 1, y + 1) + 9 * Ground(x, y) + 27 * Ground(x + 1, y);
                    Tile(x, y, PeatWorksPalette.MossFrame(corners, rng.Next(12)), -8);
                    if (y < 5 && (x < 2 || x > 11 || y == 0 || y == 4) && rng.Next(3) != 0)
                        Tile(x, y, PeatWorksPalette.Fern + rng.Next(16), -6);
                }
                foreach (int x in new[] { -1, 12 })
                {
                    int tree = PeatWorksPalette.GroveFrame(x + 1, 4);
                    for (int i = 0; i < 3; i++)
                    {
                        for (int j = 0; j < 2; j++) Tile(x + i, 4 - j, tree + 3 * j + i, -5);
                        Tile(x + i, 1, PeatWorksPalette.Bower + i, -4);
                    }
                }
                var dog = new Entity { ID = "step-study-dog", BlueprintName = "PetDog" };
                dog.Tags["Creature"] = "";
                dog.AddPart(new RenderPart { RenderString = "d", RenderLayer = 20 });
                if (!animals.TryGetAsset(dog, out var canine)) throw new InvalidOperationException("Pet dog art unavailable.");
                var cast = new[] { people.LocalAsset(PeatWorksFigures.Dress), people.Traveler, canine };
                var walkers = new Walker[cast.Length];
                for (int i = 0; i < walkers.Length; i++)
                    walkers[i] = new Walker(cast[i], Layer("Body", 2 * i + 1), Layer("Footfall", 2 * i, oval), i);

                foreach (Style mode in Enum.GetValues(typeof(Style)))
                {
                    string folder = Path.Combine(dir, mode.ToString());
                    Directory.CreateDirectory(folder);
                    WriteTitle(folder, (int)mode);
                    for (int k = 0; k < Frames; k++)
                    {
                        foreach (var walker in walkers) walker.Pose(mode, (float)k / Fps);
                        camera.Render();
                        RenderTexture.active = screen;
                        frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0, false);
                        RenderTexture.active = active;
                        File.WriteAllBytes(Path.Combine(folder, $"{k:D3}.png"), frame.EncodeToPNG());
                    }
                    Debug.Log("Captured step study " + mode);
                }
                Debug.Log("Recorded cell movement to " + dir);
            }
            finally
            {
                RenderTexture.active = active;
                EditorSceneManager.ClosePreviewScene(preview);
                Object.DestroyImmediate(paper);
                Object.DestroyImmediate(oval);
                Object.DestroyImmediate(shadow);
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(screen);
            }
        }

        static void WriteTitle(string folder, int index)
        {
            var title = new Texture2D(W, 14, TextureFormat.RGB24, false);
            try
            {
                for (int y = 0; y < 14; y++)
                for (int x = 0; x < W; x++)
                    title.SetPixel(x, y, new Color32(15, 24, 32, 255));
                void Text(string value, int left, Color32 color)
                {
                    foreach (char c in value)
                    {
                        for (int row = 0; row < 7; row++)
                        for (int column = 0; column < 5; column++)
                            if ((HudPixelFont.RowBits(c, row) & (16 >> column)) != 0)
                                title.SetPixel(left + column, 10 - row, color);
                        left += 6;
                    }
                }
                Text(index == 0 ? "--" : index.ToString("D2"), 7, new Color32(255, 205, 112, 255));
                Text(Titles[index], 26, new Color32(245, 237, 206, 255));
                File.WriteAllBytes(Path.Combine(folder, "title.png"), title.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(title); }
        }
    }
}
#endif
