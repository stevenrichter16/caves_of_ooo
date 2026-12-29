set -eu
source Tools/CloneVerification/env.sh
n=$(coo_need_clone clone4)
r=$HOME/coo-verification/runs/BrineShelf20261217
coo_ensure_mcp
for base in Assets/Scripts/Presentation/Rendering Assets/Tests/EditMode/Presentation/Rendering;do
  rsync -a "$base/" "$n/$base/"
done
for f in Assets/Tests/EditMode/Gameplay/World/SoddenDistrictGenerationTests.cs Assets/Scripts/Gameplay/World/Generation/SoddenDistrictPlan.cs; do
  rsync -a "$f" "$n/$f"
done

rsync -a Assets/Scripts/Gameplay/World/Map/SeenTerrain.cs "$n/Assets/Scripts/Gameplay/World/Map/SeenTerrain.cs"
rsync -a Assets/Resources/NearbyOutline.shader{,.meta} "$n/Assets/Resources/"
rsync -a Assets/Scripts/Gameplay/World/DestructionSystem.cs "$n/Assets/Scripts/Gameplay/World/DestructionSystem.cs"
for f in Assets/Tests/EditMode/Presentation/Input/CampFixtureBumpInputTests.cs Assets/Scripts/Gameplay/World/DestructionSystem.cs Assets/Scripts/Gameplay/World/DestructiblePart.cs;do rsync -a "$f" "$n/$f";done
for f in Assets/Scripts/Scenarios/Custom/QuestFreeSpreadStateNativePlayer.{Modes,Hauling}.cs;do rsync -a "$f" "$n/$f";done
for f in Assets/Scripts/Presentation/Rendering/WorldAffordanceRenderer.cs{,.meta};do
 if test -f "$n/$f";then mv "$n/$f" "$r/original-$(basename "$f")";fi
done
