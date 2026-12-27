using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Saved vocabulary. Extend at the end. Text is captured while the event is
    // observable. No entity, blueprint, effect or simulation query survives here.
    public enum CombatChange : byte
    {
        Strike, Miss, Parry, Block, Damage, Healing, Death, Applied, Spent, Ended,
        Resistance, Move, Ground, Payoff, Cost, Throw, Landing, Detail, Counter, LostTurn, Contact, Accuracy
    }

    public readonly struct CombatFact
    {
        public readonly CombatChange Kind;
        public readonly string Subject, Text;
        public readonly int Before, After, Origin;

        internal CombatFact(CombatChange kind, string subject, string text, int before, int after, int origin)
        {
            Kind = kind;
            Subject = subject ?? "";
            Text = text ?? "";
            Before = before;
            After = after;
            Origin = origin;
        }
    }

    public sealed class CombatInteraction
    {
        public int Number { get; }
        public int Tick { get; }
        public string Title { get; }
        public string Location { get; }
        public string Power { get; }
        public IReadOnlyList<CombatFact> Facts { get; }

        internal CombatInteraction(int number, int tick, string title, string location, string power, List<CombatFact> facts)
        {
            Number = number;
            Tick = tick;
            Title = title;
            Location = location;
            Power = power;
            Facts = facts.AsReadOnly();
        }
    }

    /// <summary>One synchronous action owns the consequences it actually caused.
    /// Open before dispatching reactions. Commit on exit, after deaths and counters.
    /// Unlike World messages, repeated actions never coalesce.</summary>
    public static partial class CombatHistory
    {
        private static List<CombatInteraction> records = new();
        public static int Count => records.Count;
        public static int LastWorldLine { get; private set; }
        public static int Generation { get; private set; }
        internal static int LastFatalHit()
        {
            for (int i = Count - 1; i >= 0; i--)
                foreach (var fact in records[i].Facts)
                    if (fact.Kind == CombatChange.Death && fact.Subject == "You") return i;
            return Count - 1;
        }
        public static CombatInteraction At(int index) => index >= 0 && index < Count ? records[index] : null;

        [ThreadStatic] static ActionRecord pending;
        [ThreadStatic] internal static Effect Ticking;

        internal sealed class ActionRecord : IDisposable
        {
            internal readonly string Title, Location;
            internal string Power = "";
            // Only the in-flight command keeps the user. A reply or an extra
            // attack can have a different source from the action it interrupts.
            internal Entity SkillUser;
            internal string SkillName;
            internal string SpellCaster;
            internal Dictionary<Entity, string> SpellTargets;
            internal string SpellRecipient, FirstContact;
            internal readonly int Tick, Session;
            internal readonly List<CombatFact> Facts = new();
            internal readonly List<Effect> Origins = new();
            internal HashSet<(Cell cell, string layer)> Ground;

            internal ActionRecord(string name, Entity actor)
            {
                Title = name;
                var cell = actor?.SpatialZone?.GetEntityCell(actor);
                Location = cell?.IsVisible == true && Seen(actor) ? Place(cell) : "";
                Tick = MessageLog.TickProvider?.Invoke() ?? 0;
                Session = Generation;
            }

            public void Dispose()
            {
                if (pending != this) return;
                pending = null;
                if (Session != Generation || Facts.Count == 0) return;
                var record = new CombatInteraction(Count + 1, Tick, Title, Location, Power, Facts);
                records.Add(record);
                LastWorldLine = MessageLog.Count;
                foreach (var effect in Origins)
                {
                    if (effect.HistoryGeneration != Generation)
                    {
                        effect.HistoryOrigins = null;
                        effect.HistoryGeneration = Generation;
                    }
                    var list = effect.HistoryOrigins ??= new List<int>(1);
                    if (list.Count == 0 || list[list.Count - 1] != record.Number) list.Add(record.Number);
                }
            }
        }

        internal static bool HasFacts => Active && pending.Facts.Count != 0;
        internal static bool Active => pending != null && MessageLog.Observed;
        internal static bool Seen(Entity e) => e != null && MessageLog.Observed &&
            (e.HasTag("Player") || (MessageLog.CanObserve(e) && !MessageLog.HiddenFromTraveler(e, e.SpatialZone)));
        internal static string Name(Entity e, Entity other = null)
        {
            if (e == null) return "Something";
            if (e.HasTag("Player")) return "You";
            if (!Seen(e)) return "Something";
            if (pending?.SpellTargets != null && pending.SpellTargets.TryGetValue(e, out string contact))
                return contact;
            if (other == null && e.HasTag("Creature") && e.SpatialZone != null)
                return MessageLog.LandingName(e, e.SpatialZone.GetEntityCell(e)) ?? e.GetDisplayName();
            return MessageLog.CombatName(e, other, e.SpatialZone);
        }
        internal static string Capital(string text) => string.IsNullOrEmpty(text) ? "" :
            char.ToUpperInvariant(text[0]) + text.Substring(1);

        internal static ActionRecord Begin(string title, Entity actor = null)
        {
            if (pending != null || !MessageLog.Observed) return null;
            return pending = new ActionRecord(Capital(title), actor);
        }

        internal static ActionRecord Skill(Entity actor, CavesOfOoo.Skills.BaseSkillPart skill)
        {
            if (pending != null || !Seen(actor)) return null;
            string label = skill.DisplayName;
            var record = Begin((actor.HasTag("Player") ? "Your " : Name(actor) + "'s ") + label, actor);
            record.SkillUser = actor;
            record.SkillName = label;
            if (skill is CavesOfOoo.Skills.SpellSkillPart)
                record.SpellCaster = Capital(Name(actor));
            record.Power = skill.Name ?? "";
            return record;
        }

        // Only spell resolvers know the direct targets. A later reaction,
        // reflected damage or healing the caster must not redirect a cast.
        internal static void SpellTarget(Entity caster, Entity target)
        {
            if (!Active || pending.SpellCaster == null || pending.SkillUser != caster ||
                target == caster || !Seen(target)) return;
            var contacts = pending.SpellTargets ??= new Dictionary<Entity, string>();
            if (contacts.ContainsKey(target)) return;

            // Retain the visible position before damage or a shove. Identical
            // creatures can stand in a line and take different amounts.
            string name = Name(target, caster);
            string label = name;
            var cell = target.SpatialZone?.GetEntityCell(target);
            if (!target.HasTag("Player") && cell != null && cell.ShowsOccupant(target))
                label += " (" + cell.X + "," + cell.Y + ")";
            contacts.Add(target, label);
            if (contacts.Count == 1)
            {
                pending.FirstContact = label;
                pending.SpellRecipient = name;
            }
            else pending.SpellRecipient = "multiple targets";
        }

        // One visible cast caption in the existing contact vocabulary. Keep
        // the original action title for effect sources and old save readers.
        internal const string CastPrefix = "Cast    ";
        internal static void SpellCommitted(Entity caster, CavesOfOoo.Skills.SpellSkillPart spell)
        {
            if (!Active || pending.SkillUser != caster || pending.SpellCaster == null ||
                pending.Power != spell.Name || pending.Facts.Count == 0 && pending.SpellRecipient == null) return;
            // A single target is already unambiguous in the heading.
            if (pending.SpellTargets?.Count == 1 && pending.FirstContact != pending.SpellRecipient)
                for (int i = 0; i < pending.Facts.Count; i++)
                {
                    var fact = pending.Facts[i];
                    if (fact.Subject == pending.FirstContact)
                        pending.Facts[i] = new CombatFact(fact.Kind, pending.SpellRecipient, fact.Text,
                            fact.Before, fact.After, fact.Origin);
                }
            string target = pending.SpellRecipient == "You" ? "you" : pending.SpellRecipient;
            string caption = pending.SpellCaster + (target != null ?
                " -> " + target : caster.HasTag("Player") ? " cast" : " casts");
            pending.Facts.Insert(0, new CombatFact(CombatChange.Contact, pending.SkillName,
                CastPrefix + caption, 0, 0, 0));
        }

        internal static ActionRecord Attack(Entity actor, Entity target)
        {
            if (pending != null || (!Seen(actor) && !Seen(target))) return null;
            return Begin(Name(actor, target) + (actor.HasTag("Player") ? " attack " : " attacks ") +
                         (target.HasTag("Player") ? "you" : Name(target, actor)), actor);
        }

        internal static void Add(CombatChange kind, string text, string subject = "", int before = 0, int after = 0, int origin = 0)
        {
            if (Active) pending.Facts.Add(new CombatFact(kind, subject, text, before, after, origin));
        }

        // Contacts carry the witnessed pair, even on a miss, parry or a
        // non-damaging move. Keep the original skill title for later wounds.
        // A rolled contact is followed immediately by its ordinary result.
        internal static void MeleeContact(Entity actor, Entity target, string result, string skill = null)
        {
            if (!Active || !Seen(actor) || !Seen(target)) return;
            if (skill == null && pending.SkillUser == actor) skill = pending.SkillName;
            if (string.IsNullOrEmpty(skill)) return;
            string pair = Capital(Name(actor, target)) + " -> " + (target.HasTag("Player") ? "you" : Name(target, actor));
            Add(CombatChange.Contact, result + "    " + pair, skill);
        }

        internal static void Strike(Entity actor, Entity victim, MeleeWeaponPart weapon, MeleeStrikeOrigin origin,
            CombatChange kind, string result, string action)
        {
            if (!Active || !Seen(actor) && !Seen(victim)) return;
            bool counter = origin == MeleeStrikeOrigin.ReactiveCounter;
            string piece = Seen(actor) && weapon?.ParentEntity != actor ? weapon?.ParentEntity?.GetDisplayName() : null;
            string target = victim.HasTag("Player") ? "you" : Name(victim, actor);
            if (counter) Add(CombatChange.Counter,
                Seen(actor) && !string.IsNullOrEmpty(action) ? action.Trim('(', ')') : "Counterattack", Name(actor, victim));
            string who = actor.HasTag("Player") ? "You" : Name(actor, victim);
            if (Seen(actor) && !counter && !string.IsNullOrEmpty(action))
                piece = action.Trim('[', ']', '(', ')');
            if (!Seen(victim)) Add(CombatChange.Contact, "Attacked an unseen target", who);
            else
            {
                // Vault enters through ordinary melee. Extra attacks keep
                // their own name even inside another skill's action.
                string skill = origin == MeleeStrikeOrigin.ExtraAttack ? piece :
                    pending.SkillUser == actor ? pending.SkillName :
                    origin == MeleeStrikeOrigin.ActiveAbility ? piece : null;
                if (!counter && !string.IsNullOrEmpty(skill) && Seen(actor))
                    Add(CombatChange.Contact, Capital(who) + " -> " + target, skill);
                bool you = actor.HasTag("Player");
                string line = kind switch
                {
                    CombatChange.Miss => who + (you ? " miss " : " misses ") + target,
                    CombatChange.Parry => Capital(target) + (victim.HasTag("Player") ? " parry " : " parries ") + (you ? "your attack" : "the attack"),
                    _ => result + "    " + who + " -> " + target
                };
                Add(kind, Capital(line), piece);
            }
        }

        internal static void Accuracy(Entity attacker, Entity defender, int roll, int total, int dodge)
        {
            if (!Active || !Seen(attacker) || !Seen(defender)) return;
            Add(CombatChange.Accuracy, "Rolled " + roll + "   /   " + total + " to hit vs " + dodge + " DV", "Accuracy");
        }

        internal static void Lost(Entity target, Entity source, int before, int after, string cause, int rolled)
        {
            if (!Active || !Seen(target) || before <= after) return;
            string name = Name(target, source);
            if (Ticking != null && Ticking.Owner == target) ExplainOrigins(Ticking, name);
            Add(CombatChange.Damage, cause, name, before, after);
            if (rolled > before - after)
                Add(CombatChange.Detail, rolled + " damage, limited to " + (before - after) + " HP remaining", name);
        }

        internal static void Healed(Entity target, int restored, string cause)
        {
            if (!Active || !Seen(target)) return;
            int after = target.GetStat("Hitpoints")?.BaseValue ?? 0;
            Add(CombatChange.Healing, cause, Name(target), after - restored, after);
        }

        // Food and drinks can heal before the surrounding inventory command
        // settles. Snapshot effective HP now, and publish only after payment.
        internal static void HealingItem(Entity actor, Entity item, string verb, int before, int after,
            Inventory.InventoryTransaction transaction, Effect cleared = null)
        {
            if (!actor.HasTag("Player") || !Seen(actor)) return;
            string name = item?.GetPart<RenderPart>()?.DisplayName;
            string title = string.IsNullOrWhiteSpace(name) ? "Your healing item" : "You " + verb + " " + name;
            int session = Generation;
            void Report()
            {
                if (session != Generation) return;
                using var dose = Begin(title, actor);
                Add(CombatChange.Healing, "", "You", before, after);
                if (cleared != null)
                {
                    Add(CombatChange.Ended, Capital(cleared.DisplayName) + " ended", "You");
                    ExplainOrigins(cleared, "You");
                }
            }
            if (transaction == null) Report();
            else transaction.AfterCommit(Report);
        }

        internal static void ExplainOrigins(Effect effect, string subject)
        {
            if (effect.HistoryGeneration != Generation || effect.HistoryOrigins == null) return;
            bool first = true;
            foreach (int number in effect.HistoryOrigins)
            {
                var entry = At(number - 1);
                if (entry != null) Add(CombatChange.Detail,
                    (first ? "Source    " : "Changed by    ") + entry.Title, subject, origin: number);
                first = false;
            }
        }

        internal static float Strength(Effect effect) => effect switch
        {
            FrozenEffect frozen => frozen.Cold,
            WetEffect wet => wet.Moisture,
            ElectrifiedEffect electric => electric.Charge,
            _ => 0
        };

        internal enum StatusChange { New, Longer, Stronger }

        internal static void Status(Entity owner, Effect effect, StatusChange change, int priorArmor = -1)
        {
            if (!Seen(owner) || effect.Duration == 0 || effect.Owner != owner) return;
            // A visibly acquired mark can later explain a spell, even if it came
            // from crossing water outside combat. Avoid logging passive upkeep.
            bool mark = effect is WetEffect or FrozenEffect or BurningEffect or BleedingEffect
                or ElectrifiedEffect or PoisonedEffect or ParalyzedEffect or StunnedEffect or AcidicEffect;
            if (!mark && (!Active || effect.IsOfTypes(Effect.TYPE_EQUIPMENT))) return;
            string subject = Name(owner);
            string label = Capital(effect.DisplayName);
            using var standalone = Begin(subject + "  /  " + label, owner);
            if (!Active) return;
            string duration = effect.Duration == 1 ? "1 turn" : effect.Duration > 1 ? effect.Duration + " turns" : "";
            string detail = label + (change == StatusChange.Stronger ? " strengthened" : "");
            if (change == StatusChange.Longer)
                detail = (effect is PoisonedEffect ? "Poison" : label) + " extended" +
                    (duration.Length > 0 ? " to " + duration : " indefinitely");
            else if (duration.Length > 0)
                detail += " (" + duration + ")";
            bool noArmor = effect is ShatterArmorEffect && priorArmor == 0;
            if (noArmor) detail += "  /  Already at zero armor";
            Add(noArmor ? CombatChange.Detail : CombatChange.Applied, detail, subject);
            pending.Origins.Add(effect);
        }

        internal static void Restore(List<CombatInteraction> saved)
        {
            records = saved ?? new List<CombatInteraction>();
            LastWorldLine = MessageLog.Count;
            pending = null;
            Ticking = null;
            unchecked { Generation++; }
        }
    }
}
