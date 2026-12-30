# Why the grazer test still fails

**The original pilot baseline and AR3 both report 54 against a fixed expectation of 48.** The same fixture passed when it was written. Six later creatures account for the full difference. They all entered the game before the pilot began.

The failing assertion is the last line of `FurrowstalkerContentTests.ExistingGrazerCorpseChanceAndHandRecipePopulationAreUnchanged`. It counts every blueprint with a nonempty `NaturalWeapon` property after inheritance. The grazer checks that run before it passed, including the 70% corpse chance, the `ReedbackGrazerCorpse` blueprint, the absence of a harvest blueprint and the predator and body-attack exclusions. The three other tests in that fixture passed in both runs.

## How the roster grew

| Commit | Count after change | New blueprint | Recipe and source |
| --- | ---: | --- | --- |
| `24bf76155` | 48 | Initial test population | 43 direct, 5 inherited |
| `158f22298` | 50 | MarlbackCindercaller and MarlbackSoursprayer | Both inherit MarlbackRake from MarlbackScrabbler |
| `7f6fcfa04` | 51 | CurationHalfSet | Declares DefaultTendril directly |
| `5988676bd` | 52 | MarlbackPatchbearer | Inherits MarlbackRake through MarlbackGleaner from MarlbackScrabbler |
| `c7e154dbc` | 53 | MarlbackStormbinder | Inherits MarlbackRake from MarlbackScrabbler |
| `9fff61389` | 54 | PaleMatriarch | Inherits StalkerTalon from PaleStalker |

[History.csv](History.csv) covers the original fixture and all 156 subsequent changes to `Objects.json` along the first-parent history through baseline `c2bdd13ec`. No original name, recipe or inheritance path disappeared or changed. [Population.csv](Population.csv) lists all 54 assignments, including the 44 direct and 10 inherited properties. Its first-seen column starts at the fixture commit. Neither the grazer nor the Furrowstalker belongs to this list.

[Sources.csv](Sources.csv) records SHA-256 digests for the content file, blueprint loader and data type, both factories and the test. All six files match byte for byte across `c2bdd13ec`, `92f30a11b`, AR3 `aae4c4a03`, AR4 `656bd1f33` and the attack fixture correction `4e989bb3d`. The inheritance loader and the grazer test also match the historical pass at `24bf76155`.

**Disposition.** Retain the failure as a pre-existing content test issue. This evidence supports leaving the game data and test expectation unchanged during the art pass. A separate content review could split the grazer checks from the global roster assertion and test the expected assignments by name.

## Recheck

[Unity.csv](Unity.csv) records the historical Unity pass and the two matching failures with their source XML digests. The baseline and AR3 XML files stay in the private verification workspace. The historical XML is in the repository at `Docs/Verification/QuestFreeExploration/F11/Mechanics/final-green.xml` in the fixture commit.

Run the first command in this folder with Python 3.9 or newer for the packaged table checks. The second command additionally requires Git and a local repository with the recorded history.

```sh
python3 -B Verify.py
python3 -B Verify.py --repo /path/to/checkout
```

The optional flags `--control-xml` and `--ar3-xml` accept the original XML files. The Git check reads committed blobs and reconstructs the relevant property inheritance using parent values with child overrides. Only the three rows in the Unity table represent observed test runs for this comparison. This audit does not rerun Unity or assess art, damage timing or frame rate.
