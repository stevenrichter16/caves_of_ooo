# Longer seasons — first timing check

The release keeps its existing calendar. This is a private arithmetic test of the weather code at 70e95f224, before the required play trials. Neither candidate has been selected.

A player who saved beside the Grovelands apple at tick 27,180 was in Gathering. Both longer calendars interpreted that tick as Flourishing when read directly. In the first old year, 2,880 of 3,840 samples ten ticks apart would change season. This would change the availability of the crop in the middle of a visit.

Simply changing the season length also raised an index error in the six-day experiment. The rain patterns contain 16 entries. The period used to select a weather entry must be independent of the number of windows in a season.

| Private candidate | Windows per season | Rainy windows in one year across 256 seeds, Spread and Grovelands | Sodden | Beating |
|---|---|---|---|---|
| Current, 0.8 days | 16 | 15 | 27 | 5 |
| Six days | 120 | 111–114 | 201–204 | 36–39 |
| Eight days | 160 | 150 | 270 | 50 |

The two private variants repeated each 16-entry pattern within its season, keeping the existing seed offset and the 5% of a day weather window. Both stayed close to the original proportion of wet windows. Eight days fits ten full repeats, so every tested seed had the same annual total. Six days fits seven and a half repeats. A regular pattern can still become predictable even if its average is right.

## Method and next checks

* Used a private .NET 10 harness with copies of RegionalWeather, the BiomeType enum and the game’s day length. Removed only the lookup that needs a live zone. Seeds 0–255 in each of four regions. Checked both sides of every seasonal boundary, wet counts against enumeration, a next-rain lookup per seed and region, and counts over 10,000 repeated years. The generator, harness and output are in the private verification run under SoddenShale20261217/season-preflight.
* For an old world, anchor the season and its elapsed fraction to the saved clock. Explicitly preserve the active weather window, current year, completed rain history and next change. Recomputing a longer season’s earlier rain risks granting mushrooms the player never earned. Keep world ticks, time of day, elapsed work and shipment deadlines unchanged. All readers and the renderer should share the same calendar query.
* Before choosing a pace, play both lengths over ordinary travel, a home visit and an actual shipment. Check turn spacing, new and old saves, dry and rainy transitions, depleted banks, frost, fruit, cargo, Continue and bounded unloaded work. No migration or in-game pacing trial has been delivered yet.
