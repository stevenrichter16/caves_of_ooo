from pathlib import Path
_,box,mp,ms,pick,world,req,storage,labels=map(Path,(Path(__file__).parent/'owned').read_text().splitlines())
def edit(s,a,b):
 assert a in s,a
 return s.replace(a,b)
s=labels.read_text()
s=edit(s, '        // Only for a disclosed choice.', '''        // A title may also describe a pile or a holder which has moved since
        // the menu opened. Only identify this exact, visible personal store.
        internal static string WithPlacedMark(Entity holder, Cell cell, string title)
        {
            if (cell?.ParentZone == null || holder?.GetPart<StorageLabelPart>() == null
                || !HeldFixtureActions.IsPlayerHeld(holder)
                || holder.GetPart<ContainerPart>() is not { IsLocked: false, AllowsCleanAccess: true, OffersStorageView: true }
                || !WorldResourceActions.DisclosedGroundOccupant(holder, cell.ParentZone, cell)) return title;
            return WithMark(holder, title);
        }

        // Only for a disclosed choice.''')
labels.write_text(s)
s=storage.read_text()
s=edit(s,'        private string StorageRefusal()', '''        private string StorageTitle => StorageAccessible()
            ? StorageLabels.WithPlacedMark(_sourceContainer, _openedStorageCell, _sourceContainer.GetDisplayName())
            : _sourceContainer.GetDisplayName();

        private string StorageRefusal()''')
s=edit(s,'TruncateStorageTitle(_sourceContainer.GetDisplayName(), 25)','TruncateStorageTitle(StorageTitle, 25)')
s=edit(s,'string title = _openedStorage != null ? _sourceContainer.GetDisplayName()','string title = _openedStorage != null ? StorageTitle')
storage.write_text(s)
s=world.read_text()
s=edit(s,'            string health = HealthReadout.Describe(target);','''            title = StorageLabels.WithPlacedMark(target, cell, title);
            string health = HealthReadout.Describe(target);''')
s=edit(s,'''                if (!disabled && action?.WorldMenuOptions != null && !NativeGamepadInput.IsConnected)
                    aside = index == _cursorIndex && _choicePinned ? "Confirm" : "Choose";''','''                if (!disabled && !guided && string.IsNullOrEmpty(aside) && action?.WorldMenuOptions != null
                    && !NativeGamepadInput.IsConnected)
                    aside = index == _cursorIndex && _choicePinned ? "Selected" : "Click row to choose";''')
s=edit(s,'bool confirm = _choicePinned && !selected.IsDisabled && !NativeGamepadInput.IsConnected;', 'bool confirm = _choicePinned && !selected.IsDisabled && !NativeGamepadInput.IsConnected;')
world.write_text(s)
