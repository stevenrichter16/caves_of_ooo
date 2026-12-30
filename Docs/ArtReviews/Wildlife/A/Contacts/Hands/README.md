# Gin Frog · Two natural fists

**The attack reads more clearly to the west.** At 1× the frog keeps its broad face, dips into the press and folds the hand back. Eastward, the traveler leans into the hand and most of the pad disappears. The body motion and recoil still convey impact. One attack sequence covers both rolls, so the silhouette alone cannot identify the hand that hit. This is an informed review of the 529 and 4843 takes. No user approval is recorded.

[Native comparison](Native.png) · [3× contact detail](Contact.png)

- 529 and 4843 · [Before](Before/hands/RealTime.mp4) · [Candidate](After/hands/RealTime.mp4)
- 8916 and 2684 · [Before](Before/hands-two/RealTime.mp4) · [Candidate](After/hands-two/RealTime.mp4)

## What landed

Each row reads left fist then right fist. HP values give damage per fist. West and east describe the strike. DV is the defense used for that roll. The two directions share player state within a recording.

| Seed | West | West DV | East | East DV |
| --- | --- | --- | --- | --- |
| 529 | miss → 1 HP | 7 → 7 | miss → 1 HP | 7 → 7 |
| 4843 | 2 HP → 2 HP | 7 → 3 | 2 HP → 2 HP | 3 → 3 |
| 8916 | 2 HP → miss | 7 → 7 | 2 HP → miss | 7 → 7 |
| 2684 | 1 HP → miss | 7 → 7 | 1 HP → miss | 7 → 7 |

Seed 4843 is a **double hit**. On the westward strike, the first fist stuns on a roll of 9 against a 15% chance. Defense drops from 7 to 3 and the second total of 4 lands. The full stack reads 2, Stunned, 2. The eastward strike starts at 3. Its first fist also rolls 9. A repeat stun extends the existing effect, so the game shows two 2s without a new stun label. The status label was still visible at the candidate’s last west frame at 1.008 s. The longer original take ended at 1.117 s with the label gone. The exact expiry time remains unverified.

## What changed on screen

- **Miss marker.** In the 6 mixed cases the gray bar shrinks from 16 × 4 pixels across the torso to 8 × 2 at the boots. It covers 7 opaque traveler pixels at impact, down from 47. It clears the hand but still crosses the soles. The two-hit cases show no dash. Both mixed roll orders are represented.
- **Hand.** In 529 the west strike exposes 16 of 23 pixels entering the traveler’s cell and 13 of 20 on the first press. East exposes 3 in each pose. The release clears that cell. A future correction should keep the colored pads visible against the leaning cloak and preserve the frontal rest.
- **Motion.** All five attack poses were sampled in each candidate take. In candidate captures the traveler first returns upright at 100.0–125.0 ms and reaches Idle at 141.6–183.3 ms. The frog’s original tile returns at 300.0–325.0 ms. These are first observed samples on the unscaled clock.

## Verification

I checked 1,472 gameplay frames across 8 paired attacks. The gameplay source tree is unchanged and both builds produced matching combat records after removing session identifiers and timestamps. Each attack groups two independent fist rolls with matching damage receipts and health changes. Full-frame captures confirm the damage and status glyphs at samples 18, 23 and 32. The comparison sheets use original pixels without interpolation.

Hand counts use the sprite masks for the recorded frog and traveler poses. The color check uses the same scene and pose from the original 4843 take, which has no dash. Across 37 reach and press samples, pixels behind the traveler differed by at most 4 RGB levels per channel. Exposed pixels differed by at least 19 in one channel.

[Hand rolls and stun checks](Hands.csv) · [Take timings and video offsets](Takes.csv) · [Frame and overlap checks](Samples.csv)
