using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexMixedOilAudit
{
    const string Work = "/Users/steven/coo-verification/runs/MixedLampOil20261130";
    const string Game = "9ba2c3d179134acc9f898addede41f94";
    const string Recipient = "c6079358f8fc4e4d83fd8416612932e3";
    const string Flask = "controlled-mixed-oil-flask";
    const string Oil = "16367";
    const string Slip = "Overworld.16.11.0";
    const string Lights = "Slip.EastLampsLit";
    static readonly (int dx,int dy,string key)[] Directions = {
        (0,-1,"Up"),(1,-1,"Keypad9"),(1,0,"Right"),(1,1,"Keypad3"),
        (0,1,"Down"),(-1,1,"Keypad1"),(-1,0,"Left"),(-1,-1,"Keypad7")
    };

    static void Check(bool ok,string why)
    {
        if (!ok) throw new InvalidOperationException(why);
    }

    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets",
            "Require the isolated Unity batch project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    static string SavePath(string label) => Path.Combine(Work,label,label is "fixture" or "arrival" or "prepared" ? Game : Recipient,"Quick.sav.gz");

    static bool Safe(Zone zone, Entity player, (int x,int y) point)
    {
        var cell = zone.GetCell(point.x,point.y);
        if (cell == null || cell.BlocksMovement(player)) return false;
        foreach (var owner in cell.Occupants)
            if (owner != player && (owner.HasTag("Creature") || owner.HasPart<LiquidPoolPart>())) return false;
        return true;
    }

    static string Walk(Zone zone,Entity player,(int,int) start,(int,int) finish)
    {
        var previous = new Dictionary<(int,int),((int,int) point,string key)> { [start]=(start,null) };
        var queue = new Queue<(int,int)>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            if (point == finish)
            {
                var steps = new List<string>();
                for (var at=point;at!=start;at=previous[at].point) steps.Add(previous[at].key);
                steps.Reverse();
                return string.Join(" ",steps);
            }
            foreach (var (dx,dy,key) in Directions)
            {
                var next=(point.Item1+dx,point.Item2+dy);
                if (previous.ContainsKey(next) || !Safe(zone,player,next)) continue;
                previous.Add(next,(point,key)); queue.Enqueue(next);
            }
        }
        return null;
    }

    static string Aim((int,int) nearby,(int,int) at) => Directions.Single(d => nearby.Item1+d.dx==at.Item1 && nearby.Item2+d.dy==at.Item2).key;

    public static void Prepare()
    {
        var factory=Factory();
        var source=SaveGameService.LoadState(SavePath("arrival"),factory);
        var sourcePack=source.Player.GetPart<InventoryPart>();
        var bottle=sourcePack.Objects.Single(item=>item.ID==Oil && item.BlueprintName=="LampOil");
        Check(bottle.GetPart<StackerPart>().StackCount==1 && sourcePack.RemoveObject(bottle),"Wrong earned inventory");
        var game=SaveGameService.LoadState(SavePath("recipient-fixture"),factory);
        var zone=game.ZoneManager.ActiveZone;
        Check(zone.ZoneID==Slip,"The comparison save must be the known unsupplied village");
        var player=game.Player;
        var pack=player.GetPart<InventoryPart>();
        Check(game.ZoneManager.CachedZones.Values.SelectMany(z=>z.GetReadOnlyEntities()).All(item=>item.ID!=Oil)
            && pack.Objects.All(item=>item.ID!=Oil),"The source identity must be unused by the recipient");
        var replaced=pack.Objects.Where(item=>item.BlueprintName=="LampOil").ToArray();
        Check(replaced.Sum(item=>item.GetPart<StackerPart>().StackCount)==3,"Expected three separate purchased units before the control");
        foreach (var item in replaced) Check(pack.RemoveObject(item),"Could not substitute controlled supplies");
        Check(pack.AddObject(bottle) && pack.Objects.Contains(bottle),"Exact earned bottle was not transferred");
        var flask=factory.CreateEntity("LiquidFlask");
        flask.ID=Flask;
        flask.GetPart<LiquidVesselPart>().LiquidId="oil";
        flask.GetPart<LiquidVesselPart>().Volume=2;
        Check(pack.AddObject(flask) && pack.Objects.Contains(flask),"The private trial has no room for the comparison flask");
        string output=Path.GetDirectoryName(SavePath("recipient"));
        Check(!Directory.Exists(output),"Preserve the original private branch");
        Directory.CreateDirectory(output);
        foreach (var name in new[]{"Quick.json","Quick.json.bak","Quick.sav.gz.bak"})
            File.Copy(Path.Combine(Path.GetDirectoryName(SavePath("recipient-fixture")),name),Path.Combine(output,name));
        using (var file=File.Create(SavePath("recipient")))
        using (var gzip=new GZipStream(file,System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(gzip));

    }

    public static void Plan()
    {
        var game=SaveGameService.LoadState(SavePath("controlled-open"),Factory());
        var zone=game.ZoneManager.ActiveZone;
        var player=game.Player;
        var start=zone.GetEntityPosition(player);
        var warden=zone.GetReadOnlyEntities().Single(item=>item.BlueprintName=="Warden");
        var wardenAt=zone.GetEntityPosition(warden);
        var lamps=zone.GetReadOnlyEntities().Where(item=>item.BlueprintName=="SlipEastLamp")
            .OrderBy(item=>zone.GetEntityPosition(item).x).ToArray();
        Check(lamps.Length==2 && !game.ZoneManager.SettlementManager.HasExistingCondition(Slip,Lights),"Expected two unlit original road lamps");
        var lampAt=zone.GetEntityPosition(lamps[0]);
        var lampNear=Directions.Select(d=>(lampAt.x+d.dx,lampAt.y+d.dy)).Where(point=>Safe(zone,player,point))
            .Select(point=>(point,route:Walk(zone,player,start,point))).Where(q=>q.route!=null)
            .OrderBy(q=>q.route.Split(' ').Length).First();
        var wardenNear=Directions.Select(d=>(wardenAt.x+d.dx,wardenAt.y+d.dy)).Where(point=>Safe(zone,player,point))
            .Select(point=>(point,route:Walk(zone,player,lampNear.point,point))).Where(q=>q.route!=null)
            .OrderBy(q=>q.route.Split(' ').Length).First();
        var back=Walk(zone,player,wardenNear.point,lampNear.point);
        Check(back!=null,"Need an ordinary route to the road lights");
        File.WriteAllText(Path.Combine(Work,"controlled-setup.json"),JsonConvert.SerializeObject(new {
            game=Recipient,tick=game.TurnManager.TickCount,earnedBottle=Oil,providedFlask=Flask,measuredUnits=2,
            x=start.x,y=start.y,warden=warden.ID,wardenX=wardenAt.x,wardenY=wardenAt.y,
            lamp=lamps[0].ID,lampX=lampAt.x,lampY=lampAt.y,lampRoute=lampNear.route,
            lampAim=Aim(lampNear.point,lampAt),wardenRoute=wardenNear.route,wardenAim=Aim(wardenNear.point,wardenAt),back
        },Formatting.Indented));
    }

    public static void PlanReturn()
    {
        var game=SaveGameService.LoadState(SavePath("return-pose"),Factory());
        var zone=game.ZoneManager.ActiveZone;
        var route=Walk(zone,game.Player,zone.GetEntityPosition(game.Player),(43,11));
        Check(route!=null,"Could not return to the same viewing spot");
        File.WriteAllText(Path.Combine(Work,"return-route.txt"),route);
    }

    public static void Verify()
    {
        var factory=Factory();
        int originalPurse=-1,originalXp=-1,returnedXp=-1;
        string[] originalLamps=null;
        var results=new List<object>();
        foreach (string label in new[]{"fixture","arrival","prepared","recipient-fixture","recipient","controlled-open","dark","paid","lit","return-pose","reported","continued"})
        {
            if (!File.Exists(SavePath(label))) continue;
            var game=SaveGameService.LoadState(SavePath(label),factory);
            var zone=game.ZoneManager.ActiveZone;
            var pack=game.Player.GetPart<InventoryPart>();
            var bottle=pack.Objects.SingleOrDefault(item=>item.ID==Oil);
            var flask=pack.Objects.SingleOrDefault(item=>item.ID==Flask);
            var liquid=flask?.GetPart<LiquidVesselPart>();
            bool lit=game.ZoneManager.SettlementManager.HasExistingCondition(Slip,Lights);
            Check(!game.ZoneManager.SettlementManager.HasExistingCondition(Slip,"Slip.NamesSaid"),"Oil should leave the names approach separate");
            int drams=TradeSystem.GetDrams(game.Player),xp=game.Player.GetStatValue("Experience");
            if (label=="recipient-fixture") { originalPurse=drams; originalXp=xp; }
            if (label!="fixture") Check(zone.ZoneID==Slip,"Wrong active handover zone");
            if (label is "fixture" or "arrival" or "prepared" or "recipient" or "controlled-open" or "dark")
                Check(bottle?.BlueprintName=="LampOil" && !lit,"Earned oil or initial condition changed");
            if (label is "recipient" or "controlled-open" or "dark")
                Check(drams==originalPurse && xp==originalXp,"Recipient opening purse or experience changed");
            if (label is "prepared" or "recipient" or "controlled-open" or "dark")
                Check(liquid?.LiquidId=="oil" && liquid.Volume==2,"The prepared flask must hold two measures");
            if (label is "paid" or "lit" or "return-pose" or "reported" or "continued")
                Check(bottle==null && liquid?.Volume==0 && liquid.LiquidId=="" && liquid.ParentEntity==flask
                    && flask.GetPart<PhysicsPart>().InInventory==game.Player,"Mixed payment must spend both portions and preserve its flask");
            if (label is "lit" or "return-pose" or "reported" or "continued") Check(lit,"The original road lamps must be supplied");
            if (label is "paid" or "lit") Check(drams==originalPurse && xp==originalXp,"The report must own the rewards");
            if (label is "return-pose" or "reported" or "continued")
                Check(drams==originalPurse+10 && xp>=originalXp+60,"Wrong new purse or lost quest XP");
            if (label=="reported") returnedXp=xp;
            if (label=="continued") Check(xp==returnedXp,"Reload changed accumulated XP");
            var (x,y)=zone.GetEntityPosition(game.Player);
            var lamps=zone.GetReadOnlyEntities().Where(item=>item.BlueprintName=="SlipEastLamp").Select(item=>item.ID).OrderBy(id=>id).ToArray();
            if (label=="controlled-open")
            {
                Check(lamps.Length==2,"Expected both original lamps");
                originalLamps=lamps;
            }
            if (originalLamps!=null) Check(lamps.SequenceEqual(originalLamps),"Lamp fixtures changed identity");
            if (label is "dark" or "reported" or "continued") Check((x,y)==(43,11),"Wrong comparison pose");
            results.Add(new { label,tick=game.TurnManager.TickCount,zone=zone.ZoneID,x,y,drams,xp,
                bottle=bottle?.ID,flask=flask?.ID,remaining=liquid?.Volume,lit,lamps });
        }
        File.WriteAllText(Path.Combine(Work,"save-graph.json"),JsonConvert.SerializeObject(results,Formatting.Indented));
    }
}
