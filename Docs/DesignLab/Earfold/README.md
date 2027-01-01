# Earfold in the Grovelands

**[Implementation handoff for Earfold](HANDOFF.md)** · Structures, infrastructure and silent NPCs only. Includes the 80 × 25 plan, resident placements and acceptance checks.

Design studies for Caves of Ooo. The proposed village occupies the Fruiting Wall at **(7, 5)** on the surface. The visual baseline is [the second Grovelands art pass](../../ArtReviews/Grovelands/README.md) at `72ca5acc4`. The game on this branch still has the wilderness site.

![The Earfold spiral, with a west workshop, a south entrance and a stage inside the curl](The-Early-Laugh/images/01-earfold.png)

## Five settlement concepts

[Illustrated book](Grovelands/Grovelands.pdf) · [Editable fieldbook](Grovelands/Fieldbook.md) · [Ten plates](Grovelands/plates/) · [ImageGen prompts](Grovelands/ImageGen-prompts.md) · [Download art and text](Grovelands/Grovelands-art-and-text.zip)

Pages 6–8 cover Earfold. The two plates show its ordinary layout and the western gills shedding. The later study above adds the inhabited outer walk. The other four settlements are alternatives.

## The Early Laugh

[Branching reading copy](The-Early-Laugh/The-Early-Laugh.pdf) · [One uninterrupted reading](The-Early-Laugh/One-reading.md) · [All scenes](The-Early-Laugh/All-scenes.md) · [Eight illustrations](The-Early-Laugh/images/) · [ImageGen prompts](The-Early-Laugh/ImageGen-prompts.md) · [Download art and text](The-Early-Laugh/Earfold-art-and-script.zip)

The expanded script supersedes the short outline on page 18 of the original fieldbook. Download the PDF for its internal page links. Start at page 2 or use the scene guide on page 102. The scripts, dialogue, incidents and services are proposals for a later pass.

## Source files

Both PDFs include their original layout sources. To regenerate a copy, run `python3 build.py` from `Grovelands/` or `python3 layout.py` from `The-Early-Laugh/` in a scratch copy. They use ReportLab and the macOS Georgia and Trebuchet MS fonts. Each writes the PDF in the current directory. Their JSON inputs are publishing sources, outside game content. The ZIPs collect the editable Markdown and full-resolution art for sharing.
