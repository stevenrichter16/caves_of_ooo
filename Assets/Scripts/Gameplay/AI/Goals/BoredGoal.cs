using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Default bottom-of-stack goal. Scans for hostiles, wanders, or idles.
    /// Mirrors Qud's Bored goal handler.
    ///
    /// Decision order:
    /// 1. If sitting: check threats, duty work and distance from an assigned post
    /// 2. Scan for hostile → push KillGoal or FleeGoal
    /// 3. Fire AIBoredEvent → if consumed, return
    /// 4. Check WhenBoredReturnToOnce → push MoveToGoal
    /// 5. If Staying and not at home → push MoveToGoal(StartingCell)
    /// 6. If AllowIdleBehavior → scan furniture → push MoveToGoal + DelegateGoal
    /// 7. If Staying and at home → push WaitGoal
    /// 8. If Wanders → push WanderRandomlyGoal
    /// 9. Else → push WaitGoal(1)
    /// </summary>
    public class BoredGoal : GoalHandler
    {
        // Optional, in squares from a staying resident's current home.
        internal const string IdleFurnitureRadius = "IdleFurnitureRadius";

        public override bool IsBusy() => false;

        public override void TakeAction()
        {
            if (ParentEntity.GetPart<WorksiteGuardPart>()?.TakeIdleAction(ParentBrain, CurrentZone) == true) return;
            if (ParentEntity.GetPart<GuardDutyPart>()?.TakeIdleAction(ParentBrain, CurrentZone) == true) return;

            // Situation roles admit their own current targets before faction
            // acquisition. Higher goals (Calm, work, follow, combat) still win.
            var territory = ParentEntity.GetPart<SpreadTerritoryPart>();
            if (territory != null && territory.TakeIdleAction(ParentBrain, CurrentZone)) return;
            var hunter = ParentEntity.GetPart<SpreadPredatorPart>();
            if (hunter != null && hunter.TakeIdleAction(ParentBrain, CurrentZone)) return;
            var grazer = ParentEntity.GetPart<SpreadGrazerPart>();
            if (grazer != null && grazer.TakeIdleAction(ParentBrain, CurrentZone)) return;

            // 1. If currently sitting, check for threats, then for duty work.
            if (ParentEntity.HasEffect<SittingEffect>())
            {
                // 1a. Hostile in sight → stand up and fight.
                Entity sittingHostile = AIHelpers.FindNearestHostileCached(ParentEntity, CurrentZone, ParentBrain.SightRadius, ParentBrain, noticesLight: true);
                if (sittingHostile != null)
                {
                    ParentEntity.RemoveEffect<SittingEffect>();
                    if (ParentBrain.Target == null) SeenByLight.Tell(ParentEntity, sittingHostile, CurrentZone, ParentBrain.SightRadius);
                    ParentBrain.Target = sittingHostile;
                    PushChildGoal(new KillGoal(sittingHostile));
                    return;
                }

                // 1b. Fire AIBoredEvent while seated so AIBehaviorPart
                // subclasses can pull the NPC out of their sit when they
                // have duty work. Fixes "NPC sits in a chair forever": once
                // seated, BoredGoal used to short-circuit to WaitGoal(1) at
                // Step 1 without ever firing AIBoredEvent, so AIUndertaker /
                // AIGuard / AIPetter / AIWellVisitor / AIFleeToShrine never
                // got a chance to push their goals on a seated NPC.
                //
                // AIBoredEvent.Check returns false if any handler consumed
                // the event (typically by pushing a goal). If consumed,
                // stand the NPC up so the pushed goal drives movement
                // cleanly — otherwise the goal stack has both SittingEffect
                // and a move-oriented goal simultaneously, which works but
                // confuses the inspector.
                if (!AIBoredEvent.Check(ParentEntity))
                {
                    ParentEntity.RemoveEffect<SittingEffect>();
                    return;
                }

                // A saved seat can be far from a current post. Release it
                // normally. Next turn the usual return-home logic can walk back.
                if (AwayFromPost(ParentEntity))
                {
                    ParentEntity.RemoveEffect<SittingEffect>();
                    return;
                }
                IdleInPlace();
                return;
            }

            // 2. Scan for hostiles
            Entity hostile = AIHelpers.FindNearestHostileCached(ParentEntity, CurrentZone, ParentBrain.SightRadius, ParentBrain, noticesLight: true);
            if (hostile != null)
            {
                // Passive creatures do not initiate combat proactively. They WILL
                // still defend themselves against entities they've personally
                // aggroed (PersonalEnemies), and they'll still flee when HP is low
                // — but a Passive scholar won't chase a marlback across the zone.
                // Mirrors Qud's Brain.Passive + !HasGoal() gate.
                bool canInitiate = !ParentBrain.Passive
                    || ParentBrain.IsPersonallyHostileTo(hostile);

                if (canInitiate || ShouldFlee())
                {
                    bool firstAggro = ParentBrain.Target == null;
                    ParentBrain.Target = hostile;

                    if (firstAggro)
                    {
                        ParentEntity.GetPart<CombatTacticsPart>()?.AlertAllies(hostile, CurrentZone);
                        var myPos = CurrentZone.GetEntityPosition(ParentEntity);
                        if (myPos.x >= 0)
                            AsciiFxBus.EmitParticle(CurrentZone, myPos.x, myPos.y - 1, '!', "&R", 0.25f);
                        SeenByLight.Tell(ParentEntity, hostile, CurrentZone, ParentBrain.SightRadius);
                    }

                    if (ShouldFlee())
                        PushChildGoal(new FleeGoal(hostile));
                    else
                        PushChildGoal(new KillGoal(hostile));
                    return;
                }
                // Passive + not personally hostile + not low HP: ignore and continue to idle behavior.
            }

            // 3. Fire AIBoredEvent — let behavior parts handle custom idle behavior
            if (!AIBoredEvent.Check(ParentEntity))
                return;
            if (FieldSiteEncounters.TryIdle(ParentEntity, CurrentZone))
                return;

            if (ParentEntity.GetPart<HuntsBySoundPart>() is { ClatterSteps: > 0 } ears
                && !ShouldFlee() && ears.Investigate(ParentBrain, CurrentZone)) return;

            // 4. Check one-shot return destination
            string returnOnce = null;
            ParentEntity.Properties?.TryGetValue("WhenBoredReturnToOnce", out returnOnce);
            if (!string.IsNullOrEmpty(returnOnce))
            {
                ParentEntity.Properties.Remove("WhenBoredReturnToOnce");
                var parts = returnOnce.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[0], out int rx) && int.TryParse(parts[1], out int ry))
                {
                    var pos = CurrentZone.GetEntityPosition(ParentEntity);
                    if (pos.x != rx || pos.y != ry)
                    {
                        PushChildGoal(new MoveToGoal(rx, ry, 200));
                        return;
                    }
                }
            }

            // 5. Staying: return to starting cell if drifted
            if (ParentBrain.Staying && ParentBrain.HasStartingCell)
            {
                var pos = CurrentZone.GetEntityPosition(ParentEntity);
                if (pos.x != ParentBrain.StartingCellX || pos.y != ParentBrain.StartingCellY)
                {
                    if (ParentEntity.GetPart<CivilianCourtesyPart>()?.HoldingStationReturn(CurrentZone) == true)
                    {
                        ParentBrain.CurrentState = AIState.Idle;
                        return;
                    }
                    PushChildGoal(new MoveToGoal(ParentBrain.StartingCellX, ParentBrain.StartingCellY, 200));
                    return;
                }
            }

            // 6. Idle furniture query: scan zone objects for idle offers
            if (ParentEntity.HasTag("AllowIdleBehavior"))
            {
                var offer = ScanForIdleOffer();
                if (offer != null)
                {
                    var pos = CurrentZone.GetEntityPosition(ParentEntity);
                    // An abandoned offer needs cleanup even when no walk was needed.
                    PushChildGoal(new DelegateGoal(offer.Action, offer.Cleanup, offer.TargetX, offer.TargetY));
                    if (pos.x != offer.TargetX || pos.y != offer.TargetY)
                        PushChildGoal(new MoveToGoal(offer.TargetX, offer.TargetY, 50));
                    return;
                }
            }

            if (MireFieldSites.TryIdle(ParentEntity, CurrentZone))
                return;

            // 7. At home and Staying → idle in place.
            // Important: do NOT push a child goal here. Pushing WaitGoal(1) would
            // block BoredGoal from re-running next tick, delaying hostile reactivity
            // by 2 ticks. Just set state and return — BoredGoal stays on top and
            // re-scans for threats every tick.
            if (ParentBrain.Staying && ParentBrain.HasStartingCell)
            {
                ParentBrain.CurrentState = AIState.Idle;
                return;
            }

            if (WindfallJuicePart.TryFeed(ParentBrain, CurrentZone)) return;

            // 8. Wander or idle
            if (ParentBrain.Wanders && ParentBrain.WandersRandomly)
            {
                PushChildGoal(new WanderRandomlyGoal());
            }
            else
            {
                IdleInPlace();
            }
        }

        private void IdleInPlace()
        {
            ParentBrain.CurrentState = AIState.Idle;
            // A new child acts immediately at age zero, then waits again next
            // turn. Keep an idle listener ready for its next sound instead.
            // Existing waits and deliberate orders keep their own duration.
            if (!(CreatureBehaviors.PerceptionOf(ParentEntity) is HuntsBySoundPart))
                PushChildGoal(new WaitGoal(1));
        }

        private bool AwayFromPost(Entity target)
        {
            if (!ParentBrain.Staying || !ParentBrain.HasStartingCell) return false;
            int radius = ParentEntity.GetIntProperty(IdleFurnitureRadius);
            // Some freight counters have no staple stock. Their keepers
            // still need to be close by when the porter returns.
            if (radius == 0 && ParentEntity.HasPart<TraderPart>()
                && (MerchantStockService.ManagesStaples(ParentEntity) || TradePosts.OnDuty(ParentEntity)))
                radius = 2;
            if (radius <= 0) return false;
            var cell = CurrentZone?.GetEntityCell(target);
            return cell != null && AIHelpers.ChebyshevDistance(ParentBrain.StartingCellX,
                ParentBrain.StartingCellY, cell.X, cell.Y) > radius;
        }

        private IdleOffer ScanForIdleOffer()
        {
            var zone = CurrentZone;
            if (zone == null) return null;

            var rng = Rng;

            foreach (var entity in zone.GetReadOnlyEntities())
            {
                // Quick filter: only furniture with idle-query-capable parts
                if (!entity.HasPart<ChairPart>() && !entity.HasPart<BedPart>())
                    continue;

                // 1% chance to consider each piece of furniture per tick
                if (rng.Next(100) >= 1) continue;

                // Keep the normal roll, but skip distant furniture before QueryOffer reserves it.
                if (AwayFromPost(entity)) continue;

                var offer = IdleQueryEvent.QueryOffer(entity, ParentEntity);
                if (offer != null) return offer;
            }
            return null;
        }
    }
}
