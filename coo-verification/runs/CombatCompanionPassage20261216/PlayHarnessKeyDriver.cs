using System.Collections.Generic;
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Build-only remote keyboard for an isolated play-evidence build. Never under
/// Assets in the owner's tree; Tools/PlayHarness/build.sh copies it in and deletes it
/// again. Active only when COO_KEY_DRIVER names a directory. It queues keyboard
/// state events into the Input System, so every key goes through the game's own input
/// handler and menus; test scene setup is controlled and recorded separately. It also saves screenshots and a small
/// position readout, used only to steer and to record receipts.</summary>
public sealed class PlayHarnessKeyDriver : MonoBehaviour
{
    private string _dir; private Keyboard _keyboard; private Gamepad _pad; private Mouse _mouse; private InputHandler _input; private int _batch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string dir = Environment.GetEnvironmentVariable("COO_KEY_DRIVER");
        if (string.IsNullOrEmpty(dir)) return;
        var go = new GameObject("PlayHarnessKeyDriver"); DontDestroyOnLoad(go);
        go.AddComponent<PlayHarnessKeyDriver>()._dir = dir;
    }

    private void ObserveContact(Entity a, Entity b, Zone zone)
    {
        if (zone == null || a == null || b == null || (a != _input?.PlayerEntity && b != _input?.PlayerEntity && a.ID!="10070" && b.ID!="10070")) return;
        var first = zone.GetEntityCell(a);
        var second = zone.GetEntityCell(b);
        File.AppendAllText(Path.Combine(_dir, "contacts.txt"), $"{a.ID} {a.GetDisplayName()} {first?.X},{first?.Y} -> {b.ID} {b.GetDisplayName()} {second?.X},{second?.Y} hp={b.GetStatValue("Hitpoints")}\n");
    }

    private void ObserveMove(Entity a, Zone z, int ox, int oy, int x, int y, bool forced)
    {
        if (a?.ID == "10070" || a == _input?.PlayerEntity)
            File.AppendAllText(Path.Combine(_dir,"movements.txt"),$"{a?.ID} {ox},{oy} to {x},{y} forced={forced}\n");
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(_dir);
        var settings = Instantiate(InputSystem.settings);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = settings; Application.runInBackground = true;
        _keyboard = InputSystem.AddDevice<Keyboard>();
        File.WriteAllText(Path.Combine(_dir, "ready"), Application.persistentDataPath + " " + Screen.width + "x" + Screen.height + " batch=" + Application.isBatchMode);
        while (true)
        {
            string file = Path.Combine(_dir, "cmd.txt");
            if (!File.Exists(file)) { yield return new WaitForSecondsRealtime(.05f); continue; }
            string[] lines = null; try { lines = File.ReadAllLines(file); File.Delete(file); } catch { lines = null; }
            if (lines == null) { yield return null; continue; }
            foreach (var raw in lines)
            {
                // One bad line must never kill the driver: it strands the session.

                var p = raw.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0] == "watch") {
                    EntityVisualHooks.MovedCallback -= ObserveMove;
                    EntityVisualHooks.MovedCallback += ObserveMove;
                    EntityVisualHooks.AttackCallback -= ObserveContact;
                    EntityVisualHooks.AttackCallback += ObserveContact;
                }
                else if(p[0]=="aim-roll"){
                    var hero=_input.PlayerEntity;
                    var other=_input.CurrentZone.GetCell(63,16).Objects.Single(t=>t.ID=="5070");
                    var body=hero.GetPart<Body>();
                    string location=p[1].Replace('_',' ');
                    int selected=-1;
                    for(int seed=1;seed<10000;seed++){
                        var probe=new System.Random(seed);
                        int roll=probe.Next(1,21);
                        if(roll<14 || roll>=20)continue;
                        var hit=CombatSystem.SelectHitLocation(body,probe);
                        if(hit.GetDisplayName()!=location && hit.Type!=location)continue;
                        selected=seed;break;
                    }
                    if(selected<0)throw new Exception("no such hit location "+location);
                    if(p.Length>2)selected=int.Parse(p[2]);
                    Diag.SetChannel("damage",true);
                    other.GetPart<BrainPart>().Rng=new System.Random(selected);
                    File.AppendAllText(Path.Combine(_dir,"seed.txt"),location+" "+selected+"\n");
                }
                else if(p[0]=="read-hits"){
                    var report=new StringBuilder();
                    foreach(var key in new[]{"HitRoll","Penetration"}){
                      var rows=DiagQuery.Apply(new DiagQuery.Filter{Actor="5070",Target=_input.PlayerEntity.ID,Kind=key}).Records;
                      foreach(var row in rows)report.AppendLine(key+" "+row.PayloadJson);
                    }
                    File.WriteAllText(Path.Combine(_dir,"hits.txt"),report.ToString());
                }
                else if(p[0]=="ceiling" || p[0]=="observe-ceiling"){
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;
                    var bug=z.GetCell(22,1).Objects.FirstOrDefault(a=>a.ID=="68556");
                    for(int y=0;y<6 && bug==null;y++)for(int x=17;x<26 && bug==null;x++)bug=z.GetCell(x,y).Objects.FirstOrDefault(a=>a.ID=="68556");
                    if(bug==null)throw new Exception("missing ambusher");
                    if(p[0]=="ceiling"){
                      if(_input.TurnManager.TickCount!=9580 || z.GetEntityCell(h)!=z.GetCell(21,3) || bug.GetPart<GlowmawAmbushPart>().HasDropped)throw new Exception("wrong approach");
                      if(!z.MoveEntity(bug,21,0))throw new Exception("anchor");
                      if(p[1]!="open")for(int x=18;x<=23;x++){
                         if(x==20 && p[1]=="gap")continue;
                         if(!z.AddEntity(_input.EntityFactory.CreateEntity("SandstoneWall"),x,1))throw new Exception("divider");
                      }
                      bug.GetPart<BrainPart>().Rng=new System.Random(43);
                    }
                    var cell=z.GetEntityCell(bug);
                    File.AppendAllText(Path.Combine(_dir,"ceiling.txt"),$"{_input.TurnManager.TickCount} at={cell.X},{cell.Y} visible={bug.GetPart<RenderPart>().Visible} dropped={bug.GetPart<GlowmawAmbushPart>().HasDropped} light={bug.HasPart<LightSourcePart>()} hp={bug.GetStatValue("Hitpoints")} traveler={h.GetStatValue("Hitpoints")}\n");
                }
                else if(p[0]=="supply-hand"){
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;
                    if(_input.TurnManager.TickCount!=497||z.GetEntityCell(h)!=z.GetCell(62,16)||h.GetStatValue("Hitpoints")!=40)throw new Exception("wrong yard");
                    var hands=h.GetPart<Body>().GetPartsByType("Hand");
                    var item=_input.EntityFactory.CreateEntity(p[1]);
                    if(!h.GetPart<InventoryPart>().AddObject(item)) throw new Exception("cannot carry supplied item");
                    if(p.Length>2 && !InventorySystem.Equip(h,item,hands[int.Parse(p[2])]))throw new Exception("cannot equip supplied item");
                }
                else if(p[0]=="wet-neighbors") {
                    var z=_input.CurrentZone;
                    var actor=z.GetAllEntities().Single(e=>e.ID=="10070");
                    var owner=z.GetEntityCell(actor);
                    int count=0;
                    foreach(var dy in new[]{-1,0,1})foreach(var dx in new[]{-1,0,1}) {
                        var c=z.GetCell(owner.X+dx,owner.Y+dy);
                        if(c.BlocksMovement(actor) || c.Occupants.Any(e=>e.HasTag("Creature")||e.HasPart<LiquidPoolPart>())) continue;
                        if(!z.AddEntity(_input.EntityFactory.CreateEntity("WaterPuddle"),c.X,c.Y))throw new Exception("could not add water");
                        ++count;
                    }
                    File.AppendAllText(Path.Combine(_dir,"wet.txt"),$"added {count} puddles");
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="read-order"){
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    string pos(Entity a){var c=z.GetEntityCell(a);return $"{c.X},{c.Y}/{a.GetStatValue("Hitpoints")}";}
                    var sb=new StringBuilder($"{_input.TurnManager.TickCount} player={pos(h)}");
                    foreach(var a in z.GetAllEntities().Where(e=>e.ID=="10070" || e.BlueprintName=="SariSnake" && z.GetEntityCell(e).X>=33 && z.GetEntityCell(e).X<=47 && z.GetEntityCell(e).Y<=15).OrderBy(e=>e.ID)) {
                       var br=a.GetPart<BrainPart>();var k=br.FindGoal<KillGoal>();var fol=br.FindGoal<FollowLeaderGoal>();
                       sb.Append($" {a.ID}={pos(a)} link={br.PartyLeader==h} recruited={a.GetEffect<RecruitedEffect>()?.Recruiter==h} stay={CompanionOrders.IsStaying(a)} top={br.PeekGoal()?.GetType().Name} target={k?.Target?.ID} focus={br.Target?.ID} search={k?.Searching} reply={a.GetEffect<RecruitedEffect>()?.PendingAttacker?.ID} age={fol?.Age} tm={_input.TurnManager.IsRegistered(a)}");
                    }
                    File.AppendAllText(Path.Combine(_dir,"order.txt"),sb.ToString()+"\n");
                }
                else if (p[0] == "rescue") {
                    var z=_input.CurrentZone;var hero=_input.PlayerEntity;var tm=_input.TurnManager;
                    var target=z.GetCell(37,8).Objects.Single(e=>e.ID=="10070");
                    if(tm.TickCount!=2260 || z.GetEntityCell(hero)!=z.GetCell(37,9) || target.GetStatValue("Hitpoints")!=13)throw new Exception("not at the earned scribe");
                    var pack=hero.GetPart<InventoryPart>();
                    var vessel=pack.Objects.Single(a=>a.ID=="9873").GetPart<LiquidVesselPart>();
                    if(vessel.Volume!=0)throw new Exception("flask in use");
                    if(!p.Contains("dry")){vessel.Volume=3;vessel.LiquidId="water";}
                    if(p.Contains("clay"))pack.AddObject(_input.EntityFactory.CreateEntity("FireClay"));
                    if(p.Contains("second")){
                        var skin=_input.EntityFactory.CreateEntity("Waterskin");skin.GetPart<WaterskinPart>().Charges=2;pack.AddObject(skin);
                    }
                    if(!p.Contains("town") && !target.GetPart<BrainPart>().SetPartyLeader(hero))throw new Exception("no party");
                    target.GetPart<BrainPart>().PushGoal(new WaitGoal(6));
                    var crop=_input.EntityFactory.CreateEntity("EmberwheatCrop");
                    if(!z.AddEntity(crop,36,9))throw new Exception("no room for bed");
                    if(p.Contains("pool") && !z.AddEntity(_input.EntityFactory.CreateEntity("WaterPuddle"),38,9))throw new Exception("no room for puddle");
                    var recipient=p.Contains("self")?hero:target;
                    if(!p.Contains("quiet") && !recipient.ApplyEffect(new BurningEffect(.65f,null,new System.Random(321)),null,z))throw new Exception("fire rejected");
                    _input.ZoneRenderer.MarkDirty();
                }
                else if(p[0]=="read-fire"){
                    var z=_input.CurrentZone;var hero=_input.PlayerEntity;var tm=_input.TurnManager;
                    var target=z.GetAllEntities().Single(e=>e.ID=="10070");
                    var crop=z.GetAllEntities().Single(c=>c.BlueprintName=="EmberwheatCrop" && z.GetEntityCell(c)==z.GetCell(36,9)).GetPart<CropPart>();
                    var pack=hero.GetPart<InventoryPart>();
                    string fb(Entity t){
                        var c=z.GetEntityCell(t);var burn=t.GetEffect<BurningEffect>();var wet=t.GetEffect<WetEffect>();var temp=t.GetPart<ThermalPart>();
                        return $"{c.X},{c.Y}/{t.GetStatValue("Hitpoints")}/burn={burn?.Intensity}/{burn?.Duration}/wet={wet?.Moisture}/temperature={temp?.Temperature}/coated={t.HasEffect<LiquidCoveredEffect>()}";
                    }
                    string liquids=string.Join(",",pack.Objects.Where(i=>i.HasPart<LiquidVesselPart>()).Select(i=>i.ID+"="+i.GetPart<LiquidVesselPart>().LiquidId+i.GetPart<LiquidVesselPart>().Volume));
                    var rain=hero.GetPart<ActivatedAbilitiesPart>()?.GetAbilityBySlot(2);
                    var ground=string.Join(",",new[]{z.GetCell(37,8),z.GetCell(38,9)}.SelectMany(c=>c.Objects.Where(i=>i.HasPart<LiquidPoolPart>()).Select(i=>c.X+"="+i.GetPart<LiquidPoolPart>().LiquidId+i.GetPart<LiquidPoolPart>().Volume)));
                    var s=$"{tm.TickCount} hero={fb(hero)} target={fb(target)} friend={BrainPart.ArePartyAligned(hero,target)} water={liquids} skin={pack.Objects.FirstOrDefault(x=>x.HasPart<WaterskinPart>())?.GetPart<WaterskinPart>().Charges} clay={pack.Objects.Any(i=>i.BlueprintName=="FireClay")} bed={crop.MoistureTicks} rain={rain?.CooldownRemaining} pools={ground}";
                    File.AppendAllText(Path.Combine(_dir,"fire.txt"),s+"\n");
                }
                else if (p[0] == "prepare-pull" || p[0] == "prepare-row" || p[0] == "aim-sill" || p[0] == "aim-field") {
                    var hero = _input.PlayerEntity;
                    var z = _input.CurrentZone;
                    var tag=p[0];
                    if(tag=="aim-sill"){
                        if(z.ZoneID!="Overworld.10.10.0" || z.GetEntityCell(hero)!=z.GetCell(68,12) || _input.TurnManager.TickCount!=2490) throw new Exception("not by Dovrin");
                    }else{
                        if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(hero)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820
                            || !z.GetCell(41,12).Objects.Any(e=>e.BlueprintName=="SpringTrapLaid"))throw new Exception("wrong field start");
                        if(tag=="prepare-pull"||tag=="prepare-row"){
                            var serpent = z.GetCell(42,11).Objects.Single(b=>b.BlueprintName=="SariSnake");
                            if(!z.CanPlaceFootprint(serpent,42,12)|| !z.MoveEntity(serpent,42,12)) throw new Exception("wrong snake");
                            if(tag=="prepare-row"){
                                var north = z.GetCell(40,11).Objects.Single(b=>b.BlueprintName=="SariSnake");
                                if(!z.CanPlaceFootprint(north,43,12) || !z.MoveEntity(north,43,12)) throw new Exception("wrong 2nd snake");
                            }
                        }
                    }
                    var skills = hero.GetPart<CavesOfOoo.Skills.SkillsPart>();
                    var book = hero.GetPart<ActivatedAbilitiesPart>();
                    int slot=2;
                    foreach(var skill in new CavesOfOoo.Skills.BaseSkillPart[]{new CavesOfOoo.Skills.Hydromancy_Undertow(),new CavesOfOoo.Skills.Galvanism_RailSpike(),new CavesOfOoo.Skills.Galvanism_GroundSurge(),new CavesOfOoo.Skills.Pyromancy_Oilmark()}){
                        if(!skills.AddSkill(skill,source:"test"))throw new Exception(skill.Name);
                        book.AssignAbilityToSlot(skill.ActivatedAbilityID,slot++);
                    }
                    _input.ZoneRenderer.MarkDirty();
                    File.WriteAllText(Path.Combine(_dir,"control.txt"),"Private copy only. "+tag+" granted four spells on keys 3-6. "+(tag=="prepare-pull"?"Moved east snake to (42,12).":tag=="prepare-row"?"Moved both snakes to (42,12) and (43,12).":"No repositioning."));
                }
                else if (p[0] == "tap") yield return Tap(p.Skip(1).Select(ParseKey).ToArray());
                else if (p[0] == "padstep" || p[0] == "padpoint") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var direction = new UnityEngine.Vector2(int.Parse(p[1]),int.Parse(p[2])).normalized;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = direction, rightTrigger = p[0] == "padstep" ? 1 : 0 }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "paddirected") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var direction = new Vector2(int.Parse(p[1]), int.Parse(p[2])).normalized;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[3], true);
                    var pointed = new GamepadState { leftStick = direction };
                    InputSystem.QueueStateEvent(_pad, pointed); yield return null;
                    yield return new WaitForSecondsRealtime(.15f);
                    if (p.Length>4) {
                        yield return new WaitForEndOfFrame();
                        var active = Field(_input, "_controllerDirectionCue") as WorldCursorState;
                        var here = active != null && active.Active ? $"{active.Mode} {active.X},{active.Y}" : "inactive";
                        var stick = NativeGamepadInput.TrySelectedDirection(out int dx, out int dy);
                        File.WriteAllText(Path.Combine(_dir,p[4]+".txt"), $"controller={stick} dx={dx} dy={dy} cue={here} tick={_input.TurnManager?.TickCount}\n");
                        CaptureScene(p[4]);
                    }
                    if (p.Length<6 || p[5]!="release") {
                        InputSystem.QueueStateEvent(_pad, pointed.WithButton(button)); yield return null;
                    }
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "padinfo") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f, rightTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "padmod") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[1], true);
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }.WithButton(button)); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState { leftTrigger = 1f }); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "pad") {
                    if (_pad == null) _pad = InputSystem.AddDevice<Gamepad>();
                    _pad.MakeCurrent(); yield return null; yield return null;
                    var button = (GamepadButton)Enum.Parse(typeof(GamepadButton), p[1], true);
                    InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(button)); yield return null;
                    InputSystem.QueueStateEvent(_pad, new GamepadState()); yield return null;
                    yield return new WaitForSecondsRealtime(.20f);
                }
                else if (p[0] == "wear-click" || p[0] == "gear-click") {
                    var label = FindObjectsByType<SkillScreenText>(FindObjectsSortMode.None)
                        .FirstOrDefault(t => t.isActiveAndEnabled && (p[0]=="gear-click" ? t.Content.Trim()=="Replace" : t.Content.StartsWith("Use A - ", StringComparison.Ordinal)));
                    if (label != null) {
                        if (_mouse == null) _mouse = InputSystem.AddDevice<Mouse>();
                        _mouse.MakeCurrent();
                        Canvas.ForceUpdateCanvases();
                        var rect = label.rectTransform;
                        var canvas = label.canvas.rootCanvas;
                        var pos = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
                        var at = new MouseState { position = pos };
                        File.WriteAllText(Path.Combine(_dir,"pointer.txt"), label.Content+" "+pos);
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at.WithButton(MouseButton.Left)); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        yield return new WaitForSecondsRealtime(.18f);
                    }
                }
                else if (p[0] == "click-one" || p[0] == "arc-click" || p[0] == "aid-click" || p[0] == "aside-click") {
                    var label = FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                        .FirstOrDefault(t => t.isActiveAndEnabled && (p[0]=="arc-click" ? t.text.Trim().Replace("\n"," ")=="Arc Bolt" : t.text.Trim().StartsWith(p[0]=="aid-click" ? "stay here" : p[0]=="aside-click" ? "ask companion to step aside" : "Take one [", StringComparison.OrdinalIgnoreCase)));
                    if (label != null) {
                        if (_mouse == null) _mouse = InputSystem.AddDevice<Mouse>();
                        _mouse.MakeCurrent();
                        Canvas.ForceUpdateCanvases();
                        var rect = label.rectTransform;
                        var canvas = label.canvas.rootCanvas;
                        var pos = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
                        var at = new MouseState { position = pos };
                        File.WriteAllText(Path.Combine(_dir,"pointer.txt"), label.text+" "+pos);
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at.WithButton(MouseButton.Left)); yield return null;
                        InputSystem.QueueStateEvent(_mouse, at); yield return null;
                        yield return new WaitForSecondsRealtime(.18f);
                    }
                }
                else if (p[0] == "rep") { int n = int.Parse(p[1]); var keys = p.Skip(2).Select(ParseKey).ToArray(); for (int i = 0; i < n; i++) yield return Tap(keys); }
                else if (p[0] == "wait") yield return new WaitForSecondsRealtime(float.Parse(p[1], CultureInfo.InvariantCulture));
                else if (p[0] == "quit") { WriteState(); File.WriteAllText(Path.Combine(_dir, "done." + (++_batch)), "");
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.Exit(0);
#else
                    Application.Quit();
#endif
                }
                else if (p[0] == "labels") { CaptureMenu(p[1]); }
                else if (p[0]=="scene") { yield return new WaitForEndOfFrame(); CaptureScene(p[1]); }
                else if (p[0] == "shot") { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_dir, p[1] + ".png")); yield return null; yield return null; }
            }
            WriteState();
            File.WriteAllText(Path.Combine(_dir, "done." + (++_batch)), "");
        }
    }

    private static Key ParseKey(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "down": return Key.DownArrow;
            case "up": return Key.UpArrow;
            case "left": return Key.LeftArrow;
            case "right": return Key.RightArrow;
        }
        return Enum.TryParse(name, true, out Key key) ? key : Key.None;
    }

    private IEnumerator Tap(Key[] keys)
    {
        if (_input == null) _input = FindFirstObjectByType<InputHandler>();
        double began = Time.realtimeSinceStartupAsDouble;
        while (_input != null && Time.time - (float)Field(_input, "_lastMoveTime") < _input.MoveRepeatDelay
            && Time.realtimeSinceStartupAsDouble - began < 2) yield return null;
        _keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys)); yield return null;
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
        yield return new WaitForSecondsRealtime(.13f);
        began = Time.realtimeSinceStartupAsDouble;
        while (_input != null && Field(_input, "_inputState").ToString() == "WaitingForFxResolution"
            && Time.realtimeSinceStartupAsDouble - began < 4) yield return null;
    }

    private static object Field(object owner, string name)
        => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(owner);

    private void CaptureScene(string label)
    {
        var game = Camera.main;
        var screen = RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        Texture2D photo=null;
        try
        {
            var sp=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=screen };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(game,sp);
            RenderTexture.active=screen;
            photo=new Texture2D(screen.width,screen.height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);photo.Apply();
            // Read the native sidebar camera into its own viewport on the same frame.
            var side=_input.ZoneRenderer.SidebarCamera;
            if (side!=null && side.enabled)
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(side,sp);
                RenderTexture.active=screen;
                var rect=side.pixelRect;
                photo.ReadPixels(rect,Mathf.RoundToInt(rect.x),Mathf.RoundToInt(rect.y));photo.Apply();
                File.WriteAllText(Path.Combine(_dir,label+".rect"),rect.ToString());
            }
            File.WriteAllBytes(Path.Combine(_dir,label+".png"),photo.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(screen);
            if(photo!=null)Destroy(photo);
        }
    }

    private void CaptureMenu(string label)
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.gameObject.activeInHierarchy).OrderByDescending(c => c.sortingOrder);
        var canvas = canvases.FirstOrDefault(c => VisibleWords(c).Any());
        if (canvas == null) return;
        File.WriteAllLines(Path.Combine(_dir, label + ".labels.txt"), VisibleWords(canvas));
        if (label != "directions-read" && label != "first-local-lot" && label != "purchase" && label != "reopened-read" && label != "hearth-after-continue") return;
        var cameraObject = new GameObject("Private menu capture");
        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f,.04f,.04f);
        var target = RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var oldMode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        float oldDistance = canvas.planeDistance;
        Texture2D photo = null;
        try
        {
            camera.targetTexture = target;
            camera.transform.position = new Vector3(25000,25000,-100);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            photo = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,target.width,target.height),0,0); photo.Apply();
            File.WriteAllBytes(Path.Combine(_dir,label+".png"),photo.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = oldMode;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = oldDistance;
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(cameraObject);
            if (photo != null) Destroy(photo);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static IEnumerable<string> VisibleWords(Canvas c) =>
        c.GetComponentsInChildren<SkillScreenText>().Where(t => t.isActiveAndEnabled).Select(t => t.Content)
            .Concat(c.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text))
            .Where(s => !string.IsNullOrWhiteSpace(s));

    private readonly Dictionary<Entity, Effect[]> _visibleWhenLoaded = new Dictionary<Entity, Effect[]>();

    private void WriteState()
    {
        var text = new StringBuilder();
        try
        {
            if (_input == null) _input = FindFirstObjectByType<InputHandler>();
            var player = _input?.PlayerEntity; var zone = _input?.CurrentZone;
            text.AppendLine("input=" + (_input == null ? "none" : Field(_input, "_inputState"))
                + (_input != null && Field(_input, "_pauseMenuController") is PauseMenuController { IsOpen: true } ? " PAUSE-MENU-OPEN" : ""));
            if(_input?.ZoneRenderer!=null && Field(_input.ZoneRenderer,"_pendingHotbarAbility") is ActivatedAbility pending){
                var aiming = SidebarStateBuilder.BuildSpellFocus(player,zone,pending);
                if(aiming!=null)text.AppendLine("sights="+string.Join(" | ", SidebarTextFormatter.FormatFocus(aiming,28,11)));
            }
            if (_input?.ZoneRenderer!=null && Field(_input,"_worldCursorState") is WorldCursorState cursor && cursor.Active){
                var cell=zone?.GetCell(cursor.X,cursor.Y);
                text.AppendLine($"cursor={cursor.Mode} {cursor.X},{cursor.Y} visible={cell?.IsVisible} explored={cell?.Explored}");
                if (Field(_input.ZoneRenderer,"_currentLookSnapshot") is LookSnapshot snap)
                    text.AppendLine("focus="+string.Join(" | ",SidebarTextFormatter.FormatFocus(snap,38,11)));
                if(cursor.ThrowPreview!=null)text.AppendLine("aim="+cursor.ThrowPreview.Description);
            }
            if (_input != null && Field(_input, "_inputState").ToString() == "InventoryOpen" && _input.InventoryUI is {} inv)
            {
                text.AppendLine($"inventory pane={Field(inv, "_panel")} equip={Field(inv, "_equipCursorIndex")} cursor={Field(inv, "_cursorIndex")}");
                if(Field(inv,"_equipSlots") is IList slots) text.AppendLine("slots: " + string.Join(" | ",slots.Cast<object>().Select(q=>Field(q,"SlotName") + " " + Field(q,"ItemName"))));
                if(Field(inv,"_rows") is IList rows) text.AppendLine("rows: " + string.Join(" | ",rows.Cast<object>().Select(q=>Field(q,"Text"))));
                if(Field(inv,"_itemActionPopup") is {} pop && Field(pop,"Actions") is IList acts)
                    text.AppendLine("actions: " + string.Join(" | ",acts.Cast<object>().Select(q=>string.Join(" ",q.GetType().GetFields().Where(f=>f.FieldType==typeof(string)||f.FieldType==typeof(char)).Select(f=>f.GetValue(q))))));
            }
            if (player != null && zone != null)
            {
                var cell = zone.GetEntityCell(player);
                text.AppendLine($"zone={zone.ZoneID} at={cell?.X},{cell?.Y} tick={_input.TurnManager?.TickCount} hp={player.GetStatValue("Hitpoints")} drams={TradeSystem.GetDrams(player)}");
            }
            if (_input?.WorldActionMenuUI is { IsOpen: true } w && Field(w,"_actions") is List<InventoryAction> choices)
                text.AppendLine($"forge menu cursor={Field(w,"_cursorIndex")} scroll={Field(w,"_scrollOffset")}: " + string.Join(" | ",choices.Select(c=>c.Command+"="+c.Display)));
            var skillsNow = player?.GetPart<CavesOfOoo.Skills.SkillsPart>();
            if (skillsNow != null) text.AppendLine("trinket skill rank=" + skillsNow.GetRank("LongBlades_Deflect") + " learned=" + skillsNow.GetLearnedRank("LongBlades_Deflect"));
            var effects = player?.GetPart<StatusEffectsPart>();
            if (effects != null) text.AppendLine("effects=" + string.Join("|", effects.GetAllEffects().Select(effect => effect.ClassName + " " + effect.Duration)));
            if (_input?.ZoneManager is OverworldZoneManager om && zone!=null) {
                if (zone.ZoneID=="Overworld.12.9.0" && zone.GetCell(41,12).IsVisible) {
                    var patch = zone.GetCell(41,12);
                    var frame = patch.Objects.FirstOrDefault(e=>e.BlueprintName=="SpringTrapLaid");
                    var film = zone.TileState.Get(41,12);
                    text.AppendLine("patch frame=" + (frame?.ID??"spent") + " ice=" + zone.TileState.HasCoating(41,12,"ice") + " water=" + zone.TileState.HasCoating(41,12,"water") + " layers=" + (film==null ? "-" : string.Join(",",film.Coatings.Select(c=>c.Id+" "+c.Turns))));
                    foreach(var body in zone.GetAllEntities().Where(e=>e.BlueprintName=="SariSnake" && zone.GetEntityCell(e).IsVisible)) {
                        var at=zone.GetEntityCell(body);
                        text.AppendLine($"subject {body.ID} at={at.X},{at.Y} hp={body.GetStatValue("Hitpoints")} frozen={body.HasEffect<FrozenEffect>()}");
                    }
                }
                text.AppendLine($"world={om.WorldSeed} disposition={om.Exploration.DispositionFor(zone.ZoneID)}");
                foreach (var item in zone.GetAllEntities().Where(e=>zone.GetEntityCell(e) is {IsVisible:true} && !string.IsNullOrEmpty(e.GetProperty("SpreadWorksite.Role")))) {
                    var c = zone.GetEntityCell(item); text.AppendLine($"seen-role={item.GetProperty("SpreadWorksite.Role")} {item.BlueprintName} at {c.X},{c.Y}");
                }
            }
            var packItems=player?.GetPart<InventoryPart>()?.Objects;
            if (packItems != null)
                foreach (var item in packItems.Where(i=>i.HasPart<MeleeWeaponPart>()||i.HasPart<BrewItemPart>()))
                    text.AppendLine($"carried {item.ID} {item.GetDisplayName()} picked={CraftingMarkPart.IsMarked(item)} count={item.GetPart<StackerPart>()?.StackCount??1} tempers={item.GetPart<WeaponTemperPart>()?.TemperCount??0} effects={item.GetPart<WeaponTemperPart>()?.AppliedSpecsRaw}");
            foreach (var line in MessageLog.GetRecent(20)) if (!line.StartsWith("\u00cd")) text.AppendLine("log: " + line);
            if (player != null && zone != null)
            {
                // A text rendering of what the screen already shows: named things on cells
                // the player can currently see, and the pack's own rows.
                var here = zone.GetEntityCell(player);
                var seen = zone.GetAllEntities().Where(e => e != player && zone.GetEntityCell(e) is { IsVisible: true } && !WorldInteractionSystem.IsTerrain(e))
                    .Select(e => (name: e.GetDisplayName(), cell: zone.GetEntityCell(e)))
                    .GroupBy(e => e.name).OrderBy(g => g.Key)
                    .Select(g => g.Key + " " + string.Join(" ", g.OrderBy(e => Math.Abs(e.cell.X - here.X) + Math.Abs(e.cell.Y - here.Y)).Take(4).Select(e => e.cell.X + "," + e.cell.Y)) + (g.Count() > 4 ? " (+" + (g.Count() - 4) + ")" : ""));
                text.AppendLine("see: " + string.Join("; ", seen));
                foreach (var actor in zone.GetAllEntities().Where(e => zone.GetEntityCell(e) is { IsVisible: true } && e.GetStat("Hitpoints") != null && e.HasTag("Creature") && e.GetPart<RenderPart>()?.Visible == true))
                {
                    var position = zone.GetEntityCell(actor);
                    if (!_visibleWhenLoaded.ContainsKey(actor))
                        _visibleWhenLoaded[actor] = actor.GetPart<StatusEffectsPart>()?.GetAllEffects().ToArray() ?? Array.Empty<Effect>();
                    var hp = actor.GetStat("Hitpoints");
                    text.AppendLine($"actor: {actor.GetDisplayName()} at {position.X},{position.Y} HP {hp.Value}/{hp.Max}");
                }
                foreach(var pair in _visibleWhenLoaded)
                {
                    var actor=pair.Key;
                    var active=actor.GetPart<StatusEffectsPart>()?.GetAllEffects().ToArray() ?? Array.Empty<Effect>();
                    var added=active.Where(e=>!pair.Value.Any(old=>ReferenceEquals(e,old))).Select(e=>e.ClassName);
                    text.AppendLine($"tracked {actor.ID} {actor.GetDisplayName()} dead={CombatSystem.IsDeathHandled(actor)} new={string.Join(",",added)} prior={string.Join(",",pair.Value.Select(e=>e.ClassName))}");
                }
                // What the screen shows around the player: # blocked, . open, ~ unseen.
                for (int y = here.Y - 5; y <= here.Y + 5; y++)
                {
                    var row = new StringBuilder("map: ");
                    for (int x = here.X - 12; x <= here.X + 12; x++)
                    {
                        var cell = zone.InBounds(x, y) ? zone.GetCell(x, y) : null;
                        row.Append(cell == null ? ' ' : x == here.X && y == here.Y ? '@' : !cell.Explored ? '~' : cell.IsPassable() ? '.' : '#');
                    }
                    text.AppendLine(row.ToString());
                }
                var pack = player.GetPart<InventoryPart>();
                if (pack != null)
                {
                    foreach (var i in pack.Objects.Concat(pack.EquippedItems.Values).Where(i=>i!=null).Distinct()
                        .Where(i=>i.BlueprintName=="GlowQuartz" || i.BlueprintName=="Torch" || i.BlueprintName=="Dagger"))
                    {
                        var l=i.GetPart<LightSourcePart>(); var g=i.GetPart<EnhancementGlowQuartz>();
                        text.AppendLine($"observed {i.BlueprintName} {i.ID} stack={i.GetPart<StackerPart>()?.StackCount??1} held={pack.EquippedItems.ContainsValue(i)} light={l?.Enabled} radius={l?.Radius} fuel={i.GetPart<FuelPart>()?.FuelMass} bonus={g?.RadiusBonus} applied={g?.AppliedBonus}");
                    }
                }
                if (pack != null) text.AppendLine("pack: " + string.Join("; ", pack.Objects.Select(i => i.GetDisplayName())));
            }
        }
        catch (Exception error) { text.AppendLine("state error: " + error.Message); }
        var inventory = FindFirstObjectByType<InventoryUI>();
        if (inventory != null && inventory.IsOpen && Field(inventory, "_itemActionPopup") is object popup && Field(popup,"Actions") is IList actions)
            text.AppendLine("item menu "+ Field(popup,"CursorIndex")+": " + string.Join(" | ",actions.Cast<object>().Select(action => Field(action,"Label"))));
        foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).OrderByDescending(c=>c.sortingOrder))
        {
            var words=canvas.GetComponentsInChildren<UnityEngine.UI.Text>().Where(t=>t.enabled && !string.IsNullOrWhiteSpace(t.text)).Select(t=>t.text);
            if(words.Any()) text.AppendLine("UI "+canvas.name+": "+string.Join(" | ",words));
        }
        File.WriteAllText(Path.Combine(_dir, "state.txt"), text.ToString());
    }
}
