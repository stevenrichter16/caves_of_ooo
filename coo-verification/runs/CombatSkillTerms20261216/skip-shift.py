from pathlib import Path
d=Path(__file__).parent
f=Path((d/'owned').read_text().splitlines()[5])
s=f.read_text()
i=s.index('            // Reverse iteration so an effect removing itself')
j=s.index('            // After damage ticks',i)
s=s[:i]+'''            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.OnTurnStart(ParentEntity, e);
                i = ResumeAfterTick(i, effect);
            }

'''+s[j:]
i=s.index('        private void HandleEndTurn(')
s=s[:i]+'''        // A damage tick can wake a sleeper, whose removal listeners can
        // remove more effects. Resume below the effect we just paid, even
        // when it shifted several places. No scan on an unchanged list.
        private int ResumeAfterTick(int index, Effect ticked)
        {
            if (index < _effects.Count && _effects[index] == ticked) return index;
            int current = _effects.IndexOf(ticked);
            return Math.Min(index, current < 0 ? _effects.Count : current);
        }

'''+s[i:]
s=s.replace('''                    // Same index shift as a damaging turn-start tick.
                    if (i > 0 && i <= _effects.Count && _effects[i - 1] == effect) i--;''','''                    i = ResumeAfterTick(i, effect);''')
f.write_text(s)
