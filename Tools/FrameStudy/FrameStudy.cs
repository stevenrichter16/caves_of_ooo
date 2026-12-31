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
public sealed partial class FrameStudy : MonoBehaviour
{
    public enum Section { Input, Turns, Zone, Paint, Fov, Light, BaseCells, Environment, Sidebar, Hotbar, Rain, Air, Ambient, Attack, AttackCore, Damage, Actors, Reconcile, Door, Pack, Catalog, Step, Fog, Cell, Surface, Upper, Swing, BodyRead, Count }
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
    readonly long[,] rows = new long[12000, 14 + 2*N];
    // Unity returns delayed GPU measurements. Compare steady sections,
    // never attribute the last available sample to a particular input.
    readonly FrameTiming[] timing = new FrameTiming[1];
    readonly double[] gpu = new double[12000];
    ulong stamp;
    int n;
    long previous, priorBytes;
    string phase;
    Entity target;
    DoorPart door;
    readonly Entity[] pack = new Entity[32];
    AnimatedEntityRenderer actors;
    public static int BaseCount, CatalogCount;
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

    // A new Update advances Time.time. Capturing there would compare
    // the previous frame's lamp spill with a newer sample of the same flame.
    void OnEnable() => StartCoroutine(CheckFinishedPaint());

    IEnumerator CheckFinishedPaint()
    {
        var end = new WaitForEndOfFrame();
        while (true)
        {
            yield return end;
            if (compare && phase != null && (((phase == "walk" || phase == "wade") && WorldClock.CurrentTick != priorTick)
                || costs[(int)Section.Door] > 0 || costs[(int)Section.Pack] > 0))
            {
                priorTick = WorldClock.CurrentTick;
                ComparePaint.Check(rendererUnderTest, phase, ++checkedSteps);
            }
        }
    }

    // An early Update-to-Update interval includes rendering and any present wait.
    // Timers and counters describe the frame that just finished, not the next input.
    void Update()
    {
        long now = Watch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        if (phase != null && n < rows.GetLength(0))
        {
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
            rows[n,c++] = BaseCount;
            rows[n,c++] = CatalogCount;
            rows[n,c++] = actors != null ? actors.ActiveViewCount : 0;
            for (int j=0; j<N; ++j) rows[n,c++] = costs[j];
            for (int j=0; j<N; ++j) rows[n,c++] = allocations[j];
            FrameTimingManager.CaptureFrameTimings();
            gpu[n] = 0;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && stamp != timing[0].frameStartTimestamp)
            {
                stamp = timing[0].frameStartTimestamp;
                gpu[n] = timing[0].gpuFrameTime;
            }
            ++n;
        }
        previous = now;
        priorBytes = bytes;
        BaseCount = CatalogCount = 0;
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
        // The private save directory is fresh. There is no Continue
        // menu to dismiss and N can already mean southeast.
        Tap(Key.None);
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
        actors = FindFirstObjectByType<AnimatedEntityRenderer>();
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
        if (Environment.GetEnvironmentVariable("COO_GROVE") == "1")
        {
            if (compare) { Fail("Use a separate paint run"); yield break; }
            if (!GroveDepthFilm.TryRoute(destination, out var site)) yield break;
            foreach (string period in new[] { "day", "night" })
            {
                Enter(site.id,site.x,site.y,period == "day" ? 3010 : 9010);
                input.CameraFollow.StepGameplayZoom(false);
                yield return Study(period+"-idle", 3);
                yield return Study(period+"-walk", 7, GroveDepthFilm.Route);
            }
            File.WriteAllText(Path.Combine(destination, "done"), "ok");
            Application.Quit(0);
            yield break;
        }
        if (Environment.GetEnvironmentVariable("COO_TRAVEL") == "1")
        {
            if (compare) { Fail("Travel and tile comparison are separate trials"); yield break; }
            yield return Travel("town", "3.6.0");
            yield return Travel("cellar", "11.10.1");
            File.WriteAllText(Path.Combine(destination, "done"), "ok");
            Application.Quit(0);
            yield break;
        }
        yield return Study("start", 2);
        Enter("0.8.0",28,16,3010);
        yield return Study("shore", 2);
        yield return Study("repaint", 3, "!!!!!!!!!!!!!!!!!!!!");
        Enter("0.8.0",28,16,3620);
        yield return Study("rain", 2);
        yield return Study("wade", 5, "RRRRDDLLUULLRRRRDDLL");
        Enter("6.5.0",31,9,9010);
        yield return Study("night", 2);
        if (compare)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,"night.png"));
        }
        yield return Study("walk", 5, "RRRRRRRRRRLLLLLLLLLL");
        var at=input.CurrentZone.GetEntityCell(input.PlayerEntity);
        target=input.EntityFactory.CreateEntity("GinFrog");
        var hp=target.Statistics["Hitpoints"];
        hp.Max=hp.BaseValue=10000;
        if (!input.CurrentZone.AddEntity(target,at.X+1,at.Y)) throw new InvalidOperationException("Target placement");
        ZoneRenderHooks.MarkFullDirty("Study");
        yield return Study("melee",6,"AAAAAA");
        var zone = input.CurrentZone;
        zone.RemoveEntity(target);
        var gate = input.EntityFactory.CreateEntity("VillageDoor");
        door = gate.GetPart<DoorPart>();
        for (int y = at.Y - 1; y <= at.Y + 1 && zone.GetEntityCell(gate) == null; y++)
        for (int x = at.X + 1; x >= at.X - 1; x--)
        {
            if (!zone.AddEntity(gate, x, y)) continue;
            if (door.TrySetOpen(input.PlayerEntity, zone, false)) break;
            zone.RemoveEntity(gate);
        }
        if (zone.GetEntityCell(gate) == null) { Fail("No usable door"); yield break; }
        ZoneRenderHooks.MarkFullDirty("Study");
        yield return Study("door", 3, "GGGGGGGGGGGG");
        zone.RemoveEntity(gate);
        if (!PlacePack(zone, at)) { Fail("Cannot stage crowd"); yield break; }
        ZoneRenderHooks.MarkFullDirty("Study");
        yield return Study("crowd", 2);
        yield return Study("stride", 4, "PPPPPPPPPPPPPPPP");
        if (compare)
        {
            foreach (var actor in pack) zone.RemoveEntity(actor);
            Enter("6.5.0",31,9,3010);
            yield return new WaitForSecondsRealtime(.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,"grove.png"));
            yield return new WaitForSecondsRealtime(.4f);
            input.CameraFollow.StepGameplayZoom(false);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,"wide.png"));
            yield return new WaitForSecondsRealtime(.5f);
            Enter("6.5.0",35,13,3010);
            input.CameraFollow.StepGameplayZoom(false);
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,"stand.png"));
            yield return new WaitForSecondsRealtime(.4f);
            Enter("6.5.0",35,13,9010);
            input.CameraFollow.StepGameplayZoom(false);
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,"dusk.png"));
            yield return new WaitForSecondsRealtime(.4f);
        }
        else yield return TurnStudy();
        File.WriteAllText(Path.Combine(destination,"done"), "ok");
        Application.Quit(0);
    }

    void Fail(string message) { Debug.LogError("[FrameStudy] " + message); Application.Quit(3); }

    bool PlacePack(Zone zone, Cell at)
    {
        int count = 0;
        for (int radius=1; radius<=13; ++radius)
        for (int y=at.Y-radius; y<=at.Y+radius; ++y)
        for (int x=at.X-2*radius; x<=at.X+2*radius; x+=2)
        {
            if (Math.Max(Math.Abs(x-at.X)/2, Math.Abs(y-at.Y)) != radius) continue;
            var here = zone.GetCell(x, y);
            var next = zone.GetCell(x+1, y);
            if (here == null || next == null || !here.IsVisible || !next.IsVisible
                || here.IsFoundation || next.IsFoundation || !here.IsPassable() || !next.IsPassable()) continue;
            var body = input.EntityFactory.CreateEntity(count%2==0 ? "MarlbackScrabbler" : "MarlbackGleaner");
            if (body == null || !zone.CanPlaceFootprint(body,x+1,y) || !zone.AddEntity(body,x,y)) continue;
            pack[count++] = body;
            if (count == pack.Length) return true;
        }
        return false;
    }

    bool MovePack(int index)
    {
        var zone = input.CurrentZone;
        int dir = (index/4) % 2 == 0 ? 1 : -1;
        for (int i=index%4; i<pack.Length; i+=4)
        {
            var old = zone.GetEntityCell(pack[i]);
            if (!zone.MoveEntity(pack[i],old.X+dir,old.Y)) return false;
            ZoneRenderHooks.MarkCellDirty(old, "Move.Old");
            ZoneRenderHooks.MarkCellDirty(old.X+dir,old.Y, "Move.New");
            EntityVisualHooks.EmitMoved(pack[i],zone,old.X,old.Y,old.X+dir,old.Y);
        }
        return true;
    }

    // Cover an authored settlement and a dungeon outside the selective
    // movement path. Use real ground, in place, with all NPCs still active.
    IEnumerator Travel(string label, string id)
    {
        var zone = ((OverworldZoneManager)input.ZoneManager).GetZone("Overworld." + id);
        int best = int.MaxValue, left = -1, row = -1;
        for (int y = 2; y < Zone.Height-2; ++y)
        for (int x = 2; x < Zone.Width-6; ++x)
        {
            int score = Math.Abs(x+2-Zone.Width/2) + Math.Abs(y-Zone.Height/2);
            if (score >= best) continue;
            bool free = true;
            for (int dx = 0; dx <= 4; ++dx)
            {
                var cell = zone.GetCell(x+dx, y);
                if (cell == null || cell.BlocksMovement() || cell.IsFoundation) { free = false; break; }
                foreach (var entity in cell.Occupants)
                    if (entity.HasTag("Creature") || entity.BlueprintName is "StairsUp" or "StairsDown" ||
                        entity.HasPart<TriggerOnStepPart>()) free = false;
            }
            if (!free) continue;
            best = score;
            left = x;
            row = y;
        }
        if (left < 0 || zone.EntityCount == 0) { Fail("No clear route in " + id); yield break; }
        Enter(id, left, row, 4010);
        Debug.Log($"[FrameStudy] {label} zone={zone.ZoneID} x={left} y={row} entities={zone.EntityCount}");
        yield return Study(label, 4, "RRRRLLLLRRRRLLLL");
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
        // Tap queues the change for the next input update. This early
        // sampler sees the resulting move one Update later. Keep that
        // interval (and the end-of-frame comparison) even on an overrun.
        while(Time.realtimeSinceStartupAsDouble-start<duration || k<route.Length || release)
        {
            if (release) { Tap(Key.None); release=false; }
            else if(k<route.Length && Time.realtimeSinceStartupAsDouble>=due)
            {
                char action=route[k++];
                due=Time.realtimeSinceStartupAsDouble+(action=='!'?.12:action=='A'?.9:.22);
                if (action=='!') ZoneRenderHooks.MarkFullDirty("Study");
                else if (action=='G')
                {
                    using var timer=new Sample(Section.Door);
                    if (!door.TrySetOpen(input.PlayerEntity,input.CurrentZone,door.IsClosed))
                    { Fail("Door rejected"); yield break; }
                }
                else if (action=='P')
                {
                    using var timer=new Sample(Section.Pack);
                    if (!MovePack(k-1)) { Fail("Crowd blocked"); yield break; }
                }
                else if (action=='A')
                {
                    using var timer=new Sample(Section.Attack);
                    CombatSystem.PerformMeleeAttack(input.PlayerEntity,target,input.CurrentZone,random);
                }
                else
                {
                    Tap(GroveDepthFilm.Translate(action));
                    release=true;
                }
            }
            yield return null;
        }
        phase=null;
        if(n==0 || n>=rows.GetLength(0)) throw new InvalidOperationException("Incomplete sample");
        using var output=new StreamWriter(Path.Combine(destination,label+".csv"));
        output.Write("frameMs,threadBytes,tick,x,y,full,partial,cells,envWrites,reuse,gc0,baseCount,catalogCount,views");
        for(int j=0;j<N;++j) output.Write(","+(Section)j+"Ms");
        for(int j=0;j<N;++j) output.Write(","+(Section)j+"Bytes");
        output.WriteLine(",lastGpuMs");
        for(int i=0;i<n;++i)
        {
            for(int j=0;j<rows.GetLength(1);++j)
            {
                if(j>0) output.Write(',');
                if(j==0 || (j>=14 && j<14+N))
                    output.Write((rows[i,j]*1000.0/Watch.Frequency).ToString("F4",CultureInfo.InvariantCulture));
                else output.Write(rows[i,j]);
            }
            output.WriteLine(","+gpu[i].ToString("F4",CultureInfo.InvariantCulture));
        }
        Debug.Log($"[FrameStudy] {label}: {n} frames");
    }
}
