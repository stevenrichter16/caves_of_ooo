using CavesOfOoo.Diagnostics;
using Unity.Profiling;

namespace CavesOfOoo.Core
{
    /// <summary>Local, non-intentional slippage at one empty point. Called
    /// after the ending player's status cleanup, so waiting works and the
    /// brief nonstacking aftereffect expires normally after leaving.</summary>
    public sealed class SeventhPositionPart : Part, IDescribeUse
    {
        public override string Name => "SeventhPosition";
        public const int ExposureDuration = 2;
        private static readonly ProfilerMarker Marker = new ProfilerMarker("COO.Turns.FellingExposure");

        // Older saves retain the blueprint's "empty" label. Read the same saved
        // choice that governs the circle, only for this character's actual site.
        internal static int ReadLocalEnding(Entity position)
        {
            if (position?.BlueprintName != "SeventhPosition" || position.GetPart<SeventhPositionPart>()?.ParentEntity != position)
                return 0;
            var zone = position.SpatialZone;
            var player = CavesOfOoo.Storylets.StoryletPart.LocalPlayer;
            if (zone?.ZoneID != FellingSiteBuilder.ZoneID || player?.SpatialZone != zone) return 0;
            var cell = zone.GetEntityCell(position);
            return cell?.X == FellingSiteBuilder.SeventhX && cell.Y == FellingSiteBuilder.SeventhY
                ? EndingSpine.Enacted(player) : 0;
        }

        internal static string ResolveDisplayName(Entity position, string name) => ReadLocalEnding(position) switch
        {
            EndingSpine.VesselPath => "held seventh position",
            EndingSpine.PracticePath => "answered seventh position",
            _ => name
        };

        /// <summary>Checks only the ending player's occupied cell. NPC ends,
        /// absent actors and ordinary cells have no exposure or world effects.</summary>
        public static void OnPlayerTurnEnded(Entity actor, Zone zone)
        {
            if (actor == null || !actor.HasTag("Player") || zone == null) return;
            using (Marker.Auto())
            {
                var cell = zone.GetEntityCell(actor); if (cell == null) return;
                for (int i = 0; i < cell.Objects.Count; i++)
                {
                    var part = cell.Objects[i].GetPart<SeventhPositionPart>();
                    if (part == null) continue;
                    part.TryAffectStandingPlayer(actor, zone);
                    return; // Multiple malformed markers still mean one point.
                }
            }
        }

        /// <summary>Revalidates live membership before applying. Respects
        /// existing confusion and normal immunity/veto hooks; never forces it.</summary>
        /// <summary>ES.4: the empty seventh offers its two enactments underfoot; once one is
        /// enacted the exposure ends — the near and far edges of the circle agree.</summary>
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
                EndingSpine.AddActions(e.GetParameter<InventoryActionList>("Actions"),
                    e.GetParameter<Entity>("Actor") ?? CavesOfOoo.Storylets.StoryletPart.LocalPlayer);
            return true;
        }

        public int Order => 10;

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (context.Owner != ParentEntity || !EndingSpine.TryReadChoices(ParentEntity, context.Viewer, context.Zone, out var reading)) return;
            guide.How.Add("Read either choice from beside the circle. Standing in the gap can briefly confuse you. Choosing an ending takes a separate confirmation.");
            guide.Choices.Add(EndingSpine.StrikeMeaning);
            guide.Choices.Add(EndingSpine.NameMeaning);
            guide.Choices.Add(EndingSpine.PromiseCount(reading) + " " + EndingSpine.NamingReadiness(reading));
            if (reading.Open > 0) guide.Choices.Add("Still open: " + reading.Descriptions[0]);
            guide.Limits.Add(EndingSpine.Finality);
            guide.ReadyText = "You can consider either choice here.";
            foreach (string description in reading.Descriptions)
                guide.Notes.Add(description);
        }

        public bool TryAffectStandingPlayer(Entity actor, Zone zone)
        {
            if (EndingSpine.Enacted(actor) != 0) return false;
            if (actor == null || !actor.HasTag("Player") || zone == null || ParentEntity == null
                || actor.GetStatValue("Hitpoints", 0) <= 0) return false;
            var cell = zone.GetEntityCell(actor);
            if (cell == null || zone.GetEntityCell(ParentEntity) != cell
                || !cell.Objects.Contains(actor) || !cell.Objects.Contains(ParentEntity)) return false;
            var effects = actor.GetPart<StatusEffectsPart>();
            if (effects?.HasEffect<ConfusedEffect>() == true) return false;
            var exposure = new ConfusedEffect(ExposureDuration);
            if (!actor.ApplyEffect(exposure, source: ParentEntity, zone: zone)) return false;
            // This application follows, rather than precedes, owner EndTurn
            // cleanup. Keeping its mid-action flag would add a third action.
            exposure.JustApplied = false;
            MessageLog.Add("At the empty position, near and far slip out of agreement.");
            if (Diag.IsChannelEnabled("event")) Diag.Record("event", "FellingExposure", target: actor,
                payload: new { zone = zone.ZoneID, x = cell.X, y = cell.Y, duration = ExposureDuration });
            return true;
        }
    }
}
