const string owner = "Codex.PorterShallowFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")
    || input?.CurrentZone?.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1060)
    throw new InvalidOperationException("The isolated earned Gleaners order is required.");
var actor = input.PlayerEntity;
var abilities = actor.GetPart<CavesOfOoo.Core.ActivatedAbilitiesPart>();
var skills = actor.GetPart<CavesOfOoo.Skills.SkillsPart>();
if (abilities.AbilityList.Any(a=>a.Command=="CommandJetBlast"))
    throw new InvalidOperationException("Refusing to replace an existing Jet Blast.");
if (!skills.AddSkill(new CavesOfOoo.Skills.Hydromancy_JetBlast(), "controlled-footing-comparison"))
    throw new InvalidOperationException("Did not supply the exact Jet Blast skill.");
int slot = Enumerable.Range(0, CavesOfOoo.Core.ActivatedAbilitiesPart.SlotCount)
    .Single(i => abilities.GetAbilityBySlot(i)?.Command == "CommandJetBlast");
return new { slot = slot + 1, supplied = "Jet Blast", fixtureTurn = 1060 };
