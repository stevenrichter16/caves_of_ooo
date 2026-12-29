const string owner = "Codex.TineWeirContractDay20261127.";
const string tine = "Overworld.13.7.0";
const string siteId = "Weir";
const string questId = "concern.tine.weir";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Tine runtime");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player = input?.PlayerEntity;
var active = input?.CurrentZone;
var zones = input?.ZoneManager as CavesOfOoo.Core.OverworldZoneManager;
if (player == null || active == null || zones == null)
    return new { ready = false, root };

const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance
    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var settlements = zones.SettlementManager;
CavesOfOoo.Core.RepairableSiteState site = null;
settlements?.TryGetExistingSite(tine, siteId, out site);
var settlement = typeof(CavesOfOoo.Core.SettlementManager).GetMethod("ExistingSettlement", fields)
    ?.Invoke(settlements, new object[] { tine }) as CavesOfOoo.Core.SettlementState;
var story = CavesOfOoo.Storylets.StoryletPart.Current;
var quest = story?.GetQuestState(questId);
var facts = CavesOfOoo.Core.NarrativeStatePart.Current;
var position = active.GetEntityCell(player);
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>();
zones.CachedZones.TryGetValue(tine, out var tineZone);
var owners = tineZone?.GetReadOnlyEntities() ?? System.Linq.Enumerable.Empty<CavesOfOoo.Core.Entity>();

System.Func<CavesOfOoo.Core.Entity,bool> RelevantStock = item =>
    item.BlueprintName == "LakePerch" || item.BlueprintName == "SalvagedTimber"
    || item.BlueprintName == "OakHaftComponent" || item.BlueprintName == "Hatchet";
System.Func<CavesOfOoo.Core.Entity,object> Stock = item => new
{
    item.ID,
    item.BlueprintName,
    count = item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1
};

var fixtures = owners.Where(entity => entity.BlueprintName == "FishingWeir" || entity.BlueprintName == "Well"
    || entity.BlueprintName == "Elder" || entity.GetPart<CavesOfOoo.Core.TraderPart>() != null)
    .Select(entity =>
    {
        var cell = tineZone.GetEntityCell(entity);
        var value = entity.GetPart<CavesOfOoo.Core.InventoryPart>();
        return new
        {
            entity.ID,
            entity.BlueprintName,
            name = entity.GetDisplayName(),
            x = cell?.X,
            y = cell?.Y,
            visible = cell?.IsVisible,
            installation = entity.GetPart<CavesOfOoo.Core.InstallationMarkerPart>()?.InstallationId,
            drams = CavesOfOoo.Core.TradeSystem.GetDrams(entity),
            stock = value?.Objects.Where(RelevantStock).Select(Stock).ToArray()
        };
    }).ToArray();

return new
{
    ready = true,
    root,
    zone = active.ZoneID,
    seed = zones.WorldSeed,
    player = player.ID,
    x = position?.X,
    y = position?.Y,
    hp = player.GetStatValue("Hitpoints"),
    drams = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    tick = input.TurnManager.TickCount,
    clock = CavesOfOoo.Core.WorldClock.CurrentTick,
    settlementClock = settlements?.GetCurrentTurn(),
    settlementLastAdvanced = settlement?.LastAdvancedTurn,
    dueTick = settlement == null ? null : settlement.GetType().GetProperty("WeirContractDueTick", fields)?.GetValue(settlement),
    conditions = settlement?.GetConditionsSnapshot(),
    contractCondition = settlements?.HasExistingCondition(tine, CavesOfOoo.Core.SettlementManager.ContractCondition(siteId)),
    mode = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState", fields)?.GetValue(input)?.ToString(),
    quest = new
    {
        active = story?.IsQuestActive(questId),
        completed = story?.IsQuestCompleted(questId),
        stage = quest?.CurrentStageIndex,
        approach = facts?.GetFact(questId + ".approach"),
        reported = facts?.GetFact(questId + ".reported")
    },
    site = site == null ? null : new
    {
        site.SiteId,
        stage = site.Stage.ToString(),
        tier = site.OutcomeTier.ToString(),
        method = site.ResolvedByMethod.ToString(),
        site.ResolvedAtTurn,
        site.RelapseAtTurn,
        pendingFields = site.GetType().GetFields(fields)
            .Where(field => field.Name.IndexOf("Contract", StringComparison.OrdinalIgnoreCase) >= 0
                || field.Name.IndexOf("Due", StringComparison.OrdinalIgnoreCase) >= 0
                || field.Name.IndexOf("Pending", StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(field => new { field.Name, value = field.GetValue(site)?.ToString() }).ToArray()
    },
    pack = pack?.Objects.Select(Stock).ToArray(),
    equipment = pack?.EquippedItems.Select(pair => new { slot = pair.Key, item = Stock(pair.Value) }).ToArray(),
    fixtures,
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(16).Select(entry => entry.Text).ToArray()
};
