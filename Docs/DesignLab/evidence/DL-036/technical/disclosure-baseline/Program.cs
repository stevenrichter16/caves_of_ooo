using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

class VexProbe
{
    static GameSessionState state;
    static EntityFactory factory;
    static Zone zone;
    static Entity player,sael,theron;
    static int conversationsWithTheronAfterSael;
    static bool thankingCompleted;
    static void Log(string message) => Console.WriteLine("VEX " + message);
    static void Need(bool cond, string message) { if (!cond) throw new Exception(message); }
    static string Hash(string path) {
        using var s=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
    }
    static void Load(string path) {
        state=SaveGameService.LoadState(path,factory);
        zone=state.ZoneManager.ActiveZone;
        player=state.Player;
        SettlementRuntime.ActiveZone=zone;
        CavesOfOoo.Storylets.StoryletPart.LocalPlayer=player;
        Entity Find(string id) => zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>().Single(x=>x.GetPart<HouseDramaPart>().NpcId==id);
        sael=Find("sael"); theron=Find("theron");
        Log($"load={Path.GetFileName(path)} sha256={Hash(path)} world={state.WorldSeed} turn={state.TurnManager.TickCount} zone={zone.ZoneID} game={state.GameID}");
        foreach (var e in new[]{sael,theron}) {
            var c=zone.GetEntityCell(e); var h=e.GetPart<HouseDramaPart>();
            Log($"actor={e.ID} blueprint={e.BlueprintName} identity={h.DramaID}/{h.NpcRole}/{h.NpcId} home={h.HomeZone} xy={c.X},{c.Y} hp={e.GetStatValue("Hitpoints")} conv={e.GetPart<ConversationPart>().ConversationID}");
        }
    }
    static void Speak(Entity who) {
        ConversationManager.EndConversation();
        var cell=zone.GetEntityCell(who);
        var near=Enumerable.Range(-1,3).SelectMany(dx=>Enumerable.Range(-1,3).Select(dy=>(dx,dy))).Where(p=>p.dx!=0||p.dy!=0)
          .Select(p=>zone.GetCell(cell.X+p.dx,cell.Y+p.dy)).First(c=>c!=null&&c.IsPassable());
        Need(zone.MoveEntity(player,near.X,near.Y),"fixture adjacency");
        Need(ConversationManager.StartConversation(who,player),"public StartConversation");
        if(who==theron && thankingCompleted) conversationsWithTheronAfterSael++;
        Log($"conversation={who.GetPart<HouseDramaPart>().NpcId} at={near.X},{near.Y} node={ConversationManager.CurrentNode.ID}");
    }
    static bool Visible(string target) => ConversationManager.VisibleChoices.Any(c=>c.Target==target);
    static void Choose(string target) {
        var choice=ConversationManager.VisibleChoices.ToList().FindIndex(c=>c.Target==target);
        Need(choice>=0, "missing target: "+target);
        var label=ConversationManager.VisibleChoices[choice].Text;
        var from=ConversationManager.CurrentNode.ID;
        ConversationManager.SelectChoice(choice);
        Log($"select={label} from={from} to={ConversationManager.CurrentNode?.ID??"End"}");
    }
    static void Status(string stage) {
        Log($"stage={stage} active={HouseDramaRuntime.IsDramaActive("Vex")} theronWarlords={HouseDramaRuntime.WitnessKnows("Vex","theron","poisons_reach_warlords")} theronMurder={HouseDramaRuntime.WitnessKnows("Vex","theron","kess_uses_poisons_for_murder")} theronValdris={HouseDramaRuntime.WitnessKnows("Vex","theron","competing_merchant_valdris")} notes={string.Join(" / ",HouseWitnessNotes.Read(player))} theronContactsAfterThanks={conversationsWithTheronAfterSael}");
    }
    static void ReportOption(string stage) {
        Speak(theron); Log($"stage={stage} WarlordTruthVisible={Visible("WarlordTruth")} StartChoices={string.Join(" | ",ConversationManager.VisibleChoices.Select(c=>c.Text))}");
    }
    static void Hear() {
        Speak(sael);
        Choose("Deflects");Choose("Edge");Choose("Opening");Choose("Breaks");
        Log("heard="+ConversationManager.CurrentText); Status("before thanks");
        Choose("After"); thankingCompleted=true; Status("after thanks before talking to Theron");
        Choose("End"); Status("after Sael goodbye before talking to Theron");
    }
    static void Main(string[] args) {
        var source=Environment.GetEnvironmentVariable("COO_REPO");
        var content=Path.Combine(source,"Assets/Resources/Content");
        AppDomain.CurrentDomain.AssemblyResolve += (_,e)=>e.Name.StartsWith("CavesOfOoo,",StringComparison.Ordinal)?typeof(Entity).Assembly:null;
        factory=new EntityFactory(); factory.LoadBlueprints(File.ReadAllText(Path.Combine(content,"Blueprints/Objects.json")));
        ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content,"Conversations/HouseVex.json")));
        HouseDramaLoader.LoadAll(); foreach(var d in HouseDramaLoader.GetAll()) HouseDramaRuntime.RegisterDrama(d);
        Log($"mode={args[0]} pid={Environment.ProcessId} framework={System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription} registerActive={HouseDramaRuntime.IsDramaActive("Vex")} initialWarlords={HouseDramaRuntime.WitnessKnows("Vex","theron","poisons_reach_warlords")} dllSHA256={Hash(typeof(Entity).Assembly.Location)}");
        var bootMap=new OverworldZoneManager(factory,704860946);
        var bootId=FreshGameStart.CandidateZoneIds(bootMap,"").First();
        var boot=bootMap.GetZone(bootId); bootMap.SetActiveZone(boot);
        Log($"managed generated default before load: zone={boot.ZoneID} VexActive={HouseDramaRuntime.IsDramaActive("Vex")}");
        if(args[0]=="warm") {
            // The native cache records Vex. Use its exact house builder on a disposable zone to set the entry-time runtime, without regenerating the saved cast.
            var fixtureZone=new Zone("Overworld.13.7.0");
            Need(new HouseDramaZoneBuilder("Vex").BuildZone(fixtureZone,factory,new Random(1)), "known house builder");
            Log($"controlled Vex zone-builder entry: VexActive={HouseDramaRuntime.IsDramaActive("Vex")} disposable zone={fixtureZone.ZoneID}");
            Need(HouseDramaRuntime.IsDramaActive("Vex"),"preload warm Vex activation through actual known house builder failed");
        }
        Load(args[1]); Status("loaded");
        ReportOption("loaded before hearing or rehearing Sael");
        Choose("TheronWeight"); Choose("PressTheron"); Choose("Start");
        Status("Theron referral"); Hear();
        var after=args[2];
        if(args[0]=="warm") {
            using(var f=File.Open(after,FileMode.CreateNew)) using(var outStream=new GZipStream(f,CompressionLevel.Fastest))
                state.Save(new SaveWriter(outStream));
            Log($"saved after Sael and before any return: {after} sha256={Hash(after)}");
            Load(after); Status("same-process reload before returning");
        }
        ReportOption("returned after account");
        if(Visible("WarlordTruth")) {Choose("WarlordTruth"); Choose("TheronResolve"); Status("after explicit report");}
    }
}
