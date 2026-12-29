# The salt-carrier is here when you agree to help

December 16, 2026 · The First Tent · Private Mac player · GameBootstrap

**Ask a host at the First Tent if something is wrong and accept The Clan at the Poles.** If you are sworn, stand beside the salt-carrier and use **Extend the Cloth** toward her. Return to a host and collect the reward. Paying the clan and reading the oath cord remain alternatives.

![Nesset explains why the clan is waiting and how a sworn host can help](01-instructions.png)

## What blocked the player

Nesset said the carrier arrived four days ago, her third day would end at dawn, and I should wait until then. The objective told me to act sooner. At tick 3820 the job was active. The cord was in the zone but the carrier was absent, with no active oath or deadline to wait out. I walked south across the boundary and came back. At tick 4000 the unprotected carrier appeared at (37,12). A different wayfarer had claimed protection on that brief trip.

A first-time visitor could easily leave to wait out a nonexistent timer. A sworn host could already act, and someone traveling without cash could still read the cord. The useful decision is how to settle the dispute. Requiring a journey or adding a countdown would distract from it.

## What changed

- The host and journal give compatible instructions. A sworn host can act immediately. The new three days start with a successful oath.
- Accepting work invites its designated guest near the giver on eligible ground. It does not replay a zone arrival or bring in a fight. The placement record is written only after the guest actually appears. A guest joining an active zone gets a turn.
- Continue can supply a never-placed guest for earlier open work. Already placed guests keep their identities and locations. Losing one does not cause a replacement. Placement still depends on open ground. The search does not guarantee sight or a walkable route in every generated layout.
- Extend the Cloth checks that the intended host’s protection took effect before announcing agreement, spending the action or crediting the job.

![The traveler in yellow, the carrier immediately east and Nesset below her on acceptance](02-present.png)

## Results from the running game

The private setup brought the existing seed 65 traveler to the generated First Tent, supplied standing and swearing for the sworn branch, and assigned hotbar slot 3. The comparison started from the same pre-job save. The traveler had zero drams. Conversation, movement, targeting, reward collection and Continue used the game controls.

| Check | What happened |
| --- | --- |
| Accept at (18,13) | One visible carrier at (19,13) before the next turn. In a separate unsworn branch she appeared at (21,14) without conferring protection. |
| Cancel or decline | Canceling direction selection and a controlled refusal both left the time at 3820, cooldown at zero and job open. No ordinary refusal listener was found for this case. |
| Choose east | Both the ordinary cast and the retry after a controlled refusal protected the same carrier through tick 7420. At 3830 the cooldown showed 29 and the job was ready to report. |
| Save and Continue | Look showed 3,590 ticks left. The guest, host, expiry and held inventory matched. |
| Collect reward and Continue | One award of 2,200 XP raised the traveler from level 4 to 5. The job stayed done with no second reward offered. The protected guest kept the same host and expiry. Standing was already capped in play. Native tests cover the two separate increases. |
| Open an older save | The carrier missing before the patch appeared at (17,12) exactly once. The old return save kept its existing carrier at (37,12). The eight held item entries matched across each comparison. |

![The oath completes the objective and the traveler can report back](03-oath.png)

![Look after Continue shows the protected carrier and the time remaining](04-continue.png)

![Reporting the job pays 2,200 XP and advances the traveler to level 5](05-paid.png)

The original traveler’s separate copy retained tick 24337, 11/43 HP, location, money, 32 carried entries, worn gear and existing temper effects on re-save. Four original file hashes matched. No save format change.

## Checks and limits

The two new checks failed before the change. The other 79 focused checks passed. A broader run found one existing thirst test failure. Running that group on unchanged 0a49c6d1f reproduced the same failure with the other 99 passing. The test expected a message from an actor absent from any visible cell. Its live and dead controls now have a visible cell. A separate test verifies that concealed thirst still deepens silently. This changes no thirst behavior.

Final native run passed 550 checks, with one opt-in save contract generator skipped. Independent source and play review covered the placement, rejection, payment, Continue and test correction. Apple M5, Unity 6000.3.4f1. The private build took 17.172 seconds with four warnings and no errors. No full regression, Intel run, performance benchmark or public package. The live setup did not measure a pursuer stopping mid-fight, the full passage of three days or every alternative settlement. The unrelated wayfarer provided a real pursuit checkpoint for the next comparison.

Local evidence is in the CombatTruce20261216 verification folder. The lesson for other jobs is to check whether the person an instruction names is already present when the player can first follow it.
