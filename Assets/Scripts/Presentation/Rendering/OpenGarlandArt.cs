using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    // Every paired frame is one drawing cut at the cell boundary. This lets
    // hands pass an object and bodies cross without a third actor in the world.
    internal sealed class OpenGarlandArt : System.IDisposable
    {
        internal const string Resource = "Sprites/Live16x24/open-garland";
        internal const string Poppy = "GarlandDancer", Husk = "GarlandTender";
        internal const int Count = 10, Frames = 48, Fps = 15;
        const int Columns = 12, Size = 48, Height = 40;
        readonly Texture2D sheet;
        readonly List<Sprite> owned = new();
        readonly Sprite[] pairs = new Sprite[Count * Frames * 2];
        readonly EntityVisualAsset dancer, tender;

        internal static bool Member(Entity e) => e != null && e.BlueprintName is Poppy or Husk &&
            e.HasTag("Creature") && !e.HasTag("Player") && e.GetTag("Faction") == "OpenGarland" &&
            e.GetPart<RenderPart>() is { Visible: true } render && render.ParentEntity == e &&
            string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant);

        internal OpenGarlandArt()
        {
            sheet = Resources.Load<Texture2D>(Resource);
            if (!sheet || sheet.width != Columns * Size || sheet.height != Height * (Count * Frames / Columns) + 24) return;
            dancer = Solo(Poppy, 0);
            tender = Solo(Husk, 5);
        }

        internal EntityVisualAsset Body(string id) => id == Poppy ? dancer : id == Husk ? tender : null;

        EntityVisualAsset Solo(string id, int index)
        {
            Sprite Pose(int i) => Slice(new Rect(16 * (index + i), 0, 16, 24), new Vector2(.5f, 0), id + " " + i);
            var definition = new EntityVisualDefinition
            {
                ID = "live16x24.motion." + id, Blueprints = new[] { id },
                FrameWidth = 16, FrameHeight = 24, PixelsPerUnit = 16, PivotX = .5f,
                IdleFrames = 1, WalkFrames = 2, AttackFrames = 2, HurtFrames = 2, CastFrames = 0,
                MoveDuration = .10f, AttackDuration = .16f, HurtDuration = .14f
            };
            return new EntityVisualAsset(definition, Pose(0), Pose(1), Pose(2), Pose(3), Pose(4));
        }

        Sprite Slice(Rect rect, Vector2 pivot, string label)
        {
            var art = Sprite.Create(sheet, rect, pivot, 16, 0, SpriteMeshType.FullRect);
            art.name = label;
            art.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(art);
            return art;
        }

        internal static int At(float seconds, int selected)
        {
            int n = Mathf.FloorToInt(seconds * Fps);
            return selected >= 1 && selected <= Count
                ? (selected - 1) * Frames + n % Frames : n % (Count * Frames);
        }

        internal Sprite Half(int frame, bool right)
        {
            int index = frame * 2 + (right ? 1 : 0);
            if (pairs[index]) return pairs[index];
            int x = frame % Columns * Size + (right ? Size / 2 : 0);
            int y = sheet.height - (1 + frame / Columns) * Height;
            // Roots remain 16 px apart. Each half extends eight pixels
            // outward for hems and wrists, with four below for footwork.
            var pivot = new Vector2((right ? 8f : 16f) / (Size / 2), 4f / Height);
            return pairs[index] = Slice(new Rect(x, y, Size / 2, Height), pivot,
                "Garland " + frame + (right ? " east" : " west"));
        }

        internal Rect Outline(Sprite pose)
        {
            var rect = pose.rect;
            if (pose.texture != sheet || rect.width != Size / 2 || rect.height != Height) return rect;
            rect.x -= rect.x % Size;
            rect.width = Size;
            return rect;
        }

        public void Dispose()
        {
            foreach (var sprite in owned)
                if (Application.isPlaying) Object.Destroy(sprite);
                else Object.DestroyImmediate(sprite);
            owned.Clear();
        }
    }
}
