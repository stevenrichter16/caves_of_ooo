using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Ceiling ambush behavior for the Glowmaw creature.
    /// While lurking (Visible=false), the creature is invisible but its LightSourcePart
    /// still emits light as a lure. When the player walks within TriggerRadius,
    /// the Glowmaw drops down adjacent to the player with a surprise melee attack.
    ///
    /// Lurking owns the brain's scheduled action, including the turn of the drop.
    /// A saved creature can have its brain before or after this part.
    /// </summary>
    public class GlowmawAmbushPart : Part, IPendingBehavior
    {
        public override string Name => "GlowmawAmbush";

        public int TriggerRadius = 2;
        public bool HasDropped = false;

        public bool AdvancePending(Zone zone, Random rng)
        {
            if (HasDropped) return false;
            if (zone == null || ParentEntity == null) return true;

            var brain = ParentEntity.GetPart<BrainPart>();
            if (brain == null || brain.CurrentZone != zone || brain.InConversation ||
                ParentEntity.HasTag("Player")) return true;

            // This is a new attack. Let the ordinary goal clock spend the
            // truce turn, so a temporary peace can end at the usual time.
            if (brain.FindGoal<NoFightGoal>() is NoFightGoal peace && !peace.Finished()) return false;

            var players = zone.GetEntitiesWithTag("Player");
            if (players.Count == 0) return true;

            Entity player = players[0];
            Cell playerCell = zone.GetEntityCell(player);
            Cell myCell = zone.GetEntityCell(ParentEntity);
            if (playerCell == null || myCell == null ||
                AIHelpers.ChebyshevDistance(myCell.X, myCell.Y, playerCell.X, playerCell.Y) > TriggerRadius)
                return true;

            Cell landing = FindDropCell(zone, myCell, playerCell);
            if (landing == null || (landing != myCell && !zone.MoveEntity(ParentEntity, landing.X, landing.Y)))
                return true;

            int dropX = landing.X, dropY = landing.Y;
            // Reveal before any swing or reaction can name the creature.
            var render = ParentEntity.GetPart<RenderPart>();
            if (render != null)
                render.Visible = true;

            HasDropped = true;

            MessageLog.Add("A glowmaw drops from the ceiling!");

            // Drop FX — yellow V falling down, impact sparks
            AsciiFxBus.EmitParticle(zone, dropX, dropY - 1, 'V', "&Y", 0.2f,
                dy: 1, moveInterval: 0.08f);
            AsciiFxBus.EmitParticle(zone, dropX, dropY, '*', "&Y", 0.3f, delay: 0.1f);
            if (zone.InBounds(dropX - 1, dropY))
                AsciiFxBus.EmitParticle(zone, dropX - 1, dropY, '.', "&y", 0.2f, delay: 0.12f);
            if (zone.InBounds(dropX + 1, dropY))
                AsciiFxBus.EmitParticle(zone, dropX + 1, dropY, '.', "&y", 0.2f, delay: 0.12f);

            // Surprise melee attack if adjacent to player
            Cell newCell = zone.GetEntityCell(ParentEntity);
            if (newCell != null && AIHelpers.IsAdjacent(newCell.X, newCell.Y, playerCell.X, playerCell.Y))
            {
                CombatSystem.PerformMeleeAttack(ParentEntity, player, zone, rng ?? new Random());
            }

            // Remove light source lure (it's on the ground now)
            var light = ParentEntity.GetPart<LightSourcePart>();
            if (light != null)
                ParentEntity.RemovePart(light);

            // Set Brain's target so it chases immediately on next turn.
            // Also commit PERSONAL hostility (ALPHA-READINESS item 2 SM3,
            // belt-and-braces): the ambush is a commitment that must
            // survive any future faction-math change — a Target ref alone
            // can be cleared by goal churn.
            brain.Target = player;
            brain.SetPersonallyHostile(player);

            return true;
        }

        private Cell FindDropCell(Zone zone, Cell source, Cell player)
        {
            // Prefer the space between the lure and the traveler, including a
            // drop in place when already adjacent. Otherwise try a side opening.
            int x = player.X + Math.Sign(source.X - player.X);
            int y = player.Y + Math.Sign(source.Y - player.Y);
            Cell preferred = zone.GetCell(x, y);
            if (preferred != player && CanDrop(zone, source, preferred)) return preferred;

            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Cell candidate = zone.GetCell(player.X + dx, player.Y + dy);
                if (CanDrop(zone, source, candidate)) return candidate;
            }
            return null;
        }

        private bool CanDrop(Zone zone, Cell source, Cell landing)
        {
            if (landing == null || landing.BlocksMovement(ParentEntity)) return false;
            foreach (var occupant in landing.Occupants)
                if (occupant != ParentEntity && occupant.HasTag("Creature")) return false;

            // Check the short ceiling run to the landing, not visibility of the
            // traveler. Fog and floor occupants do not seal a ceiling passage.
            int x = source.X, y = source.Y;
            while (x != landing.X || y != landing.Y)
            {
                int nx = x + Math.Sign(landing.X - x);
                int ny = y + Math.Sign(landing.Y - y);
                if (zone.GetCell(nx, ny).IsWall()) return false;
                if (nx != x && ny != y && zone.GetCell(nx, y).IsWall() && zone.GetCell(x, ny).IsWall())
                    return false;
                x = nx;
                y = ny;
            }
            return true;
        }
    }
}
