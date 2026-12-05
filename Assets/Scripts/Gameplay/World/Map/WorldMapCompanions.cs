using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    internal static class WorldMapCompanions
    {
        internal static void SetOut(Entity leader, WorldMapPart journey, Zone origin, ZoneManager manager)
        {
            journey.RoadCompanions = null;
            var party = leader.GetPart<BrainPart>()?.PartyMembers;
            if (party == null || party.Count == 0 || !Alive(leader)) return;
            var members = new List<Entity>(party);
            members.RemoveAll(member => member == null);
            members.Sort((a, b) => string.CompareOrdinal(a.ID, b.ID));
            var onRoad = new List<Entity>();
            string place = Place(journey.LastZoneIDOnSurface, manager);
            foreach (var member in members)
            {
                if (!IsOwnRecruit(leader, member) || !Alive(member)) continue;
                string name = member.GetDisplayName();
                if (!IsAt(member, origin))
                    MessageLog.Add("You set out without " + name + ".");
                else if (member.GetEffect<RecruitedEffect>().StayHere)
                    MessageLog.Add(name + " stays at " + place + " as you asked.");
                else if (FactionManager.IsHostile(member, leader))
                    MessageLog.Add(name + " refuses to take the road with you and stays at " + place + ".");
                else if (SpatialQuery.DistanceAt(origin, leader, journey.LastZoneX, journey.LastZoneY, member)
                    > FollowLeaderGoal.OrdinaryFollowingDistance)
                    MessageLog.Add(name + " is too far behind to set out with you and stays at " + place + ".");
                else
                {
                    member.RemoveEffect<SittingEffect>();
                    onRoad.Add(member);
                    MessageLog.Add(name + " sets out with you.");
                }
            }
            if (onRoad.Count > 0) journey.RoadCompanions = onRoad.ToArray();
        }

        internal static void Land(Entity leader, WorldMapPart journey, Zone destination, ZoneManager manager, int x, int y)
        {
            var members = journey?.RoadCompanions;
            if (members == null) return;
            journey.RoadCompanions = null;
            Zone origin = null;
            if (journey.HasSavedSurface) manager.CachedZones.TryGetValue(journey.LastZoneIDOnSurface, out origin);
            foreach (var member in members)
            {
                if (member == null) continue;
                string name = member.GetDisplayName();
                if (!IsOwnRecruit(leader, member) || !Alive(leader) || !Alive(member) || !IsAt(member, origin)
                    || member.GetEffect<RecruitedEffect>().StayHere || FactionManager.IsHostile(member, leader))
                {
                    MessageLog.Add(name + " does not arrive with you.");
                    continue;
                }

                // Returning to the departure cell already reunites the party.
                if (origin == destination && SpatialQuery.Distance(origin, leader, member) <= FollowLeaderGoal.OrdinaryFollowingDistance)
                {
                    MessageLog.Add(name + " returns with you.");
                    continue;
                }
                var (mx, my) = ZoneTransitionSystem.FindAdjacentPassableCell(destination, member, x, y,
                    requireUnoccupiedBody: true);
                if (mx < 0 || !origin.TryTransferEntityTo(member, destination, mx, my))
                {
                    MessageLog.Add("There is no room for " + name + " beside you. You can meet again at "
                        + Place(origin.ZoneID, manager) + ".");
                    continue;
                }
                member.GetPart<BrainPart>().CurrentZone = destination;
                MessageLog.Add(name + " arrives with you.");
            }
        }

        internal static bool IsOwnRecruit(Entity leader, Entity member)
        {
            if (leader == null || member == null) return false;
            var effect = member.GetEffect<RecruitedEffect>();
            var brain = member.GetPart<BrainPart>();
            return member != leader && effect?.Owner == member && effect.Duration != 0 && effect.Recruiter == leader
                && brain?.ParentEntity == member && brain.PartyLeader == leader
                && leader.GetPart<BrainPart>()?.PartyMembers.Contains(member) == true;
        }

        internal static bool Alive(Entity actor)
        {
            var body = actor.GetPart<PhysicsPart>();
            return actor.HasTag("Creature") && actor.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(actor)
                && body?.ParentEntity == actor && body.InInventory == null && body.Equipped == null;
        }

        private static bool IsAt(Entity member, Zone place) =>
            place != null && member.SpatialZone == place && member.GetPart<BrainPart>().CurrentZone == place
            && place.GetEntityCell(member) != null;

        private static string Place(string zoneId, ZoneManager manager)
        {
            var (x, y, _) = WorldMap.FromZoneID(zoneId);
            var name = (manager as OverworldZoneManager)?.WorldMap?.GetPOI(x, y)?.Name;
            return string.IsNullOrEmpty(name) ? "the ground at [" + x + ", " + y + "]" : name;
        }
    }
}
