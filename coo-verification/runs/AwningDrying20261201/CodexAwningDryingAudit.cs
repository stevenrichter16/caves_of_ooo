using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexAwningDryingAudit
{
    const string Run = "/Users/steven/coo-verification/runs/AwningDrying20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = "/Users/steven/coo-verification/runs/SillHearthField20261127/archives/TorchWetAcquired/" + Game;
    static readonly (int dx, int dy, string key)[] Directions = { (0,-1,"Up"),(1,0,"Right"),(0,1,"Down"),(-1,0,"Left") };

    static EntityFactory Factory()
    {
        Require(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets", "isolated verification only");
        var factory=new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }
    static void Require(bool value,string note) { if(!value) throw new InvalidOperationException(note); }
    static int[] At(Zone zone, Entity owner) => owner!=null && zone?.GetEntityCell(owner) is Cell cell ? new[]{cell.X,cell.Y} : null;
    static void Save(GameSessionState state)
    {
        var slot=Path.Combine(Run,"fixture",Game);
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(Original,"Quick.json"),Path.Combine(slot,"Quick.json"));
        using (var f=File.Create(Path.Combine(slot,"Quick.sav.gz")))
        using (var gz=new GZipStream(f,CompressionMode.Compress)) state.Save(new SaveWriter(gz));
        foreach(var name in new[]{"Quick.json","Quick.sav.gz"}) File.Copy(Path.Combine(slot,name),Path.Combine(slot,name+".bak"));
    }
    public static void Prepare()
    {
        var factory=Factory();
        var state=SaveGameService.LoadState(Path.Combine(Original,"Quick.sav.gz"),factory);
        var player=state.Player;
        var pack=player.GetPart<InventoryPart>();
        var torch=pack.Objects.Single(e=>e.BlueprintName=="Torch" && e.GetEffect<WetEffect>()?.Moisture>.35f);
        var kit=factory.CreateEntity("CampAwning");
        Require(kit?.GetPart<PackableFixturePart>()?.Kind==CampKinds.Awning && kit.GetPart<ShadePart>()?.Radius==1,"Wrong ordinary awning");
        Require(pack.AddObject(kit), "Pack cannot carry the 16 lb awning");
        Save(state);
        var now=state.TurnManager.TickCount;
        var manager=state.ZoneManager;
        var map=manager.WorldMap;
        var current=manager.ActiveZone;
        var from=WorldMap.FromZoneID(current.ZoneID);
        var candidates=new List<object>();
        for(int radius=1;radius<=5 && candidates.Count<6;radius++)
        for(int dx=-radius;dx<=radius;dx++)
        for(int dy=-radius;dy<=radius;dy++)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=radius) continue;
            int x=from.x+dx, y=from.y+dy;
            if(!WorldMapAuthoring.InBounds(x,y)) continue;
            string id=$"Overworld.{x}.{y}.0";
            if(HeldPlaceZones.RefusalCode(HeldPlaceZones.Classify(manager,id))!=null) continue;
            var biome=map.GetBiome(x,y);
            var weather=RegionalWeather.At(state.WorldSeed,biome,now+(radius+3)*10,RegionalWeather.PolicyVersion);
            if(!weather.Valid || !weather.Raining || weather.UntilTick-now<200) continue;
            string moves=string.Join(" ",Enumerable.Repeat(dx<0?"Left":"Right",Math.Abs(dx)).Concat(Enumerable.Repeat(dy<0?"Up":"Down",Math.Abs(dy))));
            candidates.Add(new {id,biome=biome.ToString(),matchesUntil=weather.UntilTick, atlasMoves=moves });
        }
        File.WriteAllText(Path.Combine(Run,"setup.json"),JsonConvert.SerializeObject(new {original=Original,state.WorldSeed, now, zone=current.ZoneID, at=At(current,player),
          hp=player.GetStatValue("Hitpoints"), kit=kit.ID, torch=torch.ID, moisture=torch.GetEffect<WetEffect>().Moisture,
          fuel=torch.GetPart<FuelPart>().FuelMass, pack=pack.Objects.Select(e=> new {e.ID,e.BlueprintName}), candidates },Formatting.Indented));
    }
    public static void Probe()
    {
        var factory=Factory();var rows=new List<object>();
        foreach(var path in Directory.GetDirectories(Run))
        {
            var file=Path.Combine(path,Game,"Quick.sav.gz");if(!File.Exists(file))continue;
            var state=SaveGameService.LoadState(file,factory);
            var zone=state.ZoneManager.ActiveZone;var player=state.Player;var pack=player.GetPart<InventoryPart>();
            var source=zone.GetEntityCell(player);
            const string expectedKit = "28406", expectedTorch = "5af19e50c1904d1bae18f0978a67e61a";
            var campZone=state.ZoneManager.CachedZones.Values.FirstOrDefault(z=>z.GetReadOnlyEntities().Any(e=>e.ID==expectedKit));
            var kit=pack.Objects.FirstOrDefault(e=>e.ID==expectedKit) ?? campZone?.GetReadOnlyEntities().Single(e=>e.ID==expectedKit);
            var torch=pack.Objects.Concat(pack.EquippedItems.Values).Concat(zone.GetReadOnlyEntities()).FirstOrDefault(e=>e.ID==expectedTorch);
            var fire=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="25611");
            var clock=state.TurnManager.TickCount;
            var weather=RegionalWeather.Current(zone,clock,RegionalWeather.PolicyVersion);
            var spec=PackableFixtureRegistry.Get(CampKinds.Awning).Spec;
            var allowed=source!=null && kit!=null ? Directions.Where(d=>PlacementCheck.Evaluate(state.ZoneManager,zone, source.X+d.dx, source.Y+d.dy,spec,kit).Ok).Select(d=>d.key).ToArray() : Array.Empty<string>();
            var sites=new List<object>();
            if(source!=null && kit!=null)
                foreach(var d in Directions)
                foreach(var e in Directions)
                {
                    int px=source.X+d.dx, py=source.Y+d.dy;
                    if(zone.GetCell(px,py) is not Cell step || step.BlocksMovement(player) || step.Occupants.Any(o=>o.HasTag("Creature")))continue;
                    if (PlacementCheck.Evaluate(state.ZoneManager,zone,px+e.dx,py+e.dy,spec,kit).Ok) sites.Add(new {move=d.key,aim=e.key});
                }
            rows.Add(new {label=Path.GetFileName(path), zone=zone.ZoneID, tick=clock, at=At(zone,player), hp=player.GetStatValue("Hitpoints"),
              kit=kit?.ID, kitZone=campZone?.ZoneID, kitAt=At(campZone,kit), placement=kit?.GetPart<PackableFixturePart>()?.PlacementSerial,
              fromPack=pack.Objects.Contains(kit), torch=torch?.ID, torchAt=At(zone,torch), torchInPack=pack.Objects.Contains(torch), moisture=torch?.GetEffect<WetEffect>()?.Moisture ?? 0,
              torchInHand=torch!=null && pack.EquippedItems.Values.Contains(torch), fuel=torch?.GetPart<FuelPart>()?.FuelMass,
              flame=torch?.GetPart<ThermalPart>()?.IsAflame, lit=torch?.GetPart<LightSourcePart>()?.Enabled,
              strikes=pack.Objects.FirstOrDefault(e=>e.BlueprintName=="FlintStriker")?.GetPart<FlintStrikerPart>()?.Strikes,
              fire=fire?.ID, fireAt=At(zone,fire), fireFuel=fire?.GetPart<FuelPart>()?.FuelMass, fireLit=fire?.GetPart<ThermalPart>()?.IsAflame,
              weather.Valid,weather.Raining,weather.UntilTick,allowed,sites});
        }
        File.WriteAllText(Path.Combine(Run,"probe.json"),JsonConvert.SerializeObject(rows,Formatting.Indented));
    }
}
