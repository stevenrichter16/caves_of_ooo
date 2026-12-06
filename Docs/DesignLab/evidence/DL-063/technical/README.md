# Release checks

Unity 6000.3.4f1 ran six EditMode fixtures in the isolated native verification project. On the first candidate the result was 289 passes. After changing the sentence about finding a different campfire, the three most directly affected fixtures produced 137 passes and one failure. The short-reader test still searched for the old literal “village campfire.” Two negative checks also used that stale text and could therefore pass without protecting the revised sentence. Changing all three checks to “another campfire” restored meaningful coverage. Gameplay is byte-for-byte identical in Git between signed source `632c2b631024c0e3a3322e38d3178d97566c3e24` and final fixture commit `1cfe228e1a4732e1776a6b6854de5b4b2f81bb5d`. The final run executed all 289 cases, all passed, with no skips or inconclusive results. [First run](release-3cab265a2.xml.gz) · [Failed literal check](release-632c2b631.xml.gz) · [Final native results](release-1cfe228e1.xml.gz)

| Fixture | Passed | What it protects |
| --- | ---: | --- |
| CampFireUxTests | 67 | Cold, empty, visible ground fire versus warm, stocked, concealed or carried states. Compact passive Look and the C menu. Available fuel names. |
| CampFireQolTests | 37 | Feeding and stoking, including the receipt on already cookable coals. |
| SpreadWorldExamineReaderTests | 34 | The actual F1 reader, freshly obtained refusal, restored selection, and turn-free inspection. |
| FiniteCookingSourceTests | 98 | Enabled cooking, item custody, persistence, and the different rules for established village fires. |
| PortableKindlingTests | 35 | Ignition sources and consumables. |
| LiquidHearthFuelTests | 18 | Oil transfer and vessel state. |

The marked verification Editor completed compilation outside Play and Unity MCP returned zero console errors. The last status snapshot included the transport’s stale-status advisory. The direct console call succeeded. The previously documented package certificate findings belong to the existing Editor setup. [Editor check](editor.json) · [Earlier package verification](../../DL-062/technical/README.md)

The signed, Universal Mac build from `632c2b631024c0e3a3322e38d3178d97566c3e24` was installed at `~/Desktop/Caves of Ooo Wilderness Pilot.app`. It booted at the title and closed with the four pre-existing Quick files checksum-identical. Native players used separate, signed private copies. The published ordinary-play checkpoints are copies from those profiles. [Installed release identity and hashes](final-release/installed-build.json) · [Installed title](final-release/installed-title.png) · [Cross-build inventory after Continue](../keeping-the-next-planting/kept-for-another-day.jpg)
