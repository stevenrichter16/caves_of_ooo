using System;
using System.Collections.Generic;
using CavesOfOoo.Concerns;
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
        private const string CarrierDelivery = "deliver-carrier";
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

        private static RegionalRequestPart GroveSmithAtCounter(Entity smith, Entity listener, out OverworldZoneManager manager)
        {
            manager = null;
            var request = smith?.GetPart<RegionalRequestPart>();
            var zone = SettlementRuntime.ActiveZone;
            if (request?.DefinitionId != "cinderhold-iron" || request.ParentEntity != smith || ConversationManager.Speaker != smith
                || ConversationManager.Listener != listener || ConversationManager.CurrentConversation?.ID != "Shop_Weaponsmith"
                || smith.GetPart<ConversationPart>()?.ConversationID != "Shop_Weaponsmith"
                || !request.Context(listener, zone, true, out manager) || manager.ActiveZone != zone) return null;
            return request;
        }

        internal static bool CanAskSmithAboutGrove(Entity smith, Entity listener, string topic)
        {
            var request = GroveSmithAtCounter(smith, listener, out var manager);
            if (request == null) return false;
            string node = ConversationManager.CurrentNode?.ID;
            if (topic == "loose") return node == "Start" && (SillCourtComposition.MatchesSite(manager, SillCourtComposition.ZoneID)
                || HasLooseIronForSale(smith, listener));
            if (!RegionalSituations.SourceAllowed(request.definition, manager)) return false;
            if (topic == "fires") return node == "Start";
            return topic == "cathedral" && node == "GroveFires"
                && AreaCompositionScope.IsCathedralSite(manager.WorldMap.GetPOI(5, 4));
        }

        private static bool HasLooseIronForSale(Entity smith, Entity visitor)
        {
            if (TradeSystem.TraderUnableToTrade(smith, out _)) return false;
            var pack = smith.GetPart<InventoryPart>();
            foreach (var item in TradeSystem.GetTraderStock(smith))
                if (item.BlueprintName == "ChoirIron" && pack.CanConsumeOne(item)
                    && WorldResourceActions.Carried(smith, item, single: false) && TradeSystem.CanBeTraded(item, visitor, smith, "Buy"))
                    return true;
            return false;
        }

        internal static string AskSmithAboutGrove(Entity smith, Entity visitor, string topic)
        {
            const string unavailable = "grove_referral_unavailable";
            if (topic != "loose") return CanAskSmithAboutGrove(smith, visitor, topic) ? null : unavailable;
            if (ConversationManager.CurrentNode?.ID != "Start" || GroveSmithAtCounter(smith, visitor, out var manager) == null)
                return unavailable;
            bool sill = SillCourtComposition.MatchesSite(manager, SillCourtComposition.ZoneID);
            bool local = HasLooseIronForSale(smith, visitor);
            var answer = ConversationManager.CurrentConversation.GetNode("LooseIron");
            if (answer == null || !sill && !local) return unavailable;

            // Capture the answer at this exchange. Redrawing text must not query inventory or item vetoes.
            const string here = "I have loose choir-iron here. Ask to trade and I'll show you my price.";
            var speech = local && sill ? here + "\n\n" + answer.Text : local ? here : answer.Text;
            ConversationManager.CurrentNode = new NodeData { ID = answer.ID, Text = speech, Choices = answer.Choices, AllowEscape = answer.AllowEscape };
            return null;
        }

        private Entity DeliveryCargo(OverworldZoneManager manager, Entity holder)
            => definition == GantrySandTerms.Job ? GantrySandTerms.OriginalCargo(manager,holder,this)
                : RegionalSituations.CarriedCargo(holder,definition,expectedInstance);

        private Entity WorkerWithParcel(Entity actor, Zone zone, OverworldZoneManager manager)
        {
            if (definition.Id != "wellmeet-filters" || !(actor.GetPart<BrainPart>()?.PartyMembers.Count > 0)) return null;
            var worker = SaltCarrierAgreement.TryGetWillingCarrier(actor, ParentEntity, zone);
            return worker != null && DeliveryCargo(manager,worker) != null ? worker : null;
        }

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
            if(action==CarrierDelivery)return Accepted && WorkerWithParcel(actor,zone,manager)!=null;
            // Local terms remain readable even when a known consignment is lost.
            if(action=="read")return true;
            if(action!="accept"||Accepted)return false;
            if(definition.Kind==RegionalSituationKind.Supply)return true;
            if(!RegionalSituations.SourceAllowed(definition,manager))return false;
            if(!manager.CachedZones.TryGetValue(definition.SourceZoneId,out var source))return true;
            return RegionalSituations.IsCargo(RegionalSituations.FindOwner(source,expectedInstance+":source"),definition,expectedInstance)
                ||RegionalSituations.CarriedCargo(actor,definition,expectedInstance)!=null || WorkerWithParcel(actor,zone,manager)!=null;
        }

        public bool TryAct(Entity actor,Zone zone,string action)
        {
            if(!CanAct(actor,zone,action))return Reject(actor,action,"unavailable");
            return InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(ParentEntity,"RegionalRequest:"+action),actor,zone).Success;
        }
        public override bool HandleEvent(GameEvent e)
        {
            var zone=e.GetParameter<Zone>("Zone")??SettlementRuntime.ActiveZone;
            var actor=e.GetParameter<Entity>("Actor");
            if(e.ID=="GetInventoryActions")
            {
                var actions=e.GetParameter<InventoryActionList>("Actions");
                if(CanAct(actor,zone,"read"))actions?.AddAction("RegionalRequestRead","read the regional request","RegionalRequest:read",'q',9);
                if(CanAct(actor,zone,"accept"))actions?.AddAction("RegionalRequestAccept","accept this request","RegionalRequest:accept",'a',9);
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
                string preview=RegionalSituationNotes.Preview(definition,ParentEntity,manager.Factory,
                    ObservedAvailability(actor,manager),Accepted) + SandHandlingTerms(actor);
                transaction.AfterCommit(()=>MessageLog.Add(RegionalSituationNotes.CoordinateHint + " " + preview));
            }
            else if(action=="accept")
            {
                Zone source=null;
                if(RegionalSituations.SourceAllowed(definition,manager))source=manager.GetZone(definition.SourceZoneId);
                if(definition.Kind==RegionalSituationKind.Recovery
                    &&!RegionalSituations.IsCargo(RegionalSituations.FindOwner(source,expectedInstance+":source"),definition,expectedInstance)
                    &&RegionalSituations.CarriedCargo(actor,definition,expectedInstance)==null && WorkerWithParcel(actor,zone,manager)==null)
                {Reject(actor,action,"source-unavailable");return true;}
                Accepted=true;
                string note=RecordNote(actor,manager,"accepted");
                transaction.AfterCommit(()=>MessageLog.Add(RegionalSituationNotes.CoordinateHint + " " + note + " Recorded in [Q], [Tab] Field Notes."));
            }
            else if(action=="release")
            {
                Accepted=false;RecordNote(actor,manager,"released");
                string releaseMessage="You release "+definition.Title+". No goods or payment change hands.";
                transaction.AfterCommit(()=>MessageLog.Add(releaseMessage));
            }
            else if(action=="deliver" || action==CarrierDelivery)
            {
                var worker = action == CarrierDelivery ? WorkerWithParcel(actor,zone,manager) : null;
                if (action == CarrierDelivery && worker == null) return true;
                if(!Deliver(actor,zone,manager,transaction,worker))return true;
            }
            else return true;
            e.Handled=true;
            var recipient=ParentEntity;
            // ES.2: an accepted request is an undertaken act on the closure-ledger;
            // release ends it aloud, delivery carries it through. After commit only,
            // so a rolled-back transaction leaves the ledger untouched.
            string actId="regional:"+InstanceId,actTitle=definition.Title;
            transaction.AfterCommit(()=>{var sp=StoryletPart.Current;if(sp==null)return;
                if(action=="accept")sp.UndertakeAct(actId,actTitle,recipient,zone);else if(action=="release")sp.RefuseAct(actId);else if(action=="deliver"||action==CarrierDelivery)sp.CloseAct(actId);});
            var receipt=new{definition=DefinitionId,instance=InstanceId,action};
            transaction.AfterCommit(()=>Diag.Record("quest","RegionalRequestApplied",actor:actor,target:recipient,payload:receipt));
            return false;
        }

        private string SandHandlingTerms(Entity actor)
        {
            if (definition != GantrySandTerms.Job) return "";
            if (GantrySandTerms.BacksSix(actor))
                return " The registrar counted six. With this job accepted, you can break the seal at the field bank for two loose measures. They weigh two pounds together. The merchant keeps the twelve drams and clay.";
            if (GantrySandTerms.BacksFive(actor))
                return " Your countersignature covers the unbroken parcel. While this job is open, Wellmeet’s cracked pan scales can hold it as a counterweight. Withdraw that same sack before bringing it to me for the twelve drams and clay.";
            return "";
        }

        internal void SettleFieldSplit(InventoryTransaction tx, Entity actor, RegionalSituationDefinition job, string instance)
        {
            string done = RegionalSituationNotes.CompletionKey(instance), key = RegionalSituationNotes.NoteKey(instance);
            bool hadDone = actor.IntProperties.TryGetValue(done,out int previousDone);
            bool hadNote = actor.Properties.TryGetValue(key,out string previousNote);
            string note = job.Title + " [closed]. You split the sealed filter-sand consignment at the field bank under Gantry's six-count and kept two measures of silver sand. "
                + ParentEntity.GetDisplayName() + " received no sand. No drams or fire clay were paid.";
            tx.ApplyAtCommit(() =>
            {
                Accepted = false;
                Completed = true;
                actor.IntProperties[done] = 1;
                actor.Properties[key] = note;
            }, () =>
            {
                Accepted = true;
                Completed = false;
                if (hadDone) actor.IntProperties[done] = previousDone; else actor.IntProperties.Remove(done);
                if (hadNote) actor.Properties[key] = previousNote; else actor.Properties.Remove(key);
            });
            tx.AfterCommit(() =>
            {
                StoryletPart.Current?.CloseAct("regional:" + instance);
                MessageLog.Add(note);
            });
        }

        private void AddDeliveryAction(Entity actor, Zone zone, InventoryActionList actions)
        {
            var factory = WorldLocationContext.For(zone)?.Factory;
            string item = RegionalSituationNotes.ItemName(factory, definition.ItemBlueprint);
            string goods = $"{definition.ItemCount} {item}";
            bool recovery = definition.Kind == RegionalSituationKind.Recovery;
            string label = "deliver " + (recovery ? definition.RecoveryCargoName : goods);
            string reward = $"Pays {definition.RewardDrams} drams and one {RegionalSituationNotes.ItemName(factory, definition.RewardBlueprint)}.";
            string bonus = definition.Id == "sumphold-oil" ? " 3 extra drams if the marked bank stays intact." : "";
            Entity holder = null;
            if (definition.Id == "wellmeet-filters" && actor.GetPart<BrainPart>()?.PartyMembers.Count > 0)
            {
                holder = SaltCarrierAgreement.TryGetLocalRecruit(actor,ParentEntity,zone);
                if (holder != null && DeliveryCargo(WorldLocationContext.For(zone),holder) == null)
                    holder = null;
            }
            if (holder != null && SaltCarrierAgreement.TryGetWillingCarrier(actor,ParentEntity,zone) == holder)
            {
                actions.AddActionWithHint("RegionalRequestDeliverCarrier", "let the salt-carrier deliver her replacement carriage",
                    "RegionalRequest:" + CarrierDelivery, $"She hands over her sealed parcel and earns {definition.RewardDrams} drams and one {RegionalSituationNotes.ItemName(factory, definition.RewardBlueprint)}. Adds {goods} to trade stock.", '\0', 10);
            }
            int carried = recovery ? 0 : CountSupply(actor, actor.GetPart<InventoryPart>());
            bool ready = recovery ? DeliveryCargo(WorldLocationContext.For(zone),actor) != null
                : carried >= definition.ItemCount;
            if (ready)
            {
                actions.AddActionWithHint("RegionalRequestDeliver", label, "RegionalRequest:deliver",
                    $"{reward} Adds {goods} to trade stock.{bonus}", 'g', 9);
                return;
            }

            string missing = holder != null ? "The salt-carrier holds the parcel. Retrieve it from her pack to deliver it yourself."
                : recovery ? $"Bring the original parcel from world-map tile ({definition.SourceX},{definition.SourceY})."
                : $"You have {carried} of {goods}.";
            actions.AddDisabled("RegionalRequestDeliver", label, "regional-delivery-not-ready", $"{missing} {reward}{bonus}", 'g', 9);
        }

        private int CountSupply(Entity actor, InventoryPart inventory, List<(Entity item, int count)> payments = null)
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

        private bool Deliver(Entity actor,Zone zone,OverworldZoneManager manager,InventoryTransaction tx,Entity worker)
        {
            var payee=worker??actor;
            var inventory=payee.GetPart<InventoryPart>();var stock=ParentEntity.GetPart<InventoryPart>();
            if(inventory==null||stock==null)return Reject(actor,"deliver","missing-inventory");
            if (worker != null)
            {
                if (!tx.TryClaim(worker,actor,CarrierDelivery)) return Reject(actor,CarrierDelivery,"payment-busy");
                var visitor = zone.GetEntityCell(actor);
                var carrier = zone.GetEntityCell(worker);
                var seller = zone.GetEntityCell(ParentEntity);
                tx.BeforeCommit(() => Accepted && !Finished(actor) && Context(actor,zone,true,out var live) && live == manager
                    && ParentEntity.GetPart<RegionalRequestPart>() == this
                    && zone.GetEntityCell(actor) == visitor && zone.GetEntityCell(worker) == carrier && zone.GetEntityCell(ParentEntity) == seller
                    && worker.GetPart<InventoryPart>() == inventory && ParentEntity.GetPart<InventoryPart>() == stock
                    && SaltCarrierAgreement.TryGetWillingCarrier(actor,ParentEntity,zone) == worker);
            }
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
                cargo=DeliveryCargo(manager,payee);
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
                    if(!RegionalSituations.OwnedPayment(payee,inventory,p.item))return false;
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
            var workerTransfers = worker == null ? null : new List<InventoryTransferSnapshot>();
            foreach(var output in outputs)
            {
                if(!tx.TryClaim(output,actor,"RegionalDelivery"))throw new InvalidOperationException("The outgoing stock is already in use.");
                var receipt=InventoryTransferSnapshot.Capture(stock,output);tx.Do(null,receipt.Restore);
                if(!receipt.Apply(()=>stock.AddObject(output))
                    ||!stock.CanAcceptWeight())
                {
                    Reject(actor, worker == null ? "deliver" : CarrierDelivery, "stock-full");
                    throw new InvalidOperationException("The recipient cannot carry this delivery.");
                }
                if(!receipt.ClaimChanges(tx,actor,"RegionalDelivery"))
                    throw new InvalidOperationException("The outgoing stock is already in use.");
                workerTransfers?.Add(receipt);
            }
            var rewardReceipt=InventoryTransferSnapshot.Capture(inventory,reward);tx.Do(null,rewardReceipt.Restore);
            if (worker != null && !tx.TryClaim(reward,actor,CarrierDelivery)) return Reject(actor,CarrierDelivery,"payment-busy");
            bool rewardOnGround = !rewardReceipt.Apply(()=>worker == null ? inventory.AddObject(reward) : inventory.AddCraftedUnitWithinCapacity(reward,out _));
            if(rewardOnGround)
            {
                rewardReceipt.Restore();var at=zone.GetEntityCell(payee);
                tx.Do(null,()=>{if(zone.GetEntityCell(reward)!=null)zone.RemoveEntity(reward);});
                if(at==null||!zone.AddEntity(reward,at.X,at.Y))throw new InvalidOperationException("The reward cannot be set down.");
                if (worker != null) tx.BeforeCommit(() => zone.GetEntityCell(reward) == at
                    && reward.GetPart<PhysicsPart>()?.InInventory == null && reward.GetPart<PhysicsPart>()?.Equipped == null);
                ZoneRenderHooks.MarkCellDirty(at.X,at.Y,"RegionalRewardOverflow");
            }
            else
            {
                if(!rewardReceipt.ClaimChanges(tx,actor,"RegionalReward"))throw new InvalidOperationException("The reward stack is already in use.");
                workerTransfers?.Add(rewardReceipt);
            }
            void CompleteRequest()
            {
                Accepted=false;Completed=true;actor.IntProperties[completionKey]=1;
                RegionalSituationNotes.RecordCompletion(actor,definition,expectedInstance,ParentEntity,manager.Factory,
                    definition.RewardDrams+preservation,
                    cargo!=null&&cargo.GetIntProperty(RegionalSituations.HabitatBonus)==3?(bool?)(preservation>0):null,worker,rewardOnGround);
            }
            if (definition == GantrySandTerms.Job)
            {
                tx.BeforeCommit(() => Accepted && !Finished(actor) && Context(actor,zone,true,out var live) && live == manager
                    && ParentEntity.GetPart<RegionalRequestPart>() == this && cargo.SpatialZone == null
                    && cargo.GetPart<PhysicsPart>()?.InInventory == null && cargo.GetPart<PhysicsPart>()?.Equipped == null
                    && !GantrySandTerms.CompetingBond(manager,cargo));
            }
            if (worker == null)
            {
                if (definition == GantrySandTerms.Job) tx.ApplyAtCommit(CompleteRequest,null);
                else CompleteRequest();
            }
            else
            {
                // Both sand units may merge into one stack. Seal the final owners
                // only after all merges and after the carrier's reward has landed.
                foreach (var transfer in workerTransfers) transfer.WatchChangedOwners(tx);
                tx.BeforeCommit(() => RegionalSituations.IsCargo(cargo,definition,expectedInstance)
                    && cargo.SpatialZone == null && !inventory.Objects.Contains(cargo)
                    && cargo.GetPart<PhysicsPart>().InInventory == null && cargo.GetPart<PhysicsPart>().Equipped == null);
                if (!SaltCarrierAgreement.RecordPerformed(tx,actor,worker,expectedInstance)) return Reject(actor,CarrierDelivery,"unavailable");
                // HandleEvent already registered the original note and flags for rollback.
                tx.ApplyAtCommit(CompleteRequest,null);
            }
            tx.DeferCurrencyCredit(payee,definition.RewardDrams+preservation);
            var cell=zone.GetEntityCell(ParentEntity);if(cell!=null)ZoneRenderHooks.MarkCellDirty(cell.X,cell.Y,"RegionalRequestCompleted");
            string deliveryMessage=worker != null
                ? ParentEntity.GetDisplayName()+" accepts the filter sand and pays "+worker.GetDisplayName()+" twelve drams and one fire clay for the replacement carriage."
                    +(rewardOnGround ? " The clay is at her feet." : "")
                : "Delivered: "+definition.Title+". The goods join the recipient's trade stock."
                +(preservation>0?" The marked wetland bank remained intact; three extra drams are included.":"");
            tx.AfterCommit(()=>MessageLog.Add(deliveryMessage));
            return true;
        }
        // This is an interaction-time snapshot, never a cue/frame-loop query.
        // Native mineral harvesting removes the owner; crop harvesting retains a
        // spent row. Neither case may continue promising an available local source.
        private string RecordNote(Entity actor,OverworldZoneManager manager,string state)
        {
            string note = RegionalSituationNotes.Record(actor,definition,expectedInstance,state,ParentEntity,manager.Factory,
                state != "accepted" || ObservedAvailability(actor,manager) == true);
            if (state == "accepted") actor.Properties[noteKey] = note += SandHandlingTerms(actor);
            return note;
        }

        // null means unvisited/unknown, never depleted. This is only queried by
        // explicit interactions, not the per-frame cue or action-eligibility path.
        private bool? ObservedAvailability(Entity actor,OverworldZoneManager manager)
        {
            if(!RegionalSituations.SourceAllowed(definition,manager))return false;
            if(definition.Kind==RegionalSituationKind.Recovery
                &&(RegionalSituations.CarriedCargo(actor,definition,expectedInstance)!=null
                    || WorkerWithParcel(actor,ParentEntity.SpatialZone,manager)!=null))return true;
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
                    message="Bring the marked sealed consignment intact from world-map tile ("+definition.SourceX+","+definition.SourceY
                        +"). Ordinary sacks and loose goods do not replace that cargo; no goods were taken.";
                else if(reason=="source-unavailable")
                    message="The marked consignment is no longer available. This request has not been accepted.";
                else if(reason=="missing-reward"||reason=="missing-stock")
                    message="The recipient cannot fulfill this delivery just now. No goods or payment changed hands.";
                else if(reason=="stock-full")
                    message="The trader has too little room for this delivery. Buying from their stock can free space. The request stays open.";
                else if(reason=="stock-busy"||reason=="payment-busy"||reason=="unavailable-or-busy")
                    message="Those goods or that recipient are already involved in another exchange. No delivery was made.";
                else message="This request action is unavailable here. No goods or payment changed hands.";
                MessageLog.Add(message);
            }
            return false;
        }
    }
}
