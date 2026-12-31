using System;
using UnityEngine;

// Unity's offline recorder fixes scaled time but leaves wall-clock time
// running at the speed of the encoder. The normal walk already respects
// captureDeltaTime. Give the six other flat presenters that same clock.
// No clock starts in a timed run, in gameplay or outside this probe.
internal static class SoddenClock
{
    static int fps, start, first, held;
    static double wall, origin;
    // Capture starts after startup and world construction. Match lamp
    // phases from here, still allowing combat to hold scaled time.
    internal static float Scaled => fps==0 ? Time.time : (float)(Time.timeAsDouble-origin);
    internal static double Seconds => fps==0 ? Time.unscaledTimeAsDouble : (Time.frameCount-start)/(double)fps;
    internal static float Now => fps==0 ? Time.unscaledTime : (float)Seconds;
    internal static float Delta => fps==0 ? Time.unscaledDeltaTime : 1f/fps;

    static bool pairLights;

    // A fresh world can allocate different numeric IDs for the very same
    // fire. In paired offline captures only, establish its *initial* flicker
    // phase from its address. Leave the identity, light, noise and all game
    // state alone. The normal component computes this hash just once.
    internal static string LampKey(CavesOfOoo.Core.Entity owner)
    {
        if (pairLights && owner.SpatialZone is { } zone &&
            zone.GetEntityCell(owner) is { } cell && !owner.HasTag("Creature"))
            return FormattableString.Invariant($"{zone.ZoneID}/{cell.X},{cell.Y},{(int)cell.Level}/{owner.BlueprintName}");
        return owner.ID ?? "";
    }

    // Pair the starting phase only. Keep the usual idle and blink rates,
    // stride, impacts and world identity. Remember the first key through
    // a move or load of the same actor within one recording.
    static System.Collections.Generic.Dictionary<string,string> phases;
    internal static string IdleKey(CavesOfOoo.Core.Entity owner) => PoseKey(owner) ?? owner?.BlueprintName;
    internal static string PoseKey(CavesOfOoo.Core.Entity owner)
    {
        string id=owner?.ID;
        if (!pairLights || string.IsNullOrEmpty(id)) return id;
        phases ??= new();
        if (phases.TryGetValue(id,out var key)) return key;
        if (owner.SpatialZone is not { } zone || zone.GetEntityCell(owner) is not { } cell) return id;
        return phases[id]=FormattableString.Invariant($"{zone.ZoneID}/{cell.X},{cell.Y},{(int)cell.Level}/{owner.BlueprintName}");
    }

    internal static void Begin(int rate)
    {
        pairLights=Environment.GetEnvironmentVariable("COO_SYNC")=="1";
        start=Time.frameCount;
        origin=Time.timeAsDouble;
        fps=rate;
    }

    // The existing hit stop waits in short real-time slices even when
    // scaled simulation time is zero. Use the same durations while filming.
    sealed class Hold : CustomYieldInstruction
    {
        readonly double release;
        internal Hold(float seconds) { release=Seconds+seconds; }
        public override bool keepWaiting => Seconds+1e-8<release;
    }

    internal static CustomYieldInstruction Wait(float seconds) =>
        fps==0 ? new WaitForSecondsRealtime(seconds) : new Hold(seconds);

    internal static void Check(string name,int i,int length)
    {
        if(i==0)
        {
            first=Time.frameCount; held=0;
            wall=Time.unscaledTimeAsDouble;
        }
        if(Time.deltaTime==0) held++;
        if(fps==0 || Time.frameCount-first!=i || Math.Abs(Time.captureDeltaTime-Delta)>1e-6 ||
            Time.deltaTime!=0 && Math.Abs(Time.deltaTime-Delta)>1e-5)
            throw new InvalidOperationException("Missed capture clock at "+name+" "+i);
        if(i==length-1)
            Debug.Log(FormattableString.Invariant(
                $"[SoddenClock] {name} frames={length} fps={fps} opening={first-start} closing={Time.frameCount-start} held={held} shown={length/(double)fps:F6}s wall={Time.unscaledTimeAsDouble-wall:F6}s"));
    }
}
