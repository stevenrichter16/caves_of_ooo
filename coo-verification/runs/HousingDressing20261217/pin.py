from pathlib import Path
_,box,mp,ms,pick,world,req=map(Path,(Path(__file__).parent/'owned').read_text().splitlines())
def edit(s,a,b):
 assert a in s,a
 return s.replace(a,b)
s=world.read_text()
s=edit(s,'private int _optionIndex;', '''private int _optionIndex;
        private bool _choicePinned;
        private Rect _confirmChoice;''')
s=edit(s,'_optionIndex = choice;', '''_optionIndex = choice;
                _choicePinned = HighlightedOptions != null;''')
i=s.index('            // A parked pointer')
j=s.index('            if (mousePressed)',i)
s=s[:i]+'''            if (mouseMoved && !mousePressed) PointAtRow(GetRowAtMouse(), false);

'''+s[j:]
s=edit(s,'''                    int option = _ledgerOptions.FindIndex''','''                    if (_confirmChoice.Contains(point))
                    {
                        SelectAction(_cursorIndex);
                        return;
                    }
                    int option = _ledgerOptions.FindIndex''')
s=edit(s,'''                        _optionIndex = option;''','''                        _choicePinned = true;
                        _optionIndex = option;''')
s=edit(s,'''                    SelectAction(clickedRow);''','''                    PointAtRow(clickedRow, true);''')
s=edit(s,'                _optionIndex = Mathf.Clamp','                _choicePinned = true;\n                _optionIndex = Mathf.Clamp')
s=edit(s,'        private void FocusRow(int index)\n        {','''        // A trip to the choices and back crosses other actions. Once a row
        // or option was chosen explicitly, only a click may change rows.
        private void PointAtRow(int row, bool pressed)
        {
            if (row < 0 || row >= _actions.Count) return;
            if (!pressed && (_choicePinned || row == _cursorIndex)) return;
            if (pressed && (_actions[row]?.WorldMenuOptions == null
                || RowDisabled(_actions[row]) || row == _cursorIndex && _choicePinned))
            {
                SelectAction(row);
                return;
            }
            FocusRow(row);
            _choicePinned = pressed;
            Render();
        }

        private void FocusRow(int index)
        {
            _choicePinned = false;''')
s=edit(s,'            _ledgerOptions.Clear();','            _ledgerOptions.Clear();\n            _confirmChoice = default;')
s=edit(s,'                if (guided && string.IsNullOrEmpty(aside)) aside = "Quest step";','''                if (!disabled && action?.WorldMenuOptions != null && !NativeGamepadInput.IsConnected)
                    aside = index == _cursorIndex && _choicePinned ? "Confirm" : "Choose";
                if (guided && string.IsNullOrEmpty(aside)) aside = "Quest step";''')
s=edit(s,'float stride = Mathf.Min(172f, (width - 72f) / options.Count);','''bool confirm = _choicePinned && !selected.IsDisabled && !NativeGamepadInput.IsConnected;
                        float stride = Mathf.Min(172f, (width - 72f - (confirm ? 112 : 0)) / options.Count);''')
s=edit(s,'''                        textY = y + 46;''','''                        if (confirm)
                        {
                            _confirmChoice = new Rect(width - 140, y + 8, 104, 29);
                            _ledger.Frame(_confirmChoice, LGold, LSelected);
                            _ledger.Label(_confirmChoice, "Confirm", LGold, 16, TextAnchor.MiddleCenter);
                        }
                        textY = y + 46;''')
world.write_text(s)
s=edit(ms.read_text(),'in the {quote.OtherBox?.PlaceName ?? plan.StockName}.','in the {quote.Receiver.PlaceName}.')
ms.write_text(s)
