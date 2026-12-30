# C4 animator review after the reveal

At normal zoom the player should see which animal occupies a patch, which way it faces and whether a reach touches its own body, the ground or another cell.

[My first read](motion4-first.md) preceded the guide. I recognized the magpie, frog, scorpion and two left-facing snakes. The names of the snake species came from the guide. I saw no attack, hit, dropped object or movement into another cell. The most consequential confusion was an apparent retreat into the ground.

## What to check first

| Priority and first impression | What the frames show | Smallest change to compare in play |
| --- | --- | --- |
| 1 · Scorpion 05, Shade the eyes. It seemed to sink into sand. | Both claw tips leave row 22 for row 19. At 12–21 the raised palms form a continuous dark bar above the face. The eyes disappear at 12–14 and 21–22 while blowing sand crosses the body. The lifting hands shorten the visible animal from below. | Leave the front walking toes planted below the raised palms. Compare the same two blinks in dust and clear air beside Dust hollow 10. A viewer should still see the same animal standing on the surface. |
| 2 · Sari Snake 06, Litter test. I saw the head bury itself. | The descending chin closes the gap over the lower turn. At 15–19 the lower fork pixel at (0, 20) touches the tail at (0, 21). At 20 it touches the coil on the right. Dust softens the short red stroke for the entire extended pose. | Start withdrawing the taper before the tongue extends. Recess the lower turn one pixel at the fork, keeping the jaw path and belly contact. Recheck 14–22 against the same cloud and a clear patch. The fork should emerge from one visible lip. |
| 3 · Reedfrog 06, Hind web stretch. It looked like another face wipe. | At 14–18 and 22–24 the raised left web meets the outer eye contour. The foot extends above the eye but its connection to the hip is hard to follow. That also weakens the distinction from Oil rub 01 and Face wash 05. | Try a one-pixel slit at the inner edge of the raised shank, preserving the bent ankle below. Compare 01, 05 and 06 at 1× in rain. Check that the web can be traced to the hip. |
| 4 · Viper 06, Hook the tail. I followed the twisting neck. | In the field variant the hook has a thin green upright against the path. At 17 its tip turns inward only two pixels, while the much wider head has shifted three pixels. | Keep the head displacement that opens the gap. Try a dark edge under the inward bend so it can be followed against the path. Compare with Reed sway 05 on the same path. |

## Contacts and controls worth keeping

- **Scorpion 01 and 08.** I saw the hook curl and later unfurl. The polish contact was hard to spot. The tip slides along the raised heel at 12–16 and 20–24, with a three-frame release between them. Preserve that separation and the grounded pincers. If the foot disappears beside a traveler, widen the raised heel's light patch before extending the tail. The longer reach in 08 already reads distinctly.
- **Scorpion 02 and 09.** I could tell a limb was working but missed both grooming contacts. Compare the moving left claw in 02 with the stationary outer right foot in 09. Preserve the notch between palms in 02. In 09 try a brighter toe below the sliding claw so the foot remains distinct through 13–14 and 20–22.
- **Magpie.** The peck, backward glance, grooming, raised wing, call and tuck were clear. Preserve the bill landing beyond the toes at 13–16 and 21–23 in 01. I read 08 as fluffing and 09 as a forward kick. In 09 the toe takes three frames to travel back from x14 to x3, crossing the supporting foot. Try one additional drawing during the pull taken from the forward hold. Keep the planted toes still.
- **Reedfrog.** The rise, low press, tongue curl and split blink read well. In 01 I followed the lifting palm toward the face and missed the rub down the flank. Compare the wet trail at 17–18 and 25–26 against the high paired hands of 05. In 09 I saw a leg stretch. The alternating pads do land at 11, 16, 22 and 27 for three frames apiece. Check those contacts beside the traveler before changing their rhythm.
- **Snakes.** The green Viper's raised taste and head turn were distinct from the Sari Snake's weight settling over its coil. In Viper 08 follow the pale nose through the frontal pose. The guide mentions a fork, but the field snake's tongue is tucked from 03 through 33. In 10 I counted the resting tongue returning at 32 as a flick. The high hold itself has a closed mouth.

## Evidence and limits

I compared [the native field sequence](Field/01.mp4) and its five keyframe strips with the C motion guide, native sheets and the relevant poses in `sting.py`, `serpents.py` and `shore.py`. Each gesture has local frames 00–35 at 12 fps. Coordinates start at the upper left of the 16×24 body. Enlargements and pixel inspection were used only after the blind record.

These are ordered-frame observations from cropped controlled footage. Real-time human recognition, ordinary idle spacing, the full HUD, neighboring actors, interruptions, other regional bodies and proposed corrections remain unverified here. I made no production changes and ran no Unity checks. This review grants no approval.
