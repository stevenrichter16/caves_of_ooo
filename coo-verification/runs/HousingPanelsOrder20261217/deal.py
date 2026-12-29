from pathlib import Path
import sys
p,m=map(Path,sys.argv[1:])
s=p.read_text().replace('using System.Collections.Generic;', 'using System.Collections.Generic;\nusing System.Linq;')
s=s.replace('            public Line(Entity item, int count) { Item = item; Count = count; }','''            internal readonly PieceLot Lot;
            public Line(Entity item, int count) : this(item, count, null) { }
            internal Line(Entity item, int count, PieceLot lot) { Item = item; Count = count; Lot = lot; }''')
i=s.index('        public Entity Player { get; }')
s=s[:i]+(m/'lot').read_text()+s[i:]
i=s.index('                GiveValue = (int)Math.Min')
s=s[:i]+'''                // A later CanBeTraded callback can have changed an earlier piece.
                foreach (var line in _deal.Takes)
                    if (line.Lot != null && !line.Lot.OfferedBy(trader, player, line.Item))
                        return Fail("lot_changed", "The selected pieces changed. Review the order again.");
'''+s[i:]
s=s.replace('                if (Tender == TenderKind.Drams && _deal.Gives.Count + _deal.Takes.Count == 1)','''                var summary = _deal.TakeSummary();
                if (Tender == TenderKind.Drams && _deal.Gives.Count + summary.Count == 1)''')
s=s.replace('var line = _deal.Gives.Count == 1 ? _deal.Gives[0] : _deal.Takes[0];','var line = _deal.Gives.Count == 1 ? _deal.Gives[0] : summary[0];')
s=s.replace('''                if (Tender == TenderKind.Drams && net != 0)''','''                if (summary.Count != _deal.Takes.Count)
                {
                    taken.Clear();
                    foreach (var line in summary) taken.Add(LineName(line));
                }
                if (Tender == TenderKind.Drams && net != 0)''')
a=s.index('                string name = line.Count > 1');z=s.index('                Entity moving',a)
method='''            static string LineName(BarterDeal.Line line)
                => line.Count > 1 && line.Lot != null ? $"{line.Count} × {line.Item.GetDisplayName(false)}"
                    : line.Count > 1 || line.Item.GetPart<StackerPart>() != null && line.Count != BarterDeal.Units(line.Item)
                        ? line.Count + " " + InventoryPart.GetUnitDisplayName(line.Item) : line.Item.GetDisplayName();

'''
s=s[:a]+'''                string name = LineName(line);
'''+s[z:]
i=s.index('            InventoryCommandResult Move(')
s=s[:i]+method+s[i:]
s=s.replace('                names.Add(name);','''                if (line.Lot != null) transaction.BeforeCommit(() => line.Lot.Matches(player, moving));
                names.Add(name);''')
p.write_text(s)
