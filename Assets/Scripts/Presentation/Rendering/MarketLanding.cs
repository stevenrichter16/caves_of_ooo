using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Rendering
{
    /// <summary>Self-contained, playable waterfront. Positions reference the feet
    /// of each figure in a 640 by 426 design with 32 pixels per world unit.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class MarketLanding : MonoBehaviour
    {
        public SpriteRenderer traveler, shadow, porter, rope, load;
        public SpriteRenderer[] reflections, floating;
        public Sprite[] east, north, south, dockhand, glints;

        const float StepSeconds = 0.15f;
        const int Waterline = 131;
        static readonly Vector2Int Arrival = new(19, 4), Foreman = new(23, 3);

        Zone zone;
        Entity player;
        Camera lens;
        Vector2Int from, to;
        Vector3[] moorings;
        Vector3 restingLoad;
        Sprite[] facing;
        float elapsed, stepRemaining, lift;
        bool alternate, raised;

        public static Vector3 Position(int x, int y) => new((x - 320) / 32f, (213 - y) / 32f, 0);
        static Vector2Int Feet(Vector2Int cell) => new(cell.x * 16, Waterline + cell.y * 12);

        // Grid steps run along the planks. A strip in front of the cargo and
        // another behind it stay clear, with a narrow run down to the road.
        internal static bool Floor(int x, int y)
        {
            if (x < 16 || x > 624 || y < Waterline || y > 419) return false;
            if (y >= 335) return true;
            if (y >= 311 && (x < 256 || x > 352)) return true;
            if (y > 191) return x >= 288 && x <= 320;
            if (x < 107 || x > 504) return false;
            // Both coats extend beyond a single grid cell.
            var porterFeet = Feet(Foreman);
            if (Mathf.Abs(x - porterFeet.x) < 24 && Mathf.Abs(y - porterFeet.y) < 16) return false;
            if (y >= 155 && y < 179 && x <= 240) return false; // stand
            if (y >= 143 && y < 191 && x >= 384) return false; // crates and crane
            return true;
        }

        static Entity Place(Zone map, string name, Vector2Int cell)
        {
            var entity = new Entity { ID = name, BlueprintName = name };
            entity.AddPart(new PhysicsPart { Solid = true });
            map.AddEntity(entity, cell.x, cell.y);
            return entity;
        }

        void Awake()
        {
            lens = GetComponent<Camera>();
            zone = new Zone("MarketLanding");
            player = Place(zone, "Player", Arrival);
            Place(zone, "Dockhand", Foreman);
            from = to = Feet(Arrival);
            facing = east;
            restingLoad = load.transform.position;
            moorings = new Vector3[floating.Length];
            for (int i = 0; i < floating.Length; ++i)
                moorings[i] = floating[i].transform.position;
        }

        void FitCamera()
        {
            const float aspect = 640f / 426;
            var target = lens.targetTexture;
            float ratio = target ? (float)target.width / target.height : (float)Screen.width / Mathf.Max(1, Screen.height);
            float w = Mathf.Min(1, aspect / ratio), h = Mathf.Min(1, ratio / aspect);
            lens.rect = new Rect((1 - w) / 2, (1 - h) / 2, w, h);
        }

        static Vector2Int ReadDirection(Keyboard keys)
        {
            if (keys == null) return Vector2Int.zero;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) return new Vector2Int(0,-1);
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) return new Vector2Int(0,1);
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) return new Vector2Int(-1,0);
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) return new Vector2Int(1,0);
            return Vector2Int.zero;
        }

        void Move(Vector2Int direction)
        {
            facing = direction.y < 0 ? north : direction.y > 0 ? south : east;
            traveler.flipX = direction.x < 0;
            var cell = zone.GetEntityCell(player);
            var next = Feet(new Vector2Int(cell.X, cell.Y) + direction);
            if (!Floor(next.x, next.y) || !MovementSystem.TryMove(player, zone, direction.x, direction.y)) return;
            from = to;
            to = next;
            alternate = !alternate;
            stepRemaining += StepSeconds;
        }

        void DrawTraveler()
        {
            float t = 1 - Mathf.Clamp01(stepRemaining / StepSeconds);
            var p = Vector2Int.RoundToInt(Vector2.Lerp(from, to, t));
            bool stride = t > 0.15f && t < 0.84f;
            int pose = stride ? (alternate ? 1 : 2) : (elapsed % 4.2f > 4.06f ? 3 : 0);
            traveler.sprite = facing[pose];
            traveler.sortingOrder = p.y;
            traveler.transform.position = Position(p.x + (traveler.flipX ? 16 : -16), p.y - 46);
            shadow.transform.position = Position(p.x - 13, p.y - 5);
            shadow.sortingOrder = p.y > 282 ? 283 : 105;
        }

        void Tide(float dt)
        {
            int phase = Mathf.FloorToInt(elapsed * 5);
            for (int i = 0; i < reflections.Length; i++)
                reflections[i].sprite = glints[(phase + i * 2) % glints.Length];
            porter.sprite = dockhand[elapsed % 3.7f > 3.54f ? 1 : 0];

            int bob = Mathf.RoundToInt(Mathf.Sin(elapsed * 2.25f));
            for (int i = 0; i < floating.Length; ++i)
                floating[i].transform.position = moorings[i] + Vector3.up * (bob / 32f);

            lift = Mathf.MoveTowards(lift, raised ? 1 : 0, dt / 1.6f);
            int rise = Mathf.RoundToInt(Mathf.SmoothStep(0, 51, lift) + bob * (1 - lift));
            load.transform.position = restingLoad + Vector3.up * (rise / 32f);
            rope.transform.localScale = new Vector3(1, 1 - rise / rope.sprite.rect.height, 1);
        }

        void Update()
        {
            FitCamera();
            float dt = Mathf.Min(Time.deltaTime, StepSeconds);
            elapsed += dt;
            var keys = Keyboard.current;
            if (keys != null && (keys.eKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
                && Vector2Int.Distance(to, Feet(Foreman)) <= 36)
                raised = !raised;
            stepRemaining -= dt;
            if (stepRemaining <= 0)
            {
                var direction = ReadDirection(keys);
                if (direction != Vector2Int.zero) Move(direction);
                stepRemaining = Mathf.Max(0, stepRemaining);
            }
            DrawTraveler();
            Tide(dt);
        }
    }
}
