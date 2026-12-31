using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Renders transient projectile, burst, aura, beam, orbit, ring-wave, and chain-arc visuals
    /// on a dedicated tilemap. FX are driven entirely by AsciiFxBus requests from gameplay code.
    /// </summary>
    public class AsciiFxRenderer
    {
        private const float DefaultBurstDuration = 0.18f;
        private const float ParticleLifetime = 0.08f;
        private const float OrbitFrameDuration = 0.03f;
        private static readonly Matrix4x4 CompactAuraTransform = Matrix4x4.Scale(new Vector3(.35f, .35f, 1f));

        private readonly Tilemap _tilemap;
        private readonly System.Random _rng = new System.Random(1337);
        private readonly List<ProjectileFxInstance> _projectiles = new List<ProjectileFxInstance>();
        private readonly List<BurstFxInstance> _bursts = new List<BurstFxInstance>();
        private readonly List<ParticleFxInstance> _particles = new List<ParticleFxInstance>();
        private readonly Dictionary<AuraKey, AuraEmitterInstance> _auras =
            new Dictionary<AuraKey, AuraEmitterInstance>();
        private readonly List<BeamFxInstance> _beams = new List<BeamFxInstance>();
        private readonly List<ChargeOrbitFxInstance> _chargeOrbits = new List<ChargeOrbitFxInstance>();
        private readonly List<RingWaveFxInstance> _ringWaves = new List<RingWaveFxInstance>();
        private readonly List<ChainArcFxInstance> _chainArcs = new List<ChainArcFxInstance>();
        private readonly List<ColumnRiseFxInstance> _columnRises = new List<ColumnRiseFxInstance>();
        private readonly List<DustMoteFxInstance> _dustMotes = new List<DustMoteFxInstance>();
        private const int MaxEventTexts = 32;
        private const int EventTextLanes = 3;
        private const int EventTextLaneStride = 2;
        private readonly List<EventTextFxInstance> _eventTexts = new List<EventTextFxInstance>(MaxEventTexts);

        /// <summary>
        /// Scratch buffer for <see cref="UpdateAuras"/>'s expired-key
        /// collection. Reused across frames so per-frame FX updates don't
        /// allocate a fresh List per call. Cleared at the start of every
        /// UpdateAuras invocation. Safe because Update is single-threaded.
        /// </summary>
        private readonly List<AuraKey> _aurasToRemoveScratch = new List<AuraKey>(8);
        private const int MaxDustMotes = 2;

        private Zone _currentZone;
        private bool _hadVisibleFxLastFrame;
        internal bool CoordinatorOwned { get; set; }
        internal SpreadParticleFrame NativeFrame { get; set; }
        public bool ClipToFieldOfView { get; set; } = true;
        /// <summary>Native presentation shrinks aura decoration and static state markers.
        /// Explicit particles and floating readouts retain their normal size.</summary>
        public bool CompactAuras { get; set; }

        // Only the flat, square-pixel world uses these panels. The legacy
        // and projected views retain their own font and cell layout.
        private FieldReadouts panels;
        private bool compactReadouts;
        public bool CompactReadouts
        {
            get => compactReadouts;
            set
            {
                if (value==compactReadouts) return;
                compactReadouts=value;
                if (!value) { panels?.Dispose(); panels=null; }
                for (int i=0;i<_eventTexts.Count;i++)
                {
                    var label=_eventTexts[i];
                    label.Lane=-1;
                    _eventTexts[i]=label;
                }
            }
        }

        /// <summary>Optional read-only native presentation occupancy. Logical
        /// owners and disclosure remain authoritative; this only supplements
        /// their cells while a visible body is moving between them. The exact
        /// except owner is allowed through an attribution corridor, never a row.</summary>
        public Func<Zone, int, int, Entity, bool> MovingBodyOverlapsCell { get; set; }
        internal Func<Zone, Entity, int> StairReadoutOffset;
        internal Func<Zone, Entity, Vector2Int> WaterReadoutOffset;
        internal Func<Entity, Cell, Vector3> AlertStride;
        internal Func<Entity, Cell, bool> WaitingForContact;
        internal Func<Entity, Cell, bool> WaitingForWaterStep;
        internal Func<Entity, Cell, bool> DrawsDeathParticles;
        internal Func<int, int, bool> WaitingForMiss;
        internal enum BiteMiss { Unpaired, Hold, Show, End }
        internal Func<string, BiteMiss> PairedMiss;
        internal Func<string, bool> WaitingForStrike;
        internal Func<Entity, Cell, bool> SkillReadoutBelow;

        private bool PendingStrike(string id) => id != null && WaitingForStrike?.Invoke(id) == true;

        public AsciiFxRenderer(Tilemap tilemap)
        {
            _tilemap = tilemap;
        }

        public bool HasBlockingFx { get; private set; }

        public int ActiveProjectileCount => _projectiles.Count;
        public int ActiveBurstCount => _bursts.Count;
        public int ActiveParticleCount => _particles.Count;
        public int ActiveEventTextCount => ReadoutCount(false);
        public int ActiveNumberCount => ReadoutCount(true);
        public int ActiveAuraCount => _auras.Count;
        public int ActiveBeamCount => _beams.Count;
        public int ActiveChargeOrbitCount => _chargeOrbits.Count;
        public int ActiveRingWaveCount => _ringWaves.Count;
        public int ActiveChainArcCount => _chainArcs.Count;
        public int ActiveColumnRiseCount => _columnRises.Count;
        public int ActiveDustMoteCount => _dustMotes.Count;

        public void SetZone(Zone zone)
        {
            _currentZone = zone;
            ClearAll();
        }

        /// <param name="readoutDelta">Unscaled wall time for readable words and numbers.
        /// Standalone callers may omit it; coordinated playback supplies it separately.</param>
        public void Update(float deltaTime, float? readoutDelta = null)
        {
            using (PerformanceMarkers.Fx.Update.Auto())
            {
                if (!CoordinatorOwned)
                    WorldFxCoordinator.ConsumeLegacyRequests(this);
                UpdateAuras(deltaTime);
                UpdateChargeOrbits(deltaTime);
                UpdateRingWaves(deltaTime);
                UpdateBeams(deltaTime);
                UpdateChainArcs(deltaTime);
                UpdateColumnRises(deltaTime);
                UpdateProjectiles(deltaTime);
                UpdateBursts(deltaTime);
                UpdateParticles(deltaTime);
                UpdateDustMotes(deltaTime);
                UpdateEventTexts(WorldFxPlayback.SanitizeDelta(readoutDelta ?? deltaTime));
                Render();
                HasBlockingFx = ComputeHasBlockingFx();
            }
        }

        public void ClearAll()
        {
            NativeFrame?.Clear();
            _projectiles.Clear();
            _bursts.Clear();
            _particles.Clear();
            _auras.Clear();
            _beams.Clear();
            _chargeOrbits.Clear();
            _ringWaves.Clear();
            _chainArcs.Clear();
            _columnRises.Clear();
            _dustMotes.Clear();
            _eventTexts.Clear();
            HasBlockingFx = false;
            _hadVisibleFxLastFrame = false;
            if (_tilemap != null)
            {
                _tilemap.ClearAllTiles();
                PerformanceDiagnostics.RecordTilemapClear();
            }
        }

        /// <summary>Accept a borrowed request. The coordinator retains/recycles its ownership.</summary>
        public void AcceptRequest(AsciiFxRequest request)
        {
            if (request == null) return;
            if (request.Type == AsciiFxRequestType.AuraStop)
            {
                RemoveAura(request.Anchor, request.Theme);
                return;
            }

            if (_currentZone == null || request.Zone != _currentZone)
                return;

            switch (request.Type)
            {
                case AsciiFxRequestType.Projectile:
                    if (request.Path != null && request.Path.Count > 0)
                    {
                        _projectiles.Add(new ProjectileFxInstance
                        {
                            Theme = request.Theme,
                            Path = request.Path,
                            ThrowFlight = request.ThrowFlight,
                            Trail = request.Trail,
                            BlocksTurnAdvance = request.BlocksTurnAdvance,
                            DelayRemaining = request.Delay,
                            CurrentIndex = 0
                        });
                    }
                    break;

                case AsciiFxRequestType.Burst:
                    _bursts.Add(new BurstFxInstance
                    {
                        Theme = request.Theme,
                        X = request.X,
                        Y = request.Y,
                        Duration = request.Duration > 0f ? request.Duration : DefaultBurstDuration,
                        BlocksTurnAdvance = request.BlocksTurnAdvance,
                        DelayRemaining = request.Delay
                    });
                    break;

                case AsciiFxRequestType.AuraStart:
                    if (request.Anchor != null)
                    {
                        _auras[new AuraKey(request.Anchor, request.Theme)] = new AuraEmitterInstance
                        {
                            Zone = request.Zone,
                            Anchor = request.Anchor,
                            Theme = request.Theme
                        };
                    }
                    break;

                case AsciiFxRequestType.Beam:
                    if (request.Path != null && request.Path.Count > 0)
                    {
                        _beams.Add(new BeamFxInstance
                        {
                            Theme = request.Theme,
                            Path = request.Path,
                            DX = request.DX,
                            DY = request.DY,
                            Duration = request.Duration,
                            BlocksTurnAdvance = request.BlocksTurnAdvance,
                            DelayRemaining = request.Delay
                        });
                    }
                    break;

                case AsciiFxRequestType.ChargeOrbit:
                    if (request.Anchor != null)
                    {
                        _chargeOrbits.Add(new ChargeOrbitFxInstance
                        {
                            Theme = request.Theme,
                            Anchor = request.Anchor,
                            Zone = request.Zone,
                            Radius = request.Radius,
                            Duration = request.Duration,
                            BlocksTurnAdvance = request.BlocksTurnAdvance,
                            DelayRemaining = request.Delay
                        });
                    }
                    break;

                case AsciiFxRequestType.RingWave:
                    _ringWaves.Add(new RingWaveFxInstance
                    {
                        Theme = request.Theme,
                        X = request.X,
                        Y = request.Y,
                        MaxRadius = request.MaxRadius,
                        StepDuration = request.StepDuration,
                        BlocksTurnAdvance = request.BlocksTurnAdvance,
                        DelayRemaining = request.Delay
                    });
                    break;

                case AsciiFxRequestType.ChainArc:
                    if (request.Path != null && request.Path.Count >= 2)
                    {
                        _chainArcs.Add(new ChainArcFxInstance
                        {
                            Theme = request.Theme,
                            Hops = request.Path,
                            HopDuration = request.StepDuration,
                            BlocksTurnAdvance = request.BlocksTurnAdvance,
                            DelayRemaining = request.Delay
                        });
                    }
                    break;

                case AsciiFxRequestType.Particle:
                    // A sampled death already supplies its own spray or shards.
                    if (request.Anchor != null && DrawsDeathParticles?.Invoke(request.Anchor, request.OriginCell) == true) break;
                    bool alert = CompactReadouts && request.Glyph=='!' && request.ColorString=="&R" &&
                        FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone);
                    if (alert && (!AlertVisible(request.X,request.Y) ||
                        request.AlertOwner != null && request.OriginCell != _currentZone.GetCell(request.X,request.Y+1))) break;
                    bool holdHit = request.Anchor != null &&
                        (WaitingForContact?.Invoke(request.Anchor, request.OriginCell) == true || PendingStrike(request.StrikeId));
                    var bite = request.MissActionId != null && PairedMiss != null
                        ? PairedMiss(request.MissActionId) : BiteMiss.Unpaired;
                    if (bite == BiteMiss.End) break;
                    _particles.Add(new ParticleFxInstance
                    {
                        StrikeId = request.StrikeId,
                        Alert = alert,
                        AlertOwner = alert ? request.AlertOwner : null,
                        AlertOrigin = alert ? request.OriginCell : null,
                        HitTarget = holdHit ? request.Anchor : null,
                        HitOrigin = holdHit ? request.OriginCell : null,
                        PairedMissId = bite == BiteMiss.Unpaired ? null : request.MissActionId,
                        HeldMiss = bite == BiteMiss.Unpaired && request.Glyph == '-' && request.ColorString == "&y" &&
                            (WaitingForMiss?.Invoke(request.X, request.Y) == true || PendingStrike(request.StrikeId)),
                        X = request.X,
                        Y = request.Y,
                        Glyph = request.Glyph,
                        ColorString = request.ColorString,
                        Remaining = request.Lifetime,
                        DY = request.DY,
                        MoveInterval = request.MoveInterval,
                        DelayRemaining = request.Delay
                    });
                    break;

                case AsciiFxRequestType.EventText:
                case AsciiFxRequestType.FloatingNumber:
                    AcceptEventText(request);
                    break;

                case AsciiFxRequestType.ColumnRise:
                    _columnRises.Add(new ColumnRiseFxInstance
                    {
                        Theme = request.Theme,
                        X = request.X,
                        Y = request.Y,
                        Height = request.Height,
                        StepDuration = request.StepDuration,
                        LingerDuration = request.LingerDuration,
                        BlocksTurnAdvance = request.BlocksTurnAdvance,
                        DelayRemaining = request.Delay
                    });
                    break;
            }
        }

        private void AcceptEventText(AsciiFxRequest request)
        {
            bool numeric = request.Type == AsciiFxRequestType.FloatingNumber;
            if (_eventTexts.Count >= MaxEventTexts || string.IsNullOrWhiteSpace(request.Text)
                || request.Text.Length > AsciiFxBus.MaxEventTextLength || !(request.Lifetime > 0f) || float.IsInfinity(request.Lifetime)
                || numeric && (request.Number <= 0 || request.Text.Length>10 || !int.TryParse(request.Text,
                    System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                    out int parsed) || parsed != request.Number)) return;
            if (numeric)
            {
                // The compact number face has ten digits. TryParse alone also
                // accepts trailing nulls, which cannot index the digit sheet.
                foreach (char c in request.Text) if (c<'0' || c>'9') return;
            }
            else
                for (int i = 0; i < _eventTexts.Count; i++)
                {
                    var active = _eventTexts[i];
                    // Distinct damage receipts never coalesce, even when both
                    // have the same value and owner. Words retain their policy.
                    if (!active.Numeric && active.Anchor == request.Anchor && active.Text == request.Text) return;
                }
            var bleed=!numeric && CompactReadouts && request.Anchor?.HasTag("Player")==true &&
                FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone)
                ? request.Anchor.GetPart<StatusEffectsPart>()?.GetEffect<BleedingEffect>() : null;
            var text = new EventTextFxInstance
            {
                Anchor = request.Anchor, Text = request.Text, Color = request.ColorString,
                OriginCell = request.OriginCell, OriginX = request.X, OriginY = request.Y, Lane = -1,
                Numeric = numeric, Number = request.Number, AllowOriginOnly = numeric && request.AllowOriginOnly,
                // A status such as Stunned arrives in the same simulation turn
                // as the damage that caused it. Reveal both on the impact frame.
                StrikeId = request.StrikeId,
                BelowCell = SkillReadoutBelow?.Invoke(request.Anchor, request.OriginCell) == true ? request.OriginCell : null,
                WetStep = request.LiquidContact,
                Bleed = bleed!=null && string.Equals(request.Text,bleed.DisplayName,StringComparison.OrdinalIgnoreCase)
                    ? bleed : null,
                Held = WaitingForContact?.Invoke(request.Anchor, request.OriginCell) == true || PendingStrike(request.StrikeId)
                    || request.LiquidContact && WaitingForWaterStep?.Invoke(request.Anchor,request.OriginCell)==true,
                Duration = request.Lifetime, Remaining = request.Lifetime,
                DelayRemaining = Math.Max(0f, request.Delay)
            };
            if (!EventTextVisible(text)) return;
            _eventTexts.Add(text);
            LayoutEventTexts();
        }

        private int ReadoutCount(bool numeric)
        {
            int count = 0;
            for (int i = 0; i < _eventTexts.Count; i++)
                if (_eventTexts[i].Numeric == numeric) count++;
            return count;
        }

        private bool EventTextVisible(EventTextFxInstance text)
        {
            if (!AsciiFxBus.IsReadoutOriginVisible(_currentZone, text.OriginCell)) return false;
            if (text.Anchor == null) return text.Numeric && text.AllowOriginOnly;
            if (text.Bleed!=null && text.Anchor.GetPart<StatusEffectsPart>()?.GetEffect<BleedingEffect>()!=text.Bleed) return false;
            if (AsciiFxBus.CanShowEventText(_currentZone, text.Anchor)) return true;
            // Only a receipt explicitly captured on a lethal hit can outlive
            // exact-owner removal. It never follows a different entity by ID.
            if (!text.Numeric || !text.AllowOriginOnly || text.Anchor.SpatialZone != null
                || _currentZone.GetEntityCell(text.Anchor) != null
                || !CombatSystem.IsDeathHandled(text.Anchor)
                    && (text.Anchor.GetStat("Hitpoints") == null || text.Anchor.GetStat("Hitpoints").BaseValue > 0)) return false;
            var physics = text.Anchor.GetPart<PhysicsPart>();
            if (physics != null && (physics.ParentEntity != text.Anchor
                || physics.InInventory != null || physics.Equipped != null)) return false;
            var occupants = text.OriginCell.Occupants;
            for (int i = 0; i < occupants.Count; i++)
            {
                var other = occupants[i];
                if (other == text.Anchor || !AsciiFxBus.CanShowEventText(_currentZone, other)) continue;
                if (!string.IsNullOrEmpty(text.Anchor.ID) && other.ID == text.Anchor.ID) return false;
                if ((other.HasTag("Creature") || other.HasTag("Player")) && !CombatSystem.IsDeathHandled(other)
                    && (other.GetStat("Hitpoints") == null || other.GetStatValue("Hitpoints") > 0)) return false;
            }
            return true;
        }

        private void UpdateEventTexts(float delta)
        {
            for (int i = _eventTexts.Count - 1; i >= 0; i--)
            {
                var text = _eventTexts[i];
                if (text.Held) text.Held = WaitingForContact?.Invoke(text.Anchor, text.OriginCell) == true || PendingStrike(text.StrikeId)
                        || text.WetStep && WaitingForWaterStep?.Invoke(text.Anchor,text.OriginCell)==true;
                float elapsed = text.Held ? 0 : delta;
                if (text.DelayRemaining > 0f)
                {
                    float delayElapsed = Math.Min(elapsed, text.DelayRemaining);
                    text.DelayRemaining -= delayElapsed;
                    elapsed -= delayElapsed;
                }
                text.Remaining -= elapsed;
                if (text.Remaining <= 0f || !EventTextVisible(text))
                    _eventTexts.RemoveAt(i);
                else
                    _eventTexts[i] = text;
            }
            LayoutEventTexts();
        }

        private void UpdateEventTextPosition(ref EventTextFxInstance text)
        {
            var cell = text.Anchor == null ? text.OriginCell : _currentZone.GetEntityCell(text.Anchor) ?? text.OriginCell;
            text.Width = CompactReadouts ? FieldReadouts.Span(text.Text,text.Numeric) : text.Text.Length;
            text.Shift = 0;
            text.StepX = text.StepY = 0;
            text.StartX = Math.Clamp(cell.X - (text.Width - 1) / 2,0,Zone.Width-text.Width);
            if (CompactReadouts)
            {
                text.BaseY=cell.Y;
                // A stair raises the hood into the next row before the level
                // changes. Reserve that row for the body, including old
                // receipts still following it. Keep the pointer on its owner.
                bool raisedTerrain=AsciiFxBus.FenDeck(_currentZone) || FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone);
                text.Raised=raisedTerrain && ArchwayArt.FootHeight(cell)>0;
                text.RecipientX=cell.X;
                // A held knockback receipt can have a new landing cell.
                // Its original visibility gate still applies to every frame.
                if (text.Held && cell != text.OriginCell && SkillReadoutBelow?.Invoke(text.Anchor, cell) == true)
                    text.BelowCell = cell;
                // Check the same rows the label must clear, including a
                // northern body projected two rows up on a span. Stay on
                // the chosen side until the traveler moves.
                if (raisedTerrain && cell.Y+1<Zone.Height && cell!=text.BelowCell &&
                    text.Anchor?.HasTag("Player")==true)
                {
                    for (int row=Math.Max(0,FirstAbove(text)); row<cell.Y; row++)
                    {
                        if (!HasDisclosedActorAt(cell.X,row,text.Anchor)) continue;
                        text.BelowCell=cell;
                        break;
                    }
                }
                text.Below = cell == text.BelowCell && cell.Y + 1 < Zone.Height ||
                    cell.Y > 0 && PeatWorksRelief.CoversLandmark(_currentZone,cell.X,cell.Y-1);
                return;
            }
            // All messages follow the same owner but retain their original visibility gate.
            // A spare row per lane prevents differently aged words rising into one another.
            int minimumRow = EventTextLaneStride * (EventTextLanes - 1) + 1;
            text.BaseY = Math.Max(minimumRow, Math.Min(Zone.Height - 1, cell.Y - 1));
        }

        private static int FirstAbove(in EventTextFxInstance text) => text.BaseY - (text.Raised ? 2 : 1);

        private int EventTextRow(EventTextFxInstance text)
        {
            // Reserve stable rows nearest the body first. At the top edge
            // try below the recipient before giving up on the entire word.
            if (CompactReadouts)
            {
                if (text.Below) return text.BaseY+1+text.Lane;
                return text.Lane<EventTextLanes ? FirstAbove(text)-text.Lane : text.BaseY+1+text.Lane-EventTextLanes;
            }
            return text.BaseY - text.Lane * EventTextLaneStride - (text.Remaining <= text.Duration * .5f ? 1 : 0);
        }

        /// <summary>One bounded chronological reservation pass for words and
        /// complete numbers. Existing lanes survive while valid; neither digits
        /// nor labels move horizontally to borrow another actor's column.</summary>
        private void LayoutEventTexts()
        {
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var text = _eventTexts[i];
                text.Placed = false;
                UpdateEventTextPosition(ref text);
                _eventTexts[i] = text;
            }
            for (int i = 0; i < _eventTexts.Count;)
            {
                var text = _eventTexts[i];
                if (text.Held || text.DelayRemaining > 0f) { i++; continue; }
                int previousLane = text.Lane;
                bool placed = text.WetStep && FollowWaterStep(ref text)
                    || previousLane >= 0 && CanPlaceEventText(text, previousLane, i);
                if (!placed)
                    for (int lane = 0; lane < (CompactReadouts ? EventTextLanes*2 : EventTextLanes); lane++)
                        if (CanPlaceEventText(text, lane, i))
                        { text.Lane = lane; placed = true; break; }
                if (!placed && CompactReadouts && text.Width>1 && text.Anchor?.HasTag("Player")==true &&
                    FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone))
                    placed=TryBesideThreat(ref text,i);
                if (!placed && previousLane<0 && !text.Waited && text.Numeric && CompactReadouts &&
                    text.Anchor?.HasTag("Player")==true && !text.AllowOriginOnly &&
                    FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone) &&
                    SoonFreeAfterStatus(text.Anchor,i,out float after))
                {
                    text.Waited=true;
                    text.DelayRemaining=after;
                    _eventTexts[i++]=text;
                    continue;
                }
                if (!placed)
                {
                    // The log keeps the outcome. Do not fragment a value or
                    // invent a distant attachment when all nearby lanes fill.
                    _eventTexts.RemoveAt(i);
                    continue;
                }
                text.Placed = true;
                _eventTexts[i++] = text;
            }
            if (CompactReadouts && _eventTexts.Count != 0)
                FollowRaisedReadouts();
        }

        // A splash label already released at contact can outlive its
        // first step. Follow the visible traveler through the next one.
        // Retain the ordinary placement for stacks, combat and stairs.
        bool FollowWaterStep(ref EventTextFxInstance text)
        {
            if (!CompactReadouts || text.Numeric || text.Raised || text.Below || _eventTexts.Count!=1 ||
                text.Anchor?.HasTag("Player")!=true || text.Lane>=EventTextLanes ||
                WaterReadoutOffset==null || !PeatWorksRelief.OpenFen(_currentZone)) return false;
            var delta=WaterReadoutOffset(_currentZone,text.Anchor);
            if (delta==default || Math.Abs(delta.x)>16 || Math.Abs(delta.y)>24) return false;
            int lane=Math.Max(0,text.Lane);
            int row=FirstAbove(text)-lane;
            int left=text.StartX+(delta.x<0 ? -1 : 0);
            int end=text.StartX+text.Width+(delta.x>0 ? 1 : 0);
            int start=row-(delta.y>0 ? 1 : 0);
            int stop=row+lane+(delta.y<0 ? 1 : 0);
            // Reserve the swept span and the path to the body. Avoid even
            // consulting the occupants of a square outside current sight.
            for (int y=start;y<=stop;y++)
            for (int x=left;x<end;x++)
                if (_currentZone.GetCell(x,y) is not { Explored:true, IsVisible:true } ||
                    HasDisclosedActorAt(x,y,text.Anchor) || PeatWorksRelief.CoversLandmark(_currentZone,x,y))
                    return false;
            text.Lane=lane;
            text.StepX=delta.x;
            text.StepY=delta.y;
            return true;
        }

        // The deck lifts the feet 26 native pixels. Bring the whole
        // lower stack up one row only when every new pixel is clear.
        // Keep the original reservations and the same pointers.
        private bool ClearBelowDeck(Entity player)
        {
            if (!AsciiFxBus.FenDeck(_currentZone) ||
                _currentZone.GetEntityCell(player)?.Level!=WalkLevel.Upper) return false;
            for (int i=0;i<_eventTexts.Count;i++)
            {
                var t=_eventTexts[i];
                if (!t.Placed || t.Anchor!=player) continue;
                if (!t.Below || !t.Raised) return false;
                int y=EventTextRow(t)-1;
                for (int x=t.StartX; x<t.StartX+t.Width; x++)
                    if (_currentZone.GetCell(x,y) is not { Explored:true, IsVisible:true } ||
                        HasDisclosedActorAt(x,y,player) || PeatWorksRelief.CoversLandmark(_currentZone,x,y))
                        return false;
                for (int j=0;j<_eventTexts.Count;j++)
                {
                    var other=_eventTexts[j];
                    if (other.Placed && other.Anchor!=player && y==EventTextRow(other) &&
                        t.StartX<=other.StartX+other.Width && other.StartX<=t.StartX+t.Width) return false;
                }
            }
            return true;
        }

        // Move the whole stack together, keeping the reserved rows intact.
        // On a stair only an unobstructed numeric stack follows the climb.
        private void FollowRaisedReadouts()
        {
            Entity player = null;
            int x = 0, shift = 0;
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var t = _eventTexts[i];
                // Status labels can outlive the numbers above them.
                if (!t.Placed || !t.Raised || !(t.Numeric || t.Below) || t.Anchor?.HasTag("Player") != true) continue;
                player = t.Anchor;
                x = t.RecipientX;
                shift = StairReadoutOffset?.Invoke(_currentZone, player) ?? 0;
                if (t.Below)
                {
                    if (shift!=0 || !ClearBelowDeck(player)) return;
                    ShiftStack(player,24);
                    return;
                }
                break;
            }
            if (shift == 0) return;
            int rows = (Math.Abs(shift) + 23) / 24;
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var t = _eventTexts[i];
                if (!t.Placed || x < t.StartX || x >= t.StartX + t.Width) continue;
                if (t.Anchor != player || !t.Numeric || t.Width != 1 || t.Below ||
                    t.Lane >= EventTextLanes) return;
                for (int j = 1; j <= rows; j++)
                {
                    int y = EventTextRow(t) - j * Math.Sign(shift);
                    if (_currentZone.GetCell(x,y) is not { IsVisible:true, Explored:true } ||
                        HasDisclosedActorAt(x,y,player)) return;
                }
            }
            ShiftStack(player,shift);
        }

        private void ShiftStack(Entity player,int shift)
        {
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var t = _eventTexts[i];
                if (!t.Placed || t.Anchor != player) continue;
                t.StepY = shift;
                _eventTexts[i] = t;
            }
        }

        // A shifted status can occupy the last local row just as a poison
        // tick arrives. One value may wait for an already expiring number.
        // All-numeric volleys keep the normal three-receipt budget. Never
        // retry a hidden word or reserve another row above a different body.
        private bool SoonFreeAfterStatus(Entity recipient,int before,out float after)
        {
            after=float.PositiveInfinity;
            bool status=false;
            int rows=0;
            for(int i=0;i<before;i++)
            {
                var prior=_eventTexts[i];
                if(prior.Anchor!=recipient) continue;
                if(prior.Waited && prior.DelayRemaining>0) return false;
                if(!prior.Placed)continue;
                rows++;
                if(prior.Numeric)after=Math.Min(after,prior.Remaining);
                else status=true;
            }
            return status && rows==EventTextLanes && after>0 && after<=.25f;
        }

        // A guard one step diagonally above the recipient can rule out
        // every centered row. Keep the pointer in the recipient's column.
        // Test the complete word, intervening bodies and earlier values again.
        private bool TryBesideThreat(ref EventTextFxInstance text,int precedingCount)
        {
            text.Width=FieldReadouts.TightSpan(text.Text,text.Numeric);
            text.Shift=text.Width%2==0?-8:0;
            for(int row=-1;row<EventTextLanes*2;row++)
            for(int side=0;side<2;side++)
            {
                int lane=row<0?text.Lane:row;
                if(lane<0 || row>=0 && row==text.Lane)continue;
                text.StartX=side==0?text.RecipientX:text.RecipientX-text.Width+1;
                if(text.StartX<0 || text.StartX+text.Width>Zone.Width ||
                    !CanPlaceEventText(text,lane,precedingCount)) continue;
                text.Lane=lane;
                return true;
            }
            return false;
        }

        private bool CanPlaceEventText(EventTextFxInstance text, int lane, int precedingCount)
        {
            // Only the actual map edge can open extra slots below a
            // recipient. Never switch sides to evade an intervening body.
            if (CompactReadouts && lane>=EventTextLanes && (text.Below || text.BaseY>=(text.Raised?1:0)+EventTextLanes))
                return false;
            text.Lane = lane;
            int row = EventTextRow(text);
            if (row < 0 || row >= Zone.Height) return false;
            // A complete label must not erase a disclosed one-cell actor body.
            // Only inspect its bounded candidate span, after the cell's fog
            // gate; hidden actors must not influence otherwise identical layout.
            for (int x = text.StartX; x < text.StartX + text.Width; x++)
                if (HasDisclosedActorAt(x,row,null)
                    || CompactReadouts && PeatWorksRelief.CoversLandmark(_currentZone,x,row)) return false;
            // A clear row can still imply the wrong recipient if another actor
            // lies between it and the owner. Check the whole glyph span, in
            // either direction (top-edge lanes can sit below their owner).
            var recipient = text.Anchor == null ? text.OriginCell : _currentZone.GetEntityCell(text.Anchor) ?? text.OriginCell;
            for (int y = Math.Min(row, recipient.Y) + 1; y < Math.Max(row, recipient.Y); y++)
                for (int x = text.StartX; x < text.StartX + text.Width; x++)
                    if (HasDisclosedActorAt(x, y, text.Anchor)) return false;
            for (int i = 0; i < precedingCount; i++)
            {
                var prior = _eventTexts[i];
                if (!prior.Placed || prior.DelayRemaining > 0f) continue;
                if (text.Anchor != null && ReferenceEquals(text.Anchor, prior.Anchor) && lane == prior.Lane) return false;
                if (row == EventTextRow(prior) && text.StartX <= prior.StartX + prior.Width
                    && prior.StartX <= text.StartX + text.Width) return false;
            }
            return true;
        }

        private bool HasDisclosedActorAt(int x, int y, Entity except)
        {
            // The upper body is lifted one row. Check its own disclosed
            // square before touching occupants. Ground visibility is unrelated.
            if (AsciiFxBus.FenDeck(_currentZone) && y+1<Zone.Height &&
                _currentZone.GetCell(x,y+1,WalkLevel.Upper) is { Explored:true,IsVisible:true } deck)
            {
                var other=deck.GetTopVisibleObject();
                if (other!=null && other!=except && (other.HasTag("Player") || other.HasTag("Creature")) &&
                    _currentZone.GetEntityCell(other)==deck && AsciiFxBus.CanShowEventText(_currentZone,other))
                    return true;
            }
            var cell = _currentZone.GetCell(x, y);
            if (cell == null || !cell.Explored || !cell.IsVisible) return false;
            var owner = cell.GetTopVisibleObject();
            if (owner != null && !ReferenceEquals(owner, except)
                && (owner.HasTag("Creature") || owner.HasTag("Player"))
                && ReferenceEquals(_currentZone.GetEntityCell(owner), cell)
                && AsciiFxBus.CanShowEventText(_currentZone, owner)) return true;
            return MovingBodyOverlapsCell?.Invoke(_currentZone, x, y, except) == true;
        }

        internal bool HasReadoutAt(Zone zone,int x,int y)
            => ReferenceEquals(zone,_currentZone) && EventTextCovers(x,y);

        private bool EventTextCovers(int x, int y)
        {
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var text = _eventTexts[i];
                if (!text.Placed || text.DelayRemaining > 0f || x < text.StartX-(text.StepX<0 ? 1 : 0) ||
                    x >= text.StartX+text.Width+(text.StepX>0 ? 1 : 0)) continue;
                int rows = EventTextRow(text) - y;
                if (rows == 0 || Math.Abs(rows * 24 - text.StepY) < 24) return true;
            }
            return false;
        }

        private void RenderEventTexts()
        {
            for (int i = 0; i < _eventTexts.Count; i++)
            {
                var text = _eventTexts[i];
                if (!text.Placed || text.DelayRemaining > 0f) continue;
                int row = EventTextRow(text);
                if (CompactReadouts)
                {
                    panels ??= new FieldReadouts(MaxEventTexts);
                    panels.Draw(_tilemap,i,text.StartX+text.Width/2,row,text.RecipientX,
                        row<text.BaseY,text.Text,text.Color,text.Numeric,
                        text.Numeric && text.Anchor?.HasTag("Player")==true,text.Shift,text.StepY,text.StepX);
                    continue;
                }
                for (int j = 0; j < text.Text.Length; j++)
                    RenderGlyphAt(text.StartX + j, row, text.Text[j], text.Color, isReadout: true);
            }
            panels?.Flush();
        }


        // In the open Beating the visible brush already carries its own
        // live flame. Keep the aura registered for renderer changes but
        // never scatter hit-like glyphs across adjacent unburnt cells.
        private bool PlantFlame(AuraEmitterInstance aura, Cell cell) =>
            CompactReadouts && aura.Theme==AsciiFxTheme.Fire && cell?.Level==WalkLevel.Ground &&
            BeatingRelief.NativeTinder(aura.Anchor) && aura.Anchor.HasEffect<BurningEffect>() &&
            aura.Anchor.GetPart<DestructiblePart>() is {Gone:false,HP:>0} &&
            FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone);

        private void UpdateAuras(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateAuras.Auto())
            {
                if (_auras.Count == 0)
                    return;

                var toRemove = _aurasToRemoveScratch;
                toRemove.Clear();
                foreach (KeyValuePair<AuraKey, AuraEmitterInstance> kvp in _auras)
                {
                    AuraEmitterInstance aura = kvp.Value;
                    if (aura == null || aura.Zone != _currentZone || aura.Anchor == null)
                    {
                        toRemove.Add(kvp.Key);
                        continue;
                    }

                    Cell anchorCell = _currentZone.GetEntityCell(aura.Anchor);
                    if (anchorCell == null)
                    {
                        toRemove.Add(kvp.Key);
                        continue;
                    }

                    FxThemeConfig config = GetThemeConfig(aura.Theme);
                    if (config.AuraGlyphs.Length == 0 || config.AuraColors.Length == 0)
                        continue;

                    if (SpellFxSettings.Mode == SpellFxMode.Off || PlantFlame(aura,anchorCell)) continue;
                    aura.SpawnTimer += deltaTime;
                    while (aura.SpawnTimer >= config.AuraInterval)
                    {
                        aura.SpawnTimer -= config.AuraInterval;
                        int particleCount = 1 + _rng.Next(2);
                        for (int i = 0; i < particleCount; i++)
                            SpawnAuraParticle(anchorCell.X, anchorCell.Y, config,aura);
                    }
                }

                for (int i = 0; i < toRemove.Count; i++)
                    _auras.Remove(toRemove[i]);
            }
        }

        private void SpawnAuraParticle(int centerX, int centerY, FxThemeConfig config,AuraEmitterInstance source)
        {
            if (config.AuraRising)
            {
                // Rising ember: spawns at anchor with slight random x offset, rises upward
                int xOffset = _rng.Next(3) - 1; // -1, 0, or 1
                int x = centerX + xOffset;
                int y = centerY;

                if (_currentZone == null || !_currentZone.InBounds(x, y))
                    return;

                _particles.Add(new ParticleFxInstance
                {
                    X = x,
                    Y = y,
                    Glyph = config.AuraGlyphs[_rng.Next(config.AuraGlyphs.Length)],
                    ColorString = config.AuraColors[_rng.Next(config.AuraColors.Length)],
                    Remaining = config.AuraRiseLifetime,
                    DY = -1, // -1 in game coords = upward on screen
                    MoveInterval = config.AuraRiseInterval,
                    IsAura = true
                });
            }
            else
            {
                // Standard static aura particle on a random neighbor cell
                Point offset = AuraOffsets[_rng.Next(AuraOffsets.Length)];
                int x = centerX + offset.X;
                int y = centerY + offset.Y;

                if (_currentZone == null || !_currentZone.InBounds(x, y))
                    return;

                _particles.Add(new ParticleFxInstance
                {
                    X = x,
                    Y = y,
                    Glyph = config.AuraGlyphs[_rng.Next(config.AuraGlyphs.Length)],
                    ColorString = config.AuraColors[_rng.Next(config.AuraColors.Length)],
                    Remaining = ParticleLifetime,
                    Venom = config==PoisonConfig ? source : null,
                    IsAura = true
                });
            }
        }

        private void UpdateChargeOrbits(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateChargeOrbits.Auto())
            {
                for (int i = _chargeOrbits.Count - 1; i >= 0; i--)
                {
                    ChargeOrbitFxInstance orbit = _chargeOrbits[i];
                    if (orbit.Anchor == null || orbit.Zone != _currentZone || _currentZone.GetEntityCell(orbit.Anchor) == null)
                    {
                        _chargeOrbits.RemoveAt(i);
                        continue;
                    }

                    float activeDelta = ConsumeDelay(ref orbit.DelayRemaining, deltaTime);
                    if (orbit.DelayRemaining > 0f)
                        continue;

                    orbit.Elapsed += activeDelta;
                    if (orbit.Elapsed >= orbit.Duration)
                        _chargeOrbits.RemoveAt(i);
                }
            }
        }

        private void UpdateRingWaves(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateRingWaves.Auto())
            {
                for (int i = _ringWaves.Count - 1; i >= 0; i--)
                {
                    RingWaveFxInstance ring = _ringWaves[i];
                    float activeDelta = ConsumeDelay(ref ring.DelayRemaining, deltaTime);
                    if (ring.DelayRemaining > 0f)
                        continue;

                    ring.Elapsed += activeDelta;
                    if (ring.Elapsed >= ring.StepDuration * ring.MaxRadius)
                        _ringWaves.RemoveAt(i);
                }
            }
        }

        private void UpdateBeams(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateBeams.Auto())
            {
                for (int i = _beams.Count - 1; i >= 0; i--)
                {
                    BeamFxInstance beam = _beams[i];
                    float activeDelta = ConsumeDelay(ref beam.DelayRemaining, deltaTime);
                    if (beam.DelayRemaining > 0f)
                        continue;

                    beam.Elapsed += activeDelta;
                    if (beam.Elapsed >= beam.Duration)
                        _beams.RemoveAt(i);
                }
            }
        }

        private void UpdateChainArcs(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateChainArcs.Auto())
            {
                for (int i = _chainArcs.Count - 1; i >= 0; i--)
                {
                    ChainArcFxInstance arc = _chainArcs[i];
                    float activeDelta = ConsumeDelay(ref arc.DelayRemaining, deltaTime);
                    if (arc.DelayRemaining > 0f)
                        continue;

                    arc.Elapsed += activeDelta;
                    if (arc.Elapsed >= arc.HopDuration * (arc.Hops.Count - 1))
                        _chainArcs.RemoveAt(i);
                }
            }
        }

        public void SpawnDustMote(int x, int y)
        {
            if (_dustMotes.Count >= MaxDustMotes)
                return;

            // Random slow drift direction
            float angle = (float)(_rng.NextDouble() * 2.0 * System.Math.PI);
            float speed = 0.3f + (float)_rng.NextDouble() * 0.2f;
            _dustMotes.Add(new DustMoteFxInstance
            {
                X = x + (float)_rng.NextDouble(),
                Y = y + (float)_rng.NextDouble(),
                DX = (float)System.Math.Cos(angle) * speed,
                DY = (float)System.Math.Sin(angle) * speed,
                Lifetime = 3f + (float)_rng.NextDouble() * 2f,
                Elapsed = 0f
            });
        }

        private void UpdateDustMotes(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateDustMotes.Auto())
            {
                for (int i = _dustMotes.Count - 1; i >= 0; i--)
                {
                    DustMoteFxInstance mote = _dustMotes[i];
                    mote.Elapsed += deltaTime;
                    if (mote.Elapsed >= mote.Lifetime)
                    {
                        _dustMotes.RemoveAt(i);
                        continue;
                    }
                    mote.X += mote.DX * deltaTime;
                    mote.Y += mote.DY * deltaTime;
                }
            }
        }

        private void RenderDustMote(DustMoteFxInstance mote)
        {
            int rx = Mathf.RoundToInt(mote.X);
            int ry = Mathf.RoundToInt(mote.Y);
            RenderGlyphAt(rx, ry, '\u00B7', "&K");
        }

        private void UpdateColumnRises(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateColumnRises.Auto())
            {
                for (int i = _columnRises.Count - 1; i >= 0; i--)
                {
                    ColumnRiseFxInstance col = _columnRises[i];
                    float activeDelta = ConsumeDelay(ref col.DelayRemaining, deltaTime);
                    if (col.DelayRemaining > 0f)
                        continue;

                    col.Elapsed += activeDelta;
                    float totalDuration = col.StepDuration * col.Height + col.LingerDuration;
                    if (col.Elapsed >= totalDuration)
                        _columnRises.RemoveAt(i);
                }
            }
        }

        private void UpdateProjectiles(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateProjectiles.Auto())
            {
                for (int i = _projectiles.Count - 1; i >= 0; i--)
                {
                    ProjectileFxInstance projectile = _projectiles[i];
                    if (projectile.Path == null || projectile.Path.Count == 0)
                    {
                        _projectiles.RemoveAt(i);
                        continue;
                    }

                    float activeDelta = ConsumeDelay(ref projectile.DelayRemaining, deltaTime);
                    if (projectile.DelayRemaining > 0f)
                        continue;

                    FxThemeConfig config = GetThemeConfig(projectile.Theme);
                    projectile.StepTimer += activeDelta;

                    while (projectile.StepTimer >= config.ProjectileStepTime)
                    {
                        projectile.StepTimer -= config.ProjectileStepTime;

                        if (projectile.CurrentIndex < projectile.Path.Count - 1)
                        {
                            projectile.CurrentIndex++;
                            continue;
                        }

                        Point impact = projectile.Path[projectile.Path.Count - 1];
                        _bursts.Add(new BurstFxInstance
                        {
                            Theme = projectile.Theme,
                            X = impact.X,
                            Y = impact.Y,
                            Duration = DefaultBurstDuration,
                            BlocksTurnAdvance = projectile.BlocksTurnAdvance
                        });
                        _projectiles.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private void UpdateBursts(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateBursts.Auto())
            {
                for (int i = _bursts.Count - 1; i >= 0; i--)
                {
                    BurstFxInstance burst = _bursts[i];
                    float activeDelta = ConsumeDelay(ref burst.DelayRemaining, deltaTime);
                    if (burst.DelayRemaining > 0f)
                        continue;

                    burst.Elapsed += activeDelta;
                    if (burst.Elapsed >= burst.Duration)
                        _bursts.RemoveAt(i);
                }
            }
        }

        private void UpdateParticles(float deltaTime)
        {
            using (PerformanceMarkers.Fx.UpdateParticles.Auto())
            {
                for (int i = _particles.Count - 1; i >= 0; i--)
                {
                    ParticleFxInstance particle = _particles[i];
                    if (particle.Alert && !PlaceAlert(particle))
                    {
                        _particles.RemoveAt(i);
                        continue;
                    }
                    if (particle.HitTarget != null)
                    {
                        if (WaitingForContact?.Invoke(particle.HitTarget, particle.HitOrigin) == true || PendingStrike(particle.StrikeId)) continue;
                        particle.HitTarget = null;
                        particle.HitOrigin = null;
                    }
                    if (particle.PairedMissId != null)
                    {
                        var cue = PairedMiss?.Invoke(particle.PairedMissId);
                        // A lost owner or interrupted pair cancels a queued
                        // dash. Never reassign it to a later occupant.
                        if (cue == BiteMiss.Hold) { particle.HeldMiss = true; continue; }
                        if (cue != BiteMiss.Show) { _particles.RemoveAt(i); continue; }
                        particle.HeldMiss = false;
                    }
                    else if (particle.HeldMiss)
                    {
                        particle.HeldMiss = WaitingForMiss?.Invoke(particle.X, particle.Y) == true || PendingStrike(particle.StrikeId);
                        if (particle.HeldMiss) continue;
                    }

                    // Handle delay before particle becomes active
                    if (particle.DelayRemaining > 0f)
                    {
                        particle.DelayRemaining -= deltaTime;
                        continue;
                    }

                    particle.Remaining -= deltaTime;
                    if (particle.Remaining <= 0f)
                    {
                        _particles.RemoveAt(i);
                        continue;
                    }

                    // Rising particles move upward periodically
                    if (particle.DY != 0 && particle.MoveInterval > 0f)
                    {
                        particle.MoveTimer += deltaTime;
                        while (particle.MoveTimer >= particle.MoveInterval)
                        {
                            particle.MoveTimer -= particle.MoveInterval;
                            particle.Y += particle.DY;
                        }
                    }
                }
            }
        }

        private void Render()
        {
            var frame = NativeFrame;
            frame?.BeginFrame(_currentZone);
            try
            {
                using (PerformanceMarkers.Fx.Render.Auto())
                {
                    if (_tilemap == null)
                        return;

                    bool hasVisibleFx = _projectiles.Count > 0 || _bursts.Count > 0 || _particles.Count > 0 ||
                                        _beams.Count > 0 || _chargeOrbits.Count > 0 || _ringWaves.Count > 0 ||
                                        _chainArcs.Count > 0 || _columnRises.Count > 0 || _eventTexts.Count > 0 ||
                                        _dustMotes.Count > 0 || (SpellFxSettings.Mode == SpellFxMode.Off && _auras.Count > 0);
                    if (!hasVisibleFx && !_hadVisibleFxLastFrame)
                        return;

                    _tilemap.ClearAllTiles();
                    PerformanceDiagnostics.RecordTilemapClear();

                    if (SpellFxSettings.Mode == SpellFxMode.Off)
                        foreach (var aura in _auras.Values)
                        {
                            var at = _currentZone.GetEntityCell(aura.Anchor);
                            var config = GetThemeConfig(aura.Theme);
                            if (PlantFlame(aura,at) || DrawVenom(aura)) continue;
                            if (at != null && config.AuraGlyphs.Length > 0 && config.AuraColors.Length > 0)
                                RenderGlyphAt(at.X, at.Y, config.AuraGlyphs[0], config.AuraColors[0], isAura: true);
                        }

                    for (int i = 0; i < _particles.Count; i++)
                        RenderParticle(_particles[i]);

                    for (int i = 0; i < _dustMotes.Count; i++)
                        RenderDustMote(_dustMotes[i]);

                    for (int i = 0; i < _ringWaves.Count; i++)
                        RenderRingWave(_ringWaves[i]);

                    for (int i = 0; i < _chargeOrbits.Count; i++)
                        RenderChargeOrbit(_chargeOrbits[i]);

                    for (int i = 0; i < _beams.Count; i++)
                        RenderBeam(_beams[i]);

                    for (int i = 0; i < _chainArcs.Count; i++)
                        RenderChainArc(_chainArcs[i]);

                    for (int i = 0; i < _columnRises.Count; i++)
                        RenderColumnRise(_columnRises[i]);

                    for (int i = 0; i < _projectiles.Count; i++)
                        RenderProjectile(_projectiles[i]);

                    for (int i = 0; i < _bursts.Count; i++)
                        RenderBurst(_bursts[i]);

                    RenderEventTexts();

                    _hadVisibleFxLastFrame = hasVisibleFx;
                }
            }
            finally { frame?.EndFrame(); }
        }

        private void RenderChargeOrbit(ChargeOrbitFxInstance orbit)
        {
            if (orbit.DelayRemaining > 0f || orbit.Anchor == null || _currentZone == null)
                return;

            Cell anchorCell = _currentZone.GetEntityCell(orbit.Anchor);
            if (anchorCell == null)
                return;

            FxThemeConfig config = GetThemeConfig(orbit.Theme);
            if (config.ChargeGlyphs.Length == 0 || config.ChargeColors.Length == 0)
                return;

            List<Point> offsets = GetRingOffsets(Math.Max(1, orbit.Radius));
            if (offsets.Count == 0)
                return;

            int phase = Math.Abs((int)(orbit.Elapsed / OrbitFrameDuration)) % offsets.Count;
            int count = Math.Min(4, offsets.Count);
            int step = Math.Max(1, offsets.Count / count);
            for (int i = 0; i < count; i++)
            {
                Point offset = offsets[(phase + (i * step)) % offsets.Count];
                char glyph = config.ChargeGlyphs[(phase + i) % config.ChargeGlyphs.Length];
                string color = config.ChargeColors[(phase + i) % config.ChargeColors.Length];
                RenderGlyphAt(anchorCell.X + offset.X, anchorCell.Y + offset.Y, glyph, color);
            }
        }

        private void RenderRingWave(RingWaveFxInstance ring)
        {
            if (ring.DelayRemaining > 0f)
                return;

            FxThemeConfig config = GetThemeConfig(ring.Theme);
            if (config.RingGlyphs.Length == 0 || config.RingColors.Length == 0)
                return;

            int radius = Mathf.Clamp((int)(ring.Elapsed / ring.StepDuration) + 1, 1, ring.MaxRadius);
            char glyph = config.RingGlyphs[Math.Min(radius - 1, config.RingGlyphs.Length - 1)];
            string color = config.RingColors[Math.Min(radius - 1, config.RingColors.Length - 1)];

            List<Point> offsets = GetRingOffsets(radius);
            for (int i = 0; i < offsets.Count; i++)
                RenderGlyphAt(ring.X + offsets[i].X, ring.Y + offsets[i].Y, glyph, color);
        }

        private void RenderBeam(BeamFxInstance beam)
        {
            if (beam.DelayRemaining > 0f || beam.Path == null || beam.Path.Count == 0)
                return;

            FxThemeConfig config = GetThemeConfig(beam.Theme);
            string[] colors = config.BeamColors.Length > 0 ? config.BeamColors : config.ProjectileColors;
            if (colors.Length == 0)
                colors = DefaultBeamColors;

            char glyph = GetBeamGlyph(beam.DX, beam.DY);
            for (int i = 0; i < beam.Path.Count; i++)
            {
                Point point = beam.Path[i];
                string color = colors[i % colors.Length];
                RenderGlyphAt(point.X, point.Y, glyph, color);
            }
        }

        private void RenderChainArc(ChainArcFxInstance arc)
        {
            if (arc.DelayRemaining > 0f || arc.Hops == null || arc.Hops.Count < 2)
                return;

            FxThemeConfig config = GetThemeConfig(arc.Theme);
            if (config.ChainGlyphs.Length == 0 || config.ChainColors.Length == 0)
                return;

            int hopIndex = Mathf.Clamp((int)(arc.Elapsed / arc.HopDuration), 0, arc.Hops.Count - 2);
            Point start = arc.Hops[hopIndex];
            Point end = arc.Hops[hopIndex + 1];
            List<Point> points = GetLinePoints(start, end);
            for (int i = 0; i < points.Count; i++)
            {
                char glyph = config.ChainGlyphs[(hopIndex + i) % config.ChainGlyphs.Length];
                string color = config.ChainColors[(hopIndex + i) % config.ChainColors.Length];
                RenderGlyphAt(points[i].X, points[i].Y, glyph, color);
            }
        }

        private void RenderColumnRise(ColumnRiseFxInstance col)
        {
            if (col.DelayRemaining > 0f)
                return;

            FxThemeConfig config = GetThemeConfig(col.Theme);
            if (config.ColumnGlyphs == null || config.ColumnGlyphs.Length == 0 ||
                config.ColumnColors == null || config.ColumnColors.Length == 0)
                return;

            // How many cells have appeared so far (bottom-to-top)
            int revealedCells = Mathf.Clamp((int)(col.Elapsed / col.StepDuration) + 1, 0, col.Height);

            // Render each revealed cell: bottom cell is at (X, Y), rising upward (Y-1 in game coords)
            for (int h = 0; h < revealedCells; h++)
            {
                int cellY = col.Y - h; // upward in game coords
                char glyph = config.ColumnGlyphs[Math.Min(h, config.ColumnGlyphs.Length - 1)];
                string color = config.ColumnColors[Math.Min(h, config.ColumnColors.Length - 1)];
                RenderGlyphAt(col.X, cellY, glyph, color);
            }
        }

        private void RenderProjectile(ProjectileFxInstance projectile)
        {
            if (projectile.DelayRemaining > 0f)
                return;

            FxThemeConfig config = GetThemeConfig(projectile.Theme);
            int currentIndex = projectile.CurrentIndex;
            if (currentIndex < 0 || currentIndex >= projectile.Path.Count)
                return;

            if (projectile.Trail)
            {
                for (int i = 0; i < currentIndex; i++)
                {
                    Point trailPoint = projectile.Path[i];
                    RenderGlyphAt(
                        trailPoint.X,
                        trailPoint.Y,
                        ResolveTrailGlyph(config),
                        ResolveTrailColor(config),flight:FlightSample(projectile,i));
                }
            }

            Point head = projectile.Path[currentIndex];
            char glyph = ResolveProjectileGlyph(config, currentIndex);
            string color = ResolveProjectileColor(config, currentIndex);
            RenderGlyphAt(head.X, head.Y, glyph, color,flight:FlightSample(projectile,currentIndex));
        }

        private static ThrowFlightPoint? FlightSample(ProjectileFxInstance projectile,int index)
            => projectile.ThrowFlight!=null && index<projectile.ThrowFlight.Count ? projectile.ThrowFlight[index] : (ThrowFlightPoint?)null;

        private void RenderBurst(BurstFxInstance burst)
        {
            if (burst.DelayRemaining > 0f)
                return;

            FxThemeConfig config = GetThemeConfig(burst.Theme);
            int frameCount = config.BurstGlyphs.Length;
            if (frameCount == 0)
                return;

            float frameDuration = burst.Duration / frameCount;
            int frame = Mathf.Clamp((int)(burst.Elapsed / frameDuration), 0, frameCount - 1);
            char glyph = config.BurstGlyphs[frame];
            string color = config.BurstColors[Math.Min(frame, config.BurstColors.Length - 1)];

            RenderGlyphAt(burst.X, burst.Y, glyph, color);
            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                int x = burst.X + CardinalOffsets[i].X;
                int y = burst.Y + CardinalOffsets[i].Y;
                RenderGlyphAt(x, y, glyph, color);
            }
        }

        // A green square on nearby sand reads as a target. Keep the real
        // pulse and leave a pair of drops at the poisoned owner's hem.
        private bool DrawVenom(AuraEmitterInstance source)
        {
            var actor=source.Anchor;
            if(!CompactReadouts || source.Theme!=AsciiFxTheme.Poison || actor?.HasTag("Player")!=true ||
                !FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone)) return false;
            if(!_auras.TryGetValue(new AuraKey(actor,source.Theme),out var current) || current!=source ||
                !AsciiFxBus.CanShowEventText(_currentZone,actor) ||
                _currentZone.GetEntityCell(actor) is not { Level:WalkLevel.Ground } at ||
                at.GetTopVisibleObject()!=actor) return true;
            var pos=new Vector3Int(at.X,Zone.Height-1-at.Y,0);
            if(_tilemap.HasTile(pos)) return true;
            panels??=new FieldReadouts(MaxEventTexts);
            _tilemap.SetTile(pos,panels.Venom());
            _tilemap.SetTileFlags(pos,TileFlags.None);
            _tilemap.SetTransformMatrix(pos,Matrix4x4.identity);
            _tilemap.SetColor(pos,Color.white);
            return true;
        }

        // BrainPart and BoredGoal put the notice one cell north of
        // the sighting. Both cells must remain disclosed.
        private bool AlertVisible(int x,int y) =>
            _currentZone.GetCell(x,y) is { IsVisible:true, Explored:true } &&
            _currentZone.GetCell(x,y+1) is { IsVisible:true, Explored:true };

        // Keep the original receipt and the moving creature disclosed.
        // A replacement in the vacated cell never inherits this notice.
        private bool PlaceAlert(ParticleFxInstance particle)
        {
            var owner = particle.AlertOwner;
            if (owner == null) return AlertVisible(particle.X, particle.Y);
            if (!AsciiFxBus.IsReadoutOriginVisible(_currentZone, particle.AlertOrigin)
                || !AlertVisible(particle.AlertOrigin.X, particle.AlertOrigin.Y-1)
                || !AsciiFxBus.CanShowEventText(_currentZone, owner)
                || _currentZone.GetEntityCell(owner) is not { Level:WalkLevel.Ground } at
                || at.GetTopVisibleObject() != owner || !AlertVisible(at.X, at.Y-1)) return false;

            particle.X = at.X;
            particle.Y = at.Y-1;
            var offset = AlertStride?.Invoke(owner, at) ?? Vector3.zero;
            particle.AlertOffset = offset;
            if (offset == Vector3.zero) return true;
            // A subcell stride can straddle a fog edge. Reject the cue
            // unless all cells swept by its tile are still visible.
            float px = at.X + offset.x, py = at.Y-1 - offset.y/1.5f;
            for (int y=Mathf.FloorToInt(py); y<=Mathf.CeilToInt(py); y++)
            for (int x=Mathf.FloorToInt(px); x<=Mathf.CeilToInt(px); x++)
                if (!AlertVisible(x,y)) return false;
            return true;
        }

        private void RenderParticle(ParticleFxInstance particle)
        {
            if (particle.HitTarget != null || particle.HeldMiss || particle.DelayRemaining > 0f)
                return;
            if (particle.Venom!=null && DrawVenom(particle.Venom)) return;
            bool miss = CompactReadouts && !particle.IsAura && particle.Glyph=='-' && particle.ColorString=="&y"
                && FlatPixelBeatingMaterialsCatalog.IsSupportedZone(_currentZone);
            RenderGlyphAt(particle.X, particle.Y, particle.Glyph, particle.ColorString, particle.IsAura, miss:miss,
                alert:particle.Alert && CompactReadouts, alertOffset:particle.AlertOffset,
                paired:particle.PairedMissId!=null);
        }

        private void RenderGlyphAt(int x, int y, char glyph, string colorString, bool isAura = false, bool isReadout = false, ThrowFlightPoint? flight = null, bool miss = false, bool alert = false, Vector3 alertOffset = default, bool paired = false)
        {
            if (_tilemap == null || _currentZone == null || !_currentZone.InBounds(x, y))
                return;

            var cell = _currentZone.GetCell(x, y, flight?.Level ?? WalkLevel.Ground);
            // Readouts have already passed strict origin AND current-owner visibility.
            // Keep the whole word readable when its letters extend beyond that visible cell.
            if (!isReadout && ClipToFieldOfView && (cell == null || !cell.Explored || !cell.IsVisible))
                return;

            Tile tile = isReadout ? CP437TilesetGenerator.GetUiTile(glyph) : CP437TilesetGenerator.GetTile(glyph);
            if (tile == null)
                return;

            Vector3Int tilePos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            // Whitespace refuses native geometry and removes any earlier native mark.
            // Also suppress covered decoration before it can allocate a native view
            // that the last-drawn word would immediately destroy on every frame.
            bool readoutCell = isReadout || (NativeFrame != null && EventTextCovers(x, y));
            var offset=flight.HasValue ? new Vector3((float)(flight.Value.X-x),(float)flight.Value.Height-.64f,(float)(y-flight.Value.Y)) : Vector3.zero;
            if(!Village3DProjection.Finite(offset.x)||!Village3DProjection.Finite(offset.y)||!Village3DProjection.Finite(offset.z))offset=Vector3.zero;
            if (NativeFrame?.TryDraw(x, y, readoutCell ? ' ' : glyph, colorString,offset) == true)
            { _tilemap.SetTile(tilePos, null); return; }
            if (miss || alert)
            {
                panels ??= new FieldReadouts(MaxEventTexts);
                tile = miss ? panels.Miss() : panels.Alert(HasDisclosedActorAt(x,y,null));
                // The traveler's stride can briefly enter the row above.
                // Keep the dash clear of that same hood throughout the pair,
                // while honoring another visible body or word in that row.
                if (miss && paired && _currentZone.GetCell(x,y-1) is { IsVisible:true,Explored:true }
                    && !HasDisclosedActorAt(x,y-1,cell.GetTopVisibleObject()) && !EventTextCovers(x,y-1)
                    && !PeatWorksRelief.CoversLandmark(_currentZone,x,y-1))
                    offset.z+=6f/16f;
            }
            _tilemap.SetTile(tilePos, tile);
            _tilemap.SetTileFlags(tilePos, TileFlags.None);
            // Reset every draw: explicit feedback can reuse an aura cell within
            // this frame, or after the coordinator returns to fallback presentation.
            if (flight?.Level == WalkLevel.Upper) offset.z += ArchwayArt.Lift/16f;
            _tilemap.SetTransformMatrix(tilePos, isAura && CompactAuras ? CompactAuraTransform :
                Matrix4x4.Translate(alert ? alertOffset : new Vector3(offset.x,offset.z,0)));
            _tilemap.SetColor(tilePos, miss || alert ? Color.white : QudColorParser.Parse(colorString));
        }

        private bool ComputeHasBlockingFx()
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                if (_projectiles[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _bursts.Count; i++)
            {
                if (_bursts[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _beams.Count; i++)
            {
                if (_beams[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _chargeOrbits.Count; i++)
            {
                if (_chargeOrbits[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _ringWaves.Count; i++)
            {
                if (_ringWaves[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _chainArcs.Count; i++)
            {
                if (_chainArcs[i].BlocksTurnAdvance)
                    return true;
            }

            for (int i = 0; i < _columnRises.Count; i++)
            {
                if (_columnRises[i].BlocksTurnAdvance)
                    return true;
            }

            return false;
        }

        private void RemoveAura(Entity anchor, AsciiFxTheme theme)
        {
            if (anchor == null)
                return;

            _auras.Remove(new AuraKey(anchor, theme));
        }

        private static FxThemeConfig GetThemeConfig(AsciiFxTheme theme)
        {
            switch (theme)
            {
                case AsciiFxTheme.Ice:
                    return IceConfig;
                case AsciiFxTheme.Poison:
                    return PoisonConfig;
                case AsciiFxTheme.Arcane:
                    return ArcaneConfig;
                case AsciiFxTheme.Lightning:
                    return LightningConfig;
                case AsciiFxTheme.WellFouled:
                    return WellFouledConfig;
                case AsciiFxTheme.WellClean:
                    return WellCleanConfig;
                case AsciiFxTheme.WellImproved:
                    return WellImprovedConfig;
                case AsciiFxTheme.Campfire:
                    return CampfireConfig;
                case AsciiFxTheme.OvenBroken:
                    return OvenBrokenConfig;
                case AsciiFxTheme.OvenWorking:
                    return OvenWorkingConfig;
                case AsciiFxTheme.OvenImproved:
                    return OvenImprovedConfig;
                case AsciiFxTheme.LanternDark:
                    return LanternDarkConfig;
                case AsciiFxTheme.LanternLit:
                    return LanternLitConfig;
                case AsciiFxTheme.LanternBright:
                    return LanternBrightConfig;
                case AsciiFxTheme.Earth:
                    return EarthConfig;
                case AsciiFxTheme.ThrownObject:
                    return ThrownObjectConfig;
                case AsciiFxTheme.Water:
                    return WaterConfig;
                case AsciiFxTheme.Holy:
                    return HolyConfig;
                default:
                    return FireConfig;
            }
        }

        private static float ConsumeDelay(ref float delayRemaining, float deltaTime)
        {
            if (delayRemaining <= 0f)
                return deltaTime;
            if (deltaTime <= 0f)
                return 0f;
            if (deltaTime <= delayRemaining)
            {
                delayRemaining -= deltaTime;
                return 0f;
            }

            float remainder = deltaTime - delayRemaining;
            delayRemaining = 0f;
            return remainder;
        }

        private static char ResolveProjectileGlyph(FxThemeConfig config, int currentIndex)
        {
            if (config.ProjectileGlyphs != null && config.ProjectileGlyphs.Length > 0)
                return config.ProjectileGlyphs[currentIndex % config.ProjectileGlyphs.Length];
            if (config.BurstGlyphs != null && config.BurstGlyphs.Length > 0)
                return config.BurstGlyphs[Math.Min(currentIndex, config.BurstGlyphs.Length - 1)];
            if (config.TrailGlyph != '\0')
                return config.TrailGlyph;
            return '*';
        }

        private static string ResolveProjectileColor(FxThemeConfig config, int currentIndex)
        {
            if (config.ProjectileColors != null && config.ProjectileColors.Length > 0)
                return config.ProjectileColors[currentIndex % config.ProjectileColors.Length];
            if (config.BurstColors != null && config.BurstColors.Length > 0)
                return config.BurstColors[Math.Min(currentIndex, config.BurstColors.Length - 1)];
            if (!string.IsNullOrEmpty(config.TrailColor))
                return config.TrailColor;
            return "&W";
        }

        private static char ResolveTrailGlyph(FxThemeConfig config)
        {
            if (config.TrailGlyph != '\0')
                return config.TrailGlyph;
            if (config.ProjectileGlyphs != null && config.ProjectileGlyphs.Length > 0)
                return config.ProjectileGlyphs[0];
            if (config.BurstGlyphs != null && config.BurstGlyphs.Length > 0)
                return config.BurstGlyphs[0];
            return '.';
        }

        private static string ResolveTrailColor(FxThemeConfig config)
        {
            if (!string.IsNullOrEmpty(config.TrailColor))
                return config.TrailColor;
            if (config.ProjectileColors != null && config.ProjectileColors.Length > 0)
                return config.ProjectileColors[0];
            if (config.BurstColors != null && config.BurstColors.Length > 0)
                return config.BurstColors[0];
            return "&W";
        }

        private static char GetBeamGlyph(int dx, int dy)
        {
            if (dy == 0)
                return '=';
            if (dx == 0)
                return '|';
            return dx == dy ? '\\' : '/';
        }

        private static List<Point> GetRingOffsets(int radius)
        {
            var offsets = new List<Point>();
            if (radius <= 0)
                return offsets;

            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) == radius)
                        offsets.Add(new Point(x, y));
                }
            }

            return offsets;
        }

        private static List<Point> GetLinePoints(Point start, Point end)
        {
            var result = new List<Point>();
            int x0 = start.X;
            int y0 = start.Y;
            int x1 = end.X;
            int y1 = end.Y;
            int dx = Math.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;

            while (true)
            {
                result.Add(new Point(x0, y0));
                if (x0 == x1 && y0 == y1)
                    break;

                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x0 += sx;
                }
                if (e2 <= dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }

            return result;
        }

        private class ProjectileFxInstance
        {
            public AsciiFxTheme Theme;
            public List<Point> Path;
            public List<ThrowFlightPoint> ThrowFlight;
            public bool Trail;
            public bool BlocksTurnAdvance;
            public int CurrentIndex;
            public float StepTimer;
            public float DelayRemaining;
        }

        private class BurstFxInstance
        {
            public AsciiFxTheme Theme;
            public int X;
            public int Y;
            public float Elapsed;
            public float Duration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private class ParticleFxInstance
        {
            public int X;
            public int Y;
            public char Glyph;
            public string ColorString;
            public float Remaining;
            public float DelayRemaining;
            public bool IsAura, HeldMiss, Alert;
            public Entity AlertOwner;
            public Cell AlertOrigin;
            public Vector3 AlertOffset;
            public string PairedMissId;
            public AuraEmitterInstance Venom;
            public string StrikeId;
            public Entity HitTarget;
            public Cell HitOrigin;
            // Rising particle support
            public int DY;
            public float MoveInterval;
            public float MoveTimer;
        }

        private struct EventTextFxInstance
        {
            public Entity Anchor;
            public Cell OriginCell, BelowCell;
            public BleedingEffect Bleed;
            public string Text, Color, StrikeId;
            public int OriginX, OriginY, StartX, BaseY, Lane, Number, Width, RecipientX, Shift, StepX, StepY;
            public float Duration, Remaining, DelayRemaining;
            public bool Numeric, AllowOriginOnly, Placed, Below, Raised, Held, WetStep, Waited;
        }

        private class AuraEmitterInstance
        {
            public Zone Zone;
            public Entity Anchor;
            public AsciiFxTheme Theme;
            public float SpawnTimer;
        }

        private class BeamFxInstance
        {
            public AsciiFxTheme Theme;
            public List<Point> Path;
            public int DX;
            public int DY;
            public float Elapsed;
            public float Duration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private class ChargeOrbitFxInstance
        {
            public Zone Zone;
            public Entity Anchor;
            public AsciiFxTheme Theme;
            public int Radius;
            public float Elapsed;
            public float Duration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private class RingWaveFxInstance
        {
            public AsciiFxTheme Theme;
            public int X;
            public int Y;
            public int MaxRadius;
            public float Elapsed;
            public float StepDuration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private class ChainArcFxInstance
        {
            public AsciiFxTheme Theme;
            public List<Point> Hops;
            public float Elapsed;
            public float HopDuration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private class DustMoteFxInstance
        {
            public float X, Y;
            public float DX, DY;
            public float Elapsed, Lifetime;
        }

        private class ColumnRiseFxInstance
        {
            public AsciiFxTheme Theme;
            public int X;
            public int Y;
            public int Height;
            public float Elapsed;
            public float StepDuration;
            public float LingerDuration;
            public bool BlocksTurnAdvance;
            public float DelayRemaining;
        }

        private readonly struct AuraKey : IEquatable<AuraKey>
        {
            public readonly Entity Anchor;
            public readonly AsciiFxTheme Theme;

            public bool Equals(AuraKey other) => ReferenceEquals(Anchor,other.Anchor) && Theme==other.Theme;
            public override bool Equals(object value) => value is AuraKey key && Equals(key);
            public override int GetHashCode() => unchecked((Anchor?.GetHashCode()??0)*397^(int)Theme);

            public AuraKey(Entity anchor, AsciiFxTheme theme)
            {
                Anchor = anchor;
                Theme = theme;
            }
        }

        private class FxThemeConfig
        {
            public char[] ProjectileGlyphs;
            public string[] ProjectileColors;
            public char TrailGlyph;
            public string TrailColor;
            public float ProjectileStepTime;
            public char[] BurstGlyphs;
            public string[] BurstColors;
            public char[] AuraGlyphs;
            public string[] AuraColors;
            public float AuraInterval;
            public char[] ChargeGlyphs;
            public string[] ChargeColors;
            public string[] BeamColors;
            public char[] RingGlyphs;
            public string[] RingColors;
            public char[] ChainGlyphs;
            public string[] ChainColors;
            // Rising aura particles: if true, aura particles spawn at the anchor
            // and rise upward (dy=-1 in game coords) instead of static neighbor dots
            public bool AuraRising;
            public float AuraRiseInterval;  // seconds between each upward step
            public float AuraRiseLifetime;  // total particle lifetime (determines rise height)
            // ColumnRise FX: glyphs appear bottom-to-top at a target position
            public char[] ColumnGlyphs;
            public string[] ColumnColors;
        }

        private static readonly string[] DefaultBeamColors = { "&W" };

        private static readonly Point[] CardinalOffsets =
        {
            new Point(0, -1),
            new Point(1, 0),
            new Point(0, 1),
            new Point(-1, 0)
        };

        private static readonly Point[] AuraOffsets =
        {
            new Point(-1, -1),
            new Point(0, -1),
            new Point(1, -1),
            new Point(-1, 0),
            new Point(1, 0),
            new Point(-1, 1),
            new Point(0, 1),
            new Point(1, 1)
        };

        private static readonly FxThemeConfig FireConfig = new FxThemeConfig
        {
            ProjectileGlyphs = new[] { '*', '+', 'x', 'X' },
            ProjectileColors = new[] { "&R", "&Y" },
            TrailGlyph = '.',
            TrailColor = "&R",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', '+', 'x' },
            BurstColors = new[] { "&R", "&Y", "&W" },
            AuraGlyphs = new[] { '*', '\u00B7', '+' },
            AuraColors = new[] { "&R", "&Y" },
            AuraInterval = 0.15f,
            ChargeGlyphs = new[] { '*', '+', 'o' },
            ChargeColors = new[] { "&R", "&Y" },
            BeamColors = new[] { "&R", "&Y", "&W" },
            RingGlyphs = new[] { '*', '+' },
            RingColors = new[] { "&R", "&Y", "&W" },
            ChainGlyphs = new[] { '*', '+', '~' },
            ChainColors = new[] { "&R", "&Y" },
            ColumnGlyphs = Array.Empty<char>(),
            ColumnColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig IceConfig = new FxThemeConfig
        {
            ProjectileGlyphs = new[] { '*', 'o', '+' },
            ProjectileColors = new[] { "&C", "&Y", "&B" },
            TrailGlyph = '.',
            TrailColor = "&C",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', '+', 'o' },
            BurstColors = new[] { "&C", "&Y", "&C" },
            AuraGlyphs = new[] { '*', '\u00B7' },
            AuraColors = new[] { "&C", "&B" },
            AuraInterval = 0.25f,
            ChargeGlyphs = new[] { 'o', '*', '.' },
            ChargeColors = new[] { "&C", "&W", "&B" },
            BeamColors = new[] { "&C", "&W", "&B" },
            RingGlyphs = new[] { 'o', '*' },
            RingColors = new[] { "&C", "&W", "&B" },
            ChainGlyphs = new[] { '*', 'o', '+' },
            ChainColors = new[] { "&C", "&W" },
            ColumnGlyphs = Array.Empty<char>(),
            ColumnColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig PoisonConfig = new FxThemeConfig
        {
            ProjectileGlyphs = new[] { 'o', 'O', '*' },
            ProjectileColors = new[] { "&G", "&g", "&y" },
            TrailGlyph = '.',
            TrailColor = "&g",
            ProjectileStepTime = 0.05f,
            BurstGlyphs = new[] { 'o', '*' },
            BurstColors = new[] { "&G", "&g" },
            AuraGlyphs = new[] { 'o', '\u00B7' },
            AuraColors = new[] { "&G", "&g" },
            AuraInterval = 0.20f,
            ChargeGlyphs = new[] { 'o', '*', '.' },
            ChargeColors = new[] { "&G", "&g" },
            BeamColors = new[] { "&G", "&g", "&y" },
            RingGlyphs = new[] { 'o', '*' },
            RingColors = new[] { "&G", "&g" },
            ChainGlyphs = new[] { '~', 'o', '*' },
            ChainColors = new[] { "&G", "&g" },
            ColumnGlyphs = Array.Empty<char>(),
            ColumnColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig ArcaneConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = new[] { "&M", "&C", "&Y" },
            TrailGlyph = '.',
            TrailColor = "&M",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', 'X', '+' },
            BurstColors = new[] { "&W", "&M", "&Y" },
            AuraGlyphs = new[] { '*', '\u00B7', '+' },
            AuraColors = new[] { "&M", "&C" },
            AuraInterval = 0.20f,
            ChargeGlyphs = new[] { '*', 'o', '+' },
            ChargeColors = new[] { "&M", "&C", "&Y" },
            BeamColors = new[] { "&M", "&W", "&C" },
            RingGlyphs = new[] { '*', 'o', '+' },
            RingColors = new[] { "&M", "&C", "&Y" },
            ChainGlyphs = new[] { '*', '+', 'o' },
            ChainColors = new[] { "&M", "&W", "&C" },
            ColumnGlyphs = Array.Empty<char>(),
            ColumnColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig LightningConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = new[] { "&Y", "&W", "&C" },
            TrailGlyph = '.',
            TrailColor = "&Y",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', 'Z', '+' },
            BurstColors = new[] { "&W", "&Y" },
            AuraGlyphs = new[] { '*', 'z' },
            AuraColors = new[] { "&Y", "&W" },
            AuraInterval = 0.10f,
            ChargeGlyphs = new[] { '*', 'z', 'Z' },
            ChargeColors = new[] { "&Y", "&W", "&C" },
            BeamColors = new[] { "&Y", "&W", "&C" },
            RingGlyphs = new[] { '*', 'Z', '+' },
            RingColors = new[] { "&Y", "&W" },
            ChainGlyphs = new[] { '~', 'z', 'Z', '*' },
            ChainColors = new[] { "&Y", "&W", "&C" },
            ColumnGlyphs = Array.Empty<char>(),
            ColumnColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig WellFouledConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&y",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&y", "&w" },
            AuraInterval = 0.40f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig WellCleanConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&c",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&c", "&C" },
            AuraInterval = 0.80f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig WellImprovedConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&C",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.', '*' },
            AuraColors = new[] { "&C", "&Y" },
            AuraInterval = 0.60f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig CampfireConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&R",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&R", "&Y", "&W" },
            AuraInterval = 0.15f,
            AuraRising = true,
            AuraRiseInterval = 0.12f,  // move up one cell every 0.12s
            AuraRiseLifetime = 0.50f,  // live ~4 cells of rise
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig OvenBrokenConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&K",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&K", "&y" },
            AuraInterval = 0.50f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig OvenWorkingConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&R",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&R", "&Y" },
            AuraInterval = 0.70f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig OvenImprovedConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&Y",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.', '*' },
            AuraColors = new[] { "&Y", "&W" },
            AuraInterval = 0.60f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig LanternDarkConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&K",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&K", "&w" },
            AuraInterval = 0.60f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig LanternLitConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&Y",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.' },
            AuraColors = new[] { "&Y", "&y" },
            AuraInterval = 0.70f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig LanternBrightConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&W",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = Array.Empty<char>(),
            BurstColors = Array.Empty<string>(),
            AuraGlyphs = new[] { '.', '*' },
            AuraColors = new[] { "&W", "&Y" },
            AuraInterval = 0.50f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig EarthConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&w",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', '+', '=' },
            BurstColors = new[] { "&w", "&Y" },
            AuraGlyphs = Array.Empty<char>(),
            AuraColors = Array.Empty<string>(),
            AuraInterval = 999f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>(),
            ColumnGlyphs = new[] { '#', '^', 'A' },
            ColumnColors = new[] { "&w", "&y", "&Y" }
        };

        private static readonly FxThemeConfig ThrownObjectConfig = new FxThemeConfig
        {
            ProjectileGlyphs = new[] { 'o', 'O', '*' },
            ProjectileColors = new[] { "&w", "&W", "&y" },
            TrailGlyph = '.',
            TrailColor = "&w",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '*', '+', '.' },
            BurstColors = new[] { "&w", "&y" },
            AuraGlyphs = Array.Empty<char>(),
            AuraColors = Array.Empty<string>(),
            AuraInterval = 999f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>()
        };

        private static readonly FxThemeConfig WaterConfig = new FxThemeConfig
        {
            ProjectileGlyphs = new[] { '~', '*', 'o' },
            ProjectileColors = new[] { "&B", "&C" },
            TrailGlyph = '.',
            TrailColor = "&b",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { 'O', 'o', '.' },
            BurstColors = new[] { "&B", "&C", "&Y" },
            AuraGlyphs = Array.Empty<char>(),
            AuraColors = Array.Empty<string>(),
            AuraInterval = 999f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = new[] { '~', '.' },
            RingColors = new[] { "&b", "&B" },
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>(),
            ColumnGlyphs = new[] { '~', '|', '|', '*' },
            ColumnColors = new[] { "&b", "&B", "&C", "&Y" }
        };

        private static readonly FxThemeConfig HolyConfig = new FxThemeConfig
        {
            ProjectileGlyphs = Array.Empty<char>(),
            ProjectileColors = Array.Empty<string>(),
            TrailGlyph = '.',
            TrailColor = "&Y",
            ProjectileStepTime = 0.04f,
            BurstGlyphs = new[] { '+', '*' },
            BurstColors = new[] { "&Y", "&W" },
            AuraGlyphs = new[] { '+', '*' },
            AuraColors = new[] { "&Y", "&W" },
            AuraInterval = 0.30f,
            ChargeGlyphs = Array.Empty<char>(),
            ChargeColors = Array.Empty<string>(),
            BeamColors = Array.Empty<string>(),
            RingGlyphs = Array.Empty<char>(),
            RingColors = Array.Empty<string>(),
            ChainGlyphs = Array.Empty<char>(),
            ChainColors = Array.Empty<string>(),
            ColumnGlyphs = new[] { '#', '+' },
            ColumnColors = new[] { "&Y", "&Y" }
        };
    }
}
