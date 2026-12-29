from pathlib import Path
d=Path(__file__).parent
f=Path((d/'owned').read_text().splitlines()[5])
s=f.read_text()
i=s.index('            //\n            for (int i = _effects.Count - 1;',s.index('        private bool HandleBeginTakeAction('))
j=s.index('            // After damage ticks',i)
s=s[:i]+'''            TickEffects(e, atEnd: false);

'''+s[j:]
i=s.index('        // A damage tick can wake a sleeper,')
j=s.index('            // Clean up expired effects',i)
s=s[:i]+'''        // Waking can remove sleep, the damaging effect itself and other
        // statuses through removal callbacks. Visit each starting effect at
        // most once, newest first. A new arrival waits until the next pass.
        private void TickEffects(GameEvent e, bool atEnd)
        {
            if (_effects.Count == 0) return;
            if (_effects.Count == 1)
            {
                Tick(_effects[0], e, atEnd);
                return;
            }

            var pending = UnityEngine.Pool.ListPool<Effect>.Get();
            try
            {
                pending.AddRange(_effects);
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var effect = pending[i];
                    // Usual case is the same slot. Recheck membership after
                    // a shift, including when an earlier callback cleared it.
                    if ((i < _effects.Count && _effects[i] == effect) || _effects.Contains(effect))
                        Tick(effect, e, atEnd);
                }
            }
            finally { UnityEngine.Pool.ListPool<Effect>.Release(pending); }
        }

        private void Tick(Effect effect, GameEvent e, bool atEnd)
        {
            if (!atEnd) effect.OnTurnStart(ParentEntity, e);
            // Do not spend a turn of an effect applied during this same action.
            else if (effect.JustApplied) effect.JustApplied = false;
            else effect.OnTurnEnd(ParentEntity, e);
        }

        private void HandleEndTurn(GameEvent e)
        {
            TickEffects(e, atEnd: true);

'''+s[j:]
s=s.replace('''                if (_effects[i].Duration == 0)
                    RemoveEffectAt(i);''','''                if (i < _effects.Count && _effects[i].Duration == 0)
                    RemoveEffectAt(i);''')
f.write_text(s)
