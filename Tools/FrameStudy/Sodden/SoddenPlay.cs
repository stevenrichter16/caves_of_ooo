using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

// Only present in the disposable recording player. Unless a fixture is
// explicitly requested this log observes live actions and changes nothing.
public sealed partial class GroveDepthFilm
{
    static bool actions;
    static bool copied, placed;
    Zone previousActionZone;

    internal static void PairWildlife(Entity actor,Cell pos,int key)
    {
        int roll=unchecked(key*2017+pos.X+80*pos.Y);
        actor.GetPart<BrainPart>().Rng=new System.Random(roll);
        if (actor.GetPart<CorpsePart>() is { } remains)
            remains.TestRng=new System.Random(unchecked(roll*31+17));
    }

    void PrepareSoddenWalk(Zone zone, BeatingRun.Take t)
    {
        actions=Option("ACTIONS")=="1";
        if (!actions) return;
        if (!copied && Option("OLD_RUN") is string directory && directory.Length!=0)
        {
            // Only take a copy of the probe's own prior, completed recording.
            // Never point SaveGameService at the original file or a user save.
            var old=Path.GetFullPath(directory);
            var target=SaveGameService.SaveRootOverride;
            if(string.IsNullOrEmpty(target) || !Path.GetFileName(target).StartsWith("save-") ||
                !File.Exists(Path.Combine(old,"done")) ||
                !File.Exists(Path.Combine(old,"stave.tsv")) ||
                File.ReadAllText(Path.Combine(old,"seed.txt")).Trim()!=ViewSeed.ToString())
                throw new InvalidOperationException("A completed FrameStudy plank take is required");
            string slot=Directory.GetDirectories(Directory.GetDirectories(old,"save-*").Single()).Single();
            string id=Path.GetFileName(slot);
            if (!Guid.TryParseExact(id,"N",out _) || !SaveGameService.FlushPendingSaves())
                throw new InvalidOperationException("Invalid old checkpoint");
            var active=Path.Combine(target,id);
            if (Directory.Exists(active)) throw new IOException("Refusing to overwrite an existing slot");
            Directory.CreateDirectory(active);
            foreach(string file in new[]{"Quick.json","Quick.sav.gz"})
                File.Copy(Path.Combine(slot,file),Path.Combine(active,file));
            SaveGameService.SetActiveGameID(id);
            copied=true;
            Debug.Log("[SoddenPlay] Bound private copy of a completed recording. F6 performs the actual load.");
        }
        if (!placed && Option("SPARRING")=="1" && t.Name=="duel")
        {
            if(zone.ZoneID!="Overworld.18.2.0" || !zone.HasCauseway) throw new InvalidOperationException();
            var frog=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Bandfrog");
            var start=zone.GetEntityCell(frog);
            zone.RemoveEntity(frog);
            if (!zone.AddEntity(frog,54,8,WalkLevel.Upper)) throw new InvalidOperationException("Occupied deck");
            Debug.Log($"[SoddenPlay] Isolated combat fixture. Moved existing Bandfrog {start.X},{start.Y} to 54,8 upper before entry.");
            placed=true;
        }
    }

    static string DescribeStock(IEnumerable<Entity> items) => string.Join(",",items.Where(o=>o!=null).Select(o=>
        o.BlueprintName+(o.GetPart<StackerPart>() is {StackCount:>1} n ? "*"+n.StackCount : "")));

    void ObserveWalk(BeatingRun.Take t, int frame, char key, Zone zone, Cell c)
    {
        var actor=input.PlayerEntity;
        // F6 recreates the brains with new clock-seeded streams. Pair
        // those new instances in a synchronized action take, leaving the
        // real saved state, journey RNG and existing combat rolls alone.
        if(key==']' && zone!=previousActionZone && Option("SYNC")=="1")
        {
            var address=WorldMap.FromZoneID(zone.ZoneID);
            int seed=unchecked(BeatingRun.Seed*397+address.x*211+address.y*53);
            foreach(var body in zone.GetReadOnlyEntitiesWithPart<BrainPart>())
                if(zone.GetEntityCell(body) is {} pos && body.GetPart<JourneyPart>()?.Enrolled!=true)
                    PairWildlife(body,pos,seed);
            Debug.Log($"[SoddenPlay] Paired the restored brains in {zone.ZoneID} at frame {frame}.");
        }
        previousActionZone=zone;
        string At(int x,int y,WalkLevel level=WalkLevel.Ground)
        {
            var owners=zone.GetCell(x,y,level)?.Objects;
            if(owners==null) return "-";
            return string.Join(",",owners.Where(o=>o!=actor).Select(o=>
                o.BlueprintName+
                (o.GetPart<DestructiblePart>() is {} d?"("+d.HP+")":"")+
                (o.GetPart<ContainerPart>() is {} box?"["+DescribeStock(box.Contents)+"]":"")+
                (o.GetPart<RepairablePart>() is {} p?"-fixed="+p.Repaired:"")+
                (o.GetPart<LocalPassagePermitPart>() is {} permit?"-paid="+permit.Allows(actor,zone):"")));
        }
        string note=zone.ZoneID switch
        {
            "Overworld.15.2.0"=>$"timber={At(39,6,WalkLevel.Upper)} axe={At(43,6,WalkLevel.Upper)}",
            "Overworld.18.2.0"=>$"deck={At(55,10,WalkLevel.Upper)} board={At(67,8)} control={At(66,8)}",
            "Overworld.15.7.0"=>$"bench={At(34,6)} crop={At(47,9)}",
            "Overworld.16.7.0"=>$"toll={At(40,8)}",
            "Overworld.17.7.0"=>$"locker={At(61,6)} salvage={At(27,16)}",
            "Overworld.17.2.0"=>$"mat={At(45,6,WalkLevel.Upper)}",
            "Overworld.16.2.0" when t.Name=="cutting"=>$"load={At(46,14)} bank={At(45,15)} plank={At(47,15)}",
            _=>""
        };
        if (t.Name is "rootway" or "sinking")
        {
            // The label stays off screen. Observe the four live owners
            // through the weather change and the player's last dry step.
            var roots=Enumerable.Range(3,4).Select(y=>
            {
                var pool=zone.GetCell(53,y).Objects.Single(o=>o.BlueprintName=="MirePool");
                var mat=pool.GetPart<FirmMirePart>();
                var cover=mat==null ? "absent" : !mat.Raised ? "open" : mat.Soft ? "soft" : "firm";
                var supported=mat?.Walker==actor.ID ? "+" : "";
                return cover+supported+"/"+pool.GetPart<LiquidPoolPart>().Volume;
            });
            var wet=actor.GetEffect<LiquidCoveredEffect>();
            var coat=wet==null ? "dry" : wet.LiquidId+"/"+wet.Amount;
            note="roots="+string.Join(",",roots)+" coat="+coat;
        }
        if(t.Name=="duel")
        {
            var frog=zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="Bandfrog");
            var fc=frog==null ? null : zone.GetEntityCell(frog);
            note+=fc==null ? " frog=absent" : $" frog={fc.X},{fc.Y},{fc.Level},{frog.GetStat("Hitpoints")?.BaseValue}";
        }
        Debug.Log($"[Action] {t.Name} {frame} {key} {WorldClock.CurrentTick} {c.X},{c.Y},{c.Level} {note} hp={actor.GetStat("Hitpoints")?.BaseValue} drams={TradeSystem.GetDrams(actor)} bag={DescribeStock(actor.GetPart<InventoryPart>().Objects)}");
    }
}
