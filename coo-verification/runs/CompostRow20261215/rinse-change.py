from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/AcidRinseActions.cs')
s=p.read_text().replace('using System.Globalization;', 'using System.Collections.Generic;\nusing System.Globalization;')
a=s.index('        internal static string UseSummary');b=s.index('        public static void AddActions',a)
s=s[:a]+'''        internal static string UseSummary => "Choose Rinse acid on the affected square or in your pack. Use 2 clean water from one vessel or 1 each from two.";
        public static string UseText => "Rinse yourself or a visible companion beside you. Two clean water remove up to "
            + MaximumAmount + " acid. Other conditions remain. The target gets wet, which conducts electricity.";

        // Only the last measure in a vessel needs a partner. Never dip into a fuller one as a side effect.
        static IEnumerable<(Entity Vessel, int Initial, int Capacity)> Singles(Entity actor, Zone zone)
        {
            foreach (var candidate in actor.GetPart<InventoryPart>().Objects)
                if (Source(actor, candidate, zone, out int amount, out int capacity, out _) && amount == 1)
                    yield return (candidate, amount, capacity);
        }

'''+s[b:]
s=s.replace('                if (!Recipient(actor, target, zone, out var coat)) continue;', '''                if (!target.HasTag("Creature") || target.GetEffect<LiquidCoveredEffect>() == null
                    || !Recipient(actor, target, zone, out var coat)) continue;''')
a=s.index('                actions.AddActionWithHint("RinseAcid"');b=s.index('        internal static bool TryAct',a)
s=s[:a]+'''                string title = "rinse acid from " + (target == actor ? "yourself" : target.GetDisplayName());
                string effect = $"Remove {Math.Min(MaximumAmount, coat.Amount)} of {coat.Amount} acid. "
                    + (target == actor ? "You" : "They") + " will get wet.";
                void AtTarget(InventoryAction row)
                {
                    if (target == actor) row.AtCell(origin.X, origin.Y);
                    else row.AtVisibleEntity(zone, target);
                    row.InGroup("rinse acid");
                }
                if (units >= WaterCost)
                {
                    AtTarget(actions.AddActionWithHint("RinseAcid", title + " (2 water)", command,
                        effect, priority: 30, time: ActionTime.OneAction));
                    continue;
                }

                var singles = WaterTransferActions.NameVessels(Singles(actor, zone)).ToList();
                if (singles.Count < 2)
                {
                    var blocked = actions.AddDisabled("RinseAcid", title, "more-clean-water",
                        "You need 1 more clean water. Refill this vessel or use one holding 2.", priority: 18);
                    // A fuller vessel already offers this action on the square.
                    if (!actor.GetPart<InventoryPart>().Objects.Any(other =>
                        Source(actor, other, zone, out int supply, out _, out _) && supply >= WaterCost))
                        AtTarget(blocked);
                    continue;
                }

                // Both flasks offer the same pair. Give it one name in either order so C shows it once.
                int index = singles.FindIndex(entry => entry.Vessel == item);
                if (index < 0) continue;
                for (int i = 0; i < singles.Count; i++)
                {
                    if (i == index) continue;
                    var other = singles[i];
                    string pair = singles[Math.Min(i, index)].Name + " + " + singles[Math.Max(i, index)].Name;
                    string choice = title + " (1 each)" + (singles.Count > 2 ? " " + pair : "");
                    string split = command + "|" + Escape(other.Vessel.ID) + "|" + SecondQuote(other.Vessel, other.Capacity);
                    var row = actions.AddActionWithHint("RinseAcid", choice, split,
                        "Use 1 water each from " + pair + ". " + effect, priority: 30, time: ActionTime.OneAction);
                    row.Shared = true;
                    AtTarget(row);
                }
            }
        }

        static Part Holder(Entity item) => (Part)item.GetPart<WaterskinPart>() ?? item.GetPart<LiquidVesselPart>();
        static string SecondQuote(Entity item, int capacity) => Identity(item) + ":" + Identity(Holder(item))
            + ":" + N(capacity) + ":" + Escape(item.BlueprintName);

        // One debit per exact physical vessel. A veto must not undo someone else's refill or change of liquid.
        static Func<bool> Debit(Entity actor, Entity item, int units, int cap, int cost, InventoryTransaction tx)
        {
            var vessel = Holder(item);
            var physics = item.GetPart<PhysicsPart>();
            var parts = item.Parts.ToArray();
            string id = Escape(item.ID), blueprint = item.BlueprintName;
            tx.Do(() => WaterTransferActions.SetUnits(item, units - cost), () => {
                if (vessel.ParentEntity != item || !item.Parts.Contains(vessel) || Holder(item) != vessel)
                { Diag.Record("event", "AcidRinseUndoVesselOwnerChanged", actor, item); return; }
                if (vessel is WaterskinPart skin)
                    skin.Charges = WaterQuantityUndo.Restore(skin.Charges, -cost, Math.Min(cap, Math.Max(0, skin.Capacity)));
                else if (vessel is LiquidVesselPart flask && (flask.LiquidId == "water"
                    || flask.Volume == 0 && string.IsNullOrEmpty(flask.LiquidId)))
                {
                    flask.Volume = WaterQuantityUndo.Restore(flask.Volume, -cost, Math.Min(cap, Math.Max(0, flask.Capacity)));
                    if (flask.Volume > 0) flask.LiquidId = "water";
                }
                else Diag.Record("event", "AcidRinseUndoLiquidChanged", actor, item);
            });
            return () => WorldResourceActions.ExactCarried(actor, id) == item && item.GetPart<PhysicsPart>() == physics
                && item.BlueprintName == blueprint && item.Parts.SequenceEqual(parts) && parts.All(p => p.ParentEntity == item)
                && Holder(item) == vessel && WaterTransferActions.Vessel(actor, item, out int now, out int capacity)
                && now == units - cost && capacity == cap;
        }

'''+s[b:]
s=s.replace('if (f.Length != 15 ||','if (f.Length != (units == 1 ? 17 : 15) ||')
s=s.replace('            if (!tx.TryClaimAction(actor)', '''            Entity second = null;
            int secondCapacity = 0;
            if (units == 1)
            {
                second = WorldResourceActions.ExactCarried(actor, f[15]);
                if (second == null || second == item
                    || !Source(actor, second, zone, out int supply, out secondCapacity, out _) || supply != 1
                    || SecondQuote(second, secondCapacity) != f[16])
                    return Reject(actor, item, "second-vessel-changed");
            }
            if (!tx.TryClaimAction(actor)''')
s=s.replace('|| !tx.TryClaim(target, actor, command))', '|| second != null && !tx.TryClaim(second, actor, command)\n                || !tx.TryClaim(target, actor, command))')
s=s.replace('var pack = actor.GetPart<InventoryPart>(); var physics = item.GetPart<PhysicsPart>(); var parts = item.Parts.ToArray();','var pack = actor.GetPart<InventoryPart>();')
s=s.replace('bool stagedWet = false; var skin = vessel as WaterskinPart; var flask = vessel as LiquidVesselPart;', '''bool stagedWet = false;
            var firstPaid = Debit(actor, item, units, cap, second == null ? WaterCost : 1, tx);
            var secondPaid = second == null ? null : Debit(actor, second, 1, secondCapacity, 1, tx);''')
a=s.index('                    && WorldResourceActions.ExactCarried(actor, f[4])');b=s.index('                    && WorldResourceActions.ExactGround',a)
s=s[:a]+'''                    && firstPaid() && (secondPaid == null || secondPaid())
'''+s[b:]
a=s.index('            tx.Do(() => WaterTransferActions.SetUnits',s.index('internal static bool TryAct'));b=s.index('            if (!Current(false))',a)
s=s[:a]+s[b:]
s=s.replace('|| units < WaterCost','|| units == 0').replace('vessel = (Part)item.GetPart<WaterskinPart>() ?? item.GetPart<LiquidVesselPart>(); return vessel != null;', '''vessel = Holder(item);
            return vessel != null && item.Parts.Count(p => p is WaterskinPart || p is LiquidVesselPart) == 1;''')
s=s.replace('". The recipient is wet; other conditions remain."', '(target == actor ? ". You are wet." : ". They are wet.")')
p.write_text(s)
