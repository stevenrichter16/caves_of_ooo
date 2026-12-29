from pathlib import Path
import sys
t,m=map(Path,sys.argv[1:]);a=t.read_text()
a=a.replace('        private static bool Available(Entity actor, Entity item)','''        private static bool FreeToCure(Entity item)
            => !LocalPorterReservationPart.Blocks(item) && !item.HasEffect<FrozenEffect>();

        private static bool Available(Entity actor, Entity item)''').replace('                && !LocalPorterReservationPart.Blocks(item) && !item.HasEffect<FrozenEffect>();','                && FreeToCure(item);')
a=a.replace('            payment.WatchChangedOwners(tx);','''            payment.WatchChangedOwners(tx);
            // Staged payment can remove the ingredients from the pack. A late freeze or
            // porter reservation still vetoes the meal, even without another change of owner.
            tx.BeforeCommit(() => FreeToCure(fish) && FreeToCure(other) && FreeToCure(salt));''')
a=a.replace('string hint = "Use " + pair + " and 1 " + NameOf(salt) + ". Makes one 1 lb meal. No fire needed.";','string hint = "Pack " + pair + " with 1 " + NameOf(salt) + ". Makes 1 lb of salt-cured perch. No fire needed.";')
a=a.replace('''            if (kinds.Length == 0 || (kinds.Length == 1 && kinds[0].Length == 1 && Count(kinds[0][0]) < 2))
            {
                Offer(rows, kinds.FirstOrDefault()?.First(), null, salt, true);
                return;
            }''','''            int start = rows.Actions.Count;''')
a=a.replace('''                    Offer(rows, fish, kinds[j][0], salt, true);
            }''','''                    Offer(rows, fish, kinds[j][0], salt, true);
            }
            if (rows.Actions.Count == start)
                Offer(rows, kinds.Length == 0 ? null : kinds[0][0], null, salt, true);''')
assert a.count('FreeToCure')==5
t.write_text(a)
a=m.read_text().replace('guide.How.Add("From your pack, choose Salt on the salt or the fish. " + SaltCuring.Instructions);','guide.How.Add("Use 1 pale-salt from your pack to cure 2 fresh perch without a fire. Lake and cutlass perch both work.");')
m.write_text(a)
