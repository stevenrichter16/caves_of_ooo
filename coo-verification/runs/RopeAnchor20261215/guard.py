from pathlib import Path
r=Path(__file__).parent
q=Path((r/'owned').read_text().splitlines()[1]);s=q.read_text()
a='                tx.Do(() => fuel.FuelMass = before - 1, () => fuel.FuelMass = before);'
assert a in s
s=s.replace(a,'''                float paid = before - 1;
                tx.Do(() => fuel.FuelMass = paid, () =>
                {
                    // Another callback may have spent fuel of its own. Refund only
                    // this debit, preserving the exact prior float when unchanged.
                    fuel.FuelMass = fuel.FuelMass == paid ? before : fuel.FuelMass + (before - paid);
                });''').replace('fuel.FuelMass == before - 1','fuel.FuelMass == paid')
q.write_text(s)
