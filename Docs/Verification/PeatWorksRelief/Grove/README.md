# Reeds and bog trees at the Peat Works

The shore now has gaps between tall reeds, with short sedges at their feet. Each new Peat Works draws six stands from a local seed. The north shore has both a short and a broad stand. The sedges only appear beside visible reeds and have no collision or harvest action. On a return visit the game uses the plants it saved.

Six tree shapes share a single blocking trunk cell. The raised crowns have broken branches, trailing moss, exposed wood, roots and shelf fungi. Overlapping branches fade behind actors. Shadows follow visible trees and respect the tree shadow setting.

## Matched frames

These are 1440 × 900 captures from the Unity Mac player in world 2, Overworld.17.7.0. The earlier build was 4e7440fe5.

| Scene | Before | After |
| --- | --- | --- |
| Eastern grove, same previously visited area at (72,18) | [Earlier trees](bole-before.png) | [New trees](bole.png) |
| North pool, first visit at (22,10) | [Earlier reeds](../Depth/cove.png) | [New stands](cove.png) |
| First exchange with the maw-toad at (62,23) | [Earlier fight](../Depth/hit.png) | [New fight](hit.png) |
| Harvest on the new build, facing north from (70,18) | [Standing tree](standing.png) | [Clearing after Continue](clearing.png) |

## What happened in play

I followed the [same route from the south](../GeneratedShorelines/README.md) with a copy of the version 8 save from turn 2230. Both runs reached (62,23) at tick 3350 with 40 HP and a 22 HP maw-toad one step east. Combat rolls vary. After two strikes in the new build the toad had 8 HP. The two maps agreed on all 251 mire cells, 59 banks, 88 walls, 37 duckboards and five trees. The new map had 26 reeds, up from 25.

I also opened a copy that already had the old grove at tick 3900. From the shed at (54,8) I walked four south, fourteen east, six south and four east. I checked the [traveler under a branch](under.png), then chopped the tree at (70,17) for two pieces of salvaged timber. I stepped into the clearing, saved at tick 4380 and used Continue in a fresh player. One step south returned me to the same view. Among the terrain and plants listed above, only the harvested tree was gone. The old 25 reeds retained their positions and identities.

## Checks and limits

Unity 6000.3.4f1 built the isolated player with zero errors and four warnings. Eight new checks cover tree visibility and removal, actors beneath branches, shadows, sedges and the five rectangular layouts across 200 seeds. Of 782 focused checks, 779 passed and none failed. The three existing regional allocation checks were inconclusive because the counter missed its positive control.

One 28-step walk on an Apple M5 produced 28 full environment redraws averaging 12.12 ms, with a maximum of 17.37 ms. This measures the environment pass during movement with Unity also running. It does not establish overall frame rate or performance on other hardware.
