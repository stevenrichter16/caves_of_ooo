using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CavesOfOoo.Core;

namespace CavesOfOoo.Presentation.Rendering
{
    /// <summary>
    /// Pass 6 §6B — wires the Pass 3 §3.C
    /// <see cref="BiomePalette"/> data layer (Cave warm/dim,
    /// Desert washed, Jungle green, Ruins desaturated cool) into
    /// the runtime so each zone's biome immediately changes the
    /// global Volume's grading.
    ///
    /// <para><b>How it works:</b>
    /// <list type="number">
    ///   <item>On Awake, find the global Volume + cache its
    ///         <c>ColorAdjustments</c> + <c>Vignette</c> overrides.</item>
    ///   <item>Per Update (cheap; just a string compare), check
    ///         the current zone's biome.</item>
    ///   <item>If biome changed, look up the
    ///         <see cref="BiomePalette"/> and start lerping the
    ///         volume's overrides toward the target values over
    ///         a short fade duration.</item>
    /// </list>
    /// </para>
    ///
    /// <para>Why lerp instead of snap? Hard color cuts on zone
    /// transition feel jarring. A 0.8s fade reads as "the world
    /// shifts as you cross the threshold."</para>
    ///
    /// <para>This is a presentation-only component. Saves +
    /// gameplay are not affected — display preference, like the
    /// CRT toggle.</para>
    ///
    /// <para>Plan: <c>Docs/GRAPHICS-PASS6.md</c> §6B.</para>
    /// </summary>
    public class BiomeColorPatcher : MonoBehaviour
    {
        private const float FadeDuration = 0.8f;

        public string GlobalVolumeName = "Global Volume";

        private Volume _globalVolume;
        private ColorAdjustments _colorAdjustments;
        private Vignette _vignette;

        // Current target (where we're lerping toward) and current
        // displayed values (where we are now).
        private BiomeType _activeBiome = BiomeType.Cave;
        private BiomePalette _targetPalette;
        private float _currentContrast;
        private float _currentSaturation;
        private Color _currentColorFilter;
        private float _currentVignetteIntensity;
        private float _fadeProgress = 1f; // 1 = fully at target
        private bool _hasResolvedPalette;
        private bool _nativeMarrowstyeGrade;
        private bool _nativeDuneGrade;
        private bool _nativeMorrowfastGrade;
        private bool _nativeSumpholdGrade;
        private bool _nativeRuinGrade;
        private bool _nativeGantryGrade;
        private bool _nativeCinderholdGrade;
        private bool _nativeTallyGrade;
        private bool _nativeWellmeetGrade;
        private bool _nativeFirstTentGrade;
        private bool _nativeSaltVaultGrade;
        private bool _nativeTineGrade;
        private bool _nativePosyGrade;
        private bool _nativeLastCounterGrade;
        private bool _nativeDrownedLedgerGrade;
        // Bounded material-hue pilot. The native sprites already contain the intended
        // warm earth/stone hues; the old green filter made those surfaces too similar.
        private static readonly BiomePalette NativeMarrowstyePalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);
        // DuneField's native sand and crest relief already carry warm arid hues.
        // Avoid a second strong gold tint over actors and distinct material values.
        private static readonly BiomePalette NativeDunePalette = new BiomePalette(
            BiomeType.Beating, Color.white, 5f, 0f, 0f);
        // Morrowfast's masonry, flags and yards carry their own material hues.
        // Keep authored Grovelands contrast while removing the duplicate green cast.
        private static readonly BiomePalette NativeMorrowfastPalette = new BiomePalette(
            BiomeType.Grovelands, Color.white, 8f, 0f, 0f);
        // Sumphold is authored Spread. Preserve its contrast while letting native
        // earth, stone, boards and water keep their own material hues.
        private static readonly BiomePalette NativeSumpholdPalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);
        // RuinField's sand, paving and masonry retain authored hues and the
        // existing Beating contrast, without a second yellow/saturation wash.
        private static readonly BiomePalette NativeRuinPalette = new BiomePalette(
            BiomeType.Beating, Color.white, 12f, 0f, 0f);

        // Sill, Gantry and Slip already hue timber, paving and grass by material.
        private static readonly BiomePalette NativeGantryPalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);
        // Cinderhold's sandstone, stone interiors and packed roads already carry
        // their own hues. Retain Grovelands contrast and existing contact shade.
        private static readonly BiomePalette NativeCinderholdPalette = new BiomePalette(
            BiomeType.Grovelands, Color.white, 8f, 0f, 0f);

        // Tally's cloth shelters, pale stone floors and earthen loading routes
        // carry their authored hues; retain Spread contrast without a green wash.
        private static readonly BiomePalette NativeTallyPalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);

        // Wellmeet cloth, sand and packed roads retain their authored material hues.
        // Keep Beating contrast while removing the duplicate gold/saturation cast.
        private static readonly BiomePalette NativeWellmeetPalette = new BiomePalette(
            BiomeType.Beating, Color.white, 12f, 0f, 0f);

        // First Tent's existing cloth, stone and packed-road hues remain distinct
        // with native material colors; keep Beating contrast and legacy elsewhere.
        private static readonly BiomePalette NativeFirstTentPalette = new BiomePalette(
            BiomeType.Beating, Color.white, 12f, 0f, 0f);

        // Salt-Vault uses its existing native sand, masonry and archive furnishings.
        // Retain Beating contrast without applying a second gold/saturation wash.
        private static readonly BiomePalette NativeSaltVaultPalette = new BiomePalette(
            BiomeType.Beating, Color.white, 12f, 0f, 0f);

        // Tine's stone court, masonry, timber and water retain their native hues.
        // Keep Spread contrast without applying a second green/saturation wash.
        private static readonly BiomePalette NativeTinePalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);

        // Posy's woven walls, stone interiors, grass and water keep their source
        // colors. Preserve Spread contrast without the additional green wash.
        private static readonly BiomePalette NativePosyPalette = new BiomePalette(
            BiomeType.Spread, Color.white, 5f, 0f, 0f);

        // Last Counter's stone, timber and courtyard keep their existing material
        // colors and contact shadows, with Beating contrast retained.
        private static readonly BiomePalette NativeLastCounterPalette = new BiomePalette(
            BiomeType.Beating, Color.white, 12f, 0f, 0f);

        // The Ledger's approved mud, stone and water retain their own muted hues.
        private static readonly BiomePalette NativeDrownedLedgerPalette = new BiomePalette(
            BiomeType.Sodden, Color.white, 6f, 0f, 0f);

        // Reference back to gameplay state. Set by GameBootstrap.
        // CurrentZone is updated on zone-change via SetCurrentZone()
        // (called from the existing zone-load flow). ZoneManager
        // gives us access to the WorldMap for biome lookup.
        public Zone CurrentZone { get; private set; }
        public OverworldZoneManager ZoneManager { get; set; }
        private CavesOfOoo.Rendering.ZoneRenderer _zoneRendererRef;

        public void SetCurrentZone(Zone zone)
        {
            CurrentZone = zone;
        }

        private void Awake()
        {
            FindVolume();
        }

        private void FindVolume()
        {
            var allVolumes = Object.FindObjectsByType<Volume>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var v in allVolumes)
            {
                if (v.gameObject.name == GlobalVolumeName)
                {
                    _globalVolume = v;
                    break;
                }
            }
            if (_globalVolume == null || _globalVolume.sharedProfile == null)
            {
                Debug.LogWarning("[BiomeColorPatcher] No global Volume "
                    + "found or profile missing. Component is a no-op.");
                return;
            }
            // Use the same Volume-owned instance as rendering and bootstrap.
            // Mutating sharedProfile instead leaves an existing clone stale and
            // changes the source profile for other volumes or later sessions.
            var profile = _globalVolume.profile;
            profile.TryGet(out _colorAdjustments);
            profile.TryGet(out _vignette);

            // Snapshot current state as the starting "current" values
            // so initial lerp from real values, not from zero.
            if (_colorAdjustments != null)
            {
                _currentContrast = _colorAdjustments.contrast.value;
                _currentSaturation = _colorAdjustments.saturation.value;
                _currentColorFilter = _colorAdjustments.colorFilter.value;
            }
            if (_vignette != null)
                _currentVignetteIntensity = _vignette.intensity.value;

            _targetPalette = BiomePalette.GetForBiome(_activeBiome);
        }

        private void Update()
        {
            if (_globalVolume == null || _colorAdjustments == null) return;

            // Auto-poll for the current zone via the global
            // ZoneRenderer so callers don't have to remember to call
            // SetCurrentZone on every transition. ZoneRenderer.CurrentZone
            // is the source of truth for "what zone is the camera
            // looking at right now."
            if (_zoneRendererRef == null)
                _zoneRendererRef = Object.FindAnyObjectByType<CavesOfOoo.Rendering.ZoneRenderer>();
            if (_zoneRendererRef != null && _zoneRendererRef.CurrentZone != null)
                CurrentZone = _zoneRendererRef.CurrentZone;

            // Continue replaces the world graph, even when its zone ID matches
            // startup. Prefer the displayed zone's attached authority; retain
            // explicit wiring for isolated scenes without an attached graph.
            var currentManager = WorldLocationContext.For(CurrentZone);
            if (currentManager != null)
                ZoneManager = currentManager;

            // 1. Detect biome change via player's current zone.
            var currentBiome = ResolveCurrentBiome();
            bool nativeMarrowstye = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == "Overworld.12.12.0"
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsMarrowstyeSite(currentManager.WorldMap.GetPOI(12, 12));
            bool nativeDune = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == "Overworld.19.14.0"
                && CavesOfOoo.Rendering.FlatPixelBeatingMaterialsCatalog.IsSupportedZone(CurrentZone);
            bool nativeRuin = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && (CurrentZone?.ZoneID == "Overworld.19.12.0" || _zoneRendererRef.DrawingFlats)
                && (CavesOfOoo.Rendering.FlatPixelBeatingMaterialsCatalog.IsSupportedZone(CurrentZone)
                    || CavesOfOoo.Rendering.BeatingRelief.OutlyingFlat(CurrentZone));
            // Morrowfast's installed native masonry, flagstones and grassy yards
            // already carry separate material hues. Keep its legacy grade elsewhere.
            bool nativeMorrowfast = currentBiome == BiomeType.Grovelands
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == MorrowfastSceneRuntime.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone);
            bool nativeSumphold = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == SumpholdCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsSumpholdSite(currentManager.WorldMap.GetPOI(15, 6));
            bool nativeGantry = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && (CavesOfOoo.Rendering.PeatWorksRelief.TownAt(CurrentZone) is CavesOfOoo.Rendering.TownStyle.Sill
                    or CavesOfOoo.Rendering.TownStyle.Slip
                    || CurrentZone?.ZoneID == GantryCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsGantrySite(currentManager.WorldMap.GetPOI(7, 8)));
            bool nativeCinderhold = currentBiome == BiomeType.Grovelands
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == CinderholdCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsCinderholdSite(currentManager.WorldMap.GetPOI(6, 6));
            bool nativeTally = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == TallyCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsTallySite(currentManager.WorldMap.GetPOI(10, 14));
            bool nativeWellmeet = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == WellmeetCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsWellmeetSite(currentManager.WorldMap.GetPOI(8, 16));
            bool nativeFirstTent = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == FirstTentCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsFirstTentSite(currentManager.WorldMap.GetPOI(5, 17));
            bool nativeSaltVault = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == StillleafSaltVault.ZoneId
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && string.IsNullOrEmpty(currentManager.WorldMap.GetPOI(15, 15).Profile);
            bool nativeTine = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == TineCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsTineSite(currentManager.WorldMap.GetPOI(13, 7));
            bool nativePosy = currentBiome == BiomeType.Spread
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == "Overworld.5.9.0"
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && string.IsNullOrEmpty(currentManager.WorldMap.GetPOI(5, 9).Profile);
            bool nativeLastCounter = currentBiome == BiomeType.Beating
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == LastCounterCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsLastCounterSite(currentManager.WorldMap.GetPOI(18, 18));
            bool nativeDrownedLedger = currentBiome == BiomeType.Sodden
                && _zoneRendererRef != null && _zoneRendererRef.FlatPixelModeActive
                && ReferenceEquals(_zoneRendererRef.CurrentZone, CurrentZone)
                && CurrentZone?.ZoneID == DrownedLedgerCompositionPlan.ZoneID
                && CavesOfOoo.Rendering.FlatPixelSettlementGroundCatalog.IsSupportedZone(CurrentZone)
                && AreaCompositionScope.IsDrownedLedgerSite(currentManager.WorldMap.GetPOI(17, 5));
            // Admission can change without changing biome: same-biome travel,
            // legacy toggle, sprites disabled or a replacement loaded world graph.
            if (!_hasResolvedPalette || currentBiome != _activeBiome
                || nativeMarrowstye != _nativeMarrowstyeGrade || nativeDune != _nativeDuneGrade
                || nativeMorrowfast != _nativeMorrowfastGrade || nativeSumphold != _nativeSumpholdGrade
                || nativeRuin != _nativeRuinGrade || nativeGantry != _nativeGantryGrade
                || nativeCinderhold != _nativeCinderholdGrade || nativeTally != _nativeTallyGrade
                || nativeWellmeet != _nativeWellmeetGrade || nativeFirstTent != _nativeFirstTentGrade
                || nativeSaltVault != _nativeSaltVaultGrade || nativeTine != _nativeTineGrade
                || nativePosy != _nativePosyGrade || nativeLastCounter != _nativeLastCounterGrade
                || nativeDrownedLedger != _nativeDrownedLedgerGrade)
            {
                _hasResolvedPalette = true;
                _activeBiome = currentBiome;
                _nativeMarrowstyeGrade = nativeMarrowstye;
                _nativeDuneGrade = nativeDune;
                _nativeMorrowfastGrade = nativeMorrowfast;
                _nativeSumpholdGrade = nativeSumphold;
                _nativeRuinGrade = nativeRuin;
                _nativeGantryGrade = nativeGantry;
                _nativeCinderholdGrade = nativeCinderhold;
                _nativeTallyGrade = nativeTally;
                _nativeWellmeetGrade = nativeWellmeet;
                _nativeFirstTentGrade = nativeFirstTent;
                _nativeSaltVaultGrade = nativeSaltVault;
                _nativeTineGrade = nativeTine;
                _nativePosyGrade = nativePosy;
                _nativeLastCounterGrade = nativeLastCounter;
                _nativeDrownedLedgerGrade = nativeDrownedLedger;
                _targetPalette = nativeDrownedLedger ? NativeDrownedLedgerPalette
                    : nativeLastCounter ? NativeLastCounterPalette
                    : nativePosy ? NativePosyPalette
                    : nativeTine ? NativeTinePalette
                    : nativeSaltVault ? NativeSaltVaultPalette
                    : nativeFirstTent ? NativeFirstTentPalette
                    : nativeWellmeet ? NativeWellmeetPalette
                    : nativeTally ? NativeTallyPalette
                    : nativeCinderhold ? NativeCinderholdPalette
                    : nativeGantry ? NativeGantryPalette
                    : nativeRuin ? NativeRuinPalette
                    : nativeSumphold ? NativeSumpholdPalette
                    : nativeMorrowfast ? NativeMorrowfastPalette
                    : nativeMarrowstye ? NativeMarrowstyePalette
                    : nativeDune ? NativeDunePalette : BiomePalette.GetForBiome(currentBiome);
                _fadeProgress = 0f;
            }

            // 2. Lerp toward target.
            if (_fadeProgress < 1f)
            {
                _fadeProgress = Mathf.Min(1f, _fadeProgress + Time.deltaTime / FadeDuration);
                float t = _fadeProgress;

                _currentContrast = Mathf.Lerp(_currentContrast, _targetPalette.Contrast, t);
                _currentSaturation = Mathf.Lerp(_currentSaturation, _targetPalette.Saturation, t);
                _currentColorFilter = Color.Lerp(_currentColorFilter, _targetPalette.ColorFilter, t);
                _currentVignetteIntensity = Mathf.Lerp(_currentVignetteIntensity,
                    _targetPalette.VignetteIntensity, t);

                _colorAdjustments.contrast.value = _currentContrast;
                _colorAdjustments.saturation.value = _currentSaturation;
                _colorAdjustments.colorFilter.value = _currentColorFilter;
                if (_vignette != null)
                    _vignette.intensity.value = _currentVignetteIntensity;
            }
        }

        /// <summary>
        /// Determine the current biome from gameplay state. If the
        /// project's wiring hasn't supplied a Player + ZoneManager
        /// reference, falls back to <see cref="BiomeType.Cave"/> (the
        /// default starting biome) so the patcher stays defined.
        /// </summary>
        private BiomeType ResolveCurrentBiome()
        {
            if (CurrentZone == null || ZoneManager == null) return BiomeType.Cave;

            string zoneID = CurrentZone.ZoneID;
            if (string.IsNullOrEmpty(zoneID)) return BiomeType.Cave;
            // Underground zones (z > 0) all use Cave palette by default.
            var (x, y, z) = WorldMap.FromZoneID(zoneID);
            if (z != 0) return BiomeType.Cave;
            var worldMap = ZoneManager.WorldMap;
            if (worldMap == null) return BiomeType.Cave;
            return worldMap.GetBiome(x, y);
        }

        // ── Test seams ───────────────────────────────────────────────────

        public BiomeType TestOnly_ActiveBiome => _activeBiome;
        public bool TestOnly_HasVolume => _globalVolume != null;
        public bool TestOnly_HasColorAdjustments => _colorAdjustments != null;
        public float TestOnly_FadeProgress => _fadeProgress;

        public void TestOnly_ForceBiome(BiomeType biome)
        {
            _activeBiome = biome;
            _targetPalette = BiomePalette.GetForBiome(biome);
            _fadeProgress = 0f;
        }
    }
}
