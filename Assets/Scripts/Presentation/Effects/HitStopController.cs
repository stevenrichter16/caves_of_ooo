using UnityEngine;

namespace CavesOfOoo.Presentation.Effects
{
    /// <summary>
    /// Combat impact-frame controller. Briefly freezes
    /// <see cref="Time.timeScale"/> on hit events to make crits/
    /// kills/dismembers feel weighty. Mirrors Hyper Light Drifter's
    /// "hit-stop" — a short pause + screen shake at the moment of
    /// impact reads as a punch, not a tap.
    ///
    /// <para><b>Three intensity tiers:</b>
    /// <list type="bullet">
    ///   <item><see cref="LIGHT_DURATION_MS"/> ≈80ms — every melee
    ///         hit (default off; opt in with PunchLight).</item>
    ///   <item><see cref="MEDIUM_DURATION_MS"/> ≈150ms — crits.</item>
    ///   <item><see cref="HEAVY_DURATION_MS"/> ≈250ms — kills,
    ///         dismembers.</item>
    /// </list>
    /// </para>
    ///
    /// <para><b>Singleton pattern:</b> a single global
    /// <see cref="Instance"/> per scene, set by
    /// <c>GameBootstrap</c>. Combat code calls
    /// <see cref="Instance"/>.<see cref="PunchHeavy"/>() etc. without
    /// having to plumb a reference.</para>
    ///
    /// <para>The freeze ends on a real-time deadline. Multiple impacts
    /// share the latest deadline, even when the frame rate drops.</para>
    ///
    /// <para>See <c>Docs/GRAPHICS-PASS4.md</c> §4A for the design
    /// rationale.</para>
    /// </summary>
    public class HitStopController : MonoBehaviour
    {
        public const float LIGHT_DURATION_MS = 80f;
        public const float MEDIUM_DURATION_MS = 150f;
        public const float HEAVY_DURATION_MS = 250f;

        public static HitStopController Instance { get; private set; }

        private bool _frozen;
        private double _until, _sample, _startedAt;
        private float _impactTime, _lastPause;
        private float _baseTimeScale = 1f;

        private void Awake()
        {
            // Last-instance-wins. Scene reloads (per project memory:
            // entering Play mode resets the scene) re-create the
            // controller; that's fine.
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            Release();
        }

        private void OnDisable() => Release();

        /// <summary>
        /// Freeze for the LIGHT duration (~80ms). Use sparingly —
        /// every-melee-hit at this duration adds up fast.
        /// </summary>
        public void PunchLight() => Punch(LIGHT_DURATION_MS);

        /// <summary>
        /// Freeze for the MEDIUM duration (~150ms). Default for
        /// critical hits.
        /// </summary>
        public void PunchMedium() => Punch(MEDIUM_DURATION_MS);

        /// <summary>
        /// Freeze for the HEAVY duration (~250ms). Default for
        /// kills, dismembers, and other "big moment" events.
        /// </summary>
        public void PunchHeavy() => Punch(HEAVY_DURATION_MS);

        /// <summary>
        /// Freeze for the given duration in milliseconds. Public
        /// so combat code can pass custom durations (e.g., scaled
        /// by damage amount).
        /// </summary>
        public void Punch(float durationMs)
        {
            if (isActiveAndEnabled) Begin(durationMs, Time.realtimeSinceStartupAsDouble);
        }

        private void Begin(float durationMs, double now)
        {
            if (!(durationMs > 0f) || float.IsInfinity(durationMs)) return;
            if (!_frozen)
            {
                if (Time.timeScale <= 0f) return;
                _baseTimeScale = Time.timeScale;
                _startedAt = now;
                _impactTime = Time.time;
                _frozen = true;
                Time.timeScale = 0f;
            }
            _sample = now;
            _until = System.Math.Max(_until, now + durationMs * .001d);
        }

        // Waiting for many short slices rounded each one up to a whole
        // frame, extending a kill pause on slower machines. Round only once.
        private void Update()
        {
            if (_frozen) Advance(Time.realtimeSinceStartupAsDouble);
        }

        private void Advance(double now)
        {
            if (!_frozen) return;
            _sample = now;
            if (now >= _until) Release();
        }

        private void Release()
        {
            if (!_frozen) return;
            _lastPause = (float)(_sample - _startedAt);
            _frozen = false;
            _until = 0;
            if (Time.timeScale == 0f) Time.timeScale = _baseTimeScale;
        }

        // The repeat clock is scaled. Once play resumes, a completed impact
        // already paid part or all of a manual command's repeat delay. The
        // first new input has a later stamp and cannot claim that time again.
        internal static bool ImpactCoversDelay(float last, float delay)
            => Instance != null && Instance.SpansImpact(last, delay, Time.time);

        internal bool SpansImpact(float last, float delay, float now)
            => !_frozen && last <= _impactTime && now > _impactTime && now - last + _lastPause >= delay;

        // The edit-mode fixture drives the same clock without a frame loop.
        public void TestOnly_BeginFreeze(float durationMs) => Begin(durationMs, _sample);
        public float TestOnly_RemainingSeconds => _frozen ? (float)(_until - _sample) : 0f;
        public void TestOnly_AdvanceRealtime(float deltaSeconds) => Advance(_sample + deltaSeconds);
    }
}
