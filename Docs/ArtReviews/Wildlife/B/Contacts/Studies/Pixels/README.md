# B · Standing forms and contact

[BR7 at 1×, unlabeled](First-look.png) · [21 paired sequences](Sequence.png) · [Standing silhouettes](Standing.png) · [Contact in color and gray](Contact.png)

Independent, informed pixel critique of BR3 `937dd7700` and BR7 `143423cd2`. The player should see which animal strikes, what connects and which neighbor it reaches. I inspected native gameplay crops before checking the drawings. Real-time recognition, vertical attacks and encounter frequency remain untested here.

## Recognition at 1×

| Animal | First read |
| --- | --- |
| W06 · Brittle Hound | Tail curl, long muzzle and hollow belly read as a lean dog or fox. The pale flank looks crusted. |
| W07 · Sima Steward | A heavy hooked bill balances the stepped tail. Eastward contact can resemble a shoulder shove. |
| W08 · Grove Lantern Moth | Rounded fans and gold bars distinguish it from the bat. The pale common form fades into summit dust. |
| W09 · Cave Bat | Broad ears frame paired eyes. The wrists and scalloped underside give each wing a distinct point. |
| W10 · Giant Spider | The green abdomen sits high above red eyes. Gaps between gold knees separate the legs from the foliage. |

## Gameplay

**Retest [the bill](Bill.png) first.** Both builds show all nine pale edge pixels westward. The pack hides seven at 07E sample 18. Three survive at closure. Extend the bright diagonal toward the cheek while preserving the amber underside, eye separator and tip depth.

**Keep [the inner fang](Fangs.png).** At 10E sample 18, BR3 shows 0/7 ivory pixels. The pale point at (33,29) belongs to the pack. BR7 shows a connected three-pixel hook beside it. The leading fang stays buried. Westward, 7/9 survive initially and 3/9 one sample later. All six ivory pixels clear the traveler on the short miss. The gold knees reappear abruptly between 10W samples 29 and 33.

**Keep [the underwing gaps](Wings.png).** BR7 shows two pixels of ground per side at body x=2 and 13, y=8–9 on both backgrounds. BR3 showed one per side farther out. The slots close during recovery and reopen at rest. The rim still fills the gaps beside the ears.

**Hound.** All four red jaw pixels survive both hits. BR7 06E jumps from drawing 0 at 41.7 ms to drawing 2 at 108.4 ms, skipping the clamp.

**Moth.** Westward, the median light-to-outline difference is 57 levels on the plain and 157 in Grove rain. Both palette and terrain differ. Test a wider dark seam along the common moth’s thorax.

## Evidence

[Take log](Samples.csv) · [RGB samples](Pixels.csv)

Seed 65, tick 3610, 1280 × 800. All 84 pre-strike and trigger crops match the full frames byte for byte. The log maps 32 × 32 source coordinates to 64 × 54 crops from top left, accounting for reflection. Bill matches use R > 180 and G > 165. Fang matches use RGB ranges 184–196, 182–193 and 140–153. Weather can shift visible ink outside those ranges. Moth readings use rounded Rec. 709 luma from source columns 11 onward.

The script names in this review refer to private studies. The shipped candidate is reproducible from the wildlife generators in the pilot branch.
