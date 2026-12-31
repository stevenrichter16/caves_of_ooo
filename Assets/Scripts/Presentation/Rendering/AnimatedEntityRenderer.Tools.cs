using CavesOfOoo.Core;
using UnityEngine;
using Tool = CavesOfOoo.Rendering.ToolFieldGuide.Tool;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        // Reuse two pixel planes across casts. The traveler is the existing
        // body, with its own visibility, facing, afflictions and contact shadow.
        internal EnvironmentSpriteRenderer WorkTerrain;
        private ToolFieldGuide.WorkArt _work;
        private PeatWorksFigures.WorkBody _workBody;
        private EntityView _worker;
        private Cell _worksite, _inlet, _fitting;
        private Cell _cloudLanding;
        private Vector2 _cloudShift;
        private SpriteRenderer _workBack, _workFront;
        private const float ToolPlaybackSpeed = 2f;
        private float _workTime;
        private int _workX, _workY, _workFacing;
        private bool _previousFlip;
        private WorldAudioRuntime _workAudio;
        private EntityView _wickBearer;
        private int _wickFrame;

        // The work plane can carry the settled grip at rest and through a
        // stride. Check the equipped light itself so reloading, running out of
        // fuel, putting it away or extinguishing it never needs a second event.
        private void CarryLight(EntityView view)
        {
            Entity light = null;
            if (!view.Dying && view.Body.enabled && view.State is EntityVisualState.Idle or EntityVisualState.Walk
                && view.Entity.GetPart<InventoryPart>() is { } pack)
            {
                foreach (var pair in pack.EquippedItems)
                {
                    var item = pair.Value;
                    if (item?.BlueprintName is not ("Torch" or "WickrushCandle")
                        || item.GetPart<TorchLightPart>()?.ControlledFlameActive != true) continue;
                    light = item;
                    break;
                }
            }
            if (light == null)
            {
                ReleaseLight(view);
                return;
            }
            EnsureWorkPlanes(view);
            bool candle = light.BlueprintName == "WickrushCandle";
            int phase = Mathf.FloorToInt(view.StateTime * 10) % 6;
            bool detailed = _peatFigures?.Traveler == view.Asset;
            int step = view.State == EntityVisualState.Walk
                ? 1 + FrameForNormalized(view,EntityVisualState.Walk,Mathf.Clamp01(view.StateTime/view.StateDuration)) : 0;
            int frame = phase + (candle ? 6 : 0) + (detailed ? 12 : 0) + step*24;
            if (_wickBearer != view || _wickFrame != frame)
            {
                _work.detailed = detailed;
                _work.CarryWick(candle,phase);
                _work.WorkFrame(_workBody ??= new PeatWorksFigures.WorkBody(),step);
                _wickBearer = view;
                _wickFrame = frame;
            }
            if (view.Lids) view.Lids.enabled = false;
            view.Body.sprite = _workBody.Frame;
            int facing = view.Body.flipX ? -1 : 1;
            _workFront.transform.position = view.BodyTransform.position - new Vector3(76 * facing,44,0) / PixelsPerWorldUnit;
            _workFront.transform.localScale = new Vector3(facing,1,1);
            _workFront.sortingOrder = view.Body.sortingOrder + 2;
            _workFront.color = Color.white;
            _workFront.enabled = true;
        }

        private void ReleaseLight(EntityView view)
        {
            if (view != _wickBearer) return;
            _wickBearer = null;
            if (_workFront) _workFront.enabled = false;
        }

        // Some transfer menus stay open after a commit. Keep only the most
        // recent gesture for the next world paint. Motion, damage, a zone
        // change and leaving flat mode all clear pending work.
        private (Entity Actor, Cell Origin, Cell Site, ToolGesture Gesture, string Material, Cell Inlet, Cell Fitting) _packWork;

        private void ResumePackWork()
        {
            var pending = _packWork;
            _packWork = default;
            if (pending.Actor == null || !_presentationVisible
                || _zone?.GetEntityCell(pending.Actor) != pending.Origin
                || pending.Site.ParentZone != _zone) return;
            StartWork(pending.Actor, _zone, pending.Site, pending.Gesture, pending.Material, pending.Inlet, pending.Fitting);
        }

        private void OnTool(Entity actor, Zone zone, Cell cell, ToolGesture gesture, string material)
            => StartWork(actor, zone, cell, gesture, material, null);

        private void OnPump(Entity actor, Zone zone, Cell from, Cell to, string liquid, Cell fitting)
            => StartWork(actor, zone, to, fitting == null ? ToolGesture.HandPump : ToolGesture.PumpMire, liquid, from, fitting);

        private void StartWork(Entity actor, Zone zone, Cell cell, ToolGesture gesture, string material, Cell inlet, Cell fitting = null)
        {
            if (gesture is ToolGesture.HandPump or ToolGesture.PumpMire
                && (inlet == null || inlet.ParentZone != zone || !inlet.IsVisible || !inlet.Explored)) return;
            if (gesture == ToolGesture.PumpMire
                && (fitting == null || fitting.ParentZone != zone || !fitting.IsVisible || !fitting.Explored)) return;
            if (!_flatPixelMode || zone != _zone || !cell.IsVisible || !cell.Explored || !isActiveAndEnabled) return;
            _packWork = default;
            if (!_presentationVisible)
            {
                if (zone.GetEntityCell(actor) is Cell startCell)
                    _packWork = (actor, startCell, cell, gesture, material, inlet, fitting);
                return;
            }
            if (!TryFlatEventView(actor, zone, false, out var view)) return;

            EndMeleeSwing();
            EndWork();
            BeginState(view, EntityVisualState.Idle, 0);
            view.RootTransform.position = CellAnchor(view.CellX, view.CellY, actor);
            _worker = view;
            _worksite = cell;
            _inlet = inlet;
            _fitting = fitting;
            _previousFlip = view.Body.flipX;
            EnsureWorkPlanes(view);
            _work.tool = gesture switch
            {
                ToolGesture.SetCampFixture => material switch
                {
                    "CampHearth" => Tool.CampHearth, "CampBedroll" => Tool.CampBedroll,
                    "CampAwning" => Tool.CampAwning, "CampBox" => Tool.CampBox,
                    "BaseChest" => Tool.BaseChest, "CampGuard" => Tool.CampGuard,
                    "TimberWallPanel" => Tool.TimberWallPanel, "HingedTimberDoor" => Tool.HingedTimberDoor,
                    _ => throw new System.ArgumentOutOfRangeException(nameof(material))
                },
                ToolGesture.CookMeal => Tool.CampHearth,
                ToolGesture.SaltMeat => Tool.CampSettlingTray,
                ToolGesture.DirectHeat => Tool.HearthNozzle,
                ToolGesture.PlaceLantern => Tool.PeatlanternCup,
                ToolGesture.CrackQuartz => Tool.GlowQuartz,
                ToolGesture.SleepOnRoll => Tool.CampBedroll,
                ToolGesture.StoreInBox => Tool.CampBox,
                ToolGesture.StoreInChest => Tool.BaseChest,
                ToolGesture.AssignGuard => Tool.CampGuard,
                ToolGesture.SwingDoor => Tool.HingedTimberDoor,
                ToolGesture.SpikeDoor => Tool.IronSpikeComponent,
                ToolGesture.WedgeDoor => Tool.FieldHaftComponent,
                ToolGesture.FitSled => Tool.CargoSled,
                ToolGesture.SoundFloor => Tool.SoundingRod,
                ToolGesture.MarkTrail => Tool.SilverSand,
                ToolGesture.PushCloud => Tool.HandBellows,
                ToolGesture.FanCloud => Tool.LampveinFan,
                ToolGesture.ChargeRod or ToolGesture.Discharge => Tool.DischargeRod,
                ToolGesture.GroundCharge => Tool.GroundwireScreen,
                ToolGesture.BraceWall => Tool.GripfrondWrap,
                ToolGesture.PlantBoots => Tool.IronshodBoots,
                ToolGesture.LayHush => Tool.HushStrip,
                ToolGesture.LoadTrap or ToolGesture.LayTrap => Tool.SpringTrap,
                ToolGesture.FillFlask => Tool.LiquidFlask,
                ToolGesture.FillClayFlask => Tool.ClayFlask,
                ToolGesture.FillTonicFlask => Tool.TonicFlask,
                ToolGesture.PourCup => Tool.GreybladderCup,
                ToolGesture.HandPump => Tool.HandPump,
                ToolGesture.SetIntake or ToolGesture.PumpMire => Tool.CampPumpIntake,
                ToolGesture.CondenseSteam => Tool.SteamCondenser,
                ToolGesture.DressWithHammer => Tool.Warhammer,
                ToolGesture.DressWithMallet => Tool.PeatMallet,
                ToolGesture.ShapeNozzle => Tool.TinkersForge,
                ToolGesture.SetBench or ToolGesture.WindRod => Tool.CampBench,
                ToolGesture.PatchRig => Tool.AbandonedFieldWorkRig,
                ToolGesture.BrewWardOil => Tool.AlchemyStill,
                ToolGesture.SetStill or ToolGesture.SettleMire => Tool.CampStill,
                ToolGesture.SetTrough or ToolGesture.ProofGarment => Tool.CampTrough,
                ToolGesture.BottleInk => Tool.InkVial,
                ToolGesture.ReinkGrimoire => Tool.WritingInkVial,
                ToolGesture.StrikeFlint => Tool.FlintStriker,
                ToolGesture.LightTorch => Tool.Torch,
                ToolGesture.LightCandle => Tool.WickrushCandle,
                ToolGesture.CastNet => Tool.KnotflaxCastNet,
                ToolGesture.Chop => Tool.Hatchet,
                ToolGesture.Till => Tool.WoodenHoe,
                ToolGesture.Scrape => Tool.Scraper,
                ToolGesture.FillSkin => Tool.Waterskin,
                ToolGesture.FillGourd or ToolGesture.DrinkGourd => material switch
                {
                    "SunbladderShell" => Tool.SunbladderShell,
                    "RaingourdCup" => Tool.RaingourdCup,
                    _ => Tool.DrawgourdShell
                },
                ToolGesture.SetFishTrap or ToolGesture.TakeTrapFish =>
                    material == "WovenFishTrap" ? Tool.WovenFishTrap : Tool.CampFishTrap,
                ToolGesture.CutWithDagger => Tool.Dagger,
                ToolGesture.CutWithSword => Tool.ShortSword,
                ToolGesture.Screen => Tool.HandSieve,
                ToolGesture.Winnow => Tool.SeedFrame,
                ToolGesture.SetTray or ToolGesture.GatherTray => Tool.CampSettlingTray,
                _ => throw new System.ArgumentOutOfRangeException(nameof(gesture))
            };
            // Guide coordinates use a bottom-centre player pivot at (76,44).
            // Mirror the artwork, never the terrain, for a left-handed reach.
            Vector3 Relative(Cell at)
            {
                var d = CellAnchor(at.X,at.Y) - view.RootTransform.position;
                if (zone.UpperLayout != null) d.y += ArchwayArt.FootHeight(at) / PixelsPerWorldUnit;
                return d * PixelsPerWorldUnit;
            }
            var delta = Relative(cell);
            var pivot = fitting != null ? Relative(fitting) : delta;
            _workFacing = pivot.x < 0 || pivot.x == 0 && _previousFlip ? -1 : 1;
            // A bellows moves a specific cloud one cell along the line of
            // aim. Start with the actual destination tile over its old cell.
            if (gesture == ToolGesture.PushCloud && WorkTerrain)
            {
                var start = zone.GetEntityCell(actor);
                var to = zone.GetCell(cell.X*2-start.X,cell.Y*2-start.Y);
                if (to is { IsVisible:true, Explored:true })
                {
                    _cloudLanding = to;
                    _cloudShift = delta - Relative(to);
                    WorkTerrain.ContactPoint(to,gesture,material);
                    WorkTerrain.LowerFixture(_cloudShift);
                }
            }
            var contact = gesture == ToolGesture.PushCloud ? new Vector2(0,10) :
                WorkTerrain ? WorkTerrain.ContactPoint(cell,gesture,material) : new Vector2(0,8);
            _workX = 76 + Mathf.RoundToInt((delta.x + contact.x) * _workFacing);
            _workY = 44 + Mathf.RoundToInt(delta.y + contact.y);
            bool lighting = gesture is ToolGesture.LightTorch or ToolGesture.LightCandle;
            _work.heldIgniter = lighting && cell == zone.GetEntityCell(actor)
                && material is "FlintStriker" or "Torch" or "WickrushCandle" or "FireMoss";
            // The final visible tongue of a Sodden pool is just inside
            // the left boot. DipAt adds one pixel along the neck. Leave
            // room for that pixel and the meniscus within the selected bed.
            _work.dipAtBoot = WorkTerrain && WorkTerrain.PaintingFen && material == "brine"
                && _work.tool is (Tool.LiquidFlask or Tool.ClayFlask or Tool.TonicFlask)
                && cell.Level == WalkLevel.Ground && cell == zone.GetEntityCell(actor)
                && delta.x == 0 && delta.y == 0;
            if (_work.dipAtBoot)
            {
                _workFacing = -1;
                _workX = 76 + 4;
                _workY = 44 + 4;
            }
            else if (!lighting && gesture < ToolGesture.SetCampFixture && delta.x == 0 && delta.y == 0)
            {
                _workX += 7;
                _workY -= 6;
            }
            if (gesture == ToolGesture.CastNet && delta.x != 0) _workX += 4;
            // The terrain is never flipped. The visible tail is two pixels
            // east of the creel's centre even on a westward reach.
            if (gesture == ToolGesture.TakeTrapFish) _workX += _workFacing * FlatPixelFallbackCatalog.CreelTailX;
            if (inlet != null)
            {
                var hose = Relative(inlet);
                _work.intake = new Vector2(76 + Mathf.RoundToInt(hose.x) * _workFacing, 52 + Mathf.RoundToInt(hose.y));
                if (fitting != null)
                    _work.mount = new Vector2(76 + Mathf.RoundToInt(pivot.x) * _workFacing,
                        44 + Mathf.RoundToInt(pivot.y) + FlatPixelFallbackCatalog.IntakeHeight);
            }
            _work.source = material ?? cell.GetTopVisibleObject()?.BlueprintName;
            _work.gesture = gesture;
            _work.guard = Vector2.zero;
            if (gesture == ToolGesture.AssignGuard)
            {
                foreach (var candidate in zone.GetReadOnlyEntities())
                    if (candidate.ID == material && zone.GetEntityCell(candidate) is { IsVisible: true, Explored: true } post)
                    {
                        var offset = Relative(post);
                        _work.guard = new Vector2(76 + offset.x * _workFacing, 56 + offset.y);
                        break;
                    }
            }
            _work.drinking = gesture == ToolGesture.DrinkGourd;
            _work.fixtureFacing = _workFacing;
            _work.placingFixture = gesture.IsPlacement();
            if (WorkTerrain && _work.placingFixture)
            {
                view.Body.flipX = _workFacing < 0;
                PositionFixture(_work.InitialFixtureOffset(_workX,_workY));
            }
            _work.waterEdge = delta.x == 0 ? 0 : 84;
            var origin = view.RootTransform.position - new Vector3(76 * _workFacing,44,0) / PixelsPerWorldUnit;
            _workBack.transform.position = _workFront.transform.position = origin;
            _workBack.transform.localScale = _workFront.transform.localScale = new Vector3(_workFacing,1,1);
            _workBack.sortingOrder = view.Body.sortingOrder - 1;
            _workFront.sortingOrder = view.Body.sortingOrder + 2;
            if (Application.isPlaying && !_workAudio) _workAudio = FindFirstObjectByType<WorldAudioRuntime>();
            _workTime = 0;
            _work.t = .7f;
            _workBack.enabled = _workFront.enabled = false;
        }

        private void PositionFixture(Vector2 offset)
            => WorkTerrain.LowerFixture(new Vector2(offset.x * _workFacing, offset.y));

        internal bool WaitingForOilSpark(Cell cell) => _worksite == cell && _worker != null
            && _work.tool == Tool.FlintStriker && _work.source == "oil" && _work.t < ToolFieldGuide.WorkArt.FlintContact;

        private void AdvanceWork(float delta, ref Vector3 scale, ref Quaternion rotation)
        {
            // Trim the guide's lead-in and caption hold. Keep every anticipation,
            // impact and recovery at its relative time in the original sequence.
            _workTime += delta * ToolPlaybackSpeed;
            float time = .7f + _workTime * 2.6f;
            if (time >= 4.98f || !_worksite.IsVisible || !_worksite.Explored
                || _cloudLanding != null && (!_cloudLanding.IsVisible || !_cloudLanding.Explored)
                || _inlet != null && (!_inlet.IsVisible || !_inlet.Explored)
                || _fitting != null && (!_fitting.IsVisible || !_fitting.Explored))
            {
                EndWork();
                return;
            }
            var view = _worker;
            if (_workAudio && _workAudio.Player != null) PlayWorkCues(_workAudio.Player, _work.t, time);
            if (WaitingForOilSpark(_worksite) && time >= ToolFieldGuide.WorkArt.FlintContact)
                ZoneRenderHooks.MarkCellDirty(_worksite, "Flint spark");
            if (WorkTerrain)
            {
                if (_cloudLanding != null && time < 3.33f)
                {
                    float f = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,3.33f,time));
                    WorkTerrain.LowerFixture(_cloudShift*(1-f));
                }
                else if (_cloudLanding != null || _work.gesture == ToolGesture.FanCloud && time >= 2.03f
                    || _work.gesture == ToolGesture.SwingDoor && time >= ToolFieldGuide.WorkArt.LatchTime)
                    WorkTerrain.RevealWorkResult();
                else if ((_work.tool is Tool.HandPump or Tool.GreybladderCup || _fitting != null) && time >= ToolFieldGuide.WorkArt.FlowContact)
                    WorkTerrain.RevealWorkResult();
                else if (_work.tool is (Tool.LiquidFlask or Tool.ClayFlask or Tool.TonicFlask) &&
                    time >= ToolFieldGuide.WorkArt.DipContact)
                    WorkTerrain.RevealWorkResult();
                else if (_work.tool == Tool.AbandonedFieldWorkRig && time >= ToolFieldGuide.WorkArt.SealRig)
                    WorkTerrain.RevealWorkResult();
                else if (_work.tool == Tool.WoodenHoe)
                    WorkTerrain.TillPass(time,_workFacing);
                else if (_work.tool == Tool.Hatchet && time >= 3.28f)
                    WorkTerrain.RevealWorkResult();
                else if (_work.tool == Tool.Hatchet && time >= 2.08f)
                    WorkTerrain.RecoilAtImpact((time - 2.08f) / 2.6f);
            }
            _work.t = time;
            _workBack.enabled = _workFront.enabled = true;
            _work.detailed = _peatFigures?.Traveler == view.Asset;
            _work.WorldFrame(_workX,_workY);
            if (WorkTerrain && (_work.placingFixture || _work.tool is Tool.CampSettlingTray or Tool.CampFishTrap or Tool.WovenFishTrap))
            {
                if (_work.placingFixture && time < ToolFieldGuide.WorkArt.FixtureContact)
                    PositionFixture(_work.fixtureOffset);
                else if (time >= ToolFieldGuide.WorkArt.FixtureContact)
                    WorkTerrain.RevealWorkResult();
            }
            if (view.Lids) view.Lids.enabled = false;
            view.Body.flipX = _workFacing < 0;
            // Keep a working resident in their own clothes while the tool
            // follows the same reach and lift as a player's.
            view.Body.sprite = PeatWorksFigures.IsOilStrainer(view.Entity) || PeatWorksFigures.IsMarketWorker(view.Entity)
                ? view.Asset.GetFrame(EntityVisualState.Attack, view.Facing, 0)
                : _work.WorkFrame(_workBody ??= new PeatWorksFigures.WorkBody());
            view.BodyTransform.localPosition += new Vector3((_work.actorX - 76) * _workFacing,
                _work.actorY - 44,0) / PixelsPerWorldUnit;
            if (_work.RestAngle != 0)
                rotation *= Quaternion.Euler(0,0,_work.RestAngle * _workFacing);
            float recovery = _work.tool is Tool.Torch or Tool.WickrushCandle ? 1f : Mathf.Clamp01((4.98f - time) / .38f);
            float opacity = Mathf.Min(Mathf.Clamp01(_workTime / .075f), recovery);
            _workBack.color = _workFront.color = new Color(1,1,1,opacity);
        }

        // Use the same clips as the lesson, via the game's existing sound pool
        // and volume settings. The water carrier already emits its own fill cue.
        private void PlayWorkCues(WorldAudioPlayer player, float before, float now)
        {
            bool Crossed(float cue) => before < cue && now >= cue;
            float pan = .18f * _workFacing;
            switch (_work.tool)
            {
                case Tool.IronSpikeComponent: case Tool.GlowQuartz: case Tool.SoundingRod:
                case Tool.DischargeRod: case Tool.GroundwireScreen: case Tool.SpringTrap:
                    if (Crossed(ToolFieldGuide.WorkArt.FixtureContact)) player.TryPlay(WorldAudioCue.HandleMetal,pan);
                    break;
                case Tool.HearthNozzle:
                    if (Crossed(1.92f)) player.TryPlayDetail("fire",pan,.46f);
                    break;
                case Tool.LampveinFan: case Tool.HandBellows:
                    if (Crossed(1.85f) || Crossed(2.92f)) player.TryPlayDetail("reed-rustle",pan);
                    break;
                case Tool.HushStrip: case Tool.SilverSand: case Tool.CampAwning: case Tool.CampBedroll:
                case Tool.GripfrondWrap:
                    if (Crossed(2.2f)) player.TryPlayDetail("reed-rustle",pan);
                    break;
                case Tool.TimberWallPanel: case Tool.FieldHaftComponent: case Tool.CargoSled:
                case Tool.CampGuard: case Tool.CampBox: case Tool.BaseChest: case Tool.IronshodBoots:
                case Tool.PeatlanternCup:
                    if (Crossed(ToolFieldGuide.WorkArt.FixtureContact)) player.TryPlay(WorldAudioCue.HandleWood,pan);
                    break;
                case Tool.InkVial:
                    if (Crossed(1.64f)) player.TryPlay(WorldAudioCue.WaterPour,pan);
                    if (Crossed(3.15f)) player.TryPlay(WorldAudioCue.HandleSoft,pan);
                    break;
                case Tool.WritingInkVial:
                    if (Crossed(1.81f)) player.TryPlay(WorldAudioCue.Page,pan);
                    if (Crossed(3.03f)) player.TryPlay(WorldAudioCue.HandleSoft,pan);
                    break;
                case Tool.FlintStriker:
                    if (Crossed(ToolFieldGuide.WorkArt.FlintContact - .13f)) player.TryPlay(WorldAudioCue.HandleMetal,pan);
                    if (Crossed(ToolFieldGuide.WorkArt.FlintContact)) player.TryPlayDetail("fire",pan,.44f);
                    break;
                case Tool.Torch: case Tool.WickrushCandle:
                    if (_work.source == "FlintStriker" && Crossed(ToolFieldGuide.WorkArt.WickContact - .08f))
                        player.TryPlay(WorldAudioCue.HandleMetal,pan);
                    if (Crossed(ToolFieldGuide.WorkArt.WickContact))
                        player.TryPlayDetail("fire",pan,_work.tool == Tool.Torch ? .32f : .16f);
                    break;
                case Tool.CampBench or Tool.CampStill or Tool.CampTrough when _work.placingFixture:
                case Tool.CampPumpIntake when _work.placingFixture:
                    if (Crossed(ToolFieldGuide.WorkArt.FixtureContact)) player.TryPlay(WorldAudioCue.HandleWood,pan);
                    break;
                case Tool.Warhammer: case Tool.PeatMallet:
                    if (Crossed(1.98f) || Crossed(3.29f))
                        player.TryPlay(_work.tool == Tool.PeatMallet ? WorldAudioCue.HandleWood : WorldAudioCue.WorkForge,pan);
                    break;
                case Tool.CampBench:
                    if (Crossed(1.98f)) player.TryPlay(WorldAudioCue.HandleWood,pan);
                    if (Crossed(3.29f)) player.TryPlay(WorldAudioCue.HandleMetal,pan);
                    break;
                case Tool.AlchemyStill: case Tool.CampStill:
                    if (Crossed(1.65f)) player.TryPlay(WorldAudioCue.WaterPour,pan);
                    if (Crossed(3.25f)) player.TryPlay(WorldAudioCue.WaterFill,pan);
                    break;
                case Tool.CampTrough:
                    if (Crossed(1.81f)) player.TryPlay(WorldAudioCue.WaterPour,pan);
                    break;
                case Tool.TinkersForge:
                    if (Crossed(3.29f)) player.TryPlay(WorldAudioCue.HandleMetal,pan);
                    break;
                case Tool.SteamCondenser:
                    if (Crossed(2.46f)) player.TryPlay(WorldAudioCue.WaterFill,pan);
                    break;
                case Tool.CampPumpIntake:
                case Tool.HandPump:
                    if (Crossed(1.71f) || Crossed(2.45f) || Crossed(3.19f))
                        player.TryPlay(WorldAudioCue.HandleWood,pan);
                    if (Crossed(ToolFieldGuide.WorkArt.FlowContact)) player.TryPlay(WorldAudioCue.WaterPour,pan);
                    break;
                case Tool.LiquidFlask: case Tool.ClayFlask: case Tool.TonicFlask:
                    if (_work.source != "water" && Crossed(2.1f)) player.TryPlay(WorldAudioCue.WaterFill,pan);
                    break;
                case Tool.KnotflaxCastNet:
                    if (Crossed(1.48f)) player.TryPlayDetail("reed-rustle",pan);
                    if (Crossed(2.34f)) player.TryPlay(WorldAudioCue.WaterPour,pan);
                    if (Crossed(3.32f)) player.TryPlay(WorldAudioCue.WaterFill,pan);
                    break;
                case Tool.Hatchet:
                case Tool.WoodenHoe:
                    if (Crossed(1.86f) || Crossed(3.06f)) player.TryPlay(WorldAudioCue.SwingBlade,pan);
                    if (Crossed(2.08f) || Crossed(3.28f))
                    {
                        if (_work.tool == Tool.Hatchet) player.TryPlay(WorldAudioCue.WorkRepairWood,pan);
                        else player.TryPlayDetail("reed-rustle",pan);
                    }
                    break;
                case Tool.Dagger:
                case Tool.ShortSword:
                    if (Crossed(2.11f) || Crossed(3.27f)) player.TryPlay(WorldAudioCue.HitCutting,pan);
                    break;
                case Tool.HandSieve:
                case Tool.SeedFrame:
                    for (int i=0; i<5; i++)
                        if (Crossed(1.46f+i*.39f)) player.TryPlayDetail("reed-rustle",pan);
                    break;
                case Tool.CampFishTrap:
                case Tool.WovenFishTrap:
                    if (Crossed(ToolFieldGuide.WorkArt.FixtureContact))
                        player.TryPlay(_work.placingFixture ? WorldAudioCue.HandleWood : WorldAudioCue.WaterFill,pan);
                    break;
                case Tool.CampSettlingTray:
                    if (Crossed(ToolFieldGuide.WorkArt.FixtureContact))
                        player.TryPlay(_work.placingFixture ? WorldAudioCue.HandleWood : WorldAudioCue.HarvestMineral,pan);
                    break;
                case Tool.Scraper:
                    if (Crossed(2.4f)) player.TryPlay(WorldAudioCue.HarvestMineral,pan);
                    break;
            }
        }

        private void EndWork()
        {
            if (_worker == null) return;
            if (WaitingForOilSpark(_worksite)) ZoneRenderHooks.MarkCellDirty(_worksite, "Interrupted spark");
            if (WorkTerrain) WorkTerrain.RevealWorkResult();
            _worker.Body.flipX = _previousFlip;
            _workBack.enabled = _workFront.enabled = false;
            _worksite = _inlet = _fitting = _cloudLanding = null;
            _worker = null;
        }

        private void DisposeWork()
        {
            EndMeleeSwing();
            EndWork();
            _workBody?.Dispose();
            _workBody = null;
            _work?.front.Dispose();
            _work?.back.Dispose();
            if (_workFront) DestroyOwned(_workFront.gameObject);
            if (_workBack) DestroyOwned(_workBack.gameObject);
            _work = null;
        }
    }
}
