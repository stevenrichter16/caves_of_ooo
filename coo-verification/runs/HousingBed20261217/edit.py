from pathlib import Path
import sys
mc,pc,pp=map(Path,sys.argv[1:])
def sub(before,after):
 global s
 assert before in s,before
 s=s.replace(before,after)
s=pp.read_text()
sub('private static FieldPickupPlanPart FindForBox','internal static FieldPickupPlanPart FindForBox')
pp.write_text(s)
s=mc.read_text()
sub('internal static class PorterMealCache','internal static partial class PorterMealCache')
sub('|| command.StartsWith(Cancel,','|| command.StartsWith(OfferPickup, StringComparison.Ordinal) || command.StartsWith(Cancel,')
sub('public string Owner, Worker, WorkerName, Item, ItemName, Zone;', '''public string Owner, Worker, WorkerName, Item, ItemName, Zone;
            public string Pickup, Purchase, Source, Healing;''')
sub('rows.AddActionWithHint("Cancel porter meal", "cancel the porter meal", Cancel + Revision(box),','''rows.AddActionWithHint("Cancel porter meal",
                        string.IsNullOrEmpty(current.Pickup) ? "cancel the porter meal" : "withdraw the pickup meal", Cancel + Revision(box),''')
sub('Contents.Where(item => AvailableFood(item, box)).ToList();','Contents.Where(item => AvailableFood(item, box)).ToArray();')
sub('if (meals.Count == 0) return;', '''if (meals.Length == 0) return;
            AddPickupOffers(owner, box, zone, rows, meals);''')
sub('            return AtStop(p, box, zone) && AvailableFood(food, box)', '''            if (!string.IsNullOrEmpty(p.Pickup))
            {
                if (!AtStop(p, box, zone) || !AvailableFood(food, box) || Named(food) != p.ItemName
                    || string.IsNullOrEmpty(p.Purchase) && (ClayStop(viewer, box, zone) is not { } plan || Draft(plan) != p.Pickup))
                    return "Pickup meal unavailable. Withdraw it to offer another.";
                string who = string.IsNullOrEmpty(p.Purchase) ? "the next clay buyer" : p.WorkerName;
                return $"One {p.ItemName} for {who} if hurt. Unused food stays here.";
            }
            return AtStop(p, box, zone) && AvailableFood(food, box)''')
sub('            var old = Read(box);','''            if (command.StartsWith(OfferPickup, StringComparison.Ordinal)) return OfferAtStop(owner, box, zone, command, tx);
            var old = Read(box);''')
sub('tx.AfterCommit(() => MessageLog.Add("You cancel the porter meal."));','''tx.AfterCommit(() => MessageLog.Add(string.IsNullOrEmpty(old.Pickup)
                    ? "You cancel the porter meal." : "You withdraw the meal. The food stays in the box."));''')
sub('''            var at = zone.GetEntityCell(box);
            var permit = new Permit { Owner = owner.ID, Worker = worker.ID,
                WorkerName = worker.GetProperty("LocalPersonalName", worker.GetDisplayName()), Item = meal.ID,
                ItemName = InventoryPart.GetUnitDisplayName(meal), Zone = zone.ZoneID, X = at.X, Y = at.Y,
                Placement = box.GetPart<PackableFixturePart>().PlacementSerial, MarkerRevision = box.GetPart<InstallationMarkerPart>().Revision };''','''            var permit = ForBox(owner, box, meal, zone);
            permit.Worker = worker.ID;
            permit.WorkerName = worker.GetProperty("LocalPersonalName", worker.GetDisplayName());''')
sub('        static void SetOnCommit','''        static Permit ForBox(Entity owner, Entity box, Entity meal, Zone zone)
        {
            var at = zone.GetEntityCell(box);
            return new Permit { Owner = owner.ID, Item = meal.ID, ItemName = InventoryPart.GetUnitDisplayName(meal),
                Zone = zone.ZoneID, X = at.X, Y = at.Y, Placement = box.GetPart<PackableFixturePart>().PlacementSerial,
                MarkerRevision = box.GetPart<InstallationMarkerPart>().Revision };
        }

        static void SetOnCommit''')
sub('''        internal static bool TryEat(Entity worker, Entity employer, Zone zone)
        {
            var hp = worker?.GetStat("Hitpoints");
            if (hp == null || hp.Value <= 0 || hp.Value >= hp.Max || hp.BaseValue >= hp.Max || employer == null
                || !worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))
                || FactionManager.IsHostile(worker, employer) || FactionManager.IsHostile(employer, worker)) return false;''','''        static Stat Injured(Entity worker)
        {
            var hp = worker?.GetStat("Hitpoints");
            return hp != null && hp.Value > 0 && hp.Value < hp.Max && hp.BaseValue < hp.Max ? hp : null;
        }

        internal static bool TryEat(Entity worker, Entity employer, Zone zone)
        {
            bool Allowed() => worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))
                && !FactionManager.IsHostile(worker, employer) && !FactionManager.IsHostile(employer, worker);
            if (Injured(worker) is not { } hp || employer == null || !Allowed()) return false;''')
sub('permission.Worker != worker.ID || !AtStop','permission.Worker != worker.ID || !string.IsNullOrEmpty(permission.Pickup) || !AtStop')
sub('food, permission, hp)', 'food, permission, hp, Allowed)')
sub('Entity food, Permit permit, Stat hp)','Entity food, Permit permit, Stat hp, Func<bool> allowed)')
sub('                    && worker.Parts.OfType<IAcceptsWorkCrewCare>().Any(role => role.AcceptsCareFrom(employer, zone))','                    && allowed()')
sub('if (zone.GetEntityCell(worker)?.IsVisible == true)','if (zone.GetEntityCell(worker)?.ShowsOccupant(worker) == true)')
mc.write_text(s)
s=pc.read_text()
sub('string guard = plan.RequireLoadingGuard', '''key += PorterMealCache.Terms(seller, plan, zone, out string serving);
                string guard = plan.RequireLoadingGuard''')
sub('const string payment = "No fee. Pay ready at pickup. Your box, Ressa or cutters\' notice.";','string payment = "No fee. Pay ready at pickup. Your box, Ressa or cutters\' notice." + serving;')
sub('            string walkKey = bits.Length', '''            key += PorterMealCache.Terms(seller, plan, zone, out _);
            string walkKey = bits.Length''')
sub('            var mark = new LocalPorterReservationPart { Ledger = ParentEntity, OrderID = command };','''            PorterMealCache.Bind(seller, Buyer, plan, zone, command, tx);
            var mark = new LocalPorterReservationPart { Ledger = ParentEntity, OrderID = command };''')
sub('            var box = Box; var mark = OwnMark();','''            var box = Box; var mark = OwnMark();
            PorterMealCache.Release(box, OrderID, tx);''')
sub('''                if (!FitsWhileLoaded()) return true;
            }
            if (HasDoorVisit''','''                if (!FitsWhileLoaded()) return true;
                bool AtPaidStop() => Phase == PeatClayOrderPhase.Returning && CurrentAccount(zone) && CarryingBoth()
                    && zone.GetEntityCell(Buyer) == Landing(zone) && LocalPorterPart.CanDoLocalWork(Buyer, zone)
                    && PayoutBoxPlacement == FieldPickupPlanPart.Placement(Box, zone);
                if (PorterMealCache.TryPickupServing(Buyer, Seller, Box, zone, OrderID, AtPaidStop)) return true;
            }
            if (HasDoorVisit''')
sub('            var previous = Phase;\n            tx.Do(() => Phase = PeatClayOrderPhase.Lost;', '            var previous = Phase;\n            tx.Do(() => Phase = PeatClayOrderPhase.Lost;') if False else None
sub('            var previous = Phase;\n            tx.Do(() => Phase = PeatClayOrderPhase.Lost,', '''            PorterMealCache.Release(Box, OrderID, tx);
            var previous = Phase;
            tx.Do(() => Phase = PeatClayOrderPhase.Lost,''')
pc.write_text(s)
