// Appended only to the owned driver's source file in a disposable project.
// The investigator channel is one-way after handoff. No scripting is allowed in play.
public sealed partial class SimulatorDriver
{
    [Serializable] sealed class Setup
    {
        public string launch, kind;
        public int batch, argument;
        public bool matched;
    }
    [Serializable] sealed class Dialogue
    {
        public bool revealing;
        public int count, total, cursor, offset, page, visible, pages;
        public bool review, offer, escape;
        public string[] options;
        public double at;
    }
    [Serializable] sealed class Evidence
    {
        public string launch, setup, sha256, map, nearby, schedule, rng, target, focus, ui, scenario;
        public int batch, seed, cursor, tick, screenX, screenY, gridX, gridY, weatherSample;
        public bool frozen, ready, readOnly, reader, modal, confirming, hasDialogue, hasHandler, death, boot;
        public string[] items, services, notes, logs;
        public Dialogue dialogue, handler;
    }

    Setup operation;
    bool recording, frozen;
    static bool armed;
    static Dialogue handled;
    static int handlerCalls;
    int startFrame;
    float standardDelta;
    double waitUntil;
    int alignment;
    int weatherSample = -1;
    string preparedCode;
    string[] privateNotes = Array.Empty<string>();

    // Called once inside HandleInput, after hover logic and before any keyboard
    // branch. It never queries input, writes a game object or changes control flow.
    internal static void Handler(DialogueUI ui, bool reveal, int count, int total, int cursor, int offset, int page)
    {
        if (!armed) return;
        handlerCalls++;
        handled = Labels(ui,new Dialogue { revealing=reveal, count=count, total=total, cursor=cursor,
            offset=offset, page=page, at=Clock });
    }

    static Dialogue Labels(DialogueUI ui, Dialogue sample)
    {
        object Property(string key) => ui.GetType().GetProperty(key,
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);
        sample.visible=ui.VisibleChoiceCount;
        sample.pages=(int)Property("TextPageCount");
        sample.review=Field(ui,"_review")!=null;
        sample.offer=(bool)Property("OnOffer");
        sample.escape=ConversationManager.CurrentNode==null || ConversationManager.CurrentNode.AllowEscape;
        var choices=(System.Collections.Generic.IReadOnlyList<CavesOfOoo.Data.ChoiceData>)Property("DisplayedChoices");
        sample.options=choices.Select(c => c.Text).ToArray();
        return sample;
    }

    Dialogue Panel()
    {
        var ui = input.DialogueUI;
        if (!ui || !ui.IsOpen) return null;
        return Labels(ui,new Dialogue {
            revealing=(bool)Field(ui,"_revealing"), count=(int)Field(ui,"_revealCount"),
            total=(int)Field(ui,"_totalRevealChars"), cursor=(int)Field(ui,"_cursorIndex"),
            offset=(int)Field(ui,"_choiceScrollOffset"), page=(int)Field(ui,"_textPage"), at=Clock
        });
    }

    void BeginStudy(Command c)
    {
        operation = null;
        handled = null;
        handlerCalls = 0;
        waitUntil = 0;
        weatherSample = -1;
        string file = Path.Combine(directory,"setup." + c.batch);
        if (!File.Exists(file)) return;
        if (frozen || c.kind == "quit") throw new Exception("Setup closed");
        recording = true;
        var setup = JsonUtility.FromJson<Setup>(File.ReadAllText(file));
        if (setup.launch != launch || setup.batch != c.batch) throw new Exception("Wrong setup");
        operation = setup;
        switch (setup.kind)
        {
            case "observe": break;
            case "motion":
                if (c.kind != "capture" || !setup.matched || (setup.argument != 24 && setup.argument != 71))
                    throw new Exception("Unassigned animation phase");
                // Diagnostic stills only. Drive the game's rain renderer from a
                // shower window. Never change the world clock or weather rules.
                for (int i=0;i<RegionalWeather.CycleWindows;i++)
                {
                    int at = WorldClock.CurrentTick + i * RegionalWeather.WindowTicks;
                    if (!RegionalWeather.Current(input.CurrentZone,at,RegionalWeather.PolicyVersion).Raining) continue;
                    weatherSample = at;
                    break;
                }
                break;
            case "align":
                if (c.kind != "capture" || alignment != 0 || setup.argument <= 0 || Ui != "Normal")
                    throw new Exception("Invalid alignment");
                alignment = setup.argument;
                // The save reader recreates unsaved active brain RNGs. Initialize these
                // once at the investigator's controlled fork, before any player input.
                int n = 0;
                foreach (var entity in input.CurrentZone.GetAllEntities().OrderBy(e => e.ID, StringComparer.Ordinal))
                {
                    var brain = entity.GetPart<BrainPart>();
                    if (brain != null && brain.Rng != null)
                        brain.Rng = new System.Random(unchecked(alignment + 7919 * ++n));
                }
                UnityEngine.Random.InitState(alignment);
                break;
            case "time":
                if (c.kind != "tap" || setup.argument < -1 || setup.argument > 1)
                    throw new Exception("Invalid timing trial");
                // Near uses remaining glyphs at the actual 15ms reveal interval.
                // Allow one frame for queueing. Late waits past the measured end.
                var d = Panel();
                if (d != null && setup.argument >= 0)
                    waitUntil = Clock + Math.Max(0, (d.total - d.count) * .015
                        + (setup.argument == 0 ? -.045 : .45));
                break;
            case "start":
                if (alignment == 0) throw new Exception("Uninitialized fork");
                frozen = true;
                break;
            default:
                if (c.kind != "capture") throw new Exception("Setup needs capture");
                PrepareFixture(setup);
                break;
        }
        if (setup.matched)
        {
            // Normalize only the scripted transition into a measured start.
            // Restore the ordinary game clock before the model sees the exposure.
            standardDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30;
        }
    }

    bool DelayTrial() => operation != null && operation.kind == "time" && Clock < waitUntil;
    void ArmStudy(int n) { armed = recording; }
    void DisarmStudy() { armed = false; }
    void BeginSettlement() { startFrame = Time.frameCount; }

    bool StudyFrame()
    {
        if (operation == null || !operation.matched) return false;
        // Schedule one ordinary end-of-frame capture at a fixed presentation
        // phase. Only the scripted opening exposure is synchronized.
        if (Time.frameCount - startFrame < 15) return true;
        return false;
    }

    void Update()
    {
        if (operation == null || !operation.matched || !input || !input.ZoneRenderer) return;
        var renderer = input.ZoneRenderer;
        renderer.GetType().GetField("_ambientTimer", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(renderer, .75f - Time.deltaTime);
        overridePhase = 24;
    }

    static string Fingerprint(string data) => Hash(System.Text.Encoding.UTF8.GetBytes(data));
    bool StudyMotion()
    {
        if (weatherSample < 0 || operation == null || operation.kind != "motion") return false;
        if (Rain is RegionalRain rain)
            rain.Present(input.CurrentZone, weatherSample, (operation.argument+.25)/30d, true);
        return true;
    }
    static string EntityName(Entity e) => e == null ? "" : e.ID + "|" + e.BlueprintName;
    static string Contents(Entity e)
    {
        var inventory = e.GetPart<InventoryPart>();
        if (inventory == null) return "";
        return string.Join(";", inventory.Objects.Select(i => EntityName(i) + "|" +
            (i.GetPart<StackerPart>()?.StackCount ?? 1) + "|" + i.GetPart<LiquidVesselPart>()?.Volume));
    }

    string Shape(Entity e)
    {
        var p = input.CurrentZone.GetEntityPosition(e);
        var crop = e.GetPart<CropPart>();
        return EntityName(e) + "|" + p.x + "|" + p.y + "|" + e.GetStatValue("Hitpoints") +
            "|" + crop?.GrowthStage + "|" + crop?.MoistureTicks + "|" + Contents(e);
    }
    static string Entropy(System.Random rng)
    {
        if (rng == null) return "-";
        var fields = typeof(System.Random).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
        return Fingerprint(string.Join("|", fields.OrderBy(f => f.Name, StringComparer.Ordinal).Select(f =>
            f.GetValue(rng) is int[] values ? string.Join(",",values) : f.GetValue(rng)?.ToString())));
    }

    void MeasureState(Evidence data)
    {
        var z = input.CurrentZone;
        var actor = z.GetEntityPosition(input.PlayerEntity);
        var entities = z.GetAllEntities().OrderBy(e => e.ID,StringComparer.Ordinal).ToArray();
        string nearby = string.Join("\n", entities.Where(e => {
            var p = z.GetEntityPosition(e);
            return Math.Abs(p.x-actor.x) <= 2 && Math.Abs(p.y-actor.y) <= 2;
        }).Select(Shape));
        data.nearby = nearby;
        data.schedule = Fingerprint(string.Join("\n", input.TurnManager.Entities.Select(e =>
            EntityName(e) + "|" + input.TurnManager.GetEnergy(e))));
        data.map = Fingerprint(string.Join("\n",entities.Select(Shape)));
        data.rng = Fingerprint(JsonUtility.ToJson(UnityEngine.Random.state) + string.Join("\n",
            entities.Where(e => e.GetPart<BrainPart>() != null).Select(e =>
                e.ID + "|" + Entropy(e.GetPart<BrainPart>().Rng))));
    }

    void MeasurePanel(Evidence data)
    {
        var world = input.WorldActionMenuUI;
        var pickup = input.PickupUI;
        var shop = input.TradeUI;
        data.reader = input.AnnouncementUI && input.AnnouncementUI.IsOpen;
        var cursor = Field(input,"_worldCursorState") as WorldCursorState;
        if (cursor != null && cursor.Active)
            data.focus = cursor.X + "," + cursor.Y;
        data.death = ((DeathScreenController)Field(input, "_deathScreenController")).IsActive;
        data.boot = ((BootMenuController)Field(input, "_bootMenuController")).IsActive;
        if (world && world.IsOpen)
        {
            data.modal = true;
            data.cursor = (int)Field(world,"_cursorIndex");
            data.target = EntityName(world.SelectedTarget);
            var choices = (System.Collections.Generic.List<InventoryAction>)Field(world,"_actions");
            var keys = (char[])Field(world,"_shortcuts");
            data.items = choices.Select((a,i) => (i<keys.Length?keys[i]:' ') + "|" + a?.Command + "|" + a?.Display).ToArray();
        }
        else if (shop && shop.IsOpen)
        {
            data.modal = true;
            data.cursor = (int)Field(shop,"_leftCursor");
            data.target = EntityName((Entity)Field(shop,"_trader"));
            data.confirming = (bool)Field(shop,"_confirmActive");
            data.items = ((IEnumerable)Field(shop,"_leftRows")).Cast<object>().Select(row =>
                EntityName((Entity)row.GetType().GetField("Item").GetValue(row)) + "|" +
                row.GetType().GetField("Price").GetValue(row)).ToArray();
        }
        else if (pickup && pickup.IsOpen)
        {
            data.modal = true;
            data.cursor = (int)Field(pickup,"_cursorIndex");
            data.items = ((System.Collections.Generic.List<Entity>)Field(pickup,"_items")).Select(EntityName).ToArray();
        }
        else if (data.dialogue != null)
        {
            data.modal = true;
            data.cursor = data.dialogue.cursor;
            data.items = data.dialogue.options;
        }
    }

    void EndStudy(Command command, ScreenSample screen)
    {
        if (!recording) return;
        if (operation != null && operation.matched)
        {
            overridePhase = -1;
            Time.captureDeltaTime = standardDelta;
        }
        var random = UnityEngine.Random.state;
        int tick = Tick;
        var data = new Evidence { launch=launch, batch=command.batch, setup=operation?.kind,
            sha256=screen.sha256, frozen=frozen, seed=alignment, tick=tick, ui=Ui, dialogue=Panel(), weatherSample=weatherSample,
            handler=handled, ready=handlerCalls<=1, notes=privateNotes, scenario=preparedCode };
        if (input.CurrentZone != null && input.PlayerEntity != null)
        {
            if (operation != null) MeasureState(data);
            MeasurePanel(data);
            ObserveFixture(data);
            var messages = MessageLog.GetMessages();
            data.logs = messages.Skip(Math.Max(0,messages.Count-5)).ToArray();
        }
        data.hasHandler = handled != null;
        data.hasDialogue = data.dialogue != null;
        data.readOnly = random.Equals(UnityEngine.Random.state) && tick == Tick && data.ui == Ui;
        Write("evidence." + command.batch,data);
        operation = null;
    }
}
