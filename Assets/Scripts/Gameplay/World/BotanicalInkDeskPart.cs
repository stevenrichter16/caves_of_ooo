using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>A bound mundane service: two sootroot pulp, one pitchpod resin and
    /// three drams become one actual ink vial. No certification or rental grant.</summary>
    public sealed class BotanicalInkDeskPart:Part
    {
        public override string Name=>"BotanicalInkDesk";
        public const string PrepareCommand="PrepareBotanicalInk";
        public const string PrepareMeasuredCommand = "PrepareBotanicalMeasuredInk";
        private const string LegacyVial = "InkVial", MeasuredVial = "WritingInkVial";
        public const int Fee=3;
        internal const int PulpRequired = 2, ResinRequired = 1;
        const string AttendantUnavailable = "The desk needs its attendant beside it.";
        public Entity Worker;
        public string WorkerID="",ZoneID="",DeskID="";
        public int DeskX,DeskY;
        public bool Configured;
        /// <summary>Call after the desk and its actual assigned worker are placed.
        /// Public fields and entity references are restored by the normal save graph.</summary>
        public bool Configure(Zone zone,Entity worker)
        {
            Worker=worker;WorkerID=worker?.ID??"";ZoneID=zone?.ZoneID??"";DeskID=ParentEntity?.ID??"";
            var at=zone?.GetEntityCell(ParentEntity);DeskX=at?.X??-1;DeskY=at?.Y??-1;
            Configured=at!=null&&worker!=null;
            return Configured;
        }
        public override bool HandleEvent(GameEvent e)
        {
            var actor=e.GetParameter<Entity>("Actor");var zone=e.GetParameter<Zone>("Zone")??ParentEntity?.SpatialZone;
            if(e.ID=="GetInventoryActions")
            {
                AddOffer(actor, zone, e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || command != PrepareCommand && command != PrepareMeasuredCommand) return true;
            if(e.GetParameter<bool>("BotanicalInkAttempted"))return true;
            e.SetParameter("BotanicalInkAttempted",true);
            if (!Prepare(actor, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled=true;return false;
        }
        void AddOffer(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (rows == null || !AtDesk(actor, zone)) return;
            var pack = actor.GetPart<InventoryPart>();
            SelectPayment(actor, pack, out long pulp, out long resin);
            var factory = SeedPart.Factory;
            string bill = $"Uses {PulpRequired} sootroot pulp ({pulp} available), {ResinRequired} pitchpod resin ({resin} available)"
                + $" and {Fee} drams ({TradeSystem.GetDrams(actor)} carried).";
            Add(PrepareCommand, LegacyVial, "PrepareInk", "prepare ink", "Makes 1 ink vial.", 'i', 20);
            if (factory?.Blueprints.ContainsKey(MeasuredVial) == true)
                Add(PrepareMeasuredCommand, MeasuredVial, "PrepareMeasuredInk", "prepare 25 blots of writing ink",
                    "Makes 25 blots in a reusable vial for grimoires. The original ink-vial option supplies rental ink.", '\0', 19);

            void Add(string command, string blueprint, string name, string text, string result, char key, int priority)
            {
                var refusal = CheckPreparation(actor, zone, pack, factory, pulp, resin, blueprint);
                string details = bill + " " + result;
                if (refusal.code == null)
                    rows.AddActionWithHint(name, text, command, details, key, priority,
                        time: command == PrepareMeasuredCommand ? ActionTime.OneAction : ActionTime.Unspecified);
                else
                    rows.AddDisabled(name, text, refusal.code, refusal.reason + " " + details, key, priority);
            }
        }

        bool AtDesk(Entity actor,Zone zone)
        {
            if(actor==null||zone==null||ParentEntity==null)return false;
            var owner=ParentEntity;var at=zone?.GetEntityCell(owner);var physics=owner?.GetPart<PhysicsPart>();
            if(!Configured||ZoneID!=MarrowstyeCompositionPlan.ZoneID||zone?.ZoneID!=ZoneID||owner?.ID!=DeskID
                ||owner.GetPart<BotanicalInkDeskPart>()!=this||owner.Parts.Count(p=>p is BotanicalInkDeskPart)!=1
                ||owner.BlueprintName!="BotanicalInkDesk"||owner.SpatialZone!=zone||at==null||at.X!=DeskX||at.Y!=DeskY
                ||!at.Objects.Contains(owner)||physics?.ParentEntity!=owner||physics.Takeable||physics.InInventory!=null||physics.Equipped!=null
                ||owner.HasTag("Creature")||owner.GetPart<RenderPart>()?.Visible!=true
                ||owner.GetPart<DestructiblePart>() is DestructiblePart d&&(d.Gone||d.HP<=0)
                ||!InkActionRules.CurrentActor(actor,zone,zone?.GetEntityCell(actor))||SpatialQuery.Distance(zone,actor,owner)>1)return false;
            return true;
        }

        bool AttendantReady(Entity actor, Zone zone)
        {
            var owner = ParentEntity;
            var worker = Worker;
            if (worker == null) return false;
            var brain=worker.GetPart<BrainPart>();var body=worker.GetPart<PhysicsPart>();var place=zone.GetEntityCell(worker);
            return worker!=actor&&worker.ID==WorkerID&&worker.BlueprintName=="CurationJuniorIndexer"
                &&worker.SpatialZone==zone&&place!=null&&place.Objects.Contains(worker)&&worker.HasTag("Creature")
                &&body?.ParentEntity==worker&&body.InInventory==null&&body.Equipped==null&&brain?.ParentEntity==worker
                &&worker.GetStatValue("Hitpoints",0)>0&&!CombatSystem.IsDeathHandled(worker)
                &&worker.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true&&SpatialQuery.Distance(zone,worker,owner)<=1
                &&!FactionManager.IsHostile(worker,actor)&&!FactionManager.IsHostile(actor,worker)
                &&!brain.IsPersonallyHostileTo(actor)&&actor.GetPart<BrainPart>()?.IsPersonallyHostileTo(worker)!=true;
        }

        bool Context(Entity actor, Zone zone) => AtDesk(actor, zone) && AttendantReady(actor, zone);

        (string code, string reason) CheckPreparation(Entity actor, Zone zone, InventoryPart pack, EntityFactory factory, long pulp, long resin, string blueprint)
        {
            if (!AttendantReady(actor, zone)) return ("attendant", AttendantUnavailable);
            if (pack?.ParentEntity != actor || factory?.Blueprints.ContainsKey(blueprint) != true
                || blueprint == MeasuredVial && LiquidRegistry.Get(MeasuredGrimoireInk.LiquidId) == null)
                return ("unavailable", "The desk cannot prepare usable ink right now.");
            if (TradeSystem.GetDrams(actor) < Fee) return ("currency", "You cannot pay the fee.");
            if ((long)TradeSystem.GetDrams(Worker) + Fee > int.MaxValue)
                return ("currency", "The attendant cannot accept the fee.");
            if (pulp < PulpRequired || resin < ResinRequired)
                return ("ingredients", "You need more ingredients.");
            if (pack.Objects.Any(item => item?.BlueprintName == blueprint && !InkActionRules.Carried(actor, pack, item)))
                return ("invalid-destination", "Your supplies cannot receive that vial.");
            return default;
        }

        internal static bool CanSpend(Entity actor, InventoryPart pack, Entity item) =>
            InkActionRules.Carried(actor, pack, item) && pack.CanConsumeOne(item) && !LocalPorterReservationPart.Blocks(item);

        static List<Entity> SelectPayment(Entity actor, InventoryPart pack, out long pulp, out long resin)
        {
            var selected = new List<Entity>(PulpRequired + ResinRequired);
            pulp = Select("SootrootPulp", PulpRequired);
            resin = Select("PitchpodResin", ResinRequired);
            return selected;

            long Select(string blueprint, int remaining)
            {
                long count = 0;
                if (pack?.ParentEntity != actor) return count;
                foreach (var item in pack.Objects)
                {
                    if (item?.BlueprintName != blueprint || !CanSpend(actor, pack, item)) continue;
                    int units = item.GetPart<StackerPart>()?.StackCount ?? 1;
                    count += units;
                    int take = Math.Min(remaining, units);
                    for (int i = 0; i < take; i++) selected.Add(item);
                    remaining -= take;
                }
                return count;
            }
        }

        bool Prepare(Entity actor, Zone zone, string command, InventoryTransaction transaction)
        {
            if(transaction==null||!AtDesk(actor,zone))return Reject(actor,"unavailable","Stand beside the ink desk to prepare ink.");
            var pack=actor.GetPart<InventoryPart>();var factory=SeedPart.Factory;var worker=Worker;var at=zone.GetEntityCell(actor);
            bool measured = command == PrepareMeasuredCommand;
            string blueprint = measured ? MeasuredVial : LegacyVial;
            var payment = SelectPayment(actor, pack, out long pulp, out long resin);
            var refusal = CheckPreparation(actor, zone, pack, factory, pulp, resin, blueprint);
            if (refusal.code != null) return Reject(actor, refusal.code, refusal.reason);
            foreach(var item in payment.Concat(new[]{actor,ParentEntity,worker}))
                if(!transaction.TryClaim(item,actor,command))return Reject(actor,"in-progress","Those materials or that service are already in use.");
            var inputState=payment.Distinct().Select(item=>new{item,count=item.GetPart<StackerPart>()?.StackCount??1,
                id=item.ID,blueprint=item.BlueprintName,stack=item.GetPart<StackerPart>(),physical=item.GetPart<PhysicsPart>()}).ToArray();
            var output=factory.CreateEntity(blueprint);
            if(!Context(actor,zone)||Worker!=worker||SeedPart.Factory!=factory||actor.GetPart<InventoryPart>()!=pack
                ||!InkActionRules.CurrentActor(actor,zone,at)||inputState.Any(s=>!CanSpend(actor,pack,s.item)
                    ||s.item.ID!=s.id||s.item.BlueprintName!=s.blueprint||s.item.GetPart<StackerPart>()!=s.stack
                    ||s.item.GetPart<PhysicsPart>()!=s.physical||(s.item.GetPart<StackerPart>()?.StackCount??1)!=s.count))
                return Reject(actor,"source-changed","The supplies or attendant changed before the ink could be prepared.");
            if(!FreshInk(output, blueprint)||pack.Objects.Any(e=>e==output||e?.ID==output.ID)
                ||zone.GetReadOnlyEntities().Any(e=>e==output||e.ID==output.ID)||!transaction.TryClaim(output,actor,command))
                return Reject(actor,"invalid-output","The desk could not produce a usable vial.");
            if(pack.Objects.Any(e=>e?.BlueprintName==blueprint&&!InkActionRules.Carried(actor,pack,e)))
                return Reject(actor,"invalid-destination","Your supplies cannot receive that vial.");
            var receipt=InventoryTransferSnapshot.Capture(pack,output);
            transaction.Do(null, () =>
            {
                if (measured)
                {
                    var physical = output.GetPart<PhysicsPart>();
                    var other = physical?.InInventory ?? physical?.Equipped;
                    if (other != null && other != actor)
                    {
                        other.GetPart<InventoryPart>()?.RemoveObject(output);
                        other.GetPart<ContainerPart>()?.RemoveItem(output);
                    }
                    output.SpatialZone?.RemoveEntity(output);
                }
                receipt.Restore();
            });
            if(!receipt.Apply(()=>
            {
                foreach(var item in payment)if(!pack.TryConsumeOne(item))return false;
                return pack.AddCraftedUnit(output,out var recipient)&&(!measured||recipient==output)&&(pack.MaxWeight<0||pack.GetCarriedWeight()<=pack.MaxWeight);
            })||!receipt.ClaimChanges(transaction,actor,command)||!Context(actor,zone)||Worker!=worker
                ||actor.GetPart<InventoryPart>()!=pack||!InkActionRules.CurrentActor(actor,zone,at))
                return Reject(actor,"transfer-refused","The supplies could not be exchanged; no ink was prepared.");
            transaction.DeferCurrencyTransfer(actor,worker,Fee);
            if (measured)
                transaction.BeforeCommit(() => Context(actor, zone) && Worker == worker && InkActionRules.CurrentActor(actor, zone, at)
                    && InkActionRules.Carried(actor, pack, output) && FullMeasuredInk(output));
            transaction.AfterCommit(()=>
            {
                MessageLog.Add(measured ? "The attendant stopples 25 blots of writing ink in a reusable vial."
                    : "The attendant mixes sootroot pigment with pitchpod resin and stopples one vial of ink.");
                Diag.Record("furniture","BotanicalInkPrepared",actor,ParentEntity,new{workerId=worker.ID,fee=Fee,outputId=output.ID});
            });
            return true;
        }
        static bool FullMeasuredInk(Entity output)
            => output.BlueprintName == MeasuredVial && !output.HasPart<InkVialPart>() && !output.HasPart<StackerPart>()
                && output.GetPart<LiquidVesselPart>() is { Capacity: MeasuredGrimoireInk.BatchVolume, Volume: MeasuredGrimoireInk.BatchVolume,
                    LiquidId: MeasuredGrimoireInk.LiquidId } liquid && liquid.ParentEntity == output
                && output.Parts.Count(part => part is LiquidVesselPart) == 1;

        internal static bool FreshInk(Entity output, string blueprint)
        {
            var physical=output?.GetPart<PhysicsPart>();var stack=output?.GetPart<StackerPart>();var ink=output?.GetPart<InkVialPart>();
            return output!=null&&output.BlueprintName==blueprint&&!string.IsNullOrEmpty(output.ID)&&output.HasTag("Item")
                &&!output.HasTag("Creature")&&!output.HasTag("Terrain")&&output.SpatialZone==null
                &&physical?.ParentEntity==output&&physical.Takeable&&!physical.Solid&&physical.InInventory==null&&physical.Equipped==null
                && (blueprint == MeasuredVial ? FullMeasuredInk(output)
                    : ink?.ParentEntity==output&&ink.InkAmount==25&&(stack==null||stack.ParentEntity==output&&stack.StackCount==1&&stack.MaxStack>=1));
        }
        bool Reject(Entity actor,string reason,string message)
        {MessageLog.Add(message);Diag.Record("furniture","BotanicalInkRejected",actor,ParentEntity,new{reason});return false;}
    }
}
