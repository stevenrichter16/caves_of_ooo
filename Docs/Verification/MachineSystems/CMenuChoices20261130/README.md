# Choosing still outputs and hearth fuel amounts

The camp still now shows one settling row for each flask and one for
a batch. Choose **Water** or **Oil** on that row and read the yield
and heat cost before confirming. A flask that lacks enough mire or
heat still shows its own reason.

The hearth’s **Fuel fire** list shows one row for salvaged timber
when both quantities fit. **1 timber** and **Up to capacity** use
the existing actions. The larger choice says how much wood it will
spend and fuel it will add. Other fuels keep their own rows.
Both options retain their specific F1 action names.

## Mac playtest

| Menu | Result |
| --- | --- |
| Peat Works camp still | The same process list went from six rows to five. Selecting Oil turned the original 12 mire into 3 oil in flask 9873. Flask 10242 kept its 12 brine. The torch spent 5 fuel plus its normal 0.3 burn. |
| Sill camp hearth | The same fuel list went from four rows to three. The larger load spent exactly three timber from stack 17596. Hearth 9886 went from 9.75 to 29.75 fuel after the normal burn. Flask 17597 kept all four oil. |

The still used an earned field-ready save. The hearth used the
previous controlled fork of an earned hearth with timber and oil
added. F1 and backing out kept both starting ticks. Each confirmed
action advanced ten ticks. Fresh Continue kept the exact outputs and
fuel in the private games. The guarded launches checked the normal
saves, play preferences, original checkpoints and retained apps.
Independent review found that F1 initially gave the first choice
the generic row label. The final app showed the specific Water and
one-timber descriptions, and the follow-up review cleared the fix.

The two intended consolidation tests failed on the old source and
passed with the new menus. The broader run exposed four timing tests
that needed to select the nested timber choice. Those tests then
passed with their original charges and rollback checks. The final
focused EditMode run passed all 346 checks. The arm64 and x86_64 Mac
app passed signature verification. The build reported zero errors
and four warnings. Actual play ran on Apple Silicon.

[Exact snapshots, test counts and Mac screenshots](observations.json)
