"""Stage the same committed FrameStudy probe for both Sodden builds, outside Assets."""
from pathlib import Path
from subprocess import check_call
import sys
import shutil

here = Path(__file__).resolve().parent
if len(sys.argv)!=3:
    sys.exit('stage.py <commit> <closed disposable .frame-study clone>')
project = Path(sys.argv[2]).resolve()
check_call([sys.executable, here.parent/'Beating/stage.py',sys.argv[1],project])
src = project/'Assets/Scripts'
for file in here.glob("*.cs"):
    shutil.copyfile(file,src/file.name)

def change(file, before, after):
    text = file.read_text()
    if text.count(before)!=1:
        raise ValueError(f'Probe hook missing or ambiguous: {file} {before}')
    file.write_text(text.replace(before,after))

run=src/'BeatingRun.cs'
film=src/'BeatingFilm.cs'
trek=src/'BeatingTrek.cs'
change(project/'Assets/Editor/PlayHarnessBuild.cs','com.cavesofooo.beatingstudy','com.cavesofooo.soddenstudy')
change(run, '"COO_BEATING"','"COO_SODDEN"')
change(run, '"COO_BEATING_SEED"','"COO_SODDEN_SEED"')
change(run, '"Beating fog"', '"Peat Works fog"')
change(run, '"Salt haze"', '"Mist over peat"')
change(run, 'active desert fog', 'active fen fog')
for file,anchor,folder in [(run, '        if(BeatingRun.Block) throw', 'destination'),
                           (film, '        var takes=BeatingRun.Takes().ToList();', 'output')]:
    change(file,anchor,'        if (!SoddenCell.VerifyStart(input,'+folder+')) yield break;\n'+anchor)
# Entering a greatdew, striking a frog and dropping loot have independent
# wall-clock streams. Use the existing injections for paired runs. Keep
# the real probability gates, rolls, effects, turn lengths and drops.
change(run, '        foreach (var actor in zone.GetReadOnlyEntitiesWithPart<BrainPart>())',
       '''        GreatdewSnarePart.TestRng=new System.Random(unchecked(key*19+7));
        CausticSkinPart.TestRng=new System.Random(unchecked(key*23+11));
        LootDropSystem.Rng=new System.Random(unchecked(key*29+13));
        foreach (var actor in zone.GetReadOnlyEntitiesWithPart<BrainPart>())''')
change(run, 'actor.GetPart<BrainPart>().Rng=new System.Random(unchecked(key*2017+pos.X+80*pos.Y));',
       'GroveDepthFilm.PairWildlife(actor,pos,key);')
change(film,'BiomeType.Beating','BiomeType.Sodden')
change(film,"'G'=>Key.G,", "'T'=>Key.Tab, 'G'=>Key.G,")
# Capture at real gameplay speed even when the encoder is faster or slower.
# These clocks address only the recorded presenters. Inputs, tick payment and
# the ordinary (non-capturing) FrameStudy process remain on their own clocks.
change(film,'Time.captureFramerate=rate;', 'Time.captureFramerate=rate; SoddenClock.Begin(rate);')
change(film,'trace.WriteLine($"{i}', 'SoddenClock.Check(t.Name,i,length);\n            trace.WriteLine($"{i}')
for name in ('ZoneRenderer','EnvironmentSpriteRenderer.Brush','AfflictionPose','FlatThreatCueLayer',
             'AnimatedEntityRenderer','WorldAudioRuntime'):
    path=src/'Presentation/Rendering'/(name+'.cs')
    original=path.read_text()
    clock=original.replace('Time.unscaledTimeAsDouble','global::SoddenClock.Seconds').replace(
        'Time.unscaledTime','global::SoddenClock.Now').replace('Time.unscaledDeltaTime','global::SoddenClock.Delta')
    if clock==original or '.global::' in clock:raise ValueError('Review the offline clock for '+name)
    path.write_text(clock)
change(src/'Gameplay/Entities/LightSourceFlickerPart.cs', 'UpdateIntensityAt(Time.time);', 'UpdateIntensityAt(global::SoddenClock.Scaled);')
change(src/'Gameplay/Entities/LightSourceFlickerPart.cs', 'string id = ParentEntity.ID ?? "";', 'string id = global::SoddenClock.LampKey(ParentEntity);')
change(src/'Presentation/Rendering/AnimatedEntityRenderer.cs','StablePhase(entity?.ID ?? entity?.BlueprintName);',
       'StablePhase(global::SoddenClock.IdleKey(entity));')
# The static tile watch runs a separate 12 Hz wildlife performance.
# Align the actor's first observed phase too. Entity IDs vary between
# fresh lives. PoseKey falls back to that ID outside paired capture.
change(src/'Presentation/Rendering/FieldBehaviorArt.cs','FormationSelector.StableIndex(owner.ID, 65521)',
       'FormationSelector.StableIndex(global::SoddenClock.PoseKey(owner), 65521)')
change(src/'Presentation/Rendering/WoundedPose.cs','owner.ID?.GetHashCode()',
       'global::SoddenClock.PoseKey(owner)?.GetHashCode()')
# A dead frog or viper has ten approved poison falls and a persistent
# resting pose. Pair the existing shuffle only, never its outcome or damage.
change(src/'Presentation/Rendering/AnimatedEntityRenderer.Death.cs',
       'DeathVariants _deathVariants = new(System.Environment.TickCount);',
       'DeathVariants _deathVariants = new(System.Environment.GetEnvironmentVariable("COO_SYNC")=="1" ? global::BeatingRun.Seed : System.Environment.TickCount);')
change(src/'Presentation/Effects/HitStopController.cs', 'new WaitForSecondsRealtime(slice)', 'global::SoddenClock.Wait(slice)')
change(film,'if(Option("MAPS")=="1") InventoryOf(zone);',
       'if(Option("MAPS")=="1") InventoryOf(zone); PrepareSoddenWalk(zone,t);')
change(film,'if(key==\'G\')', 'if(actions && (i==0 || due || i==length-1)) ObserveWalk(t,i,key,zone,c);\n            if(key==\'G\')')
change(film, 'BeatingCompositionPlan.IsWildernessZone(zone.ZoneID) ? BeatingCompositionPlan',
       'zone.GeneratedMireHabitat && !SoddenDistrictPlan.IsSupportedZone(zone.ZoneID) && SoddenCompositionPlan.IsWildernessZone(zone.ZoneID) ? SoddenCompositionPlan')
change(film,'e.GetIntProperty(BeatingPassageBuilder.Surface)','e.GetIntProperty(SoddenCompositionPlan.ReedFormKey)')
change(film,'e.GetIntProperty(BeatingPassageBuilder.Trace)','(e.HasPart<BrainPart>()?1:0)')
change(film, r'approach\tactors', r'approach\tactors\tcoating')
change(film, '{items}");', r'{items}\t{SoddenCell.Coating(zone,c)}");')
change(film, 'if(design && Option("TREK")=="1") throw new ArgumentException("Use ordinary sight for the seam trace");',
       'if(((OverworldZoneManager)input.ZoneManager).WorldSeed!=ViewSeed) throw new InvalidOperationException("Wrong world seed");')
change(film, r'screen\tvisible',r'screen\tvisible\tupper')
change(film, r'\t{seen}");',r'\t{seen}\t{(z.UpperLayout==null ? 0 : z.UpperCells.Count(a=>a.Explored && a.IsVisible))}");')
change(film,'foreach(var cell in zone.Cells)\n            if(!cell.IsVisible',
       '''if(zone.Cells.Length!=Zone.Width*Zone.Height ||
            zone.UpperLayout!=null && zone.UpperCells.Count()!=zone.UpperLayout.Count)
            throw new InvalidOperationException("Invalid survey coverage");
        foreach(var cell in zone.Cells)
            if(!cell.IsVisible''')
change(trek,'if (zone!=place && k==0)', 'if(Survey) VerifyArtView(zone,t.Name);\n                if (zone!=place && k==0)')
change(trek,'foreach (string item in new[]{"ShadefanHood","RivetedPlate","TemperedLongSword"})',
       'foreach (string item in Option("KIT")=="1" ? new[]{"RivetedPlate","TemperedLongSword"} : Array.Empty<string>())')
change(trek, 'i<68;i++', 'i<(Option("KIT")=="1"?68:0);i++')
change(src/'Presentation/Rendering/EnvironmentSpriteRenderer.cs', 'if (afterDark && cell.IsVisible)\n                        WatchStand',
       '''if(global::BeatingRun.Block && !flat.Remembered && cell.IsVisible)
                        global::SoddenCell.Block(zone,cell,ref ground,ref detail,ref front,ref baseTint);
                    if (afterDark && cell.IsVisible)
                        WatchStand''')
change(film,r'visible\tupper");',r'visible\tupper\tfacing\tequipped");')
change(film,'a.Explored && a.IsVisible))}");',r'a.Explored && a.IsVisible))}\t{SoddenCell.Traveler(input.PlayerEntity)}");')
change(film,r'shade\toverhead");',r'shade\toverhead\tfacing\tequipped");')
change(film,'{ShadePart.CoversFromAbove(zone,c)}");',r'{ShadePart.CoversFromAbove(zone,c)}\t{SoddenCell.Traveler(input.PlayerEntity)}");')
# Development only. Optional counts distinguish a broad invalidation from a costly cell.
change(src/'Presentation/Rendering/ZoneRenderer.cs',
       'public void MarkCellDirty(int x, int y, string source)\n        {',
       '''public void MarkCellDirty(int x, int y, string source)
        {
            if (global::SoddenCell.CountDirty) global::SoddenCell.Dirty(source);''')
change(src/'FrameStudy.cs','rows[n,c++] = WorldClock.CurrentTick;', '''rows[n,c++] = WorldClock.CurrentTick;
            if (SoddenCell.CountDirty && n>0) SoddenCell.Report(phase);''')
# Compare the real uploads before a second paint with the reference arrays
# after it. An optional independent player can instead use full paints only.
render=src/'Presentation/Rendering'
change(render/'ZoneRenderer.cs','bool walking = _fullDirty && TryPrepareFlatStep();',
       '''if (_fullDirty && global::SoddenPaint.Full) { _nativeGeometryFullDirty=true; _groundResetRequired=true; }
                bool walking = _fullDirty && TryPrepareFlatStep();''')
change(src/'ComparePaint.cs','renderer.RenderZone();','SoddenPaint.Repaint(renderer,tag);')
flash=src/'Gameplay/Entities/DamageFlashPart.cs'
change(flash,'private int _flashFramesRemaining;', '''private int _flashFramesRemaining;
        internal int SoddenCount {get=>_flashFramesRemaining;set=>_flashFramesRemaining=value;}''')
change(render/'ZoneRenderer.FlatPixelPaint.cs','owner.FireEvent(renderEvent);',
       '''if(global::SoddenPaint.Compare) global::SoddenPaint.Submit(owner,renderEvent);
                else owner.FireEvent(renderEvent);''')
fen=render/'EnvironmentSpriteRenderer.Sodden.cs'
upload='if(bank) return null;'
if fen.exists():
    change(fen,'readonly Color32[] cells = new Color32','internal readonly Color32[] cells = new Color32')
    upload='if(bank) return !PaintingFen ? null : real ? shores.Bank.GetPixels32() : shores.cells;'
change(render/'EnvironmentSpriteRenderer.Wind.cs','Texture2D windMask;',f'''Texture2D windMask;
        internal Color32[] SoddenPixels(bool real,bool bank)
        {{
            {upload}
            return !windMask ? null : real ? windMask.GetPixels32() : windArt;
        }}''')
# Optional instrumented builds localize spikes. Leave the release comparison
# with the standard timing scopes, not nested per-cell stopwatches.
import os
if os.getenv('COO_COSTS')=='1':
    render=src/'Presentation/Rendering'
    game=src/'Gameplay'
    inputFile=src/'Presentation/Input/InputHandler.cs'
    turns=game/'Turns/TurnManager.cs'
    zone=render/'ZoneRenderer.cs'
    tiles=game/'World/Map/ZoneTileStateSystem.cs'
    env=render/'EnvironmentSpriteRenderer.cs'
    sections=[]
    def timer(name):
        sections.append(name)
        return f'new global::FrameStudy.Sample(global::FrameStudy.Section.{name})'
    def method(file,signature,name):
        hook=signature+'\n        {'
        change(file,hook,hook+f'\n            using var cost{name}={timer(name)};')
    def around(file,statement,name):
        change(file,statement,f'using ({timer(name)}) {statement}')
    method(inputFile,'private void ExecuteMovementStep(int dx, int dy)','Execute')
    method(inputFile,'bool resumeBlocked = false)','Payment')
    method(turns,'public void EndTurn(Entity actor, Zone zone = null)','PayTurn')
    method(turns,'public Entity Tick()','TurnTick')
    around(turns,'actor.FireEventAndRelease(turnEvent);','Npc')
    around(inputFile,'MaterialSimSystem.TickMaterialEntities(paidZone);','MaterialSim')
    around(inputFile,'ZoneTileStateSystem.OnPlayerTurnEnd(paidZone);','Liquid')
    around(inputFile,'ReedNurseryPart.OnPlayerTurnEnd(paidZone, paidTurns);','Nursery')
    around(tiles,'SeedTerrainSources(zone);','Renew')
    around(tiles,'ResolveWorld(zone);','Reactions')
    around(tiles,'zone.TileState.Tick();','TileTick')
    method(zone,'public void MarkCellDirty(int x, int y, string source)','Dirty')
    method(zone,'private void RefreshWorldLights()','RefreshLights')
    method(zone,'private void RenderCell(int x, int y)','RenderCell')
    method(env,'internal bool RetainsPool(Zone zone,int x,int y)','Retain')
    method(render/'PeatWorksPalette.cs','internal void SetLight(int step)','SkySheet')
    method(render/'EnvironmentSpriteRenderer.Wind.cs','internal void ObserveWind(Zone zone, Vector2 direction, bool rain, uint seed, float time)','Breeze')
    if 'internal void ShiftFenLight(' in (render/'PeatWorksPalette.cs').read_text():
        method(render/'PeatWorksPalette.cs','internal void ShiftFenLight(int step)','MixSky')
        method(render/'PeatWorksPalette.cs','internal void FlushLight()','UploadSky')
    stepFile=render/'ZoneRenderer.FlatStep.cs'
    change(stepFile,'_tintOnly.Clear();','''if(global::SoddenCell.CountDirty) foreach(int k in _dirtyCells)
            {
                var c=CurrentZone.GetCell(k%Zone.Width,k/Zone.Width);
                global::SoddenCell.Dirty("init"+FlatPixelGreyboxCatalog.VisibleOwner(CurrentZone,c)?.BlueprintName);
            }
            _tintOnly.Clear();''')
    change(stepFile,'if (!prior.SameSurface(current)) _dirtyCells.Add(key);','''if (!prior.SameSurface(current))
                {
                    _dirtyCells.Add(key);
                    if(global::SoddenCell.CountDirty) global::SoddenCell.Dirty("owner");
                }''')
    change(stepFile,'// A flickering lamp paints','''if(global::SoddenCell.CountDirty) global::SoddenCell.Dirty("tint"+FlatPixelGreyboxCatalog.VisibleOwner(CurrentZone,cell)?.BlueprintName);
                    // A flickering lamp paints''')
    method(game/'AI/FindPath.cs','Func<Cell,bool> canContact,Func<int,int,bool> canEnter,WalkLevel goalLevel,Func<Cell,bool> canEnterCell)','Path')
    method(game/'AI/BrainPart.cs','private bool HandleTakeTurn()','Brain')
    method(render/'RegionalAtmosphere.cs','void Observe()','Weather')
    method(render/'RegionalAtmosphere.cs','void ObserveSource(Cell cell, Entity owner, int key, ref Color32 sample)','Source')
    method(render/'RegionalRain.cs','bool RefreshSurfaces()','RainSurface')
    method(game/'Materials/ThermalPart.cs','private bool HandleEndTurn(GameEvent e)','Temperature')
    method(game/'Materials/MaterialReactionResolver.cs','public static void EvaluateReactions(Entity entity, Zone zone, BurningEffect burning = null)','React')
    mats=game/'Materials/MaterialSimSystem.cs'
    change(mats,'Collect(zone.GetReadOnlyEntitiesWithPart<ThermalPart>',f'''var prep={timer("Gather")};
                Collect(zone.GetReadOnlyEntitiesWithPart<ThermalPart>''')
    change(mats,'LastCandidateCount = candidates.Count;',f'''LastCandidateCount = candidates.Count;
                prep.Dispose(); var examine={timer("Inspect")};''')
    change(mats,'// Most water and vegetation',f'''examine.Dispose(); var rank={timer("Rank")};
                // Most water and vegetation''')
    change(mats,'for (int i = 0; i < active.Count; i++)', '''rank.Dispose();
                if(global::SoddenCell.CountDirty) UnityEngine.Debug.Log($"[Dispatch] candidates={candidates.Count} passive={passive.Count} active={active.Count}");
                for (int i = 0; i < active.Count; i++)''')
    change(mats,'Entity entity = passive[i];',f'using var handler={timer("Passive")}; Entity entity = passive[i];')
    change(env,'bool mire=result.RepresentedMire','''if(global::SoddenCell.CountDirty && (x*25+y)%15==0)
                global::SoddenCell.Dirty("resolved"+result.Owner?.BlueprintName+(result.LocalGround?"L":"-")+(result.AmbientBackdrop?"A":"-")+(result.NativeForeground?"N":"-")+(result.GroundDecorationTile?"D":"-")+(result.PreserveRenderColorCue?"C":"-"));
            bool mire=result.RepresentedMire''')
    change(src/'FrameStudy.cs','Swing, BodyRead, Count','Swing, BodyRead, '+', '.join(sections)+', Count')
# Real open stretches can expose the whole 80x25 zone at FovRadius=999.
# The separate occlusion fixture uses installed walls, the real FOV and
# unmodified inputs. Never enabled in a recording or a benchmark.
change(src/'FrameStudy.cs','''        if (!zone.AddEntity(input.PlayerEntity,x,y)) throw new InvalidOperationException("Spawn failed");''',
'''        if (System.Environment.GetEnvironmentVariable("COO_OCCLUSION")=="1")
        {
            if (global::GroveDepthFilm.Survey || !compare) throw new InvalidOperationException("Occlusion requires ordinary sight comparison");
            var (wx,wy)=id switch { "17.0.0"=>(34,11), "17.1.0"=>(26,4), "18.2.0"=>(46,12), _=>(-1,-1) };
            for(int i=0;i<2;i++)
            {
                var c=zone.GetCell(wx+i,wy);
                // The second lane in the same save reuses the first pair.
                if (c!=null && c.Objects.Count==2 && c.Objects[1].HasTag("SoddenStudyWall") && c.BlocksSight()) continue;
                if(c==null || c.Objects.Count!=1 || c.Objects[0].BlueprintName!="Grass" || c.IsFoundation ||
                    !zone.AddEntity(input.EntityFactory.CreateEntity("StoneWall"),wx+i,wy) || !c.BlocksSight())
                    throw new InvalidOperationException($"Bad occlusion mark {id} ({wx+i},{wy})");
                c.Objects[1].SetTag("SoddenStudyWall");
            }
            Debug.Log($"[SightFixture] {id} temporary walls at {wx},{wy} and {wx+1},{wy}");
        }
        if (!zone.AddEntity(input.PlayerEntity,x,y)) throw new InvalidOperationException("Spawn failed");''')
