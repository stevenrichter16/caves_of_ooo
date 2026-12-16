using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// G.2 — universal "I am gas" Part. Direct mirror of Qud's
    /// <c>XRL.World.Parts.Gas</c> reduced to the foundation layer
    /// (state + render-from-def + density-change event). Dispersal
    /// (G.3), merge (G.4), and per-creature behavior (G.5+) are
    /// separate sub-milestones; this Part is intentionally inert
    /// w.r.t. world simulation — it just stores state and renders
    /// correctly.
    ///
    /// <para><b>Render is data-driven (LiquidPoolPart pattern).</b> On
    /// <see cref="Initialize"/> the Part overwrites the entity's
    /// <see cref="RenderPart"/> glyph + color from the gas's
    /// <see cref="GasDefinition.Glyph"/>/<c>Color</c> — same convention
    /// as <see cref="LiquidPoolPart"/>. A new gas blueprint only needs
    /// a <c>GasId</c>; its appearance follows the definition. Null-safe:
    /// if the <see cref="GasRegistry"/> isn't initialized, the id is
    /// empty/unknown, or there's no RenderPart, the blueprint-authored
    /// render is left untouched.</para>
    ///
    /// <para><b>Flyweight contract.</b>
    /// <see cref="GasRegistry.Get"/> returns the shared, mutable
    /// <see cref="GasDefinition"/>. This Part — and every future
    /// consumer (G.3+) — MUST treat it as read-only: copy scalars out,
    /// never hold-and-mutate. The only legitimate writer is
    /// <see cref="GasRegistry.Initialize"/>.</para>
    ///
    /// <para><b>Density-change event (Qud parity).</b> Mutating the
    /// <see cref="Density"/> property fires <c>"GasDensityChange"</c>
    /// on the parent entity (mirror of Qud <c>Gas.cs:50-55</c>) so
    /// listeners (AI nav cache flush, observability) can react.
    /// Suppressed when the new value equals the old — no zero-delta
    /// noise on the event bus.</para>
    ///
    /// <para>Fields are plain public so the Part round-trips through
    /// the reflection save path with no <c>FormatVersion</c> bump
    /// (mirroring <see cref="LiquidPoolPart"/>).</para>
    /// </summary>
    public class GasPoolPart : Part, IDescribeQuickWorldState, IMenuStatus
    {
        public override string Name => "GasPool";

        /// <summary>Registry id of the gas in this pool
        /// (e.g. "poison-vapor", "cryo-mist").</summary>
        public string GasId = "";

        /// <summary>Concentration. Drives effect strength + spread chunk +
        /// dispersal/dissipation thresholds in G.3+. Clamped to ≥ 0.
        /// Mutating fires <c>"GasDensityChange"</c>.</summary>
        public int Density
        {
            get => _density;
            set
            {
                int clamped = value < 0 ? 0 : value;
                if (clamped == _density) return; // suppress zero-delta events
                int oldValue = _density;
                _density = clamped;
                if (ParentEntity != null)
                {
                    var e = GameEvent.New("GasDensityChange");
                    e.SetParameter("OldValue", (object)oldValue);
                    e.SetParameter("NewValue", (object)clamped);
                    ParentEntity.FireEvent(e);
                    e.Release();
                }
            }
        }

        // Save-backing field for the Density property. MUST be public:
        // SaveGraphSerializer.WritePublicFields (Save path) walks public
        // FIELDS only, and a property's private backing field is silently
        // dropped — which reloaded every gas cloud at Density 0, so it
        // dissipated on the next tick (save inside a cloud → cloud gone).
        // Latent save bug surfaced by GasSystemAdversarialTests
        // (Adversarial_GasPoolPart_Density_RoundTrips). Mutate via the
        // Density property to keep the clamp + GasDensityChange event.
        public int _density;

        /// <summary>Power tier of the gas (Qud parity). Drives effect
        /// magnitude in G.5+ (e.g. PoisonGas Level 2 deals 4/turn vs
        /// Level 1's 2/turn).</summary>
        public int Level = 1;

        /// <summary>If true, this gas instance can pass through solid
        /// cells during dispersal (G.3). Inherited from the definition
        /// at spawn but overridable per-instance (a gas-tumbler upgrade
        /// could flip an existing cloud).</summary>
        public bool Seeping;

        /// <summary>If true, this gas is ANCHORED: it neither decays nor
        /// spreads nor dissipates — a fixed, persistent hazard that stays
        /// exactly where it was placed (G.3). Inherited from the definition
        /// at spawn. <para><b>Why no-spread.</b> A "persist indefinitely"
        /// cloud that still spread would fan out into unboundedly many
        /// never-removed gas entities (density is conserved per spread, but
        /// the entity COUNT grows until it freezes the sim). Anchoring
        /// stable gas keeps it bounded; see GasShowcaseProliferationTests +
        /// the spread gate in <see cref="GasSystem.ProcessGasBehavior"/>.
        /// Drifting/expanding clouds use unstable gas (the default).</para></summary>
        public bool Stable;

        /// <summary>Qud's <c>GasType</c> — merge-compatibility key.
        /// Two gases with the same GasType + ColorString merge into
        /// one (G.4). Inherited from the definition at spawn.</summary>
        public string GasType = "BaseGas";

        /// <summary>CGA color code captured from the definition at
        /// spawn. Part of merge identity (Qud parity — colored variants
        /// of the same GasType don't merge). Also used by the G.3
        /// dispersal-cycle render to color the animated glyph.</summary>
        public string ColorString = "&w";

        /// <summary>The entity that spawned this gas (for credit on
        /// damage / kills, source-side dispersal modifiers via
        /// <c>CreatorModifyGasDispersal</c> event in G.3, and cleanup
        /// when the creator is removed via <c>GeneralAmnesty</c>).
        /// Null = environmental (no credit).</summary>
        public Entity Creator;

        // Old clouds predate the Examine action. Keep any authored reader intact.
        public override void OnAfterLoad(SaveReader reader)
        {
            if (ParentEntity?.HasTag("Gas") == true && !ParentEntity.HasPart<ExaminablePart>())
                ParentEntity.AddPart(new ExaminablePart());
        }

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 10;

        private bool Disclosed(DescribeContext context)
            => Density > 0 && context?.Viewer != null && context.Owner == ParentEntity
                && WorldResourceActions.Ground(context.Viewer, context.Zone)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell)
                && ParentEntity.GetPart<GasPoolPart>() == this;

        private string Concentration => $"Density {Density}" + (Stable ? " (persistent)" : "");

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (Disclosed(context)) lines.Add(Concentration);
        }

        public string DescribeState(DescribeContext context)
        {
            if (!Disclosed(context)) return null;
            // Read actual behavior, including modified clouds. Never simulate exposure
            // or promise how quickly a cloud that can spread or merge will clear.
            var lines = new List<string> { Concentration };
            foreach (var part in ParentEntity.Parts)
            {
                if (part.ParentEntity != ParentEntity) continue;
                string risk = part switch
                {
                    GasPoisonPart _ => "Even a thin cloud can poison you.",
                    GasSleepPart _ => "Breathing this can put you to sleep.",
                    GasConfusionPart _ => "Breathing this can confuse you.",
                    GasStunPart _ => "This gas can stun you.",
                    GasCryoPart _ => "This mist can freeze you.",
                    GasFungalSporesPart _ => "These spores can cause a fungal infection.",
                    GasBloomSporesPart _ => "These spores can spread the Driving Bloom.",
                    GasPlasmaPart _ => "Plasma can lower your resistance to heat, cold and electricity.",
                    _ => null
                };
                if (risk != null && !lines.Contains(risk)) lines.Add(risk);
            }
            return string.Join("\n", lines);
        }

        public override void Initialize()
        {
            ApplyDefinitionRender();
        }

        /// <summary>
        /// Pull glyph/color from the gas definition onto the entity's
        /// RenderPart. No-op (leaves authored render) when the registry
        /// is uninitialized, the id is empty/unknown, or the entity has
        /// no RenderPart. Mirrors <see cref="LiquidPoolPart"/>.
        /// </summary>
        private void ApplyDefinitionRender()
        {
            if (ParentEntity == null) return;
            if (!GasRegistry.IsInitialized) return;
            if (string.IsNullOrEmpty(GasId)) return;

            var def = GasRegistry.Get(GasId);
            if (def == null) return;

            var render = ParentEntity.GetPart<RenderPart>();
            if (render == null) return;

            if (!string.IsNullOrEmpty(def.Glyph))
                render.RenderString = def.Glyph;
            if (!string.IsNullOrEmpty(def.Color))
                render.ColorString = def.Color;
        }
    }
}
