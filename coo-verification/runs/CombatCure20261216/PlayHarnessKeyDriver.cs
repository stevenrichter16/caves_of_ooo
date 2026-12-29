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
                else if (p[0]=="fog-case") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820)throw new Exception("Wrong field");
                    var mode=p[1];var a=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    var b=z.GetCell(42,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    void Shift(Entity e,int x,int y) {
                       if(!z.CanPlaceFootprint(e,x,y)||!z.MoveEntity(e,x,y))throw new Exception("No room at "+x+","+y);
                    }
                    if(mode!="field"){ Shift(a,48,13);Shift(b,49,12); }
                    var pack=h.GetPart<InventoryPart>();
                    pack.AddObject(_input.EntityFactory.CreateEntity("MurmurpodBladder"));
                    pack.AddObject(_input.EntityFactory.CreateEntity("AbsentmintLeaf"));
                    if(mode=="vapor"||mode=="both"||mode=="cover"){
                       if(GasFactory.SpawnGas(z,39,12,"confusion-vapor",density:20,level:1)==null)throw new Exception("No gas");
                    }
                    if(mode=="both"||mode=="cover"){
                       Shift(b,43,12);
                       if(mode=="cover" && !z.AddEntity(_input.EntityFactory.CreateEntity("SandstoneWall"),42,12))throw new Exception("No wall");
                       if(GasFactory.SpawnGas(z,43,12,"confusion-vapor",density:20,level:1)==null)throw new Exception("No enemy gas");
                    }
                    File.WriteAllText(Path.Combine(_dir,"control.txt"),"Controlled copy, stock bladder and leaf. "+mode);
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="remedy-case") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820)throw new Exception("Wrong field");
                    var mode=p[1];
                    var a=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    var b=z.GetCell(42,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    if(!z.MoveEntity(a,48,13)||!z.MoveEntity(b,49,12))throw new Exception("No room");
                    if(mode=="water"){
                        if(!h.ApplyEffect(new ParchedEffect{Stacks=2},null,z))throw new Exception("Missing parch");
                        z.TileState.WriteCoating(39,12,"water",6);
                    } else if(mode!="away"){
                        var medic=_input.EntityFactory.CreateEntity("MarlbackPatchbearer");
                        if(!z.AddEntity(medic,43,12))throw new Exception("No room for patchbearer");
                        var brain=medic.GetPart<BrainPart>();brain.CurrentZone=z;
                        brain.SetPersonallyHostile(h);brain.Target=h;
                        if(mode.StartsWith("venom")) {
                            if(!AIHelpers.TryGetVisibleTargetCell(medic,h,z,brain.SightRadius,out var remembered))throw new Exception("No prior threat in sight");
                            brain.PushGoal(new KillGoal(h){HasLastSeen=true,LastSeenX=remembered.X,LastSeenY=remembered.Y,SearchRemaining=KillGoal.MaximumSearchActions});
                        } else brain.PushGoal(new KillGoal(h));
                        if(!mode.StartsWith("venom")) medic.GetStat("Hitpoints").BaseValue=4;
                        _input.TurnManager.AddEntity(medic);
                        if(mode.EndsWith("cover") && !z.AddEntity(_input.EntityFactory.CreateEntity("SandstoneWall"),42,12))throw new Exception("Missing pillar");
                    }
                    File.WriteAllText(Path.Combine(_dir,"control.txt"),"Controlled copy. "+mode);
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="medic-dose") {
                    var z=_input.CurrentZone;
                    var medic=z.GetCell(43,12).Objects.Single(e=>e.BlueprintName=="MarlbackPatchbearer");
                    if (z.GetCell(43,12).IsVisible!=(p[1]=="venom"))throw new Exception("Invalid sight comparison");
                    if(!medic.ApplyEffect(new PoisonedEffect(8,"1d1"),null,z))throw new Exception("No poison");
                }
                else if (p[0]=="cure-case") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820)throw new Exception("Wrong field");
                    var mode=p[1];
                    var a=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    var b=z.GetCell(42,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    if(!z.MoveEntity(a,48,13)||!z.MoveEntity(b,49,12))throw new Exception("No room");
                    if (!h.GetPart<InventoryPart>().AddObject(_input.EntityFactory.CreateEntity(mode=="panacea"?"Panacea":"Antidote")))throw new Exception("Missing remedy");
                    if (mode!="healthy") {
                        if (!h.ApplyEffect(new StoneskinEffect(),null,z) || !h.ApplyEffect(new PoisonedEffect(6),null,z) || !h.ApplyEffect(new PoisonedByGasEffect{Duration=6},null,z))throw new Exception("Missing mixed poisons");
                        if (mode=="panacea"&&!h.ApplyEffect(new CharredEffect(),null,z))throw new Exception("No char");
                    }
                    File.WriteAllText(Path.Combine(_dir,"dosage.txt"),"Supplied stock cure and effects at 3820 on isolated copy: "+mode);
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="fog-read") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    var sb=new StringBuilder($"{_input.TurnManager.TickCount} ");
                    foreach(var e in z.GetAllEntities().Where(x=>x==h||x.BlueprintName=="MarlbackPatchbearer"||x.ID=="urqu:-1:s1"||x.ID=="urqu:-1:s0").OrderBy(x=>x.ID)){
                       var c=z.GetEntityCell(e);var cf=e.GetEffect<ConfusedEffect>();
                       sb.Append($"{e.ID}@{c.X},{c.Y}/{e.GetStatValue("Hitpoints")}:agi{e.GetStatValue("Agility")}:dv{CombatSystem.GetDV(e)}:raw{e.GetStatValue("DV")}:cf{cf?.Duration}:seen{c.IsVisible} ");
                       if(cf!=null)sb.Append($"[{EffectDescriber.Describe(cf)}] ");
                       if(e.BlueprintName=="MarlbackPatchbearer"||e==h){
                          sb.Append($"[{e.BlueprintName} {e.GetEffect<ParchedEffect>()?.Stacks} " +string.Join(",",e.GetPart<InventoryPart>()?.Objects?.Select(i=>i.BlueprintName) ?? Array.Empty<string>())+" "+string.Join(",",e.GetPart<StatusEffectsPart>()?.GetAllEffects().Select(t=>t.ClassName) ?? Array.Empty<string>())+"] ");
                       }
                    }
                    File.AppendAllText(Path.Combine(_dir,"fog.txt"),sb.ToString()+"\n");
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
                        .FirstOrDefault(t => t.isActiveAndEnabled && (p[0]=="arc-click" ? t.text.Trim().Replace("\n"," ")=="Glacial Wall" : t.text.Trim().StartsWith(p[0]=="aid-click" ? "stay here" : p[0]=="aside-click" ? "ask companion to step aside" : "Take one [", StringComparison.OrdinalIgnoreCase)));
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
