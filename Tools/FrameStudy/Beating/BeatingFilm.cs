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
    }

    IEnumerator BeatingFilm()
    {
        var end=new WaitForEndOfFrame();
        var takes=BeatingRun.Takes().ToList();
        bool atlas=Option("ATLAS")=="1", film=Option("MOVIE")=="1";
        // Full visibility for art development at the ordinary gameplay zoom.
        // This probe is compiled only into the isolated FrameStudy player.
        bool design=Option("DESIGN")=="1";
        File.WriteAllText(FileAt("seed.txt"),ViewSeed.ToString());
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
        if(design) File.WriteAllText(FileAt("design.txt"),"Art review with both levels revealed. No fog of war.\n");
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
                for(int k=0;k<24;k++) yield return null;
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
                else if(t.Keys.Length>0 || film) yield return Follow(t,film);
            }
        }
        Survey=false;
        Time.captureDeltaTime=0;
        BeatingRun.Finish(output);
    }

    static void VerifyArtView(Zone zone,string name)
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

    IEnumerator Follow(BeatingRun.Take t, bool movie)
    {
        using var trace=new StreamWriter(FileAt(t.Name+".tsv")){AutoFlush=true};
        trace.WriteLine("frame\tcommand\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\tshade\toverhead");
        using var brush=t.Keys.Contains('F') ? new FireWalk(FileAt(t.Name+"-fire.tsv")) : null;
        var end=new WaitForEndOfFrame();
        int length=2*t.Hold+t.Keys.Length*t.Spacing;
        using var encoder=movie ? new Recording(FileAt(t.Name),Fps) : null;
        using var contacts=Option("CONTACTS")=="1"?new BeatingContact(FileAt(t.Name+"-contact.tsv")):null;
        for(int i=0;i<length;i++)
        {
            int k=(i-t.Hold)/t.Spacing;
            bool due=i>=t.Hold && k<t.Keys.Length && (i-t.Hold)%t.Spacing==0;
            char key=due ? t.Keys[k] : '-';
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
            if(movie) encoder.Frame();
            if(i==length-1 || i==length/2 || Option("STEPS")=="1" && due)
                Photograph(t.Name+"-"+i.ToString("D4"));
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
        internal Recording(string path,int fps)
        {
            this.path=path;
            channels=(int)AudioSettings.speakerMode;
            if(channels<1 || channels>2) channels=2;
            var info=new System.Diagnostics.ProcessStartInfo{
                FileName=Option("FFMPEG")??"/opt/homebrew/bin/ffmpeg",
                Arguments=$"-hide_banner -loglevel error -n -f image2pipe -framerate {fps} -vcodec png -i - -an -c:v libx264rgb -preset ultrafast -crf 0 \"{path}.mkv\"",
                UseShellExecute=false, RedirectStandardInput=true, CreateNoWindow=true
            };
            pipe=Process.Start(info);
            listening=AudioRenderer.Start();
            File.WriteAllText(path+".audio",$"{AudioSettings.outputSampleRate} {channels} {listening}");
            if(listening) sound=File.Create(path+".f32");
        }

        internal void Frame()
        {
            if(listening)
            {
                using var buf=new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame()*channels,Allocator.Temp);
                if(!AudioRenderer.Render(buf)) throw new InvalidOperationException("Audio render failed at "+path);
                byte[] samples=buf.Reinterpret<byte>(sizeof(float)).ToArray();
                sound.Write(samples,0,samples.Length);
            }
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            var png=shot.EncodeToPNG();
            Destroy(shot);
            pipe.StandardInput.BaseStream.Write(png,0,png.Length);
        }

        public void Dispose()
        {
            if(listening) AudioRenderer.Stop();
            sound?.Dispose();
            pipe.StandardInput.Close();
            pipe.WaitForExit();
            if(pipe.ExitCode!=0) throw new InvalidOperationException("Video encoding failed for "+path);
            pipe.Dispose();
        }
    }
}
