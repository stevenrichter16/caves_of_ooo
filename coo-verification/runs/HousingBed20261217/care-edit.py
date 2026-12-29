from pathlib import Path
import sys
sd,mc,ms=map(Path,sys.argv[1:])
s=sd.read_text()
a=s.index('            var effects = status.')
b=s.index('            var receipt',a)
c=s.index('            // Remove in reverse',b)
end=s.index('            bool poisoned',c)
effects=s[a:b]
undo=s[c:end].replace('return Reject(actor, "effect-changed");','return false;').replace('!SoddenPreparationRules.CurrentActor(actor, zone, at) || actor.GetPart<InventoryPart>() != pack','!current()')
s=s[:a]+'''            bool Current() => SoddenPreparationRules.CurrentActor(actor, zone, at) && actor.GetPart<InventoryPart>() == pack
                && item.Parts.SequenceEqual(parts);
            bool Spend()
            {
                var receipt = InventoryTransferSnapshot.Capture(pack, item);
                tx.Do(null, receipt.Restore);
                return receipt.Apply(() => pack.TryConsumeOne(item)) && receipt.ClaimChanges(tx, actor, "ApplySoddenDressing");
            }
            if (!Treat(actor, item, tx, Current, Spend, out _)) return Reject(actor, "source-changed");
            tx.AfterCommit(() => MessageLog.Add("You bind the field dressing over your wounds."));
            return true;
        }

        // One treatment for a carried dressing or a specific visitor's authorized supply.
        // Snapshot the conditions before spending. The caller owns access and payment.
        internal static bool Treat(Entity actor, Entity item, InventoryTransaction tx, Func<bool> current,
            Func<bool> spend, out string treated)
        {
            treated = null;
            var status = actor.GetPart<StatusEffectsPart>();
            if (status?.ParentEntity != actor || !SoddenPreparationRules.Dressing(item) || !current()) return false;
'''+effects+'''            if (effects.Length == 0 || !spend() || !current() || actor.GetPart<StatusEffectsPart>() != status
                || effects.Any(s => !TreatsActiveEffect(s.effect) || s.effect.Owner != actor || !status.GetAllEffects().Contains(s.effect))) return false;
'''+undo+s[end:]
s=s.replace('var pack = actor.GetPart<InventoryPart>(); var status = actor.GetPart<StatusEffectsPart>();','var pack = actor.GetPart<InventoryPart>();')
s=s.replace('''            tx.AfterCommit(() =>
            {
                MessageLog.Add("You bind the field dressing over your wounds.");
                Diag.Record("event", "SoddenDressingApplied", actor, item, new { treatedPoison = poisoned, stoppedBleeding = bleeding });
            });''','''            treated = poisoned ? (bleeding ? "poison and bleeding" : "poison") : "bleeding";
            tx.AfterCommit(() => Diag.Record("event", "SoddenDressingApplied", actor, item,
                new { treatedPoison = poisoned, stoppedBleeding = bleeding }));''')
sd.write_text(s)
s=mc.read_text()
def edit(a,b):
 global s
 assert a in s,a
 s=s.replace(a,b)
edit('one named worker to eat one selected serving','one named worker to use one selected supply')
edit('public int X, Y, Placement, MarkerRevision;', '''public int X, Y, Placement, MarkerRevision;
            public bool Dressing;''')
edit('MealStock(', 'GuestStock(')
edit('static bool AvailableFood(Entity item, Entity box) => item != null', 'static bool StoredSupply(Entity item, Entity box) => item != null')
edit('> 0 && CompanionCareActions.WorkerMealHealing(item) != null;', '''> 0;

        static bool AvailableFood(Entity item, Entity box) => StoredSupply(item, box)
            && CompanionCareActions.WorkerMealHealing(item) != null;''')
edit('string.IsNullOrEmpty(current.Pickup) ? "cancel the porter meal" : "withdraw the pickup meal", Cancel + Revision(box),','''current.Dressing ? "withdraw the dressing" :
                        string.IsNullOrEmpty(current.Pickup) ? "cancel the porter meal" : "withdraw the pickup meal", Cancel + Revision(box),''')
edit('"The food stays in the box.", priority: 17', 'current.Dressing ? "The dressing stays in the box." : "The food stays in the box.", priority: 17')
edit('''            var meals = box.GetPart<ContainerPart>().Contents.Where(item => AvailableFood(item, box)).ToArray();
            if (meals.Length == 0) return;
            AddPickupOffers(owner, box, zone, rows, meals);''','''            var stock = box.GetPart<ContainerPart>().Contents.Where(item => StoredSupply(item, box)).ToArray();
            if (stock.Length == 0) return;
            AddPickupOffers(owner, box, zone, rows, stock);
            var meals = stock.Where(item => CompanionCareActions.WorkerMealHealing(item) != null).ToArray();
            if (meals.Length == 0) return;''')
edit('return $"Offered one {p.ItemName} to {p.WorkerName} if hurt at pickup.";','''return p.Dressing ? $"One {p.ItemName} for {p.WorkerName} for bleeding or ordinary poison."
                    : $"Offered one {p.ItemName} to {p.WorkerName} if hurt at pickup.";''')
edit('''!AvailableFood(food, box) || Named(food) != p.ItemName
                    || CompanionCareActions.WorkerMealHealing(food) != p.Healing''','!MatchesOffer(p, food, box)')
edit('return "Pickup meal unavailable. Withdraw it to offer another.";','''return p.Dressing ? "Dressing unavailable. Withdraw it to offer another."
                        : "Pickup meal unavailable. Withdraw it to offer another.";''')
edit('return $"One {p.ItemName} for {who} if hurt. Unused food stays here.";','''return p.Dressing ? $"One {p.ItemName} for {who} for bleeding or ordinary poison."
                    : $"One {p.ItemName} for {who} if hurt. Unused food stays here.";''')
edit('MessageLog.Add(string.IsNullOrEmpty(old.Pickup)','MessageLog.Add(old.Dressing ? "You withdraw the dressing. It stays here." : string.IsNullOrEmpty(old.Pickup)')
start=s.index('        static bool Eat(')
t=s[start:].replace('Eat(', 'UseSupply(').replace('food','item')
s=s[:start].replace('&& Eat(', '&& UseSupply(')+t
edit('''            int increase = Math.Min(hp.Max - Math.Max(hp.Value, hp.BaseValue), DiceRoller.Roll(healing, new System.Random()));
            if (increase <= 0) return false;''','''            if (hp == null || hp.Value <= 0 || (!permit.Dressing && healing == null)) return false;
            int increase = permit.Dressing ? 0 : Math.Min(hp.Max - Math.Max(hp.Value, hp.BaseValue), DiceRoller.Roll(healing, new System.Random()));
            if (!permit.Dressing && increase <= 0) return false;
            string treated = null;
            bool SameSupply() => permit.Dressing ? SoddenPreparationRules.Dressing(item)
                : CompanionCareActions.WorkerMealHealing(item) == healing;''')
edit('GuestStock(item, tx) && CompanionCareActions.WorkerMealHealing(item) == healing','GuestStock(item, tx) && SameSupply()')
edit('''                    || !tx.TryClaim(item, worker, PermitKey) || !MaterialProcessService.ReserveInput(item, tx)
                    || !MaterialProcessPayment.Spend(worker, item, box, zone, tx, () => CompanionCareActions.WorkerMealHealing(item) == healing)) return false;
                tx.BeforeCommit(InPlace);
                tx.ApplyAtCommit(() => hp.BaseValue = before + increase, () => hp.BaseValue = before);''','''                    || !tx.TryClaim(item, worker, PermitKey) || !MaterialProcessService.ReserveInput(item, tx)) return false;
                bool Spend() => MaterialProcessPayment.Spend(worker, item, box, zone, tx, SameSupply);
                if (permit.Dressing)
                {
                    if (!SoddenDressingPart.Treat(worker, item, tx, InPlace, Spend, out treated)) return false;
                }
                else
                {
                    if (!Spend()) return false;
                    tx.ApplyAtCommit(() => hp.BaseValue = before + increase, () => hp.BaseValue = before);
                }
                tx.BeforeCommit(InPlace);''')
edit('box.Properties[LastSlip] = $"Day {day}: {permit.WorkerName} took one {permit.ItemName} here.";','''box.Properties[LastSlip] = permit.Dressing
                        ? $"Day {day}: {permit.WorkerName} used one {permit.ItemName} for {treated}."
                        : $"Day {day}: {permit.WorkerName} took one {permit.ItemName} here.";''')
edit('MessageLog.Add($"{permit.WorkerName} eats', '''MessageLog.Add(permit.Dressing ? $"{permit.WorkerName} uses your {permit.ItemName} to treat {treated}."
                            : $"{permit.WorkerName} eats''')
mc.write_text(s)
s=ms.read_text()
edit('''        static string OfferKey''','''        static bool PickupSupply(Entity item, Entity box) => StoredSupply(item, box)
            && (SoddenPreparationRules.Dressing(item) || CompanionCareActions.WorkerMealHealing(item) != null);

        static bool MatchesOffer(Permit permit, Entity item, Entity box) =>
            PickupSupply(item, box) && Named(item) == permit.ItemName
            && permit.Dressing == SoddenPreparationRules.Dressing(item)
            && permit.Healing == CompanionCareActions.WorkerMealHealing(item);

        static string OfferKey''')
edit(' + "|" + CompanionCareActions.WorkerMealHealing(food);',' + "|" + (SoddenPreparationRules.Dressing(food) ? "dressing" : CompanionCareActions.WorkerMealHealing(food));')
edit('Entity[] meals)', 'Entity[] supplies)')
edit('meals.Length', 'supplies.Length')
a=s.index('            foreach (var food in meals)')
b=s.index('        static bool OfferAtStop',a)
s=s[:a]+'''            foreach (var item in supplies)
            {
                bool dressing = SoddenPreparationRules.Dressing(item);
                if (!dressing && CompanionCareActions.WorkerMealHealing(item) == null) continue;
                string hint = dressing
                    ? "The buyer can use one dressing here for bleeding or ordinary poison. It will not treat gas poisoning or restore HP."
                    : $"If hurt, the buyer can eat one serving from this box to {CompanionCareActions.WorkerMealDescription(item)}.";
                var row = rows.AddActionWithHint(dressing ? "OfferPickupDressing" : "OfferPickupMeal",
                    $"offer {Named(item)} at the next clay pickup", OfferKey(box, plan, item),
                    hint + " If unused, it stays here. The sale price stays the same.", priority: 17, time: ActionTime.Free);
                row.WorldMenuInput = item;
            }
        }

'''+s[b:]
edit('AvailableFood(', 'PickupSupply(')
edit('permit.Pickup = Draft(plan);', '''permit.Pickup = Draft(plan);
            permit.Dressing = SoddenPreparationRules.Dressing(food);''')
edit('hint = p == null ? "" : $" If hurt, Ressa may eat one {p.ItemName} from {p.Source} if still there. One extra turn.";','''hint = p == null ? "" : p.Dressing
                ? $" Ressa may use one {p.ItemName} from {p.Source} for bleeding or ordinary poison. One extra turn."
                : $" If hurt, Ressa may eat one {p.ItemName} from {p.Source}. One extra turn.";''')
a=s.index('            if (Allowed() && AtStop(')
b=s.index('            var tx = new InventoryTransaction();',a)
s=s[:a]+'''            if (Allowed() && AtStop(permit, box, zone))
            {
                var item = box.GetPart<ContainerPart>().Contents.FirstOrDefault(i => i?.ID == permit.Item);
                var hp = permit.Dressing ? worker.GetStat("Hitpoints") : Injured(worker);
                if (hp != null && MatchesOffer(permit, item, box)
                    && UseSupply(worker, seller, zone, box, item, permit, hp, Allowed)) return true;
            }
'''+s[b:]
ms.write_text(s)
