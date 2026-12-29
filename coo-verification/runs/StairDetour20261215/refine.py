from pathlib import Path
d=Path(__file__).parent
fp,st,ct,h,z,tr,pe,pr,sp,q,ui=map(Path,(d/'owned').read_text().splitlines())
def update(f,before,after):
 s=f.read_text()
 assert s.count(before)==1,(f,before,s.count(before))
 f.write_text(s.replace(before,after))
def prior(f,needle,text):update(f,needle,text+needle)
prior(fp,'        public static FindPath Search(Zone zone,','''        /// <param name="canEnter">Optional read-only filter on candidate anchors, including the destination.</param>
''')
update(fp,'bool avoidHazards = false, Func<Cell, bool> canContact = null)\n        {\n            var result', '''bool avoidHazards = false, Func<Cell, bool> canContact = null, Func<int, int, bool> canEnter = null)
        {
            var result''')
prior(fp,'                    // Ordinary movement may use a hazardous route at a cost.', '''                    if (canEnter != null && !canEnter(nx, ny)) continue;

''')
prior(tr,'        public bool ConsumeOnTrigger = true;\n', '')
update(tr,'        public bool ConsumeOnTrigger = true;','''        public bool ConsumeOnTrigger = true;

        // An automatic walk can avoid a dangerous contact without firing it.
        // Greetings and already spent devices can opt out.
        internal virtual bool TravelRisk => true;

        internal static bool PosesRisk(Entity owner, Entity actor)
        {
            if (owner == actor || !owner.HasPart<TriggerOnStepPart>() || TrapJammingPart.IsJammed(owner)) return false;
            foreach (var part in owner.Parts)
                if (part is TriggerOnStepPart trigger && trigger.TravelRisk
                    && (string.IsNullOrEmpty(trigger.TriggerFaction) || trigger.TriggerFaction != FactionManager.GetFaction(actor)))
                    return true;
            return false;
        }''')
prior(tr,'        public GreatdewSnarePart()','''        internal override bool TravelRisk => GrabChance > 0 && (HoldTurns > 0 || Corrosion > 0);

''')
for file,name,rule in [(pe,'PebbleSundewThreshold','false'),(q,'QuestMarkerTrigger','false'),(pr,'PricklebrowNest','!Triggered')]:
 line='        public override string Name => "'+name+'";'
 update(file,line,line+'\n        internal override bool TravelRisk => '+rule+';')
prior(sp,'        public SpringTrapPart() { ConsumeOnTrigger = true; }','''        internal override bool TravelRisk => Armed && SpringTrapKitPart.CartridgeFor(Kind).Length != 0;

''')
s=ct.read_text()
s=s[:s.index('        private static bool TriggersOn(')]+s[s.index('        private static bool AtEdge('):]
ct.write_text(s.replace('if (other != actor && TriggersOn(other, actor))','if (TriggerOnStepPart.PosesRisk(other, actor))'))
update(st,'''        /// <summary>Nearest reachable staircase of the requested kind, or
        /// null when there is none to walk to — in which case the caller
        /// keeps its old behaviour (world-map ascent, or the honest
        /// "no stairs here").</summary>
        public static (int x, int y)? FindTarget(Zone zone, Entity actor, bool goingDown)
        {
''','''        internal const string DangerMessage = "The way to the stairs crosses a visible hazard. Choose your next step.";

        /// <summary>Nearest staircase reachable without crossing a visible step hazard.</summary>
        public static (int x, int y)? FindTarget(Zone zone, Entity actor, bool goingDown)
            => Plan(zone, actor, goingDown, true, out _, out _);

        internal static (int x, int y)? Plan(Zone zone, Entity actor, bool goingDown,
            bool ignoreCreatures, out List<(int dx, int dy)> steps, out bool blockedByDanger)
        {
            steps = null;
            blockedByDanger = false;
''')
update(st,'''                // Nearest by walking distance, not as the crow flies:
                // an unreachable staircase is not a target at all.
                if (dist > 0 && PathTo(zone, actor, p.x, p.y) == null) continue;''','''                var path = PathTo(zone, actor, p.x, p.y, ignoreCreatures);
                if (path == null)
                {
                    // Distinguish an unsafe route from missing or unreachable stairs.
                    // Only the latter may fall through to world-map travel.
                    if (!best.HasValue && !blockedByDanger)
                        blockedByDanger = FindPath.Search(zone, from.x, from.y, p.x, p.y,
                            ignoreCreatures: ignoreCreatures, actor: actor).Usable;
                    continue;
                }
                blockedByDanger = false;
                steps = path;''')
update(st,'''                ignoreCreatures: ignoreCreatures, actor: actor);
            if (!path.Usable)''','''                ignoreCreatures: ignoreCreatures, actor: actor,
                canEnter: (px, py) => !HasVisibleStepRisk(zone, actor, px, py));
            if (!path.Usable)''')
prior(st,'        /// <summary>Stop walking.', '''        internal static bool HasVisibleStepRisk(Zone zone, Entity actor, int x, int y)
        {
            foreach (var cell in zone.GetOccupiedCells(actor, x, y))
            {
                if (cell == null || !cell.IsVisible || !cell.Explored) continue;
                foreach (var owner in cell.Occupants)
                    if (owner.HasPart<TriggerOnStepPart>()
                        && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                        && TriggerOnStepPart.PosesRisk(owner, actor)) return true;
            }
            return false;
        }

''')
prior(h,'        /// <summary>One step of an in-progress walk to the stairs.', '''        private bool TryStairStep(int dx, int dy)
        {
            // A hazard can come into view after the route was planned.
            var from = CurrentZone.GetEntityCell(PlayerEntity);
            return from != null
                && !StairTravel.HasVisibleStepRisk(CurrentZone, PlayerEntity, from.X + dx, from.Y + dy)
                && MovementSystem.TryMove(PlayerEntity, CurrentZone, dx, dy);
        }

''')
s=h.read_text()
i=s.index('            if (!MovementSystem.TryMove(PlayerEntity, CurrentZone, dx, dy))',s.index('private bool StepStairTravel()'))
j=s.index('                _stairPath = detour;',i)
s=s[:i]+'''            if (!TryStairStep(dx, dy))
            {
                // Re-plan around both newly visible hazards and stationary creatures.
                StairTravel.Plan(CurrentZone, PlayerEntity, _stairGoingDown, false,
                    out var detour, out bool danger);
                if (detour == null || detour.Count == 0)
                { CancelStairTravel(danger ? StairTravel.DangerMessage : "Something is in the way."); return false; }
'''+s[j:]
s=s.replace('if (!MovementSystem.TryMove(PlayerEntity, CurrentZone, rx, ry))','if (!TryStairStep(rx, ry))')
i=s.index('                    var target = StairTravel.FindTarget(CurrentZone, PlayerEntity, goingDown);')
j=s.index('                        if (steps != null && steps.Count > 0)',i)
k=s.index('                    }\n                }\n\n                // No stairs',j)
s=s[:i]+'''                    StairTravel.Plan(CurrentZone, PlayerEntity, goingDown, true,
                        out var steps, out bool danger);
                    if (danger)
                    {
                        MessageLog.Add(StairTravel.DangerMessage);
                        return;
                    }
'''+''.join(line[4:] for line in s[j:k].splitlines(keepends=True))+s[k+22:]
h.write_text(s)
