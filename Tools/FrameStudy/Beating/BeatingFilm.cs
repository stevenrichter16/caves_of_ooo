using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Rendering;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Input = UnityEngine.InputSystem.Key;
using Process = System.Diagnostics.Process;

public sealed partial class GroveDepthFilm
{
    static string Option(string key) => Environment.GetEnvironmentVariable("COO_"+key);
    static string FileAt(string name) => Path.Combine(output,name);
    // For stills, begin the ordinary capture clock at launch. Two wall-time
    // waits otherwise leave the sky, rain and walking animation out of phase.
    internal static readonly bool MatchStills = Option("MATCH_STILLS")=="1" && BeatingRun.Table!=null &&
        Option("GROVE_FILM")!=null && Option("MOVIE")!="1";
    static bool HasStillClock => false;
    internal static System.Random StillSaltRandom { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void StartStillClock()
    {
        if(MatchStills && HasStillClock) Time.captureFramerate=Fps;
    }

    static IEnumerator BeforeStill()
    {
        for(int i=0;i<Fps;i++) yield return null;
    }

    // Even with the same map seed, starter inventory and traders can consume
    // different numbers of IDs. Flickering light uses the actual owner's ID.
    // Load a single unplayed save on both arms, before the first camera mark.
    void LoadStillFixture(List<BeatingRun.Take> takes)
    {
        const string slot="BeatingCamera";
        string root=SaveGameService.SaveRootOverride;
        if(string.IsNullOrWhiteSpace(root) || Path.GetFullPath(Path.GetDirectoryName(root))!=Path.GetFullPath(output))
            throw new InvalidOperationException("Expected a new isolated capture save directory");
        string prior=Option("STILL_FROM");
        if(string.IsNullOrEmpty(prior))
        {
            var world=(OverworldZoneManager)input.ZoneManager;
            foreach(var take in takes) world.GetZone("Overworld."+take.Address);
            if(!SaveGameService.SaveSlot(slot)) throw new InvalidOperationException("Could not save the camera route");
        }
        else
        {
            if(!File.Exists(Path.Combine(prior,"done")) || !File.Exists(Path.Combine(prior,"clock.tsv")) ||
                !File.Exists(Path.Combine(prior,"design.txt")))
                throw new InvalidOperationException("Source must be a completed still-clock walk");
            var quick=Directory.GetFiles(root,"Quick.sav.gz",SearchOption.AllDirectories).Single();
            File.Copy(StillSave(prior),Path.Combine(Path.GetDirectoryName(quick),slot+".sav.gz"));
        }
        if(!SaveGameService.LoadSlot(slot) || input.ZoneManager is not OverworldZoneManager loaded ||
            loaded.WorldSeed!=ViewSeed || takes.Any(t=>!loaded.CachedZones.ContainsKey("Overworld."+t.Address)))
            throw new InvalidOperationException("Saved world does not contain every marked area");
    }

    static string StillSave(string folder) => Directory.GetFiles(folder,"BeatingCamera.sav.gz",
        SearchOption.AllDirectories).Single();

    // Runs before the traveler has entered the zone, without changing sight.
    void InventoryOf(Zone zone)
    {
        var path=FileAt(zone.ZoneID+".tsv");
        if(File.Exists(path)) return;
        using var file=new StreamWriter(path);
        var p = BeatingCompositionPlan.IsWildernessZone(zone.ZoneID) ? BeatingCompositionPlan.Create(zone.ZoneID,ViewSeed) : null;
        file.WriteLine($"# {p?.Formation} {p?.FocalX} {p?.FocalY} {p?.WestY} {p?.EastY} {p?.NorthX} {p?.SouthX} {zone.UpperLayout?.Count}");
        file.WriteLine("x\ty\tlevel\tblocked\tinside\tstair\tapproach\tactors");
        void CellRecord(Cell c)
        {
            string end="";
            if(zone.UpperLayout!=null && zone.UpperLayout.TryStair(c.X,c.Y,out var f)) end=$"{f.x},{f.y}";
            string items=string.Join(",",c.Objects.Select(e=>e.BlueprintName+":"+e.GetIntProperty(BeatingPassageBuilder.Surface)+
                ":"+e.GetIntProperty(BeatingPassageBuilder.Trace)+":"+(e.GetPart<LiquidPoolPart>()?.Volume??0)));
            file.WriteLine($"{c.X}\t{c.Y}\t{(int)c.Level}\t{(c.IsFoundation || c.BlocksMovement(input.PlayerEntity)?1:0)}\t{(c.IsInterior?1:0)}\t{end}\t{(p!=null && p.IsApproach(c.X,c.Y)?1:0)}\t{items}");
        }
        foreach(var c in zone.Cells) CellRecord(c);
        if(zone.UpperLayout!=null) foreach(var c in zone.UpperCells.OrderBy(c=>c.Y*Zone.Width+c.X)) CellRecord(c);
    }

    void Stage(BeatingRun.Take t)
    {
        var zone=((OverworldZoneManager)input.ZoneManager).GetZone("Overworld."+t.Address);
        if(Option("MAPS")=="1") InventoryOf(zone);
        var c=zone.GetCell(t.X,t.Y);
        if(c==null || c.IsFoundation || c.BlocksMovement(input.PlayerEntity) && zone.GetEntityCell(input.PlayerEntity)!=c)
            throw new InvalidOperationException("Blocked mark "+t.Name);
        site=(t.Address,t.X,t.Y);
        Enter(t.Tick,false);
        BeatingRun.Synchronize(input);
        if(t.Keys.Contains('v'))
        {
            var bag=input.PlayerEntity.GetPart<InventoryPart>();
            if(!bag.Objects.Exists(e=>e.BlueprintName=="LiquidFlask") && !bag.AddObject(input.EntityFactory.CreateEntity("LiquidFlask")))
                throw new InvalidOperationException("Clean flask unavailable");
        }
        if(t.Keys.Contains('p') || t.Keys.Contains('s'))
        {
            var bag=input.PlayerEntity.GetPart<InventoryPart>();
            if(!bag.Objects.Exists(e=>e.BlueprintName=="Scraper") && !bag.AddObject(input.EntityFactory.CreateEntity("Scraper")))
                throw new InvalidOperationException("Scraper unavailable");
        }
    }

    void Photograph(string path)
    {
        var image=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(FileAt(path+".png"),image.EncodeToPNG());
        Destroy(image);
        if(MatchStills)
        {
            var bag=input.PlayerEntity.GetPart<InventoryPart>();
            var items=bag.Objects.Select(item=>item.BlueprintName+"="+(item.GetPart<StackerPart>()?.StackCount??1));
            File.AppendAllText(FileAt("inventory.tsv"),
                $"{path}\t{bag.GetCarriedWeight()}\t{string.Join(",",items)}\n");
        }
    }

    IEnumerator BeatingFilm()
    {
        var end=new WaitForEndOfFrame();
        var takes=BeatingRun.Takes().ToList();
        if(MatchStills && (!HasStillClock || !BeatingRun.Design || BeatingRun.Block || BeatingRun.Reading || Option("SYNC")!="1" ||
            input.ZoneManager is not OverworldZoneManager world || world.WorldSeed!=ViewSeed))
            throw new InvalidOperationException("Use the still-clock player and the full-color, full-visibility seed.");
        bool atlas=Option("ATLAS")=="1", film=Option("MOVIE")=="1";
        // Full visibility for art development at the ordinary gameplay zoom.
        // This probe is compiled only into the isolated FrameStudy player.
        bool design=BeatingRun.Design;
        // Keep the time line of the original 24 Hz input sheets. The
        // optional 60 Hz mode records 60 actual presentations per second.
        int rate=film && Option("RATE")=="60" ? 60 : Fps;
        Time.captureFramerate=rate;
        File.WriteAllText(FileAt("seed.txt"),ViewSeed.ToString());
        if(MatchStills)
        {
            try { LoadStillFixture(takes); }
            catch(Exception error)
            {
                Debug.LogException(error);
                Application.Quit(3);
                yield break;
            }
            File.WriteAllText(FileAt("clock.tsv"),"name\tframe\tseconds\trate\n");
            int roll=int.Parse(Option("STILL_ROLL")??"0");
            StillSaltRandom=new System.Random(roll);
            File.WriteAllText(FileAt("salt-seed.txt"),roll.ToString());
            File.WriteAllText(FileAt("inventory.tsv"),"name\tweight\titems\n");
        }
        if(Option("RADIANCE")=="1")
        {
            CheckRadiance();
            File.WriteAllText(FileAt("marks.tsv"),"GPU mask fixture, no images.\n");
            BeatingRun.Finish(output);
            yield break;
        }
        if(Option("INVENTORY")=="1")
        {
            var manager=(OverworldZoneManager)input.ZoneManager;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                if(manager.WorldMap.GetBiome(x,y)!=BiomeType.Beating)continue;
                var siteZone=manager.GetZone(WorldMap.ToZoneID(x,y));
                InventoryOf(siteZone);
                if(Option("BEARINGS")=="1" && FlatPixelBeatingMaterialsCatalog.IsSupportedZone(siteZone))
                    new BeatingScout(siteZone,input.PlayerEntity,ViewSeed,output).Inspect();
                yield return null;
            }
            File.WriteAllText(FileAt("marks.tsv"),"Inventory only, no images.\n");
            BeatingRun.Finish(output);
            yield break;
        }
        if(design && Option("TREK")=="1") throw new ArgumentException("Use ordinary sight for the seam trace");
        if(design) File.WriteAllText(FileAt("design.txt"),BeatingRun.DesignMark);
        if(atlas && (film || takes.Any(t=>t.Keys.Length!=0))) throw new ArgumentException("Survey is for stills only");
        using var marks=new StreamWriter(FileAt("marks.tsv")){AutoFlush=true};
        marks.WriteLine("name\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\tvisible");
        foreach(bool all in atlas ? new[]{false,true} : new[]{false})
        {
            Survey=design || all;
            if(all) input.CameraFollow.StepGameplayZoom(false);
            foreach(var t in takes)
            {
                Stage(t);
                for(int k=0;k<rate;k++) yield return null;
                yield return end;
                var z=input.CurrentZone;
                var c=z.GetEntityCell(input.PlayerEntity);
                int seen=0;
                foreach(var ground in z.Cells) if(ground.IsVisible) ++seen;
                if(Survey) VerifyArtView(z,t.Name);
                if(c==null || c.X!=t.X || c.Y!=t.Y || !c.IsVisible || c.Level!=WalkLevel.Ground ||
                    WorldClock.CurrentTick!=t.Tick || z.ZoneID!="Overworld."+t.Address)
                    throw new InvalidOperationException("Camera mismatch "+t.Name);
                string title=t.Name+(all?"-survey":"");
                if(MatchStills) File.AppendAllText(FileAt("clock.tsv"),
                    FormattableString.Invariant($"{title}\t{Time.frameCount}\t{Time.timeAsDouble:R}\t{rate}\n"));
                marks.WriteLine($"{title}\t{BeatingRun.CameraMark(input)}\t{seen}");
                Photograph(title);
                if(Option("LAYERS") is string area && area.Length>0)
                {
                    if(atlas || film || takes.Count!=1 || t.Keys.Length!=0)
                        throw new ArgumentException("Layers require one still");
                    yield return InspectLayers(title,area);
                }
                if(Option("TREK")=="1")
                {
                    if(film || all || takes.Count!=1) throw new InvalidOperationException("Use a single movement table for a trek");
                    yield return Trek(t);
                }
                else if(t.Keys.Length>0 || film) yield return Follow(t,film,rate);
            }
        }
        Survey=design;
        Time.captureDeltaTime=0;
        BeatingRun.Finish(output);
    }

    internal static void VerifyArtView(Zone zone,string name)
    {
        foreach(var cell in zone.Cells)
            if(!cell.IsVisible || !cell.Explored)
                throw new InvalidOperationException($"Lost ground at {name} ({cell.X},{cell.Y})");
        if(zone.UpperLayout==null)return;
        foreach(var cell in zone.UpperCells)
            if(!cell.IsVisible || !cell.Explored)
                throw new InvalidOperationException($"Lost upper at {name} ({cell.X},{cell.Y})");
    }

    static Key Command(char action) => action switch
    {
        '_' or '-' or 'p' or 's' or 'v' or 'w' or '!' or '%' or '#' => Key.None,
        '.' => Key.Numpad5, 'C'=>Key.C, 'K'=>Key.L, 'E'=>Key.Enter, 'X'=>Key.Escape,
        'G'=>Key.G, 'I'=>Key.I,
        '[' => Key.F5, ']' => Key.F6,
        _ => Translate(action)
    };

    void Operate(char action)
    {
        var actor=input.PlayerEntity;
        var zone=input.CurrentZone;
        if(action=='w')
        {
            var c=zone.GetEntityCell(actor);
            var vessel=actor.GetPart<InventoryPart>().Objects.Single(e=>e.BlueprintName=="Waterskin" &&
                e.GetPart<WaterskinPart>().Charges==1);
            var skin=vessel.GetPart<WaterskinPart>();
            var well=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Cistern").GetPart<WellPart>();
            bool thirsty=actor.HasEffect<ParchedEffect>();
            int water=well.Stock;
            if(!InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(vessel,"DrinkWaterskin"),actor,zone).Success)
                throw new InvalidOperationException("Failed to drink the waystation ration");
            Debug.Log($"[Gift] {c.X}.{c.Y} shade={ShadePart.Covers(zone,c)} charges=1->{skin.Charges} parched={thirsty}->{actor.HasEffect<ParchedEffect>()} well={water}->{well.Stock}");
            return;
        }
        if(action=='v')
        {
            var vessel=actor.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="LiquidFlask");
            var c=zone.GetEntityCell(actor);
            var source=zone.GetCell(c.X,c.Y-1).Objects.Single(e=>e.BlueprintName=="WaterPuddle");
            int before=source.GetPart<LiquidPoolPart>().Volume;
            string fill=InventorySystem.GetActions(actor,vessel).Single(a=>a.Name=="FillLiquid" &&
                a.Command.Split('|')[1]==Uri.EscapeDataString(source.ID)).Command;
            if(!InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(vessel,fill),actor,zone).Success)
                throw new InvalidOperationException("Flask action failed");
            Debug.Log($"[Fill] {c.X}.{c.Y-1} {before} left={source.GetPart<LiquidPoolPart>().Volume} flask={vessel.GetPart<LiquidVesselPart>().Volume}");
            return;
        }
        if(action=='p' || action=='s')
        {
            var cell=zone.GetCell(40,14);
            var target=WorldInteractionSystem.ResolveTarget(cell,actor);
            string verb=action=='p'?"Peel loose brine crust":"Scrape dry brine crust";
            var row=WorldInteractionSystem.GatherCellActions(target,cell,actor)
                .Single(a=>!a.IsDisabled && a.Display.StartsWith(verb,StringComparison.OrdinalIgnoreCase));
            if(!InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via??target,row.Command),actor,zone).Success)
                throw new InvalidOperationException("Rim action failed");
            var stock=target.GetPart<BrineRimStockPart>();
            Debug.Log($"[Rim] {verb} peeled={stock.Peeled} spent={stock.Spent} brine={zone.GetCell(40,15).Objects.Single(e=>e.BlueprintName=="BrinePool").GetPart<LiquidPoolPart>().Volume}");
        }
        else if(action=='!' || action=='%' || action=='#')
        {
            // Explicit fixture controls, not player attacks.
            var entity=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName==(action=='#'?"SandstoneWall":"CampAwning"))
                .OrderBy(e=>Math.Abs(zone.GetEntityCell(e).X-zone.GetEntityCell(actor).X)+Math.Abs(zone.GetEntityCell(e).Y-zone.GetEntityCell(actor).Y)).First();
            if(action=='%') DestructionSystem.Damage(entity,4,actor,zone);
            else DestructionSystem.Destroy(entity,actor,zone,"comparison");
        }
        else return;
        ZoneRenderHooks.MarkFullDirty("Controlled state comparison");
    }

    IEnumerator Follow(BeatingRun.Take t, bool movie,int rate)
    {
        using var trace=new StreamWriter(FileAt(t.Name+".tsv")){AutoFlush=true};
        trace.WriteLine("frame\tcommand\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\tshade\toverhead");
        using var brush=t.Keys.Contains('F') ? new FireWalk(FileAt(t.Name+"-fire.tsv")) : null;
        var end=new WaitForEndOfFrame();
        int At(int key) => ((t.Hold+key*t.Spacing)*rate+Fps/2)/Fps;
        int length=((2*t.Hold+t.Keys.Length*t.Spacing)*rate+Fps/2)/Fps;
        int next=0;
        using var encoder=movie ? new Recording(FileAt(t.Name),rate) : null;
        using var contacts=Option("CONTACTS")=="1"?new BeatingContact(FileAt(t.Name+"-contact.tsv")):null;
        for(int i=0;i<length;i++)
        {
            bool due=next<t.Keys.Length && i==At(next);
            char key=due ? t.Keys[next++] : '-';
            if(contacts!=null) contacts.Frame=i;
            if(due) Operate(key);
            Press(key=='F' ? FireWalk.Cast(input.PlayerEntity) : Command(key));
            yield return null;
            yield return end;
            var zone=input.CurrentZone;
            if(Survey) VerifyArtView(zone,t.Name);
            var c=zone.GetEntityCell(input.PlayerEntity);
            if(c==null)
            {
                Photograph(t.Name+"-halt");
                Debug.LogError("Player left the board at "+i);
                Application.Quit(4);
                yield break;
            }
            trace.WriteLine($"{i}\t{key}\t{BeatingRun.CameraMark(input)}\t{ShadePart.Covers(zone,c)}\t{ShadePart.CoversFromAbove(zone,c)}");
            if(key=='G')
                Debug.Log("[Pickup] "+string.Join(" ",input.PlayerEntity.GetPart<InventoryPart>().Objects
                    .Select(e=>e.BlueprintName+(e.GetPart<WaterskinPart>() is WaterskinPart s ? "("+s.Charges+")" : ""))));
            brush?.Sample(i,input);
            contacts?.Trace(zone);
            bool keep=i==length-1 || i==length/2 || due && Option("STEPS")=="1";
            string still=keep ? t.Name+"-"+i.ToString("D4") : null;
            if(movie) encoder.Frame(still);
            if(keep && (!movie || Option("CHECK_CAPTURE")=="1")) Photograph(still+(movie?"-gpu":""));
        }
        Press(Key.None);
    }

    // Write a single lossless RGB stream instead of thousands of loose PNGs.
    // Unity owns the offline audio clock and HUD. Timing runs never create this.
    sealed class Recording : IDisposable
    {
        readonly Process pipe;
        readonly Stream sound;
        readonly int channels;
        readonly bool listening;
        readonly string path;
        readonly Texture2D pixels;
        readonly Rect viewport;
        readonly byte[] rgba;
        readonly List<(string name,byte[] data)> stills=new();
        readonly System.Diagnostics.Stopwatch watch=new();
        int frames;
        internal Recording(string path,int fps)
        {
            this.path=path;
            int width=Screen.width, height=Screen.height;
            viewport=new Rect(0,0,width,height);
            pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
            rgba=new byte[width*height*4];
            channels=(int)AudioSettings.speakerMode;
            if(channels<1 || channels>2) channels=2;
            var info=new System.Diagnostics.ProcessStartInfo{
                FileName=Option("FFMPEG")??"/opt/homebrew/bin/ffmpeg",
                Arguments=$"-hide_banner -loglevel error -n -f rawvideo -pix_fmt rgba -video_size {width}x{height} -framerate {fps} -i - -vf vflip,format=rgb24 -an -c:v libx264rgb -threads 4 -preset ultrafast -crf 0 \"{path}.mkv\"",
                UseShellExecute=false, RedirectStandardInput=true, CreateNoWindow=true
            };
            pipe=Process.Start(info);
            listening=AudioRenderer.Start();
            File.WriteAllText(path+".audio",$"{AudioSettings.outputSampleRate} {channels} {listening}");
            if(listening) sound=File.Create(path+".f32");
        }

        internal void Frame(string still)
        {
            if(frames++==0)watch.Start();
            if(listening)
            {
                using var buf=new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame()*channels,Allocator.Temp);
                if(!AudioRenderer.Render(buf)) throw new InvalidOperationException("Audio render failed at "+path);
                byte[] samples=buf.Reinterpret<byte>(sizeof(float)).ToArray();
                sound.Write(samples,0,samples.Length);
            }
            if(Screen.width!=pixels.width || Screen.height!=pixels.height)
                throw new InvalidOperationException("Capture size changed at "+path);
            // At end-of-frame the backbuffer contains the actual HUD and
            // final color. Read into a stable CPU buffer. Never upload it
            // back to the GPU or PNG-compress every frame on the main thread.
            pixels.ReadPixels(viewport,0,0,false);
            pixels.GetRawTextureData<byte>().CopyTo(rgba);
            pipe.StandardInput.BaseStream.Write(rgba,0,rgba.Length);
            if(still==null) return;
            // Keep memory bounded when a diagnostic walk requests many stills.
            if(stills.Count<2) stills.Add((still,(byte[])rgba.Clone()));
            else File.WriteAllBytes(FileAt(still+".png"),pixels.EncodeToPNG());
        }

        public void Dispose()
        {
            watch.Stop();
            Debug.Log(FormattableString.Invariant($"[Recording] frames={frames} wall={watch.Elapsed.TotalSeconds:F3}s (offline, excluded from timing)"));
            if(listening) AudioRenderer.Stop();
            sound?.Dispose();
            pipe.StandardInput.Close();
            pipe.WaitForExit();
            int result=pipe.ExitCode;
            pipe.Dispose();
            try
            {
                if(result!=0) throw new InvalidOperationException("Video encoding failed for "+path);
                foreach(var mark in stills)
                {
                    pixels.LoadRawTextureData(mark.data);
                    File.WriteAllBytes(FileAt(mark.name+".png"),pixels.EncodeToPNG());
                }
            }
            finally { Destroy(pixels); }
        }
    }
}
