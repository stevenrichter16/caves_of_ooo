using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Small persisted request ledger, separate from global storylets
    /// and destination-keyed directions. Keep the original receipt alongside
    /// a view of the current pack. Neither generates a destination or source.</summary>
    public static class RegionalSituationNotes
    {
        private const string Prefix="RegionalSituationNote:";
        internal static string NoteKey(string instance)=>Prefix+instance;
        internal static string CompletionKey(string instance)=>"RegionalSituationComplete:"+instance;
        internal static string PlotKey(string instance) => "RegionalPlot:" + instance;
        internal static string MeetingKey(string instance) => "RegionalMeeting:" + instance;

        // The player's own position when they agreed. Older notes have no
        // sector, and a conversation can never update this from a hidden NPC.
        private static readonly string[] MeetingAreas =
            { "", "northwest", "north", "northeast", "west", "centre", "east", "southwest", "south", "southeast" };
        internal static int MeetingSector(Cell at) =>
            at == null || at.X < 0 || at.X >= Zone.Width || at.Y < 0 || at.Y >= Zone.Height
                ? 0 : 1 + at.X * 3 / Zone.Width + 3 * (at.Y * 3 / Zone.Height);

        internal static string Record(Entity player,RegionalSituationDefinition definition,string instance,string state,
            Entity recipient,EntityFactory factory,bool localSupplyAvailable)
        {
            if(player==null||definition==null)return string.Empty;
            string text=Describe(definition,state,recipient,factory,localSupplyAvailable);
            player.Properties[NoteKey(instance)]=text;
            return text;
        }
        // Historical receipt composed from the successful transaction's own
        // outcome. Reading it never rechecks shelves, habitats or living NPCs.
        internal static void RecordCompletion(Entity player, RegionalSituationDefinition definition,
            string instance, Entity recipient, EntityFactory factory, int paidDrams, bool? habitatPreserved, bool setDown)
        {
            string who=recipient?.GetDisplayName()??"the request's recipient";
            string result=definition.Title+" [completed]. "
                +(definition.Kind==RegionalSituationKind.Recovery?"The recovered consignment supplied ":"Delivered ")
                +definition.ItemCount+" x "
                +ItemName(factory,definition.ItemBlueprint)+" to "+who+" in "+definition.RecipientName
                +" ("+definition.RecipientX+","+definition.RecipientY+"). Paid: "+paidDrams
                +" drams and one "+ItemName(factory,definition.RewardBlueprint)+".";
            if(setDown) result+=" The item was set at your feet at delivery.";
            if(habitatPreserved.HasValue)
                result+=habitatPreserved.Value
                    ?" Both marked banks were preserved at delivery. The payment includes three extra drams."
                    :" At least one marked bank was not preserved at delivery. The payment was the base rate.";
            result+=" The goods joined the recipient's trade stock at delivery. If they remain available, "
                +"their conversation offers trade; the goods may since have been sold. This request is settled and cannot pay again.";
            player.Properties[NoteKey(instance)]=result;
        }
        // Definitions are already baked by the native factory. Read their labels
        // instead of creating throwaway items or printing internal blueprint IDs.
        internal static string ItemName(EntityFactory factory,string blueprint)
            => factory?.GetBlueprintDisplayName(blueprint) ?? "requested goods";

        // The merchant remembers sowing this plot, even after harvest. Never
        // look through fog to predict whether the crop is still there or dry.
        internal static string ExchangeOffer(RegionalSituationDefinition d, Entity recipient)
        {
            if (d.Id != "gantry-grain" || recipient?.GetProperty(RegionalSituations.ExchangeBed) is not { Length: > 0 } spot)
                return "";
            return $" I sowed the public plot outside the exchange {spot}. The grain stops filling when the roots dry.";
        }

        internal static string Describe(RegionalSituationDefinition d,string state,Entity recipient,
            EntityFactory factory,bool localSupplyAvailable)
        {
            string target=d.RecipientX+","+d.RecipientY;
            string who=recipient?.GetDisplayName()??"the request's recipient";
            if(state=="released")
                return d.Title+" [released]. You released this request with "+who+" in "+d.RecipientName
                    +" ("+target+"). No goods or payment changed hands. You may inquire there again, "
                    +(d.Kind==RegionalSituationKind.Recovery
                        ?"if the recipient and marked consignment remain available."
                        :"if the recipient remains available; outside goods are still accepted after reaccepting.")
                    +" This is not an active delivery.";
            return d.Title+" ["+state+"]. "+Terms(d,recipient,factory,localSupplyAvailable)
                +" Interact with the recipient to read, deliver or release this request.";
        }
        // A preview is displayed, never stored as an undertaking or historical receipt.
        internal static string Preview(RegionalSituationDefinition d,Entity recipient,EntityFactory factory,
            bool? observedAvailability,bool accepted)
            =>d.Title+(accepted?" [already accepted]. ":" [not accepted]. ")
                +Terms(d,recipient,factory,observedAvailability)
                +(accepted?" Interact with the recipient to deliver or release this request."
                    :d.Kind==RegionalSituationKind.Recovery&&observedAvailability==false
                        ?" This offer remains unaccepted. You may inquire again if the original consignment becomes available."
                    :" Reading does not commit you. Interact with the recipient and choose 'accept this request' to take the work.");

        internal static AnnouncementDocument RequestSheet(RegionalSituationDefinition d, Entity recipient,
            EntityFactory factory, bool? available, bool accepted, string pack, string reward)
        {
            bool parcel = d.Kind == RegionalSituationKind.Recovery;
            string goods = $"{d.ItemCount} × {ItemName(factory, d.ItemBlueprint)}";
            string need = parcel ? $"Return the original sealed consignment of {goods}. Loose goods won't do."
                : $"Bring {goods}. Goods from anywhere count.";
            string source = parcel ? "Origin" : "Possible source";
            string route = $"{source} · {SourceFromTown(d)}\nReturn to {recipient.GetDisplayName()} in {d.RecipientName} ({d.RecipientX},{d.RecipientY}).";
            string next = accepted ? "Already accepted. Return here to deliver or release."
                : parcel && available == false ? "Check back if the original parcel turns up."
                : "Reading leaves this open. Choose ‘accept this request’ to take the job.";
            string status = !available.HasValue ? "Source unchecked." : available.Value
                ? (parcel ? "Original parcel accounted for." : "Source available.")
                : (parcel ? "Original parcel missing." : "Source exhausted. Other supplies count.");
            return new AnnouncementDocument(d.Title, accepted ? "ACTIVE DELIVERY" : "REGIONAL REQUEST", new[]
            {
                new AnnouncementSection("The job", need + ExchangeOffer(d, recipient) + "\n" + reward + d.BankBonusText + "\n" + next),
                new AnnouncementSection("The journey", route + "\n" + status + Caution(d, available)),
                new AnnouncementSection("Your pack", pack)
            });
        }

        private static string Caution(RegionalSituationDefinition d, bool? available) =>
            d.SourceBiome == BiomeType.Grovelands ? " Choir law charges standing for digging local mineral veins. Some shallow ore caches hold iron-bearing washings. A hand sieve recovers the ore."
            : d.SourceBiome == BiomeType.Sodden ? " Follow the dry approach. Heat makes peat release marsh gas."
            : d.SourceBiome == BiomeType.Beating ? " The Height sun parches bare heads. Wear headgear or go indoors."
            : available == true ? " The marked ripe rows can be harvested once, leaving stubble." : "";

        private static string Terms(RegionalSituationDefinition d,Entity recipient,EntityFactory factory,bool? available)
        {
            string who=recipient?.GetDisplayName()??"the request's recipient";
            string goods=d.ItemCount+" x "+ItemName(factory,d.ItemBlueprint);
            string request=d.Kind==RegionalSituationKind.Supply
                ?"Bring "+goods+"; bought or already carried goods are welcome."
                :"Payment requires the original sealed consignment containing "+goods+". Keep any loose goods.";
            string availability=!available.HasValue?" Source availability is unknown; it has not been checked."
                :available.Value && d.Kind==RegionalSituationKind.Recovery?" The original parcel is accounted for."
                :available.Value?" The marked source is currently available."
                :d.Kind==RegionalSituationKind.Supply
                    ?" At this reading, the marked local supply is unavailable or exhausted. Outside goods still fulfill the request."
                    :" The marked consignment is unavailable. It cannot be accepted unless the original cargo becomes available again.";
            string warning = Caution(d, available) + d.BankBonusText;
            return "Source ("+d.SourceX+","+d.SourceY+"); return to "+who+" in "+d.RecipientName
                +" ("+d.RecipientX+","+d.RecipientY+"). "+request+ExchangeOffer(d, recipient)+availability+warning
                +" Payment: "+d.RewardDrams+" drams and one "+ItemName(factory,d.RewardBlueprint)+".";
        }
        // The instance itself starts with "regional:". Keep the original ledger
        // key, including both prefixes, so existing undertakings stay attached.
        internal static string ActId(string instance) => "regional:" + instance;

        internal static string SourceFromTown(RegionalSituationDefinition d)
        {
            string route = RegionalGuidance.MapSteps(d.SourceX - d.RecipientX, d.SourceY - d.RecipientY);
            string cell = $"({d.SourceX},{d.SourceY})";
            return route.Length == 0 ? $"{cell} in {d.RecipientName}" : $"{cell}, {route} of {d.RecipientName}";
        }

        internal readonly struct Progress
        {
            internal readonly string Title, Pack, Return, Pay;
            internal readonly bool Ready;
            internal Progress(RegionalSituationDefinition d, EntityFactory factory, string giver, bool ready, int carried,
                string bearing, int meeting, string plot = null)
            {
                Title = d.Title;
                Ready = ready;
                string source = SourceFromTown(d);
                if (d.Kind == RegionalSituationKind.Recovery)
                    Pack = ready ? $"In pack · {d.RecoveryCargoName}"
                        : $"Recover the original {d.RecoveryCargoName}.\nOrigin · {source}";
                else
                    Pack = $"{ItemName(factory, d.ItemBlueprint)} in pack · {carried}/{d.ItemCount}"
                        + (ready ? "" : $". Any source counts.\nOriginal site · {source}");
                if (!ready && !string.IsNullOrEmpty(plot)) Pack += $"\nPublic plot · Gantry {plot}";
                Return = $"Deliver to {giver} in {d.RecipientName} ({d.RecipientX},{d.RecipientY})";
                if (bearing.Length > 0) Return += $"\nNow in sight · {bearing}";
                else if (meeting > 0 && meeting < MeetingAreas.Length)
                    Return += $"\nYou met in the {MeetingAreas[meeting]} of town. They may have moved";
                Pay = $"{d.RewardDrams} drams and one {ItemName(factory, d.RewardBlueprint)}.{d.BankBonusText}";
            }
        }

        // Both journal tabs project the same accepted job. A receipt by itself
        // is history. Never load a zone or look inside a remote supply cache.
        internal static bool TryProgress(Entity player, StoryletPart part, ClosureEntry entry, out Progress progress)
        {
            progress = default;
            if (player == null || player != StoryletPart.LocalPlayer || part == null || part != StoryletPart.Current
                || entry == null || !entry.IsOpen || string.IsNullOrEmpty(entry.GiverId)
                || string.IsNullOrWhiteSpace(entry.GiverName) || entry.QuestId == null
                || !entry.QuestId.StartsWith("regional:", StringComparison.Ordinal)
                || part.GetClosure(entry.QuestId) != entry) return false;
            var here = player.SpatialZone;
            var manager = WorldLocationContext.For(here);
            if (manager == null || !manager.CachedZones.TryGetValue(here.ZoneID, out var live)
                || live != here || here.GetEntityCell(player) == null) return false;
            foreach (var d in RegionalSituations.Definitions)
            {
                string instance = RegionalSituations.InstanceId(d, manager.WorldSeed);
                if (entry.QuestId != ActId(instance) || entry.Where != d.RecipientZoneId) continue;
                if (!player.Properties.TryGetValue(NoteKey(instance), out var note) || string.IsNullOrWhiteSpace(note)
                    || player.GetIntProperty(CompletionKey(instance)) != 0) return false;
                string bearing = "";
                // The accepted address is player knowledge. Never read the
                // current state of an offscreen bed from the journal.
                string plot = d.Id == "gantry-grain" ? player.GetProperty(PlotKey(instance)) : null;
                if (manager.CachedZones.TryGetValue(entry.Where, out var town))
                {
                    var giver = RegionalSituations.FindOwner(town, entry.GiverId);
                    var job = giver?.GetPart<RegionalRequestPart>();
                    if (job == null || !job.Accepted || job.Completed || job.InstanceId != instance
                        || job.DefinitionId != d.Id || job.RecipientId != entry.GiverId || part.IsLost(entry)) return false;
                    if (town == here) bearing = RegionalGuidance.VisibleBearing(player, giver);
                }
                bool ready = RegionalRequestPart.HasGoods(player, d, instance, out int carried);
                int meeting = ready && here == town ? player.GetIntProperty(MeetingKey(instance)) : 0;
                progress = new Progress(d, manager.Factory, entry.GiverName, ready, carried, bearing, meeting, plot);
                return true;
            }
            return false;
        }

        public static IReadOnlyList<string> Read(Entity player) => Read(player, false);
        internal static IReadOnlyList<string> ReadForJournal(Entity player) => Read(player, true);

        private static IReadOnlyList<string> Read(Entity player, bool includeProgress)
        {
            var notes=new List<KeyValuePair<string,string>>();
            if(player!=null)foreach(var p in player.Properties)
                if(p.Key.StartsWith(Prefix,StringComparison.Ordinal)&&!string.IsNullOrWhiteSpace(p.Value))notes.Add(p);
            notes.Sort((a,b)=>string.CompareOrdinal(a.Key,b.Key));
            var result = new List<string>(notes.Count);
            foreach (var pair in notes)
            {
                string text = pair.Value;
                if (includeProgress)
                {
                    var part = StoryletPart.Current;
                    var entry = part?.GetClosure(ActId(pair.Key.Substring(Prefix.Length)));
                    if (TryProgress(player, part, entry, out var now))
                        text = now.Pack + ". " + now.Return + ".\nAt acceptance · " + text;
                }
                result.Add(text);
            }
            return result;
        }
    }
}
