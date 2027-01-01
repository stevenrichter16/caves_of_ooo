using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    /// <summary>Presentation offset from an already committed destination. Never queues a turn.</summary>
    internal partial struct CellStride
    {
        private const float Speed = 1.5f;
        private const float Settle = .072f;
        private const float Decide = .050f;
        private const float Launch = .030f;
        private const float Repeat = .120f;
        private Vector3 from, direction;
        private float landing, interval, initial, cruise, brake, distance;
        private float entryLean, entryPress, entryLift, velocity;
        private bool decided, linked, single;
        private float lean, press;
        public bool Active => landing > 0;
        internal bool BeforePlant(float age) => Active && age < landing - .012f;
        public bool Bounds { get; private set; }
        public float Duration => landing + Settle;
        internal float Remaining { get; private set; }
        public int Pose { get; private set; }
        public float Lift { get; private set; }
        public Quaternion Rotation => slip != null ? Quaternion.Euler(0, 0, lean)
            : !Active || Bounds ? Quaternion.identity :
            Quaternion.Euler(0, 0, -2.8f * direction.x * lean);
        public Vector3 Scale => slip != null ? new Vector3(1 + .54f * press, 1 - press, 1)
            : !Active ? Vector3.one : Bounds
            ? new Vector3(1 + .052f * press, 1 - .145f * press, 1)
            : new Vector3(1, 1 + .044f * direction.y * lean, 1);
        internal static float FrameDelta => Time.captureDeltaTime > 0
            ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

        // The Creature tag includes humanoids, children and large monsters.
        // Only small mobile fauna get the bounding gait.
        internal static bool IsSmall(Entity actor) => actor != null && !actor.HasTag("Player")
            && actor.BlueprintName is "PetDog" or "MarlbackScrabbler" or "MarlbackGleaner"
                or "MarlbackPatchbearer" or "MarlbackStormbinder" or "BrittleHound" or "BloomedHound"
                or "Magpie" or "CaveBat" or "CaveSlime" or "Scorpion" or "GlassScorpion"
                or "Rotling" or "Reedfrog" or "Bandfrog" or "GinFrog" or "GlasspaneFrog"
                or "HelmwoodFrog" or "PrickleBrowGecko" or "GroveLanternMoth" or "Tatterjay";

        // Integrate smoothstep velocity so the speed and acceleration both
        // meet the adjacent straight section continuously.
        private static float Integral(float u) => u * u * u * (1 - .5f * u);
        private static float Smooth(float u) => Mathf.SmoothStep(0, 1, u);

        public void Start(bool small, Vector3 step, Vector3 displayedOffset, float age)
        {
            if (slip != null) this = default;
            step.z = displayedOffset.z = 0;
            Vector3 heading = step.normalized;
            float match = Vector3.Dot(direction, heading);
            bool recent = Active && small == Bounds && age > 0 && age <= .173f;
            float dt = Application.isPlaying ? Mathf.Max(.001f, FrameDelta) : Repeat;
            float nominal = Mathf.Ceil(Repeat / dt - .0001f) * dt;
            interval = recent ? Mathf.Clamp(age, .092f, .15f) : Mathf.Clamp(nominal, Repeat, .15f);
            linked = recent && match > .35f && velocity > .01f;
            entryLean = recent ? lean * match : 0;
            entryPress = recent ? press : 0;
            entryLift = recent ? Lift : 0;
            initial = linked ? Mathf.Clamp01(velocity * interval * match) : 0;
            direction = heading;
            from = displayedOffset;
            distance = Mathf.Max(.001f, from.magnitude / Mathf.Max(.001f, step.magnitude));
            Bounds = small;
            float normal = (small ? .240f : .180f) / Speed;
            brake = normal * .40f;
            // Only use a fraction of this cell as braking room. Never target
            // an uncommitted cell, including when a held step hits a wall.
            cruise = 1f / interval;
            float run = distance * interval + .5f * Launch * (1 - initial);
            landing = Mathf.Clamp(run + .5f * brake, normal, .22f);
            cruise = distance / (landing - .5f * (brake + Launch * (1 - initial)));
            single = false;
            decided = linked;
            velocity = initial * cruise;
            Pose = 0;
        }

        private float LaunchDistance(float t)
        {
            float v = Mathf.Min(1, t / Launch);
            return cruise * (Launch * (initial * v + (1 - initial) * Integral(v)) +
                Mathf.Max(0, t - Launch));
        }

        private float Advance(float t)
        {
            if (t >= landing) { velocity = 0; return distance; }
            if (t < Decide || !single && t < landing - brake)
            {
                velocity = cruise * Mathf.Lerp(initial, 1, Smooth(t / Launch));
                return LaunchDistance(t);
            }
            if (single)
            {
                // An isolated tap still reaches its target in 120 / 160 ms.
                // Match the launch speed, then ease the final ~40% to rest.
                float start = LaunchDistance(Decide), span = landing - Decide;
                float u = (t - Decide) / span, r = 1 - u;
                // Redistribute travel toward the start of the segment. This
                // term has zero slope at both endpoints and removes 72%
                // of the cubic's terminal deceleration before planting.
                float range = distance - start;
                float ease = .72f * Mathf.Max(0, 3 * range - 2 * span * cruise);
                velocity = (6 * range + 2 * ease * (1 - 2 * u)) * u * r / span
                    + cruise * r * (1 - 3 * u);
                return Mathf.Lerp(start, distance, Smooth(u)) + u * r * r * (span * cruise + ease * u);
            }
            float tail = (landing - t) / brake;
            velocity = cruise * Smooth(tail);
            return distance - cruise * brake * Integral(tail);
        }

        public Vector3 Offset(float age, bool closeFootDropsTorso = false)
        {
            if (!Active) return Vector3.zero;
            if (slip != null) return Slide(age);
            if (!decided && age >= Decide)
            {
                decided = true;
                single = !Application.isPlaying || !InputHandler.RepeatingTravel;
                if (single) landing = (Bounds ? .240f : .180f) / Speed;
            }
            if (age >= Duration - .000001f)
            {
                this = default;
                return Vector3.zero;
            }
            float travel = Advance(Mathf.Max(0, age));
            float left = Mathf.Max(0, distance - travel);
            float phase = Mathf.Repeat(1 - left, 1);
            float after = age - landing;
            float blend = Smooth(age / .032f);
            float settle = 1 - Smooth(after / Settle);
            if (Bounds)
            {
                float arc = (linked ? 3.1f : 4.8f) * 4 * phase * (1 - phase);
                Lift = Mathf.Lerp(entryLift, arc, blend);
                // Compress about the feet. A short rebound returns to the
                // authored size without pulling the ground contact upward.
                float impact = after < 0 ? 0 : Smooth(after / .020f) *
                    (1 - Smooth((after - .020f) / (Settle - .020f)));
                float passing = linked && distance > 1 && travel >= distance - 1
                    ? Smooth(phase / .08f) * (1 - Smooth((phase - .08f) / .22f)) : 0;
                press = Mathf.Lerp(entryPress, Mathf.Max(impact, .65f * passing), blend);
                Pose = after < 0 && (phase < .15f || phase > .78f) ? 1 : 0;
            }
            else
            {
                Pose = phase > .27f && phase < .74f ? 1 : 0;
                float arc = Mathf.Sin(Mathf.PI * phase);
                Lift = (closeFootDropsTorso ? Pose : 0) + .25f * arc * arc;
                // Pivot at the soles. The top of a 20-pixel body travels
                // about one pixel beyond the foot plant before returning.
                float follow = Smooth((after + .029f) / .049f) *
                    (1 - Smooth((after - .020f) / (Settle - .020f)));
                lean = Mathf.Lerp(entryLean, follow + .20f * arc * arc * settle, blend);
            }
            Remaining = left / distance;
            return from * Remaining;
        }

        // Preserve hard pixel edges while taking advantage of zoomed-in views.
        public static Vector3 Snap(Vector3 p)
            => new Vector3(Mathf.Round(p.x * 64) / 64, Mathf.Round(p.y * 64) / 64, p.z);
    }
}
