from pathlib import Path
d=Path(__file__).parent
u,p,c,t,i,tests,ui=map(Path,(d/'owned').read_text().splitlines())
def change(f,before,after):
 s=f.read_text();assert s.count(before)==1;f.write_text(s.replace(before,after))
change(u,'''            if (Contents.Count == 0) actor.Properties[EmptyVisitKey] = "";''','''            RememberVisit(actor);
        }

        internal void ObserveCarriedStorage(Entity actor)
        {
            if (actor?.HasTag("Player") == true && CarriedStorage.TryBrowse(actor, ParentEntity, out var current)
                && current == this) RememberVisit(actor);
        }

        private void RememberVisit(Entity actor)
        {
            if (Contents.Count == 0) actor.Properties[EmptyVisitKey] = "";''')
change(ui, '            if (expanded) _expandedStorage[vessel] = container;', '''            if (expanded)
            {
                _expandedStorage[vessel] = container;
                container.ObserveCarriedStorage(PlayerEntity);
            }''')
change(c,'transaction.AfterCommit(() => container.ForgetEmptyVisit(actor));','transaction.AfterCommit(() => container.ObserveCarriedStorage(actor));')
