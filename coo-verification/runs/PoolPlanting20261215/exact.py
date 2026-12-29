from pathlib import Path
base=Path('Assets/Scripts/Gameplay/Items')
p=base/'AcidRinseActions.cs'
s=p.read_text().replace('using System.Runtime.CompilerServices;','using static CavesOfOoo.Core.WaterTransferActions;')
i=s.index('        sealed class Token');j=s.index('        public static bool IsCommand',i)
tokens=s[i:j].replace('static string Identity(', 'internal static string Identity(')
s=s[:i]+s[j:]
s=s.replace('oldWet.Moisture - oldMoisture); }))','oldWet.Moisture - oldMoisture); }, tx.AfterCommit))')
assert '}, tx.AfterCommit))' in s
s=s.replace('string choice = title + " (1 each)"','string choice = title + " (1 each)"')
s=s.replace('"Use 1 water each from " + pair + ". " + effect','"Take 1 water from each of these vessels. " + pair + ". " + effect')
s=s.replace('string pair = singles[Math.Min(i, index)].Name + " + " + singles[Math.Max(i, index)].Name;', 'string pair = singles[Math.Min(i, index)].Name + " and " + singles[Math.Max(i, index)].Name;')
s=s.replace('"Take 1 water from each of these vessels. " + pair + ". " + effect','"Use 1 water from each vessel (" + pair + "). " + effect')
p.write_text(s)
p=base/'WaterTransferActions.cs';s=p.read_text().replace('using System.Linq;','using System.Linq;\nusing System.Runtime.CompilerServices;')
i=s.index('        internal static bool IsCommand')
s=s[:i]+'''        // Quotes live only as long as a menu. A replacement part with the same saved ID is a new choice.
'''+tokens+'''
        static string Stamp(Entity item, int units, int capacity)
        {
            var vessel = (Part)item.GetPart<WaterskinPart>() ?? item.GetPart<LiquidVesselPart>();
            return FormattableString.Invariant($"{Identity(item)}:{Identity(vessel)}:{Uri.EscapeDataString(item.ID)}:{units}:{capacity}");
        }
        static string TransferQuote(Entity actor, Zone zone, string from, Entity target, int units, int capacity)
            => Prefix + Identity(actor) + "|" + Identity(zone) + "|" + from + "|" + Stamp(target, units, capacity)
                + "|" + Uri.EscapeDataString(target.ID);

'''+s[i:]
s=s.replace('out int amount, out _) || amount == 0) return;', 'out int amount, out int sourceCapacity) || amount == 0) return;')
s=s.replace('            foreach (var receiver in NameVessels(receivers))','            if (receivers.Count == 0) return;\n            string from = Stamp(source, amount, sourceCapacity);\n            foreach (var receiver in NameVessels(receivers))')
s=s.replace('Prefix + Uri.EscapeDataString(receiver.Vessel.ID),','TransferQuote(actor, zone, from, receiver.Vessel, before, cap),')
s=s.replace('var fields = command.Split(\'|\'); if (fields.Length != 2)', '''// Immediate engine callers can still transfer by exact ID. Player menus always supply the full quote.
            var fields = command.Split('|');
            if (fields.Length != 2 && fields.Length != 6)''')
s=s.replace('WorldResourceActions.ExactCarried(actor, fields[1])','WorldResourceActions.ExactCarried(actor, fields[fields.Length - 1])')
s=s.replace('Vessel(actor, source, out int from, out _)','Vessel(actor, source, out int from, out int sourceCapacity)')
s=s.replace('            bool own = tx == null;', '''            if (fields.Length == 6 && command != TransferQuote(actor, zone, Stamp(source, from, sourceCapacity), target, to, cap))
                return WorldResourceActions.Reject(actor, source, command, "changed_water_transfer");
            bool own = tx == null;''')
s=s.replace('                Vessel(actor,source,out _,out int sourceCapacity);\n','')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/FiftyWorldLiquidTests.cs')
s=p.read_text().replace('a.Command == "TransferWater|" + Id(to)', 'a.Command.EndsWith("|" + Id(to), StringComparison.Ordinal)')
p.write_text(s)
