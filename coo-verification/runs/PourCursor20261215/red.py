from pathlib import Path
files=[Path(x) for x in (Path(__file__).parent/'owned').read_text().splitlines()]
def sub(p,a,b):
 s=p.read_text();assert s.count(a)==1,a;p.write_text(s.replace(a,b))
p=files[8];s=p.read_text();s=s[:s.index('                    int firstPour =')] + '''                    Assert.Greater(Array.IndexOf(commands, "pour_target"), 30);
                    Assert.AreEqual(1, commands.Count(command => command == "pour_target"));
                    Assert.False(commands.Any(command => command.StartsWith("PourLiquidVessel|") || command.StartsWith("PourOneLiquidVessel|")));
''' +s[s.index('                    for (int n = 1; n <= 30; n++)'):];p.write_text(s)
p=files[9];s=p.read_text();s=s[:s.index('                int pour=Array.FindIndex')] + '''                int pour = Array.FindIndex(actions, x => (string)Get(x,"Command") == "pour_target");
                Assert.GreaterOrEqual(pour, 0); Call(r.UI,"ExecuteItemAction",pour);
                Assert.False(r.UI.ConsumePendingEverydayTurn());
                var request = Call(r.UI, "ConsumePendingPour");
                Assert.AreSame(chosen.Item, Get(request, "Item"));
                var quote = (InventoryAction)Call(request, "QuoteAt", 11, 10, false);
                Assert.True(InventorySystem.ExecuteCommand(
                    new Core.Inventory.Commands.PerformInventoryActionCommand(chosen.Item, quote.Command), r.Player, r.Zone).Success);
''' + s[s.index('                Assert.AreEqual(1,chosen.Item.GetPart<LiquidVesselPart>'):];s=s.replace('                Assert.True(r.UI.ConsumePendingEverydayTurn()); Assert.False(r.UI.ConsumePendingEverydayTurn());\n                r.Open(); r.Tab(1); var groups','                Assert.False(r.UI.ConsumePendingEverydayTurn());\n                r.Open(); r.Tab(1); var groups');p.write_text(s)
p=files[10];p.write_text(p.read_text().replace('Pour or Pour one','Choose Pour, then aim'))
p=files[8];sub(p,'    public sealed class ProofingCoatInputTests', (Path(__file__).parent/'pourtests').read_text()+'\n    public sealed class ProofingCoatInputTests')
