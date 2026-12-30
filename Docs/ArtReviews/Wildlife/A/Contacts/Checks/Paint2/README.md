# Batch A paint

[Builds and conditions](Sources.json) · [Original records](Evidence.zip) · [Paint checks](Steps.csv) · [Offline check](recheck.py) · [File hashes](SHA256.txt)

- ABaseSThree at `92f30a11b678bcba8308e08b616c8778de9a5fc4`
- AR5 at `0f433d7c3449f85cccd460c21cc364142f9a8df6`
- **Exclude AR5/compare2** for scene differs from control.

## Separate full-paint check

| Build | Run | Ordered steps | Tilemap cells | Mismatches |
| --- | --- | ---: | ---: | ---: |
| ABaseSThree | compare2 | 68 | 2,516,000 | 0 |
| AR5 | compare2 | 68 | 2,572,000 | 0 |

For each build, a synchronous full paint was compared with that same frame’s incremental submission. The 1920 × 1080 run covers 20 wades, 20 walks, 12 door changes and 16 group moves. Each comparison checks the occupied and empty cells of every included 80 × 25 layer for tile or sprite identity, color and transform. Counts are repeated cell observations. Popup maps, final shader pixels, HUD and individual attack poses require separate checks. Comparison frames are excluded from timing. The archive preserves the ordered zero-mismatch log records and phase data. It cannot reconstruct the private in-memory tilemaps.

The original logs include thread finalization or ComputeBuffer disposal warnings. Sources.json records the counts per run. Their effect on the sampled intervals is unknown.

## Recheck

The run timestamps in Sources.json are UTC. A process observer periodically sampled other Unity batch work and frame studies. Activity between checks remains possible. The archive includes selected player log lines and original log digests. The checker can reproduce the tables from these records. The full private logs and player binaries remain outside this package. The standalone checker needs only Python 3.9 or later. Run it inside this folder.

~~~sh
python3 -B recheck.py
~~~
