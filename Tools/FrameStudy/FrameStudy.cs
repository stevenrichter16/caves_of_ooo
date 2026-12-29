using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Watch = System.Diagnostics.Stopwatch;
using Counters = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;

// Copied into the disposable player only. No image readbacks or writes while sampling.
[DefaultExecutionOrder(-30000)]
public sealed class FrameStudy : MonoBehaviour
{
    public enum Section { Input, Turns, Zone, Paint, Fov, Light, BaseCells, Environment, Sidebar, Hotbar, Rain, Air, Ambient, Attack, Count }
    public readonly struct Sample : IDisposable
    {
        readonly int slot;
        readonly long start, bytes;
        public Sample(Section section)
        {
            slot = (int)section;
            bytes = GC.GetAllocatedBytesForCurrentThread();
            start = Watch.GetTimestamp();
        }
        public void Dispose()
        {
            costs[slot] += Watch.GetTimestamp() - start;
            allocations[slot] += GC.GetAllocatedBytesForCurrentThread() - bytes;
        }
    }

    const int N = (int)Section.Count;
    static readonly long[] costs = new long[N], allocations = new long[N];
    static string destination;
    InputHandler input;
    Keyboard keys;
    readonly System.Random random = new System.Random(65);
    readonly long[,] rows = new long[12000, 11 + 2*N];
    int n;
    long previous, priorBytes;
    string phase;
    Entity target;
    bool compare;
    int checkedSteps, priorTick;
    ZoneRenderer rendererUnderTest;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        destination = Environment.GetEnvironmentVariable("COO_STUDY");
        if (string.IsNullOrEmpty(destination)) return;
        Directory.CreateDirectory(destination);
        SaveGameService.SaveRootOverride = Path.Combine(destination, "save-" + Guid.NewGuid().ToString("N"));
        Application.runInBackground = true;
        GameObject go = new GameObject("Frame timing");
        DontDestroyOnLoad(go);
        go.AddComponent<FrameStudy>();
    }

    // An early Update-to-Update interval includes rendering and any present wait.
    // Timers and counters describe the frame that just finished, not the next input.
    void Update()
    {
        long now = Watch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        if (phase != null && n < rows.GetLength(0))
        {
            if (compare && (phase == "walk" || phase == "wade") && WorldClock.CurrentTick != priorTick)
            {
                priorTick = WorldClock.CurrentTick;
                ComparePaint.Check(rendererUnderTest, phase, ++checkedSteps);
            }
            var cell = input.CurrentZone.GetEntityCell(input.PlayerEntity);
            int c = 0;
            rows[n,c++] = now-previous;
            rows[n,c++] = bytes-priorBytes;
            rows[n,c++] = WorldClock.CurrentTick;
            rows[n,c++] = cell?.X ?? -1;
            rows[n,c++] = cell?.Y ?? -1;
            rows[n,c++] = Counters.FullPasses;
            rows[n,c++] = Counters.IncrementalPasses;
            rows[n,c++] = Counters.CellsResolved;
            rows[n,c++] = Counters.TilemapWrites;
            rows[n,c++] = Counters.ReusedSurfaceTiles;
            rows[n,c++] = GC.CollectionCount(0);
            for (int j=0; j<N; ++j) rows[n,c++] = costs[j];
            for (int j=0; j<N; ++j) rows[n,c++] = allocations[j];
            ++n;
        }
        previous = now;
        priorBytes = bytes;
        Counters.Reset();
        Array.Clear(costs,0,N);
        Array.Clear(allocations,0,N);
    }

    void Tap(Key key) => InputSystem.QueueStateEvent(keys, key == Key.None ? new KeyboardState() : new KeyboardState(key));

    void Enter(string id, int x, int y, int tick)
    {
        var zone = ((OverworldZoneManager)input.ZoneManager).GetZone("Overworld." + id);
        input.CurrentZone.RemoveEntity(input.PlayerEntity);
        typeof(TurnManager).GetProperty("TickCount").SetValue(TurnManager.Active, tick);
        if (!zone.AddEntity(input.PlayerEntity,x,y)) throw new InvalidOperationException("Spawn failed");
        typeof(InputHandler).GetMethod("CompleteZoneTransition",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(input, new object[]{new ZoneTransitionResult{Success=true,NewZone=zone,NewPlayerX=x,NewPlayerY=y}, false});
        input.CameraFollow?.SnapToPlayer();
        for(int i=0;i<3;++i) input.CameraFollow?.StepGameplayZoom(true);
        ZoneRenderHooks.MarkFullDirty("Study");
    }

    IEnumerator Start()
    {
        var settings = Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings;
        keys = InputSystem.AddDevice<Keyboard>();
        WorldPresentationSettings.Mode = WorldPresentationMode.Flat16x24;
        yield return new WaitForSecondsRealtime(1);
        Tap(Key.N);
        yield return null;
        Tap(Key.None);
        for(int i=0;i<900;++i)
        {
            input = FindFirstObjectByType<InputHandler>();
            if(input != null && input.PlayerEntity != null && input.CurrentZone != null) break;
            yield return null;
        }
        if (!input || input.PlayerEntity == null) { Debug.LogError("No player"); Application.Quit(2); yield break; }
        compare = Environment.GetEnvironmentVariable("COO_COMPARE") == "1";
        if (compare) rendererUnderTest = FindFirstObjectByType<ZoneRenderer>();
        if (Environment.GetEnvironmentVariable("COO_UNCAPPED")=="1")
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
        }
        File.WriteAllText(Path.Combine(destination,"system.txt"),
            $"{Application.unityVersion} {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} " +
            $"{Screen.width}x{Screen.height} quality={QualitySettings.GetQualityLevel()} sync={QualitySettings.vSyncCount} target={Application.targetFrameRate} " +
            $"clockHz={Watch.Frequency} mode={WorldPresentationSettings.Mode} compare={compare}\n");
        yield return new WaitForSecondsRealtime(1);
        yield return Study("start", 2);
        Enter("0.8.0",28,16,3010);
        yield return Study("shore", 2);
        yield return Study("repaint", 3, "!!!!!!!!!!!!!!!!!!!!");
        Enter("0.8.0",28,16,3620);
        yield return Study("rain", 2);
        yield return Study("wade", 5, "RRRRDDLLUULLRRRRDDLL");
        Enter("6.5.0",31,9,9010);
        yield return Study("night", 2);
        yield return Study("walk", 5, "RRRRRRRRRRLLLLLLLLLL");
        var at=input.CurrentZone.GetEntityCell(input.PlayerEntity);
        target=input.EntityFactory.CreateEntity("GinFrog");
        var hp=target.Statistics["Hitpoints"];
        hp.Max=hp.BaseValue=10000;
        if (!input.CurrentZone.AddEntity(target,at.X+1,at.Y)) throw new InvalidOperationException("Target placement");
        ZoneRenderHooks.MarkFullDirty("Study");
        yield return Study("melee",6,"AAAAAA");
        File.WriteAllText(Path.Combine(destination,"done"), "ok");
        Application.Quit(0);
    }

    IEnumerator Study(string label,double duration,string route="")
    {
        yield return new WaitForSecondsRealtime(.65f);
        double start=Time.realtimeSinceStartupAsDouble, due=start+.10;
        int k=0;
        bool release=false;
        n=0;
        priorTick=WorldClock.CurrentTick;
        checkedSteps=0;
        phase=label;
        while(Time.realtimeSinceStartupAsDouble-start<duration || k<route.Length)
        {
            if (release) { Tap(Key.None); release=false; }
            else if(k<route.Length && Time.realtimeSinceStartupAsDouble>=due)
            {
                char action=route[k++];
                due=Time.realtimeSinceStartupAsDouble+(action=='!'?.12:action=='A'?.9:.22);
                if (action=='!') ZoneRenderHooks.MarkFullDirty("Study");
                else if (action=='A')
                {
                    using var timer=new Sample(Section.Attack);
                    CombatSystem.PerformMeleeAttack(input.PlayerEntity,target,input.CurrentZone,random);
                }
                else
                {
                    Tap(action=='R'?Key.RightArrow:action=='L'?Key.LeftArrow:action=='U'?Key.UpArrow:Key.DownArrow);
                    release=true;
                }
            }
            yield return null;
        }
        phase=null;
        if(release) Tap(Key.None);
        if(n==0 || n>=rows.GetLength(0)) throw new InvalidOperationException("Incomplete sample");
        using var output=new StreamWriter(Path.Combine(destination,label+".csv"));
        output.Write("frameMs,threadBytes,tick,x,y,full,partial,cells,envWrites,reuse,gc0");
        for(int j=0;j<N;++j) output.Write(","+(Section)j+"Ms");
        for(int j=0;j<N;++j) output.Write(","+(Section)j+"Bytes");
        output.WriteLine();
        for(int i=0;i<n;++i)
        {
            for(int j=0;j<rows.GetLength(1);++j)
            {
                if(j>0) output.Write(',');
                if(j==0 || (j>=11 && j<11+N))
                    output.Write((rows[i,j]*1000.0/Watch.Frequency).ToString("F4",CultureInfo.InvariantCulture));
                else output.Write(rows[i,j]);
            }
            output.WriteLine();
        }
        Debug.Log($"[FrameStudy] {label}: {n} frames");
    }
}
