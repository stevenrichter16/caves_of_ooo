# Does the jaw reach the hood?

[First south run at game speed](../../After/south/RealTime.mp4) · [Second south run](../Repeats/again1-south/RealTime.mp4) · [Southeast](../../After/se/RealTime.mp4) · [Frame table](Checks.csv) · [Native windows](Windows.png)

**At 1×, look for the face crossing into the hood.** The last frog in the second south run deals 2 HP. One row of mint outline bridges the space between its chin and the hood. Two rows of ground then open below that line while the attack still holds. Count the opening strike as a wound with weak visual contact.

![The submitted frames at 1× and 4× beside projected masks](Contact.png)

The diagram pairs actual frames with estimates of the two opaque shapes before layering. The rim comes from the four neighboring pixels in NearbyOutline.shader. It can touch a body without either animal touching the other. Layering can hide shared pixels in the final image.

| CR5 controlled attacks | Shared ink at onset | Edges touch | Separated |
| --- | ---: | ---: | ---: |
| 50 wounds | 46 | 4 | 0 |
| 45 misses | 0 | 0 | 45 |
| 10 repeat wounds | 8 | 1 | 1 |

- The Sari Snake’s south, southwest and southeast strikes and the Reedfrog’s south strike start edge to edge. The second south snake does too. The second south frog leaves the one row described above. The old estimate predicted 13 shared pixels there.
- In window 288, with the upper left pixel at (0,0), the frog ends at (21,39), mint runs across (21,40) and the hood starts at (21,41). In windows 289 and 290 the hood starts two rows lower. Test an extra chin row and check the hold as well as the first frame.
- The southeast frog shares three pixels on sample 18, then touches the edge on 19. A viewer can still read a tongue. The geometry cannot settle the anatomy.
- The second south Viper is a different failure. The traveler gains poison on the attack frame. Predicted overlap falls from 52 pixels to zero at +8.3 ms as the body folds, then rises to nine before release. A fixed extra reach would bury more of the head on the first frame.

## What changed in the measurement

The earlier estimate used the center of the cell and the legacy one-pixel hurt shake. In the flat renderer, PeatWorksFigures builds the [traveler](Player.png) at the feet, (8,24) measured from the upper left. AnimatedEntityRenderer routes these views to TickFlatView, bypassing TickHurt. BeginState resets local position on damage. Rotation and scale still reflect the affliction active when Update ran. The controlled attack follows Update. Newly applied poison can first bend the traveler on the following sample.

Use **pose** for the displayed traveler. **Aim** records the post-resolution posture at the attack step. The renderer consults it on vertical and diagonal hits. The two columns differ at seven Viper onsets. The later frames use the recorded offsets in native pixels, with positive Y up. Each record uses the actual body sprite and flip. The traveler stays unmirrored on all 105 first frames. The [actions](../Actions.csv), [submissions](../Submitted.csv), [retakes](../Repeats.csv) and [repeat samples](../RepeatSamples.csv) include the corrected geometry. The previous estimate remains in oldInk and oldRGB for the 60 wound onsets only.

## Recheck

Run `python3 -B verify.py` in this folder with Pillow. The [reader](verify.py) reconstructs the masks from the [attack atlas](../Art/Native.png), traveler and recorded transforms. Windows.png contains 44 × 60 pixel crops centered between the two cells, in rows of 15 starting at zero. All 105 onset windows also matched separate full-screen PNGs from the captures. The reader uses the preserved crops.

- The table covers 291 recorded samples in the first 60 ms. **Ink** counts shared opaque pixels. **ExSpark** removes the isolated mark at (14,4) in the hurt source. This leaves all onset classifications unchanged. **Edge** counts how many remaining traveler pixels fall on the projected mint outline. Grid distance counts horizontal and vertical steps between nearest pixel centers. Box distance also allows diagonal steps.
- Compare projected source RGB with the actual game window at opaque positions. Subtract each channel’s mean, then take the normalized dot product of the centered vectors. Median traveler correlation on the 60 wound onsets rose from 0.162 to 0.941. All 291 samples fit each body's recorded position better than any immediate one-pixel shift. Each traveler fit the expected rotation and scale better than the three other poison poses at the same position.
- These checks cover the recorded stationary setups at 1280 × 800 and 1× on `5e65468bc`. Weather, outlines, overlap and lighting affect correlation. The mask assumes point sampling at pixel centers. Actual damage comes from the combat records. These observations cannot establish legibility in real time, behavior during movement or approval.
