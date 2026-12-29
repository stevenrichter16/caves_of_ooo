import hashlib,json,subprocess,sys
from pathlib import Path
run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
support=Path('/Users/steven/Library/Application Support')
roots=(support/'DefaultCompany/caves-of-ooo',support/'com.DefaultCompany.2D-URP')
def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest() if file.is_file() else None
def manifest():
    raw=subprocess.check_output(['git','diff','HEAD','--name-only','-z'],cwd=repo)
    owned={'Assets/Scripts/Gameplay/World/DryBranchSite.cs.meta', 'Docs/WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md', 'Assets/Scripts/Gameplay/Items/HarvestablePart.cs', 'Assets/Scripts/Presentation/Rendering/FlatPixelFallbackCatalog.cs', 'Assets/Tests/EditMode/Gameplay/Preparation/CuttingToolGuideTests.cs', 'Docs/MACHINE-SYSTEMS-EXECUTION-PLAN.md', 'Docs/WEATHER-AND-SEASONAL-TOOL-USES.md', 'Assets/Scripts/Gameplay/Preparation/CuttingToolPart.cs', 'Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs', 'Assets/Scripts/Gameplay/World/DryBranchSite.cs', 'Docs/MACHINE-SYSTEMS-DESIGN.md', 'Assets/Tests/EditMode/Gameplay/World/GleanersFieldworkGenerationTests.cs', 'Assets/Scripts/Presentation/Rendering/ZoneRenderer.cs', 'Assets/Resources/Content/Blueprints/Objects.json'}
    paths=[name for name in raw.decode().split('\0') if name and name not in owned]
    return {'quick':{str(f):sha(f) for root in roots for f in root.rglob('Quick.*') if f.is_file()},
            'tracked':{name:sha(repo/name) for name in paths}}
current=manifest()
target=run/'guard-before.json'
if len(sys.argv)>1:
    original=json.loads(target.read_text())
    result={}
    for key,group in current.items():
        changed=[name for name in original[key].keys()|group.keys() if original[key].get(name)!=group.get(name)]
        result[key]={'count':len(group),'changed':changed}
    (run/'guard-after.json').write_text(json.dumps(result,indent=2)+'\n')
    print(json.dumps(result))
    if any(group['changed'] for group in result.values()): raise SystemExit(1)
else:
    target.write_text(json.dumps(current,indent=2)+'\n')
    print({key:len(group) for key,group in current.items()})
