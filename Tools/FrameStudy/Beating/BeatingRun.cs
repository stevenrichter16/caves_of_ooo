using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;

// This file is injected into the disposable player, never into Assets in the checkout.
internal static class BeatingRun
{
    internal static readonly string Table = Environment.GetEnvironmentVariable("COO_BEATING");
    internal static readonly bool Design = Table!=null && Environment.GetEnvironmentVariable("COO_DESIGN")=="1";
    internal const string DesignMark="Art review with both levels revealed. No fog of war.\n";
    internal static readonly bool Reading = Environment.GetEnvironmentVariable("COO_READ") == "1";
    internal static readonly bool Block = Environment.GetEnvironmentVariable("COO_BLOCK") == "1";
    internal static readonly int Seed = int.TryParse(Environment.GetEnvironmentVariable("COO_BEATING_SEED"), out var n) ? n : 65;
    static readonly Dictionary<int,Tile> blocks = new();

    // ComparePaint counts tilemaps. The open desert's sight layer is
    // instead one RGBA sprite. Sample every byte in comparison runs only.
    internal static byte[] CaptureHaze(ZoneRenderer renderer)
    {
        if (Table==null) return null;
        var grid=renderer.GetComponentInParent<Grid>();
        foreach(var layer in grid.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if(!layer.enabled || layer.name!="Beating fog" || !layer.sprite)continue;
            var texture=layer.sprite.texture;
            if(!texture || texture.name!="Salt haze" || texture.width!=Zone.Width*16 ||
                texture.height!=Zone.Height*24 || texture.format!=TextureFormat.RGBA32)continue;
            return texture.GetRawTextureData();
        }
        throw new InvalidOperationException("No active desert fog layer for this comparison");
    }

    internal static void CompareHaze(ZoneRenderer renderer,string phase,int step,byte[] pixels)
    {
        if(pixels==null)return;
        var full=CaptureHaze(renderer);
        if (!pixels.AsSpan().SequenceEqual(full))
            throw new InvalidOperationException("Sight mask differs from fresh paint");
        Debug.Log($"[CompareHaze] {phase} {step} bytes={full.Length} image={Hash128.Compute(full)}");
    }

    internal static Tile Greybox(Zone zone, Cell cell, Tile ground)
    {
        if (!ground || !cell.IsVisible || !cell.Explored || zone.GetCell(cell.X,cell.Y,WalkLevel.Upper)!=null) return ground;
        int color=0;
        foreach (var owner in cell.Objects)
        {
            color = owner.BlueprintName switch
            {
                "Sand" => (BeatingSurface)owner.GetIntProperty(BeatingPassageBuilder.Surface) switch
                {
                    BeatingSurface.Track => 0xd39868, BeatingSurface.Shingle => 0x906355,
                    BeatingSurface.Clay => 0xbb7659, BeatingSurface.Chalk => 0xe9ceaa, _ => 0xc2865d
                },
                "SaltCrust" => 0xf6e8d4, "RoadStone" => 0xab8662, "SandstoneFloor" => 0xb88974,
                "BrinePool" => 0x235b71, "WaterPuddle" => 0x368b83, _ => color
            };
        }
        if (color==0) return ground;
        if (blocks.TryGetValue(color,out var tile)) return tile;
        var texture = new Texture2D(16,24,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
        var pixels = new Color32[16*24];
        Array.Fill(pixels,new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        tile=ScriptableObject.CreateInstance<Tile>();
        tile.sprite=Sprite.Create(texture,new Rect(0,0,16,24),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
        tile.flags=TileFlags.None;
        tile.name="Block";
        blocks.Add(color,tile);
        return tile;
    }

    internal readonly struct Take
    {
        internal readonly string Name, Address, Keys;
        internal readonly int X,Y,Tick,Spacing,Hold;
        internal Take(string[] a)
        {
            Name=a[0]; Address=a[1]; X=int.Parse(a[2]); Y=int.Parse(a[3]); Tick=int.Parse(a[4]);
            Keys=a.Length>5 && a[5]!="-" ? a[5] : "";
            Spacing=a.Length>6 ? int.Parse(a[6]) : 8;
            Hold=a.Length>7 ? int.Parse(a[7]) : 24;
            var p=WorldMap.FromZoneID("Overworld."+Address);
            if (Name.Length<1 || Name.IndexOfAny(new[]{'.','/','\\'})>=0 || X<0 || X>=Zone.Width || Y<0 ||
                Y>=Zone.Height || Tick<0 || Spacing<2 || Hold<1 || !WorldMapAuthoring.InBounds(p.x,p.y) ||
                p.z!=0 || WorldMap.ToZoneID(p.x,p.y)!="Overworld."+Address)
                throw new ArgumentException("Invalid shot "+Name);
        }
    }

    internal static IEnumerable<Take> Takes()
    {
        var seen=new HashSet<string>();
        foreach (string row in File.ReadLines(Table))
        {
            if (row.StartsWith("#") || row.StartsWith("name\t") || string.IsNullOrWhiteSpace(row)) continue;
            var take=new Take(row.Split('\t'));
            if(!seen.Add(take.Name)) throw new ArgumentException("Duplicate take "+take.Name);
            yield return take;
        }
        if(seen.Count==0) throw new InvalidOperationException("No marks");
    }

    internal static string CameraMark(InputHandler input)
    {
        var camera=input.CameraFollow.GetComponent<Camera>();
        var q=RegionalWeather.Current(input.CurrentZone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion);
        var c=input.CurrentZone.GetEntityCell(input.PlayerEntity);
        return FormattableString.Invariant($"{input.CurrentZone.ZoneID}\t{c.X}\t{c.Y}\t{(int)c.Level}\t{WorldClock.CurrentTick}\t{q.SeasonName}\t{q.Raining}\t{camera.orthographicSize:F4}\t{camera.transform.position.x:F4}\t{camera.transform.position.y:F4}\t{Screen.width}x{Screen.height}");
    }

    // For paired observation only. Fix the ordinarily clock-seeded sources,
    // never the already persistent creature journeys or the world generator.
    internal static void Synchronize(InputHandler input)
    {
        if (Environment.GetEnvironmentVariable("COO_SYNC")!="1") return;
        var zone=input.CurrentZone;
        var address=WorldMap.FromZoneID(zone.ZoneID);
        int key=unchecked(Seed*397+address.x*211+address.y*53);
        foreach (var actor in zone.GetReadOnlyEntitiesWithPart<BrainPart>())
        {
            var pos=zone.GetEntityCell(actor);
            if (pos==null || actor.GetPart<JourneyPart>()?.Enrolled==true) continue;
            actor.GetPart<BrainPart>().Rng=new System.Random(unchecked(key*2017+pos.X+80*pos.Y));
        }
        typeof(InputHandler).GetField("_combatRng",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            .SetValue(input,new System.Random(key));
    }

    internal static void Finish(string folder)
    {
        File.WriteAllText(Path.Combine(folder,"done"),"ok");
        Application.Quit(0);
    }
}

public sealed partial class FrameStudy
{
    readonly int[] heights = new int[12000];

    IEnumerator BeatingTimings()
    {
        if(BeatingRun.Block) throw new InvalidOperationException("Do not benchmark the block-in.");
        File.WriteAllText(Path.Combine(destination,"seed.txt"),BeatingRun.Seed.ToString(CultureInfo.InvariantCulture));
        if(BeatingRun.Design)File.WriteAllText(Path.Combine(destination,"design.txt"),BeatingRun.DesignMark);
        File.AppendAllText(Path.Combine(destination,"system.txt"),"cacheTrace=1\nentryClock=isolated\n");
        using var trace = new StreamWriter(Path.Combine(destination,"marks.tsv")) { AutoFlush=true };
        using var entries = new StreamWriter(Path.Combine(destination,"entries.tsv")) { AutoFlush=true };
        entries.WriteLine("route\tzone\tcache");
        var zones=(OverworldZoneManager)input.ZoneManager;
        foreach(var t in BeatingRun.Takes())
        {
            if(t.Keys.Length==0) throw new ArgumentException("Timing needs movement");
            // The two Update samples start before GetZone. Earlier takes or
            // another zone can have populated this cache in the same world.
            string address="Overworld."+t.Address;
            // Study exports its CSV synchronously. Let Update consume that
            // interval with the sampler disarmed, even on the first route.
            // Resetting just the clock here would measure a partial frame.
            long ready = System.Diagnostics.Stopwatch.GetTimestamp();
            yield return null;
            if (previous <= ready || phase != null)
                throw new InvalidOperationException("Entry must start on a fresh Update");
            n=0;
            phase=t.Name+"-entry";
            bool cached=zones.CachedZones.TryGetValue(address,out var prior);
            Enter(t.Address,t.X,t.Y,t.Tick);
            BeatingRun.Synchronize(input);
            yield return null;
            yield return null;
            phase=null;
            WriteStudy(t.Name+"-entry");
            if (!zones.CachedZones.TryGetValue(address,out var entered) ||
                !ReferenceEquals(entered,input.CurrentZone) || (cached && !ReferenceEquals(prior,entered)))
                throw new InvalidOperationException("Unconfirmed zone cache state for "+t.Name);
            entries.WriteLine(t.Name+"\t"+address+"\t"+(cached?"hit":"miss"));
            if(BeatingRun.Design)GroveDepthFilm.VerifyArtView(input.CurrentZone,t.Name);
            trace.WriteLine(t.Name+"\t"+BeatingRun.CameraMark(input));
            yield return Study(t.Name+"-idle",3);
            yield return Study(t.Name+"-walk",.6+.22*t.Keys.Length,t.Keys);
            if(BeatingRun.Design)GroveDepthFilm.VerifyArtView(input.CurrentZone,t.Name);
        }
        BeatingRun.Finish(destination);
    }
}
