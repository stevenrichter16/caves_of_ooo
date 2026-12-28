using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>Owner-bound optional work. Public scalar fields use native Part
    /// persistence. All mutation joins the inventory command's transaction,
    /// including completion, notes, split stacks, stock, reward and currency.</summary>
    public sealed class RegionalRequestPart : Part
    {
        public override string Name => "RegionalRequest";
        public string DefinitionId, InstanceId, RecipientId;
        public bool Accepted, Completed;
        [NonSerialized] private string cachedDefinitionId, expectedInstance, expectedSourceId, completionKey, noteKey;
        [NonSerialized] private int cachedSeed;
        [NonSerialized] private RegionalSituationDefinition definition;

        private bool Context(Entity actor,Zone zone,bool adjacent,out OverworldZoneManager manager)
        {
            manager=WorldLocationContext.For(zone);
            if(manager==null||zone==null||!manager.CachedZones.TryGetValue(zone.ZoneID,out var live)||!ReferenceEquals(live,zone)
                ||actor==null||actor!=StoryletPart.LocalPlayer||!actor.HasTag("Player")
                ||ParentEntity==null||ParentEntity==actor||!ParentEntity.HasTag("Creature")
                ||actor.GetStatValue("Hitpoints")<=0||ParentEntity.GetStatValue("Hitpoints")<=0
                ||CombatSystem.IsDeathHandled(actor)||CombatSystem.IsDeathHandled(ParentEntity)
                ||ParentEntity.GetPart<RenderPart>()?.Visible!=true||FactionManager.IsHostile(ParentEntity,actor))return false;
            if(definition==null||cachedDefinitionId!=DefinitionId||cachedSeed!=manager.WorldSeed)
            {
                definition=RegionalSituations.Find(DefinitionId);cachedDefinitionId=DefinitionId;cachedSeed=manager.WorldSeed;
                expectedInstance=RegionalSituations.InstanceId(definition,cachedSeed);
                expectedSourceId=expectedInstance+":source";
                completionKey=RegionalSituationNotes.CompletionKey(expectedInstance);noteKey=RegionalSituationNotes.NoteKey(expectedInstance);
            }
            if(definition==null||zone.ZoneID!=definition.RecipientZoneId||InstanceId!=expectedInstance||RecipientId!=ParentEntity.ID
                ||!RegionalSituations.RecipientMapAllowed(definition,manager)
                ||!ReferenceEquals(RegionalSituations.Recipient(zone,definition),ParentEntity)
                ||!ParentEntity.HasPart<InventoryPart>()||!ParentEntity.HasPart<TraderPart>()||!ParentEntity.HasPart<ConversationPart>()
                ||definition.ResidentId==null&&ParentEntity.BlueprintName!=definition.RecipientBlueprint)return false;
            if(definition.ResidentId!=null&&!ReferenceEquals(MorrowfastSceneRuntime.FindOwner(zone,definition.ResidentId),ParentEntity))return false;
            var person=zone.GetEntityCell(ParentEntity);var visitor=zone.GetEntityCell(actor);
            return person!=null&&visitor!=null&&person.Objects.Contains(ParentEntity)&&visitor.Objects.Contains(actor)
                &&(!adjacent||Math.Abs(person.X-visitor.X)<=1&&Math.Abs(person.Y-visitor.Y)<=1);
        }
        private bool Finished(Entity actor)=>Completed||actor.GetIntProperty(completionKey)==1;

        /// <summary>Distance-safe cue query. No source generation, inventory
        /// scanning or JSON parsing. Identity strings are cached per world and
        /// definition; the restored native owner index is built once per zone.</summary>
        public QuestCueState GetCueState(Entity actor,Zone zone)
        {
            if(!Context(actor,zone,false,out var manager)||Finished(actor))return QuestCueState.None;
            if(definition.Kind==RegionalSituationKind.Recovery)
            {
                if(!RegionalSituations.SourceAllowed(definition,manager))return QuestCueState.None;
                if(!Accepted&&!RegionalSituations.KnownCargoAvailable(manager,actor,definition,expectedInstance,expectedSourceId))return QuestCueState.None;
            }
            return Accepted?QuestCueState.Active:QuestCueState.Available;
        }

        /// <summary>Pure action eligibility. Quantities are checked on delivery
        /// execution as well; these rows never promise a guaranteed reward.</summary>
        public bool CanAct(Entity actor,Zone zone,string action)
        {
            if(!Context(actor,zone,true,out var manager)||Finished(actor))return false;
            if(action=="release")return Accepted;
            if(action=="deliver")return Accepted;
            // Local terms remain readable even when a known consignment is lost.
            if(action=="read")return true;
            if(action!="accept"||Accepted)return false;
            if(definition.Kind==RegionalSituationKind.Supply)return true;
            if(!RegionalSituations.SourceAllowed(definition,manager))return false;
            if(!manager.CachedZones.TryGetValue(definition.SourceZoneId,out var source))return true;
            return RegionalSituations.IsCargo(RegionalSituations.FindOwner(source,expectedInstance+":source"),definition,expectedInstance)
                ||RegionalSituations.CarriedCargo(actor,definition,expectedInstance)!=null;
        }

        public bool TryAct(Entity actor,Zone zone,string action) => TryAct(actor, zone, action, null);

        internal bool TryAct(Entity actor, Zone zone, string action, Action<string> confirm)
        {
            if (!CanAct(actor, zone, action)) return Reject(actor, action, "unavailable");
            var command = new PerformInventoryActionCommand(ParentEntity, "RegionalRequest:" + action)
                { OnConfirmation = confirm };
            return InventorySystem.ExecuteCommand(command, actor, zone).Success;
        }
        public override bool HandleEvent(GameEvent e)
        {
            var zone=e.GetParameter<Zone>("Zone")??SettlementRuntime.ActiveZone;
            var actor=e.GetParameter<Entity>("Actor");
            if(e.ID=="GetInventoryActions")
            {
                var actions=e.GetParameter<InventoryActionList>("Actions");
                if (actions != null && CanAct(actor, zone, "read"))
                {
                    var read = actions.AddAction("RegionalRequestRead", "read request · " + definition.Title,
                        "RegionalRequest:read", 'q', 10);
                    read.Hint = Accepted ? "Review your delivery and payment."
                        : "Check the terms before deciding. Reading leaves the offer open.";
                }
                if(actions!=null && CanAct(actor,zone,"accept"))
                {
                    string origin = definition.Kind == RegionalSituationKind.Recovery ? "origin" : "possible source";
                    var offer = actions.AddAction("RegionalRequestAccept",
                        $"accept this request · {origin} {RegionalSituationNotes.SourceFromTown(definition)}", "RegionalRequest:accept", 'a', 9);
                    var factory = WorldLocationContext.For(zone).Factory;
                    offer.Hint = definition.Kind == RegionalSituationKind.Recovery
                        ? RecoveryPackText(actor) + " " + RewardText(factory) + definition.BankBonusText
                        : SupplyInPack(actor, factory) + " " + RewardText(factory);
                }
                if(actions!=null&&CanAct(actor,zone,"deliver"))AddDeliveryAction(actor,zone,actions);
                if(CanAct(actor,zone,"release"))actions?.AddAction("RegionalRequestRelease","release this request","RegionalRequest:release",'u',8);
                return true;
            }
            if(e.ID!="InventoryAction")return true;
            string command=e.GetStringParameter("Command");
            if(command==null||!command.StartsWith("RegionalRequest:",StringComparison.Ordinal))return true;
            string action=command.Substring("RegionalRequest:".Length);
            var transaction=e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if(transaction==null||!CanAct(actor,zone,action)||!transaction.TryClaim(ParentEntity,actor,command))
            {Reject(actor,action,"unavailable-or-busy");return true;}
            var manager=WorldLocationContext.For(zone);
            var confirm = e.GetParameter<Action<string>>("OnConfirmation");
            bool oldAccepted=Accepted,oldCompleted=Completed;
            bool hadNote=actor.Properties.TryGetValue(noteKey,out string oldNote);
            bool hadCompletion=actor.IntProperties.TryGetValue(completionKey,out int oldCompletion);
            transaction.Do(null,()=>
            {
                Accepted=oldAccepted;Completed=oldCompleted;
                if(hadNote)actor.Properties[noteKey]=oldNote;else actor.Properties.Remove(noteKey);
                if(hadCompletion)actor.IntProperties[completionKey]=oldCompletion;else actor.IntProperties.Remove(completionKey);
            });
            if(action=="read")
            {
                // Preview is ephemeral: never generate a remote zone or replace
                // an accepted/released receipt just to explain the terms.
                var available = ObservedAvailability(actor, manager);
                bool parcel = definition.Kind == RegionalSituationKind.Recovery;
                string pack = parcel ? RecoveryPackText(actor) : SupplyInPack(actor, manager.Factory);
                if (e.GetParameter<Action<AnnouncementDocument>>("OnReading") is { } present)
                {
                    var sheet = RegionalSituationNotes.RequestSheet(definition, ParentEntity, manager.Factory,
                        available, Accepted, pack, RewardText(manager.Factory));
                    transaction.AfterCommit(() => present(sheet));
                }
                else
                {
                    string preview = RegionalSituationNotes.Preview(definition, ParentEntity, manager.Factory, available, Accepted);
                    if (parcel) preview = pack + " " + preview;
                    else if (!Accepted) preview = pack + " The marked source is optional. " + preview;
                    transaction.AfterCommit(() => MessageLog.Add(preview));
                }
            }
            else if(action=="accept")
            {
                Zone source=null;
                if(RegionalSituations.SourceAllowed(definition,manager))source=manager.GetZone(definition.SourceZoneId);
                if(definition.Kind==RegionalSituationKind.Recovery
                    &&!RegionalSituations.IsCargo(RegionalSituations.FindOwner(source,expectedInstance+":source"),definition,expectedInstance)
                    &&RegionalSituations.CarriedCargo(actor,definition,expectedInstance)==null)
                {Reject(actor,action,"source-unavailable");return true;}
                Accepted=true;
                RecordNote(actor, manager, "accepted");
                string summary = definition.Title + " [accepted]. Quest log · Active and Field Notes.";
                transaction.AfterCommit(() => MessageLog.Add(summary));
            }
            else if(action=="release")
            {
                Accepted=false;RecordNote(actor,manager,"released");
                string releaseMessage="You release "+definition.Title+". No goods or payment change hands.";
                transaction.AfterCommit(()=>MessageLog.Add(releaseMessage));
            }
            else if(action=="deliver")
            {
                if(!Deliver(actor,zone,manager,transaction,confirm))return true;
            }
            else return true;
            e.Handled=true;
            var recipient=ParentEntity;
            if (action != "read")
            {
                string key = RegionalSituationNotes.MeetingKey(expectedInstance);
                string plot = action == "accept" && definition.Id == "gantry-grain"
                    ? recipient.GetProperty(RegionalSituations.ExchangeBed) : null;
                int sector = action == "accept" ? RegionalSituationNotes.MeetingSector(zone.GetEntityCell(actor)) : 0;
                transaction.AfterCommit(() =>
                {
                    if (sector > 0) actor.IntProperties[key] = sector;
                    else actor.IntProperties.Remove(key);
                    if (definition.Id == "gantry-grain")
                    {
                        string plotKey = RegionalSituationNotes.PlotKey(expectedInstance);
                        if (plot != null) actor.Properties[plotKey] = plot;
                        else actor.Properties.Remove(plotKey);
                    }
                });
            }
            // ES.2: an accepted request is an undertaken act on the closure-ledger;
            // release ends it aloud, delivery carries it through. After commit only,
            // so a rolled-back transaction leaves the ledger untouched.
            string actId=RegionalSituationNotes.ActId(InstanceId),actTitle=definition.Title;
            transaction.AfterCommit(()=>{var sp=StoryletPart.Current;if(sp==null)return;
                if(action=="accept")sp.UndertakeAct(actId,actTitle,recipient,zone);else if(action=="release")sp.RefuseAct(actId);else if(action=="deliver")sp.CloseAct(actId);});
            var receipt=new{definition=DefinitionId,instance=InstanceId,action};
            transaction.AfterCommit(()=>Diag.Record("quest","RegionalRequestApplied",actor:actor,target:recipient,payload:receipt));
            return false;
        }

        private string SupplyInPack(Entity actor, EntityFactory factory)
        {
            int carried = CountSupply(actor, actor.GetPart<InventoryPart>());
            string item = RegionalSituationNotes.ItemName(factory, definition.ItemBlueprint);
            return carried >= definition.ItemCount
                ? $"You have the full order in your pack ({definition.ItemCount} × {item})."
                : $"You have {carried} of {definition.ItemCount} needed ({item}).";
        }

        private string RecoveryPackText(Entity actor)
        {
            var parcel = RegionalSituations.CarriedCargo(actor, definition, expectedInstance);
            if (parcel != null)
                return $"You already carry the {definition.RecoveryCargoName} ({InventoryPart.GetItemWeight(parcel)} lb).";

            const int weight = RegionalSituations.SealedParcelWeight;
            string load = $"The {definition.RecoveryCargoName} weighs {weight} lb.";
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null) return load + " You have no pack.";

            int carried = pack.GetCarriedWeight();
            long free = (long)pack.MaxWeight - carried;
            string space = pack.MaxWeight < 0 ? "You have room for the parcel."
                : free >= weight ? $"You have room for the parcel ({free} lb free)."
                : $"{Math.Max(0, free)} lb free. You need {weight - free} lb more room.";
            int lift = HandlingService.GetLiftStrengthRequirement(weight, GripType.OneHand);
            if (actor.GetStatValue("Strength", 0) < lift)
                return $"{load} {space} You need Strength {lift} to lift it.";

            int walkingLimit = pack.GetMaxCarryWeight();
            if ((pack.MaxWeight < 0 || free >= weight) && walkingLimit >= 0 && (long)carried + weight > walkingLimit)
                return $"{load} {space} You cannot walk with that load.";
            return $"{load} {space}";
        }

        private string RewardText(EntityFactory factory)
            => $"Pays {definition.RewardDrams} drams and one {RegionalSituationNotes.ItemName(factory, definition.RewardBlueprint)} on delivery.";

        private bool DeliveryReady(Entity actor, out int carried)
            => HasGoods(actor, definition, expectedInstance, out carried);

        // The journal can follow the player's pack away from the recipient.
        // Stock, payment and the right to hand over still belong to the live request.
        internal static bool HasGoods(Entity actor, RegionalSituationDefinition definition, string instance, out int carried)
        {
            bool recovery = definition.Kind == RegionalSituationKind.Recovery;
            carried = recovery ? 0 : CountSupply(definition, actor, actor.GetPart<InventoryPart>());
            return recovery ? RegionalSituations.CarriedCargo(actor, definition, instance) != null
                : carried >= definition.ItemCount;
        }

        // Read an existing offer in Talk. Only explicit acceptance can generate
        // a source. The same eligible inventory and parcel checks drive [C].
        internal string TalkTerms(Entity actor, Zone zone, out string deliver)
        {
            deliver = null;
            if (!CanAct(actor, zone, "read")) return null;
            var manager = WorldLocationContext.For(zone);
            var factory = manager.Factory;
            var d = definition;
            bool parcel = d.Kind == RegionalSituationKind.Recovery;
            string need = parcel ? "the " + d.RecoveryCargoName : $"{d.ItemCount} × {RegionalSituationNotes.ItemName(factory, d.ItemBlueprint)}";
            if (Accepted && DeliveryReady(actor, out _)) deliver = "Deliver " + need + ".";
            string at = RegionalSituationNotes.SourceFromTown(d);
            bool? available = ObservedAvailability(actor, manager);
            string route = parcel
                ? (available == false ? "The original parcel is missing." : $"The shipment came from {at}.") + " Loose goods won't do."
                : (available == false ? "The nearby supply is gone." : $"You might try {at}.") + " Goods from elsewhere are welcome.";
            if (d.SourceBiome == BiomeType.Grovelands && available != false)
                route += " Digging there costs standing with the Choir.";
            if (d.Id == "gantry-grain" && !DeliveryReady(actor, out _))
                route += RegionalSituationNotes.ExchangeOffer(d, ParentEntity);
            string pack = parcel ? RecoveryPackText(actor) : SupplyInPack(actor, factory);
            return $"We need {need}. {route}\n{RewardText(factory)}{d.BankBonusText}\n{pack}";
        }

        private void AddDeliveryAction(Entity actor, Zone zone, InventoryActionList actions)
        {
            var factory = WorldLocationContext.For(zone)?.Factory;
            string item = RegionalSituationNotes.ItemName(factory, definition.ItemBlueprint);
            string goods = $"{definition.ItemCount} {item}";
            bool recovery = definition.Kind == RegionalSituationKind.Recovery;
            string label = "deliver " + (recovery ? definition.RecoveryCargoName : goods);
            string reward = RewardText(factory);
            string bonus = definition.BankBonusText;
            if (DeliveryReady(actor, out int carried))
            {
                actions.AddActionWithHint("RegionalRequestDeliver", label, "RegionalRequest:deliver",
                    $"{reward} Adds {goods} to trade stock.{bonus}", 'g', 9);
                return;
            }

            string missing = recovery ? $"Bring the original parcel from ({definition.SourceX},{definition.SourceY})."
                : $"You have {carried} of {goods}.";
            actions.AddDisabled("RegionalRequestDeliver", label, "regional-delivery-not-ready", $"{missing} {reward}{bonus}", 'g', 9);
        }

        private int CountSupply(Entity actor, InventoryPart inventory, List<(Entity item, int count)> payments = null)
            => CountSupply(definition, actor, inventory, payments);

        private static int CountSupply(RegionalSituationDefinition definition, Entity actor, InventoryPart inventory,
            List<(Entity item, int count)> payments = null)
        {
            if (inventory == null) return 0;
            int remaining = definition.ItemCount;
            foreach (var item in inventory.Objects)
            {
                if (item?.BlueprintName != definition.ItemBlueprint || !RegionalSituations.OwnedPayment(actor, inventory, item)) continue;
                int count = Math.Min(remaining, item.GetPart<StackerPart>()?.StackCount ?? 1);
                payments?.Add((item, count));
                remaining -= count;
                if (remaining == 0) break;
            }
            return definition.ItemCount - remaining;
        }

        private bool Deliver(Entity actor,Zone zone,OverworldZoneManager manager,InventoryTransaction tx,Action<string> confirm)
        {
            var inventory=actor.GetPart<InventoryPart>();var stock=ParentEntity.GetPart<InventoryPart>();
            if(inventory==null||stock==null)return Reject(actor,"deliver","missing-inventory");
            var reward=RegionalSituations.CreateItem(manager.Factory,definition.RewardBlueprint);
            if(reward==null)return Reject(actor,"deliver","missing-reward");
            var payments=new List<(Entity item,int count)>();var outputs=new List<Entity>();
            Entity cargo=null;int preservation=0;
            if(definition.Kind==RegionalSituationKind.Supply)
            {
                if(CountSupply(actor,inventory,payments)!=definition.ItemCount)return Reject(actor,"deliver","missing-supply");
            }
            else
            {
                cargo=RegionalSituations.CarriedCargo(actor,definition,expectedInstance);
                if(cargo==null)return Reject(actor,"deliver","wrong-cargo");
                payments.Add((cargo,1));
                for(int i=0;i<definition.ItemCount;i++)
                {var output=RegionalSituations.CreateItem(manager.Factory,definition.ItemBlueprint);if(output==null)return Reject(actor,"deliver","missing-stock");outputs.Add(output);}
                if(manager.CachedZones.TryGetValue(definition.SourceZoneId,out var source))
                    preservation=RegionalSituations.PreservationBonus(cargo,source,expectedInstance);
            }
            // Lock the recipient and every possible destination merge stack
            // before callbacks from splitting or packing can re-enter trade.
            foreach(var e in stock.Objects)if(!tx.TryClaim(e,actor,"RegionalDelivery"))return Reject(actor,"deliver","stock-busy");
            foreach(var p in payments)if(!tx.TryClaim(p.item,actor,"RegionalDelivery"))return Reject(actor,"deliver","payment-busy");
            foreach(var p in payments)
            {
                Entity transferred=null;var receipt=InventoryTransferSnapshot.Capture(inventory,p.item);
                // Do executes apply before registering undo, so pre-register the
                // receipt. SplitStack changes count BEFORE calling clone hooks.
                tx.Do(null,receipt.Restore);
                bool removed=receipt.Apply(()=>
                {
                    if(!RegionalSituations.OwnedPayment(actor,inventory,p.item))return false;
                    var stack=p.item.GetPart<StackerPart>();int count=stack?.StackCount??1;
                    if(count<p.count)return false;
                    if(count>p.count)
                    {
                        transferred=stack.SplitStack(p.count);
                        if(transferred==null)return false;
                        var physics=transferred.GetPart<PhysicsPart>();if(physics!=null){physics.InInventory=null;physics.Equipped=null;}
                        return true;
                    }
                    transferred=p.item;return inventory.RemoveObject(p.item);
                });
                if(!removed)throw new InvalidOperationException("The requested payment could not be transferred.");
                if(cargo==null)outputs.Add(transferred);
            }
            foreach(var output in outputs)
            {
                if(!tx.TryClaim(output,actor,"RegionalDelivery"))throw new InvalidOperationException("The outgoing stock is already in use.");
                var receipt=InventoryTransferSnapshot.Capture(stock,output);tx.Do(null,receipt.Restore);
                if(!receipt.Apply(()=>stock.AddObject(output))||!receipt.ClaimChanges(tx,actor,"RegionalDelivery")
                    ||stock.MaxWeight>=0&&stock.GetCarriedWeight()>stock.MaxWeight)
                    throw new InvalidOperationException("The recipient cannot carry this delivery.");
            }
            var rewardReceipt=InventoryTransferSnapshot.Capture(inventory,reward);tx.Do(null,rewardReceipt.Restore);
            bool setDown = !rewardReceipt.Apply(()=>inventory.AddObject(reward));
            if(setDown)
            {
                rewardReceipt.Restore();var at=zone.GetEntityCell(actor);
                tx.Do(null,()=>{if(zone.GetEntityCell(reward)!=null)zone.RemoveEntity(reward);});
                if(at==null||!zone.AddEntity(reward,at.X,at.Y))throw new InvalidOperationException("The reward cannot be set down.");
                ZoneRenderHooks.MarkCellDirty(at.X,at.Y,"RegionalRewardOverflow");
            }
            else if(!rewardReceipt.ClaimChanges(tx,actor,"RegionalReward"))throw new InvalidOperationException("The reward stack is already in use.");
            // Publish completion before deferred currency notifications. The
            // transaction rolls these exact fields/properties back if any later
            // native AfterInventoryAction callback or currency check refuses.
            Accepted=false;Completed=true;actor.IntProperties[completionKey]=1;
            // Existing transaction undo restores this same note key. Publish
            // the historical result before callbacks, alongside completion.
            int paid = definition.RewardDrams + preservation;
            bool? preserved = cargo != null && cargo.GetIntProperty(RegionalSituations.HabitatBonus) == 3
                ? (bool?)(preservation > 0) : null;
            RegionalSituationNotes.RecordCompletion(actor,definition,expectedInstance,ParentEntity,manager.Factory,
                paid, preserved, setDown);
            tx.DeferCurrencyCredit(actor,paid);
            var cell=zone.GetEntityCell(ParentEntity);if(cell!=null)ZoneRenderHooks.MarkCellDirty(cell.X,cell.Y,"RegionalRequestCompleted");
            string item = RegionalSituationNotes.ItemName(manager.Factory, definition.RewardBlueprint);
            string payment = $"{paid} drams and one {item}.";
            string drop = setDown ? " I left it at your feet." : "";
            string banks = preserved == true ? " That includes three extra drams for protecting both banks."
                : preserved == false ? " Base rate only. The banks were disturbed." : "";
            string deliveryMessage = $"Delivered: {definition.Title}. The goods joined their trade stock. Paid: {payment}"
                + (setDown ? " The item is at your feet." : "") + banks;
            tx.AfterCommit(() => MessageLog.Add(deliveryMessage));
            if (confirm != null)
            {
                string goods = RegionalSituationNotes.ItemName(manager.Factory, definition.ItemBlueprint);
                string reply = $"I've added {definition.ItemCount} × {goods} to our trade stock.\nHere's your pay — {payment}{drop}{banks}";
                tx.AfterCommit(() => confirm(reply));
            }
            return true;
        }
        // This is an interaction-time snapshot, never a cue/frame-loop query.
        // Native mineral harvesting removes the owner; crop harvesting retains a
        // spent row. Neither case may continue promising an available local source.
        private string RecordNote(Entity actor,OverworldZoneManager manager,string state)
            =>RegionalSituationNotes.Record(actor,definition,expectedInstance,state,ParentEntity,manager.Factory,
                state!="accepted"||ObservedAvailability(actor,manager)==true);

        // null means unvisited/unknown, never depleted. This is only queried by
        // explicit interactions, not the per-frame cue or action-eligibility path.
        private bool? ObservedAvailability(Entity actor,OverworldZoneManager manager)
        {
            if(!RegionalSituations.SourceAllowed(definition,manager))return false;
            if(definition.Kind==RegionalSituationKind.Recovery
                &&RegionalSituations.CarriedCargo(actor,definition,expectedInstance)!=null)return true;
            if(!manager.CachedZones.TryGetValue(definition.SourceZoneId,out var source))return null;
            if(definition.Kind==RegionalSituationKind.Recovery)
                return RegionalSituations.IsCargo(RegionalSituations.FindOwner(source,expectedSourceId),definition,expectedInstance);
            int units=0;
            for(int i=0;i<definition.ItemCount;i++)
            {
                string id=i==0?expectedSourceId:expectedSourceId+":"+i;
                var owner=RegionalSituations.FindOwner(source,id);
                var damage=owner?.GetPart<DestructiblePart>();
                if(owner==null||damage!=null&&(damage.Gone||damage.HP<=0))continue;
                var row=owner.GetPart<FieldHarvestPart>();
                var vein=owner.GetPart<HarvestablePart>();
                if(row!=null&&!row.Harvested&&row.YieldBlueprint==definition.ItemBlueprint)units+=Math.Max(0,row.YieldCount);
                else if(vein!=null&&vein.YieldBlueprint==definition.ItemBlueprint&&vein.YieldChance>0)units+=Math.Max(0,vein.YieldMin);
            }
            return units>=definition.ItemCount;
        }
        private bool Reject(Entity actor,string action,string reason)
        {
            Diag.Record("quest","RegionalRequestRejected",actor:actor,target:ParentEntity,payload:new{definition=DefinitionId,instance=InstanceId,action,reason});
            if(actor==StoryletPart.LocalPlayer)
            {
                var manager=WorldLocationContext.For(SettlementRuntime.ActiveZone);
                string message;
                if(reason=="missing-supply"&&definition!=null)
                    message="This delivery needs "+definition.ItemCount+" x "+RegionalSituationNotes.ItemName(manager?.Factory,definition.ItemBlueprint)
                        +" in your carried inventory. Bought or already carried goods are accepted; no goods were taken.";
                else if(reason=="wrong-cargo"&&definition!=null)
                    message="Bring the marked sealed consignment intact from ("+definition.SourceX+","+definition.SourceY
                        +"). Ordinary sacks and loose goods do not replace that cargo; no goods were taken.";
                else if(reason=="source-unavailable")
                    message="The marked consignment is no longer available. This request has not been accepted.";
                else if(reason=="missing-reward"||reason=="missing-stock")
                    message="The recipient cannot fulfill this delivery just now. No goods or payment changed hands.";
                else if(reason=="stock-busy"||reason=="payment-busy"||reason=="unavailable-or-busy")
                    message="Those goods or that recipient are already involved in another exchange. No delivery was made.";
                else message="This request action is unavailable here. No goods or payment changed hands.";
                MessageLog.Add(message);
            }
            return false;
        }
    }
}
