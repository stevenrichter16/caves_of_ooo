import json, re
C='/Users/steven/coo-verification/clone'
def patch(rel, old, new, count=1):
    p=f'{C}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
# names (surgical splices, parse-validated)
for q,name in (('MessageForHermit','A Message for the Hermit'),('ClearTheWarren','The Warren Beneath'),('HiddenShrine','The Hidden Shrine')):
    rel=f'Assets/Resources/Content/Data/Storylets/{q}.json'
    patch(rel, '      "Quest": {\n        "Accomplishment"', '      "Quest": {\n        "Name": "%s",\n        "Accomplishment"' % name)
    assert json.load(open(f'{C}/{rel}'))['Storylets'][0]['Quest']['Name']==name
# COMPLETED lists closures outside the quest layer
patch('Assets/Scripts/Presentation/Rendering/QuestLogStateBuilder.cs', '''            foreach (var id in completedSet)
                completed.Add(StoryletPart.QuestDisplayName(id));
''', '''            foreach (var id in completedSet)
                completed.Add(StoryletPart.QuestDisplayName(id));
            // B.1 (Docs/BREADTH-PASS.md): acts closed outside the quest layer (regional
            // requests) are listed by title; the closure line below already counts them.
            var completedIds = new HashSet<string>(completedSet);
            foreach (var e in part.Ledger.Values)
                if (e.State == ClosureState.Closed && !completedIds.Contains(e.QuestId))
                    completed.Add(StoryletPart.ClosureTitle(e));
''')
# the cell description never names the player
patch('Assets/Scripts/Gameplay/Interaction/WorldInteractionSystem.cs', '''            foreach (var e in cell.Occupants)
            {
                if (e == null) continue;
                if (IsTerrain(e))
                {
                    if (topTerrain == null || RenderLayer(e) >= RenderLayer(topTerrain)) topTerrain = e;''', '''            foreach (var e in cell.Occupants)
            {
                if (e == null) continue;
                // B.1 (Docs/BREADTH-PASS.md): the player is the one looking, never the thing
                // described — a title on your own cell names what is underfoot, not "you".
                if (e.HasTag("Player")) continue;
                if (IsTerrain(e))
                {
                    if (topTerrain == null || RenderLayer(e) >= RenderLayer(topTerrain)) topTerrain = e;''')
# test isolation: the storylet registry is static; leave it reset
for rel in ['Assets/Tests/EditMode/Gameplay/Storylets/%s.cs' % f for f in ('QuestCandyTaxDialogueTests','QuestDispatchTests','MarcelineQuestDialogueTests','QuestStrongmanDialogueTests','QuestActionTests','QuestDeliverDialogueTests','QuestPredicateTests')]+['Assets/Tests/EditMode/Presentation/Rendering/QuestLogStateBuilderTests.cs']:
    p=f'{C}/{rel}'; s=open(p).read()
    m=re.search(r'public void TearDown\(\)\n(\s*)\{\n', s); assert m, rel
    indent=m.group(1)+'    '
    s=s[:m.end()]+f'{indent}StoryletRegistry.Reset(); // B.1: a test-only registry must not outlive this class (Docs/BREADTH-PASS.md)\n'+s[m.end():]
    open(p,'w').write(s); print('reset on teardown:', rel.split('/')[-1])
print('B.1 applied')
