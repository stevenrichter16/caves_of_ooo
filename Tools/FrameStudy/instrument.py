"""Insert timing scopes into a disposable project. Run only on a fresh copy."""
from pathlib import Path
import shutil, sys
tools = Path(__file__).resolve().parent
clone = Path(sys.argv[1]).resolve()
if not (clone/'.frame-study').is_file() or (clone/'.git').exists() or clone in tools.parents:
    raise SystemExit('Expected a disposable .frame-study project outside the checkout')
src = clone / 'Assets/Scripts'
render = src / 'Presentation/Rendering'
def patch(file, before, after):
    data = file.read_text()
    if before not in data:
        raise ValueError(f"Instrumentation point missing in {file}: {before}")
    file.write_text(data.replace(before, after))

def timer(section):
    return f'new global::FrameStudy.Sample(global::FrameStudy.Section.{section})'

# The seed is normally configurable only in editor audits.
patch(src/'Presentation/Bootstrap/GameBootstrap.cs', 'new OverworldZoneManager(_factory, NativeAuditBootstrapSettings.ResolveSeed())', 'new OverworldZoneManager(_factory, 65)')
zone = render/'ZoneRenderer.cs'
for file, category, marker, label in [
    (src/'Gameplay/Turns/TurnManager.cs', 'Turns','ProcessUntilPlayerTurn','Turns'),
    (src/'Presentation/Input/InputHandler.cs','Input','Update','Input'),
    *[(zone,'Zone',marker,label) for marker,label in [
        ('LateUpdate','Zone'),('RenderZone','Paint'),('ComputeFov','Fov'),('ComputeLightMap','Light'),
        ('RenderCells','BaseCells'),('RenderSidebar','Sidebar'),('RenderHotbar','Hotbar'),
        ('UpdateAmbientAnimations','Ambient')]]
]:
    patch(file, f'PerformanceMarkers.{category}.{marker}.Auto()',timer(label))
for name,section in [('rain','Rain'),('atmosphere','Air')]:
    call=f'_{name}.Present(CurrentZone, WorldClock.CurrentTick, seconds, worldPainted);'
    patch(zone,call,f'using ({timer(section)}) {call}')
patch(render/'EnvironmentSpriteRenderer.cs', 's_PostRenderMarker.Auto()',timer('Environment'))
shutil.copyfile(tools/'FrameStudy.cs',src/'FrameStudy.cs')
build = clone/'Assets/Editor/PlayHarnessBuild.cs'
shutil.copyfile(tools.parent/'PlayHarness/BuildOnly/PlayHarnessBuild.cs',build)
patch(build,'com.cavesofooo.playharness','com.cavesofooo.framestudy')
shutil.copyfile(tools/'ComparePaint.cs',src/'ComparePaint.cs')
