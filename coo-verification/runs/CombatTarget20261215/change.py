from pathlib import Path
g=Path('Assets/Scripts/Gameplay')
p=Path('Assets/Scripts/Presentation')
def swap(file,old,new):
 s=file.read_text()
 assert s.count(old)==1,(file,old)
 file.write_text(s.replace(old,new))
effects=g/'Effects/EffectDescriber.cs'
swap(effects,'        public static string Describe(Effect effect)', '''        public static string ShortName(Effect effect) => effect is WetEffect wet
            ? (wet.SuppressesIgnition ? "Soaked" : "Damp") : effect?.DisplayName;

        public static string Describe(Effect effect)''')
swap(effects,'(w.SuppressesIgnition ? "Soaked" : "Damp") + " - " + percent','ShortName(w) + " - " + percent')
cursor=g/'Look/WorldCursorState.cs'
swap(cursor,'''        public void SetThrowPreview(bool ground,bool focused,ThrowPreview preview)
        { ThrowGroundAim=ground;ThrowFocused=focused;ThrowPreview=preview; }''','''        public LookSnapshot ThrowFocus { get; private set; }
        public void SetThrowPreview(bool ground, bool focused, ThrowPreview preview, LookSnapshot focus = null)
        {
            ThrowGroundAim = ground;
            ThrowFocused = focused;
            ThrowPreview = preview;
            ThrowFocus = preview == null ? null : focus;
        }''')
assert cursor.read_text().count('ThrowGroundAim=false;ThrowFocused=false;ThrowPreview=null;')==2
cursor.write_text(cursor.read_text().replace('ThrowGroundAim=false;ThrowFocused=false;ThrowPreview=null;PlaceValid=false;', 'SetThrowPreview(false, false, null);\n            PlaceValid = false;'))
throwing=p/'Input/InputHandler.Throwing.cs'
source=throwing.read_text()
i=source.index('        int ThrowVisibilitySignature()')
j=source.index('        void RefreshThrowPreview(',i)
source=source[:i]+source[j:]
source=source.replace('int _throwPreviewVersion=-1,_throwPreviewDoor=-1,_throwPreviewTick=-1,_throwPreviewVisibility;', 'int _throwPreviewVersion=-1, _throwPreviewTick=-1;')
source=source.replace('''            int visibility=ThrowVisibilitySignature(),tick=TurnManager?.TickCount??0;
            if(!force && _throwPreviewVersion==CurrentZone.EntityVersion && _throwPreviewDoor==CurrentZone.DoorOcclusionVersion
                && _throwPreviewTick==tick && _throwPreviewVisibility==visibility)return;''','''            int tick = TurnManager?.TickCount ?? 0;
            if (!force && _throwPreviewVersion == CurrentZone.EntityVersion && _throwPreviewTick == tick
                && _worldCursorState.ThrowPreview?.IsCurrent(CurrentZone, PlayerEntity, _worldCursorState.X, _worldCursorState.Y) == true)
                return;''')
i=source.index('            _worldCursorState.SetThrowPreview(')
j=source.index('            ZoneRenderer?.SetWorldCursorState(',i)
source=source[:i]+'''            _throwPreviewVersion = CurrentZone.EntityVersion;
            _throwPreviewTick = tick;
            // Use the disclosed intent from the preview. The aiming cell can hold
            // several objects, and the first contact can be somewhere else.
            var intent = preview.Trace.Intent;
            var cell = CurrentZone.GetCell(intent.X, intent.Y);
            string heading = IsMeasuredFollowup ? "Ready: " : state.Mode == ThrowMode.Measured ? "Prepare: "
                : state.Mode == ThrowMode.Driving ? "Driving: " : "Throw: ";
            heading += state.Item.GetDisplayName();
            var details = new List<string>();
            if (!string.IsNullOrEmpty(preview.Condition)) details.Add(preview.Condition);
            details.Add(heading);
            if (IsMeasuredFollowup) details.Add("Item and target retained. Cancel to choose another target.");
            details.Add(preview.Outcome);
            if (state.Mode == ThrowMode.Measured || IsMeasuredFollowup)
                details.Add($"Prepared throw: +{ThrowingRules.MeasuredPenetrationBonus} penetration and cap against the selected target.");
            details.Add(ThrowActionHint(NativeGamepadInput.IsConnected));
            details.Add("Cyan: known route / initial splash.");
            details.Add("Yellow: item rest / spill. Red: first contact.");
            details.Add("Magenta: conditional push.");
            var focus = new LookSnapshot(intent.X, intent.Y, preview.AimLabel,
                IsMeasuredFollowup || state.Mode == ThrowMode.Measured ? ThrowPhaseText() : heading,
                details, intent.Target, cell);
            _worldCursorState.SetThrowPreview(state.GroundAim, state.Focused, preview, focus);
            ZoneRenderer?.SetLookSnapshot(focus);
'''+source[j:]
assert 'ThrowVisibilitySignature' not in source
throwing.write_text(source)
preview=g/'Look/ThrowPreview.cs'
swap(preview,'        public string Description { get; private set; }','''        public string Description { get; private set; }
        public string AimLabel { get; private set; }
        public string Condition { get; private set; }
        public string Outcome { get; private set; }

        private Entity _actor;
        private Zone _zone;
        private int _version, _doorVersion, _visibility;

        // Input and the post-FOV paint must agree on the exact disclosed preview.
        // A ground cursor can still report uncertainty in unexplored space.
        public bool IsCurrent(Zone zone, Entity actor, int x, int y)
        {
            var intent = Trace.Intent;
            return zone != null && zone == _zone && actor == _actor && intent.X == x && intent.Y == y
                && zone.EntityVersion == _version && zone.DoorOcclusionVersion == _doorVersion
                && (intent.Target == null || ThrowTrajectory.IsKnownOwner(zone.GetCell(x, y), intent.Target))
                && (Trace.HitEntity == null || ThrowTrajectory.IsKnownOwner(Trace.ImpactCell, Trace.HitEntity))
                && _visibility == VisibilitySignature(zone);
        }

        private int VisibilitySignature(Zone zone)
        {
            unchecked
            {
                int signature = 17;
                void CellHash(Cell cell)
                {
                    if (cell == null) return;
                    signature = signature * 31 + (cell.IsVisible ? 1 : 0) + (cell.Explored ? 2 : 0);
                    if (!cell.IsVisible || !cell.Explored) return;
                    for (int i = 0; i < cell.Occupants.Count; i++)
                        signature = signature * 31 + (cell.Occupants[i].GetPart<RenderPart>()?.Visible == true ? 1 : 0);
                }
                foreach (var p in Trace.VisibilityCells)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++) CellHash(zone.GetCell(p.X + dx, p.Y + dy));
                var aim = Trace.Intent;
                CellHash(zone.GetCell(aim.X, aim.Y));
                if (aim.Target?.HasTag("Creature") == true)
                {
                    var hp = aim.Target.GetStat("Hitpoints");
                    signature = signature * 31 + (hp?.Value ?? 0);
                    signature = signature * 31 + (hp?.Max ?? 0);
                    var effects = aim.Target.GetPart<StatusEffectsPart>()?.GetAllEffects();
                    for (int i = 0; i < (effects?.Count ?? 0); i++)
                        signature = signature * 31 + (EffectDescriber.ShortName(effects[i])?.GetHashCode() ?? 0);
                }
                return signature;
            }
        }

        private static string CreatureCondition(Entity target)
        {
            if (target?.HasTag("Creature") != true) return null;
            string line = HealthReadout.Describe(target);
            var effects = target.GetPart<StatusEffectsPart>()?.GetAllEffects();
            for (int i = 0; i < (effects?.Count ?? 0); i++)
            {
                var label = EffectDescriber.ShortName(effects[i]);
                if (string.IsNullOrEmpty(label)) continue;
                if (i >= 2) return line + " +" + (effects.Count - i);
                line += (line.Length == 0 ? "" : " | ") + label;
            }
            return line;
        }
''')
s=preview.read_text()
s=s.replace('p.Description=aim+" / "+cost+', 'p.Outcome=cost+').replace('p.Description+=','p.Outcome+=')
s=s.replace('            return p;','''            p.Description = aim + " / " + p.Outcome;
            p._actor = actor;
            p._zone = zone;
            var from = zone?.GetEntityCell(actor);
            p.AimLabel = aim;
            p.Condition = CreatureCondition(intent.Target);
            if (from != null)
            {
                int dx = intent.X - from.X, dy = intent.Y - from.Y;
                p.AimLabel += " | " + (dx == 0 && dy == 0 ? "here" : SoundingRodPart.Bearing(dx, dy));
                p._version = zone.EntityVersion;
                p._doorVersion = zone.DoorOcclusionVersion;
                p._visibility = p.VisibilitySignature(zone);
            }
            return p;''')
preview.write_text(s)
rend=p/'Rendering/ZoneRenderer.cs'
swap(rend,'''            if (!_worldCursorState.Active || _worldCursorState.Mode != WorldCursorMode.Look
                || CurrentZone == null''','''            if (!_worldCursorState.Active || CurrentZone == null''')
swap(rend,'''            // LookQueryService reads live contents; never call it through stale FOV''','''            // Throwing owns a different, already filtered view. Never inspect the
            // top object here or retain an ordinary Look snapshot across modes.
            if (_worldCursorState.Mode != WorldCursorMode.Look)
            {
                var focus = _worldCursorState.ThrowFocus;
                if (_worldCursorState.Mode == WorldCursorMode.ThrowTarget && focus != null
                    && cell != null && ReferenceEquals(focus.Cell, cell) && focus.X == x && focus.Y == y
                    && _worldCursorState.ThrowPreview?.IsCurrent(CurrentZone, PlayerEntity, x, y) == true)
                    SetLookSnapshot(focus);
                else if (_currentLookSnapshot != null) ClearLookSnapshot();
                return;
            }

            // LookQueryService reads live contents; never call it through stale FOV''')
