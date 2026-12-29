from pathlib import Path
d=Path(__file__).parent
container,pickup,carried,take,put,tests=map(Path,(d/'owned').read_text().splitlines())
def change(f,a,b):
 s=f.read_text();assert s.count(a)==1,(f,a,s.count(a));f.write_text(s.replace(a,b))
change(container,'public class ContainerPart : Part, IInventoryActionReceiptOwner','public class ContainerPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus')
needle='        internal bool InStorageReach(Entity actor, Zone zone, Cell openedAt)'
change(container,needle,'''        // Personal history belongs to the traveler, not to the basket's stack identity.
        // Never consult live contents in a reader. Someone else may have come by since.
        private string EmptyVisitKey => "Storage.LastEmpty." + ParentEntity.ID;

        internal void ObserveStorage(Entity actor, Zone zone, Cell cell)
        {
            if (actor?.HasTag("Player") != true || !OffersStorageView || Contents == null
                || IsLocked || !AllowsCleanAccess || !InStorageReach(actor, zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)) return;
            if (Contents.Count == 0) actor.Properties[EmptyVisitKey] = "";
            else actor.Properties.Remove(EmptyVisitKey);
        }

        internal void ForgetEmptyVisit(Entity actor)
        {
            if (actor?.HasTag("Player") == true && !string.IsNullOrEmpty(ParentEntity?.ID))
                actor.Properties.Remove(EmptyVisitKey);
        }

        ReaderScope IDescribeState.Scope => ReaderScope.Both;
        int IDescribeState.Order => 10;
        public string DescribeState(DescribeContext context)
        {
            if (context?.Viewer == null || context.Owner != ParentEntity || !OffersStorageView
                || ParentEntity.GetPart<ContainerPart>() != this
                || !WorldResourceActions.Ground(context.Viewer, context.Zone)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell))
                return null;
            return context.Viewer.Properties.ContainsKey(EmptyVisitKey) ? "Empty when you last checked." : null;
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is string report) lines.Add(report);
        }

'''+needle)
change(pickup,'''            if (_depositing) RefreshStorageItems();
            else RefreshRowsAfterTransfer();''','''            if (_depositing) RefreshStorageItems();
            else RefreshRowsAfterTransfer();
            if (storage != null && items == storage.Contents)
                storage.ObserveStorage(PlayerEntity, CurrentZone, _openedStorageCell);''')
change(pickup,'RenderStorageTab(ContentsTab, "←  Contents", !_depositing);','''bool empty = StorageAccessible() && _openedStorage.Contents.Count == 0;
                RenderStorageTab(ContentsTab, empty ? "←  Contents (empty)" : "←  Contents", !_depositing);''')
change(take,'            LocalGatheringClaims.RecordTake(gathering, transaction);','''            var visitZone = context.Zone ?? context.Actor.SpatialZone;
            var visitCell = visitZone?.GetEntityCell(_container);
            transaction.AfterCommit(() => containerPart.ObserveStorage(context.Actor, visitZone, visitCell));
            LocalGatheringClaims.RecordTake(gathering, transaction);''')
change(put,'            if (_packAccess != null || delivery != null || _cargo != null || repair != null) transaction.AfterCommit(Announce);','''            transaction.AfterCommit(() => containerPart.ForgetEmptyVisit(context.Actor));
            if (_packAccess != null || delivery != null || _cargo != null || repair != null) transaction.AfterCommit(Announce);''')
change(carried,'                transaction.AfterCommit(pack.RefreshHandlingCarryPenalty);','''                transaction.AfterCommit(pack.RefreshHandlingCarryPenalty);
                transaction.AfterCommit(() => container.ForgetEmptyVisit(actor));''')
