from pathlib import Path
d=Path(__file__).parent
s=(d.parent/'CombatCure20261216/driver-proof.cs').read_text()
s=s[:s.index('                else if (p[0]=="fog-case")')]+(d/'inject.txt').read_text()+s[s.index('                else if (p[0] == "tap")'):]
s=s.replace('    private IEnumerator Start()', '''    public sealed class TrialRefusal : CavesOfOoo.Core.Part {
        public override string Name=>"TrialBerserkRefusal";
        public override bool HandleEvent(CavesOfOoo.Core.GameEvent evt) => evt.ID!="BeforeApplyEffect" || !(evt.GetParameter<Effect>("Effect") is BerserkEffect);
    }
    private IEnumerator Start()''')
(d/'PlayHarnessKeyDriver.cs').write_text(s)
