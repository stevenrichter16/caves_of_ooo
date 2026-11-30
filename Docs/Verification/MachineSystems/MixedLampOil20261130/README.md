# Mixed oil supplies Slip’s road lamps

Slip’s warden and the Quillhold copyists accept three usable measures of
oil. One short flask of settled oil can be combined with bottled lamp
oil in a single handover. The quote shows the exact amounts and the
player keeps the selected flask. Both settlements still accept a full
bill in either form.

## Peat Works oil at Slip

The original bottle, 16367, was made from two gathered gourds at the
Peat Works strainer in the [earlier native run](../PeatOilReader20261129/README.md).
The traveler carried it through the local atlas to (16,11) in the Mac
candidate. That save’s map lacked the Slip warden. To test the handover,
the audit moved that exact bottle into a private copy of the known
unsupplied Slip save. It replaced the copy’s three purchased bottles
and provided two measures of oil in one standard flask. The recipient’s
world, NPC placement, clock and purse came from the original Slip save.

| Native action | Observed result |
| --- | --- |
| Walked to (43,11) and examined the road lamp at 1910 | The lamp was out. |
| Accepted East of the Well, then handed over two flask measures and bottle 16367 at 2250 | Brinna accepted both forms. The exact flask stayed in the pack empty. The purse stayed at three drams. |
| Waited once at 2260 | The oil objective completed and the original pair of road lamps gained the supplied condition. |
| Reported to Brinna Mosswick | She paid 10 drams and awarded 60 XP. The names approach stayed separate. |
| Walked back to (43,11), examined the same lamp and made a fresh Continue at 2750 | The lamp was visibly lit and read as lit in both sessions. The save retained the original fixtures, empty flask, reported reward and incidental XP gained on the walk back. |

## Verification

Four native EditMode checks first failed on the missing mixed quote.
The focused Slip, Quillhold, concern and oil-straining regression passed
176 cases. A subsequent direct Quillhold mixed-payment check passed.
These checks cover stale quotes and conservation as well as the old
pure-payment paths. Quillhold’s new mixed handover was verified in
EditMode. The Mac gameplay evidence covers the controlled Slip branch.

The signed arm64 and x86_64 package was built from `61836e11c` with
zero errors and four warnings. The Mac playtest ran on Apple Silicon.
The 866 protected normal save files, original test archives and retained
applications matched their pre-run hashes. The preference files matched
after restoration. The extended runs, screenshots, build report and
isolated save checkpoints are in
`/Users/steven/coo-verification/runs/MixedLampOil20261130`.
[Save and screenshot receipt](observations.json)
