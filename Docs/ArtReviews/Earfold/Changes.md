# Earfold file list

[60 implementation and test paths](README.md) between `1a0f43e671e3ec442062b8492e19268c4c58826e` and `50bb66d0741e05a248878528cf4325f0a2154db1`. This review folder holds the subsequent notes, small proofs and input tables. It contains no live assets.

## Content, light and native sheet

- Modified [`Assets/Resources/Content/Blueprints/Objects.json`](../../../Assets/Resources/Content/Blueprints/Objects.json)
- Modified [`Assets/Resources/Content/Data/Installations.json`](../../../Assets/Resources/Content/Data/Installations.json)
- Modified [`Assets/Resources/GroveBody.shader`](../../../Assets/Resources/GroveBody.shader)
- Modified [`Assets/Resources/GroveCanopy.cginc`](../../../Assets/Resources/GroveCanopy.cginc)
- Modified [`Assets/Resources/RegionalSky.shader`](../../../Assets/Resources/RegionalSky.shader)
- New [`Assets/Resources/Sprites/Live16x24/earfold.png`](../../../Assets/Resources/Sprites/Live16x24/earfold.png)
- New [`Assets/Resources/Sprites/Live16x24/earfold.png.meta`](../../../Assets/Resources/Sprites/Live16x24/earfold.png.meta)

## World and residents

- Modified [`Assets/Scripts/Gameplay/Conversations/RegionalGuidance.cs`](../../../Assets/Scripts/Gameplay/Conversations/RegionalGuidance.cs)
- Modified [`Assets/Scripts/Gameplay/World/BiomeCropPlan.cs`](../../../Assets/Scripts/Gameplay/World/BiomeCropPlan.cs)
- New [`Assets/Scripts/Gameplay/World/Generation/Builders/EarfoldBuilder.cs`](../../../Assets/Scripts/Gameplay/World/Generation/Builders/EarfoldBuilder.cs)
- New [`Assets/Scripts/Gameplay/World/Generation/Builders/EarfoldBuilder.cs.meta`](../../../Assets/Scripts/Gameplay/World/Generation/Builders/EarfoldBuilder.cs.meta)
- New [`Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs`](../../../Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs)
- New [`Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs.meta`](../../../Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs.meta)
- Modified [`Assets/Scripts/Gameplay/World/Generation/GrovelandsAtlas.cs`](../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsAtlas.cs)
- Modified [`Assets/Scripts/Gameplay/World/Generation/GrovelandsCompositionPlan.cs`](../../../Assets/Scripts/Gameplay/World/Generation/GrovelandsCompositionPlan.cs)
- Modified [`Assets/Scripts/Gameplay/World/Generation/WorldGenerator.cs`](../../../Assets/Scripts/Gameplay/World/Generation/WorldGenerator.cs)
- Modified [`Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs`](../../../Assets/Scripts/Gameplay/World/Map/OverworldZoneManager.cs)
- Modified [`Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs`](../../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs)

## Live rendering

- Modified [`Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.FlatPixel.cs`](../../../Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.FlatPixel.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.FlatShadow.cs`](../../../Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.FlatShadow.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.cs`](../../../Assets/Scripts/Presentation/Rendering/AnimatedEntityRenderer.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.FlatShadow.cs`](../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.FlatShadow.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.cs`](../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.cs)
- New [`Assets/Scripts/Presentation/Rendering/FlatPixelEarfoldCatalog.cs`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelEarfoldCatalog.cs)
- New [`Assets/Scripts/Presentation/Rendering/FlatPixelEarfoldCatalog.cs.meta`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelEarfoldCatalog.cs.meta)
- Modified [`Assets/Scripts/Presentation/Rendering/FlatPixelGreyboxCatalog.cs`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelGreyboxCatalog.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/FlatPixelGrovelandsMaterialsCatalog.cs`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelGrovelandsMaterialsCatalog.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/FlatPixelSettlementGroundCatalog.cs`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelSettlementGroundCatalog.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/FlatPixelSiteAdmission.cs`](../../../Assets/Scripts/Presentation/Rendering/FlatPixelSiteAdmission.cs)
- New [`Assets/Scripts/Presentation/Rendering/GroveImprint.Earfold.cs`](../../../Assets/Scripts/Presentation/Rendering/GroveImprint.Earfold.cs)
- New [`Assets/Scripts/Presentation/Rendering/GroveImprint.Earfold.cs.meta`](../../../Assets/Scripts/Presentation/Rendering/GroveImprint.Earfold.cs.meta)
- Modified [`Assets/Scripts/Presentation/Rendering/GroveImprint.Roof.cs`](../../../Assets/Scripts/Presentation/Rendering/GroveImprint.Roof.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/GroveImprint.cs`](../../../Assets/Scripts/Presentation/Rendering/GroveImprint.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/PeatWorksPalette.cs`](../../../Assets/Scripts/Presentation/Rendering/PeatWorksPalette.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/PeatWorksRelief.GroveFloor.cs`](../../../Assets/Scripts/Presentation/Rendering/PeatWorksRelief.GroveFloor.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/PeatWorksRelief.cs`](../../../Assets/Scripts/Presentation/Rendering/PeatWorksRelief.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.Ecology.cs`](../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.Ecology.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.Sky.cs`](../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.Sky.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.cs`](../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/ZoneRenderer.FlatStep.cs`](../../../Assets/Scripts/Presentation/Rendering/ZoneRenderer.FlatStep.cs)
- Modified [`Assets/Scripts/Presentation/Rendering/ZoneRenderer.cs`](../../../Assets/Scripts/Presentation/Rendering/ZoneRenderer.cs)

## Assembly reference

- Modified [`Assets/Scripts/CavesOfOoo.asmdef`](../../../Assets/Scripts/CavesOfOoo.asmdef)

## Unity regression tests

- New [`Assets/Tests/EditMode/Gameplay/World/EarfoldTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/EarfoldTests.cs)
- New [`Assets/Tests/EditMode/Gameplay/World/EarfoldTests.cs.meta`](../../../Assets/Tests/EditMode/Gameplay/World/EarfoldTests.cs.meta)
- Modified [`Assets/Tests/EditMode/Gameplay/World/FruitingWallLayoutTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/FruitingWallLayoutTests.cs)
- Modified [`Assets/Tests/EditMode/Gameplay/World/GrovelandsRegionalTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/GrovelandsRegionalTests.cs)
- Modified [`Assets/Tests/EditMode/Gameplay/World/InstallationCoverageCensusTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/InstallationCoverageCensusTests.cs)
- Modified [`Assets/Tests/EditMode/Gameplay/World/PlaceProfileTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/PlaceProfileTests.cs)
- Modified [`Assets/Tests/EditMode/Gameplay/World/SporewalkTests.cs`](../../../Assets/Tests/EditMode/Gameplay/World/SporewalkTests.cs)
- New [`Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Earfold.cs`](../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Earfold.cs)
- New [`Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Earfold.cs.meta`](../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Earfold.cs.meta)

## Editable art tools

- New [`Tools/Earfold/README.md`](../../../Tools/Earfold/README.md)
- New [`Tools/Earfold/cast.mjs`](../../../Tools/Earfold/cast.mjs)
- New [`Tools/Earfold/equipment.mjs`](../../../Tools/Earfold/equipment.mjs)
- New [`Tools/Earfold/ink.mjs`](../../../Tools/Earfold/ink.mjs)
- New [`Tools/Earfold/plan.mjs`](../../../Tools/Earfold/plan.mjs)
- New [`Tools/Earfold/render.mjs`](../../../Tools/Earfold/render.mjs)
- New [`Tools/Earfold/shelf.mjs`](../../../Tools/Earfold/shelf.mjs)
- New [`Tools/Earfold/spring.mjs`](../../../Tools/Earfold/spring.mjs)
- New [`Tools/Earfold/theatre.mjs`](../../../Tools/Earfold/theatre.mjs)
