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
patch(src/'Presentation/Bootstrap/GameBootstrap.cs', 'new OverworldZoneManager(_factory, NativeAuditBootstrapSettings.ResolveSeed())', 'new OverworldZoneManager(_factory, global::GroveDepthFilm.ViewSeed)')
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
shutil.copyfile(tools/'GroveDepthFilm.cs',src/'GroveDepthFilm.cs')
shutil.copyfile(tools/'GroveDepthFilm.Views.cs',src/'GroveDepthFilm.Views.cs')
# Only a disposable capture player can reveal an entire bank. Timings,
# walks and the standard camera still run with normal line of sight.
fov = 'FieldOfView.Compute(CurrentZone, playerCell.X, playerCell.Y, FovRadius);'
patch(zone, fov, fov + '\n                    if (global::GroveDepthFilm.Survey) global::GroveDepthFilm.Reveal(CurrentZone);')
shutil.copyfile(tools/'ComparePaint.cs',src/'ComparePaint.cs')

def method(file,signature,section,counter=''):
    opening = signature+'\n        {'
    patch(file,opening,opening+f'\n            {counter}using var frameScope = {timer(section)};')

method(render/'AnimatedEntityRenderer.cs','private void AdvanceViews(float deltaTime, int afflictionStep, float strideDelta)','Actors')
method(render/'AnimatedEntityRenderer.FlatPixel.cs','private void ReconcileFlatViews(bool flushRepaints)','Reconcile')
method(render/'EnvironmentSpriteRenderer.cs','private bool ResolveMaterial(Zone zone,int x,int y,out FlatPixelGreyboxCell flat,out string pool)','Catalog','global::FrameStudy.CatalogCount++; ')
method(render/'ZoneRenderer.FlatStep.cs','private bool TryPrepareFlatStep()','Step')
method(render/'PeatWorksFog.cs','internal void Present(Zone zone, HashSet<int> dirty = null)','Fog')
for label,marker in [('AttackCore','PerformMeleeAttack'),('Damage','ApplyDamage')]:
    patch(src/'Gameplay/Combat/CombatSystem.cs',f'PerformanceMarkers.Combat.{marker}.Auto()',timer(label))
patch(zone,'private void RenderCell(int x, int y)\n        {','private void RenderCell(int x, int y)\n        {\n            global::FrameStudy.BaseCount++;')

# Record GPU time only in the disposable standalone project.
patch(clone/'ProjectSettings/ProjectSettings.asset','enableFrameTimingStats: 0','enableFrameTimingStats: 1')
shutil.copyfile(tools/'TurnStudy.cs',src/'TurnStudy.cs')
method(render/'EnvironmentSpriteRenderer.NightLeaves.cs','private void ResolveCell(Zone zone,int x,int zoneY,Vector3Int pos)','Cell')
method(render/'EnvironmentSpriteRenderer.cs','private void PaintSurfaceLayer(Tilemap layer, Vector3Int pos, Tile tile, Color tint)','Surface')
method(render/'EnvironmentSpriteRenderer.UpperLevel.cs','private void PaintUpperFloor(HashSet<int> dirty)','Upper')
method(render/'AnimatedEntityRenderer.Melee.cs','private bool TryStartMeleeSwing(Entity attacker, Entity defender, Zone zone, EntityView view,\n            MeleeSequence blade = null)','Swing')
method(render/'BodySample.cs','internal bool Read(Sprite sprite)','BodyRead')
