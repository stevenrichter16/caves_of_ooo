using System;
using UnityEngine;

// Unity's offline recorder fixes scaled time but leaves wall-clock time
// running at the speed of the encoder. The normal walk already respects
// captureDeltaTime. Give the six other flat presenters that same clock.
// No clock starts in a timed run, in gameplay or outside this probe.
internal static class SoddenClock
{
    static int fps, start, first, held;
    static double wall;
    internal static double Seconds => fps==0 ? Time.unscaledTimeAsDouble : (Time.frameCount-start)/(double)fps;
    internal static float Now => fps==0 ? Time.unscaledTime : (float)Seconds;
    internal static float Delta => fps==0 ? Time.unscaledDeltaTime : 1f/fps;

    internal static void Begin(int rate)
    {
        start=Time.frameCount;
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
