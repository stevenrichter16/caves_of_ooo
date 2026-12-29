from pathlib import Path
d=Path(__file__).parent
for path,token,extra in [('AI/FactionAITests.cs','        [Test]\n        public void PlayerReputation_Modify_ChangesRep','standing-tests'),('Concerns/H1OathTests.cs','        [Test] public void ARefusedGiftStaysUnpaidUntilTheHostHasRoom','gift-tests')]:
 p=Path('Assets/Tests/EditMode/Gameplay')/path
 s=p.read_text();assert token in s
 p.write_text(s.replace(token,(d/(extra+'.txt')).read_text()+token))
