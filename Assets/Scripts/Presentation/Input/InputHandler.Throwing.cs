using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        Entity _throwDebtActor,_throwSelectionActor;
        Zone _throwSelectionZone,_throwDebtZone;
        TurnManager _throwDebtTurns;
        int _throwPreviewVersion=-1, _throwPreviewTick=-1;
        Rect _throwControlsRect;
        GUIStyle _throwControlStyle, _throwLegendStyle;
        bool _throwConfirmNeedsRelease;
        bool IsMeasuredFollowup => _pendingThrowTarget?.PreparedTarget != null;

        ThrowAttackIntent _throwAttack;

        // Bind consent to the actual aim and the disclosed recipients. The
        // ordinary inventory command still owns payment and physical flight.
        sealed class ThrowAttackIntent
        {
            public readonly ThrowPreview Preview;
            readonly ThrowTargetState state;
            readonly ThrowIntent aim;
            readonly Entity item, launcher;
            readonly Cell source;
            readonly string custody;
            readonly (string effect, int duration, string dice, float magnitude, string brew) dose;
            readonly ThrowMode mode;
            readonly bool focused;
            readonly int range;

            public ThrowAttackIntent(InputHandler input)
            {
                state = input._pendingThrowTarget;
                aim = state.Intent;
                item = state.Item;
                launcher = state.Launcher;
                source = input.CurrentZone.GetEntityCell(input.PlayerEntity);
                custody = ThrowingRules.SourcePlace(input.PlayerEntity, item, input.CurrentZone);
                dose = Dose();
                mode = state.Mode;
                focused = state.Focused;
                range = input._worldCursorState.MaxRange ?? 0;
                Preview = Forecast(input);
            }

            (string, int, string, float, string) Dose()
            {
                var status = item.GetPart<StatusTonicPart>();
                return (status?.EffectName, status?.EffectDuration ?? 0, status?.EffectDamageDice,
                    status?.EffectMagnitude ?? 0, item.GetPart<BrewItemPart>()?.EffectsRaw);
            }

            ThrowPreview Forecast(InputHandler input) => ThrowPreview.Build(input.CurrentZone, input.PlayerEntity,
                item, aim, range, focused, mode == ThrowMode.Driving);

            public bool IsCurrent(InputHandler input)
            {
                if (state != input._pendingThrowTarget || item != state.Item || launcher != state.Launcher
                    || aim != state.Intent || mode != state.Mode || focused != state.Focused
                    || custody != ThrowingRules.SourcePlace(input.PlayerEntity, item, input.CurrentZone) || dose != Dose()
                    || source == null || source != input.CurrentZone.GetEntityCell(input.PlayerEntity)
                    || input._worldCursorState.X != aim.X || input._worldCursorState.Y != aim.Y
                    || range != (launcher == null ? HandlingService.GetThrowRange(input.PlayerEntity, item)
                        : SlingGearPart.Range(input.PlayerEntity, item))) return false;
                var current = Forecast(input);
                if (current.Trace.HitEntity != Preview.Trace.HitEntity || current.Trace.ImpactCell != Preview.Trace.ImpactCell
                    || current.Trace.BurstCell != Preview.Trace.BurstCell || current.Trace.Intent != aim
                    || current.Bystanders.Count != Preview.Bystanders.Count) return false;
                for (int i = 0; i < current.Bystanders.Count; i++)
                    if (current.Bystanders[i] != Preview.Bystanders[i]) return false;
                return true;
            }
        }

        void ResolveThrowAttackConfirmation(bool confirmed, Entity expected)
        {
            var request = _throwAttack;
            _throwAttack = null;
            ExitCenteredPopupOverlayViewToGameplay();
            if (_pendingThrowTarget == null || _throwSelectionActor != PlayerEntity || _throwSelectionZone != CurrentZone)
            {
                ExitThrowTargetingToNormal();
                return;
            }
            _inputState = InputState.ThrowTargeting;
            _throwConfirmNeedsRelease = true;
            if (!confirmed)
            {
                RefreshThrowPreview(true);
                return;
            }
            if (IsMeasuredFollowup && !RefreshMeasuredFollowup()) return;
            if (request.Preview.Bystanders[0].owner != expected || !request.IsCurrent(this)
                || (_pendingThrowTarget.Origin == ThrowOriginKind.ControllerQuick && !CanQuickThrow(_pendingThrowTarget.Item, out _)))
            {
                ExitThrowTargetingToNormal();
                MessageLog.Add("The situation changed. Choose your throw again.");
                return;
            }
            CommitAimedThrow();
        }

        bool ThrowConfirmHeld() => InputHelper.GetKey(KeyCode.Return)
            || InputHelper.GetKey(KeyCode.KeypadEnter) || Input.GetMouseButton(0);

        // Preserve the exact owner, not whichever entity replaces it at its old
        // cell. A moved owner is followed only through currently visible cells.
        bool RefreshMeasuredFollowup()
        {
            var pending=_pendingThrowTarget;
            if(pending?.PreparedTarget==null)return true;
            var preparation=PlayerEntity?.GetPart<ThrowingStatePart>();
            Cell contact=null;
            if(_throwSelectionActor==PlayerEntity && _throwSelectionZone==CurrentZone
                && preparation?.Prepared==true && preparation.PreparedSource==pending.Item
                && preparation.PreparedTarget==pending.PreparedTarget
                && preparation.PreparationSerial==pending.PreparationSerial
                && pending.PreparedTarget.GetPart<RenderPart>()?.Visible==true
                && HandlingService.CanThrow(PlayerEntity,pending.Item,out _))
            {
                int range=HandlingService.GetThrowRange(PlayerEntity,pending.Item);
                var from=CurrentZone.GetEntityCell(PlayerEntity);
                foreach(var cell in CurrentZone.GetOccupiedCells(pending.PreparedTarget))
                {
                    if(cell.Level!=from.Level || !cell.IsVisible || !cell.Explored || !cell.Occupants.Contains(pending.PreparedTarget)
                        || AIHelpers.ChebyshevDistance(from.X,from.Y,cell.X,cell.Y)>range)continue;
                    if(contact==null || cell.X==_worldCursorState.X && cell.Y==_worldCursorState.Y)contact=cell;
                }
            }
            if(contact==null)
            {
                ExitThrowTargetingToNormal();
                MessageLog.Add("Measured Throw interrupted: the prepared item or target is no longer available. No throw made.");
                return false;
            }
            if(pending.Intent?.Target!=pending.PreparedTarget || pending.Intent.X!=contact.X || pending.Intent.Y!=contact.Y)
                pending.Intent=ThrowIntent.AtEntity(pending.PreparedTarget,contact.X,contact.Y);
            pending.GroundAim=false;
            _worldCursorState.SetPosition(contact.X,contact.Y);
            return true;
        }

        string ThrowPhaseText() => IsMeasuredFollowup ? "2/2 READY TO THROW - confirm again; no wait needed."
            : _pendingThrowTarget?.Mode==ThrowMode.Measured ? "1/2 PREPARE - choose a target, then confirm (1 turn)." : "";

        string ThrowActionHint(bool pad) => IsMeasuredFollowup
            ? (pad ? "A / RT: throw (1 turn) | B: cancel" : "Enter / click target: throw (1 turn) | Esc: cancel")
            : (pad ? "D-pad / sticks: aim | A / RT: confirm | B: cancel" : "Arrows / mouse: aim | Enter / click: confirm | Esc: cancel");

        void HoldThrowAction()
        { _throwDebtActor=PlayerEntity;_throwDebtZone=CurrentZone;_throwDebtTurns=TurnManager;ActionResolutionGuard.HoldPendingAction(_throwDebtActor); }

        void OpenSlingshot()
        {
            var pack=PlayerEntity?.GetPart<InventoryPart>();
            var cell=CurrentZone?.GetEntityCell(PlayerEntity);
            if(pack==null || cell==null) return;
            var picker=new ThrowPopupState {Kind=ThrowPopupKind.SkillPicker,Title="Fire slingshot",
                SourceTileX=cell.X,SourceTileY=cell.Y};
            foreach(var frame in pack.EquippedItems.Values)
            {
                var gear=frame?.GetPart<SlingGearPart>();
                if(gear==null || !gear.Held(PlayerEntity)) continue;
                picker.Launcher=frame;
                foreach(var item in pack.Objects)
                {
                    if(!gear.Accepts(PlayerEntity,item) || !HandlingService.CanThrow(PlayerEntity,item,out _)
                        || LocalPorterReservationPart.Blocks(item) || cell.Level==WalkLevel.Upper &&
                        (SlingGearPart.Flask(item) || ThrowPayloadResolver.RequiresGroundField(item))) continue;
                    var detail=item.GetPart<SlingGearPart>()?.ToolMenuState();
                    picker.Options.Add(new ThrowPopupOption{Item=item,Label=ThrowChoiceName(item)
                        +(string.IsNullOrEmpty(detail)?"":" · "+detail)});
                }
                if(picker.Options.Count>0) break;
            }
            if(picker.Options.Count==0)
            {
                MessageLog.Add(picker.Launcher==null?"Equip a slingshot in a hand first."
                    :"No compatible pack ammo here. Try stones, sling balls or tonics. Flasks need ground level.");
                return;
            }
            _throwPopup=picker;
            OpenThrowPopup();
        }

        bool TryOpenThrowSkill(ActivatedAbility ability)
        {
            if(ability==null || (ability.Command!="CommandMeasuredThrow" && ability.Command!="CommandDrivingThrow"
                && ability.Command!="CommandRecoveringStep"))return false;
            if(!ThrowingRules.TryBeginSelection(PlayerEntity,ability.Command,out var request))
            {MessageLog.Add("That throwing skill is unavailable or cooling down.");return true;}
            var cell=CurrentZone.GetEntityCell(PlayerEntity);
            var popup=new ThrowPopupState{Kind=ThrowPopupKind.SkillPicker,SkillSelection=request,
                Title=request.Kind==ThrowSelectionKind.Measured?"Prepare which item?":request.Kind==ThrowSelectionKind.Driving?"Drive with which item?":"Step & recover (no equip)",
                SourceTileX=cell.X,SourceTileY=cell.Y};
            var seen=new HashSet<Entity>();
            void Add(Entity item)
            {
                if(item==null || !seen.Add(item))return;
                var world=CurrentZone.GetEntityCell(item);
                if(world!=null && !ThrowTrajectory.IsKnownOwner(world,item))return;
                if(request.Kind==ThrowSelectionKind.Recovery)
                {if(!ThrowingRules.CanRecover(PlayerEntity,item,CurrentZone,out _))return;}
                else if(!ThrowingRules.IsPhysical(item) || !HandlingService.CanThrow(PlayerEntity,item,out _)
                    || (item.GetPart<StackerPart>()?.StackCount??1)<=0
                    || request.Kind==ThrowSelectionKind.Driving && HandlingService.GetWeight(item)<8)return;
                popup.Options.Add(new ThrowPopupOption{Item=item,Label=ThrowChoiceName(item)
                    +(world==null?(item.GetPart<PhysicsPart>()?.Equipped==PlayerEntity?" (equipped)":""):$" [{world.X},{world.Y}]")});
            }
            if(request.Kind!=ThrowSelectionKind.Recovery)
            {
                var pack=PlayerEntity.GetPart<InventoryPart>();
                if(pack!=null){foreach(var item in pack.Objects)Add(item);foreach(var item in pack.EquippedItems.Values)Add(item);}
            }
            for(int y=cell.Y-1;y<=cell.Y+1;y++)for(int x=cell.X-1;x<=cell.X+1;x++)
            {
                if(request.Kind!=ThrowSelectionKind.Recovery && Math.Abs(x-cell.X)+Math.Abs(y-cell.Y)>1)continue;
                var source=CurrentZone.GetCell(x,y,cell.Level);if(source==null || !source.IsVisible || !source.Explored)continue;
                foreach(var item in source.Objects)Add(item);
            }
            if (popup.Options.Count == 0)
            {
                MessageLog.Add(request.Kind == ThrowSelectionKind.Recovery
                    ? "No recovery here. You need a clear adjacent space with an item you threw. Try ordinary pickup or throw from the ground."
                    : "No accessible physical item meets this throw's requirements.");
                return true;
            }
            _throwPopup=popup;OpenThrowPopup();return true;
        }

        void ExecuteThrowSkillSelection()
        {
            var popup=_throwPopup;var item=popup.Options[popup.CursorIndex].Item;var request=popup.SkillSelection;
            ClearThrowPopupTiles();ExitCenteredPopupOverlayViewToGameplay();_throwPopup=null;_inputState=InputState.Normal;
            if(request.Kind==ThrowSelectionKind.Recovery)
            {
                var result=ThrowingRules.Recover(PlayerEntity,item,CurrentZone);
                if(!string.IsNullOrEmpty(result.Reason))MessageLog.Add(result.Reason);
                if(result.Committed){HoldThrowAction();EndTurnAndProcess();SyncHotbarState();}
                return;
            }
            if(BeginThrowTargeting(item,ThrowOriginKind.Skill,popup.SourceTileX,popup.SourceTileY,true))
            {
                _pendingThrowTarget.Mode=request.Kind==ThrowSelectionKind.Measured?ThrowMode.Measured:ThrowMode.Driving;
                RefreshThrowPreview(true);
            }
        }

        void ToggleThrowAim()
        {
            if(_pendingThrowTarget==null || IsMeasuredFollowup)return;
            _pendingThrowTarget.GroundAim=!_pendingThrowTarget.GroundAim;RefreshThrowPreview(true);
        }
        void ToggleThrowFocus()
        {
            if(_pendingThrowTarget==null)return;
            if(!ThrowingRules.CanFocus(PlayerEntity,_pendingThrowTarget.Item))
            {MessageLog.Add("Focused Splash needs its skill and a tonic payload.");return;}
            _pendingThrowTarget.Focused=!_pendingThrowTarget.Focused;RefreshThrowPreview(true);
        }
        private string ThrowChoiceName(Entity item)
        {
            var physical = item.GetPart<PhysicsPart>();
            return PlayerEntity != null && (physical?.InInventory == PlayerEntity || physical?.Equipped == PlayerEntity)
                ? StorageLabels.ChoiceName(item) : item.GetDisplayName();
        }

        void RefreshThrowPreview(bool force=false)
        {
            if(_pendingThrowTarget==null || CurrentZone==null || !_worldCursorState.Active || _worldCursorState.Mode!=WorldCursorMode.ThrowTarget)return;
            if(IsMeasuredFollowup && !RefreshMeasuredFollowup())return;
            int tick = TurnManager?.TickCount ?? 0;
            var state = _pendingThrowTarget;
            // Contents, stack size and personal labels can change without a map edit.
            string itemName = ThrowChoiceName(state.Item);
            if (!force && state.PreviewItemName == itemName && _throwPreviewVersion == CurrentZone.EntityVersion && _throwPreviewTick == tick
                && _worldCursorState.ThrowPreview?.IsCurrent(CurrentZone, PlayerEntity, _worldCursorState.X, _worldCursorState.Y) == true)
                return;
            state.PreviewItemName = itemName;
            if(!IsMeasuredFollowup)
                state.Intent=state.GroundAim?ThrowIntent.Ground(_worldCursorState.X,_worldCursorState.Y)
                    :ThrowTrajectory.ResolveIntent(CurrentZone,PlayerEntity,_worldCursorState.X,_worldCursorState.Y,true);
            var preview=ThrowPreview.Build(CurrentZone,PlayerEntity,state.Item,state.Intent,_worldCursorState.MaxRange??0,state.Focused,state.Mode==ThrowMode.Driving,state.Mode==ThrowMode.Measured);
            _throwPreviewVersion = CurrentZone.EntityVersion;
            _throwPreviewTick = tick;
            // Use the disclosed intent from the preview. The aiming cell can hold
            // several objects, and the first contact can be somewhere else.
            var intent = preview.Trace.Intent;
            var cell = CurrentZone.GetCell(intent.X, intent.Y, CurrentZone.LevelOf(PlayerEntity));
            string heading = IsMeasuredFollowup ? "Ready: " : state.Mode == ThrowMode.Measured ? "Prepare: "
                : state.Mode == ThrowMode.Driving ? "Driving: " : "Throw: ";
            if(state.Launcher!=null) heading="Slingshot - ";
            heading += itemName;
            var details = new List<string>();
            if (!string.IsNullOrEmpty(preview.Condition)) details.Add(preview.Condition);
            details.Add(heading);
            if (IsMeasuredFollowup) details.Add("Item and target retained. Cancel to choose another target.");
            details.Add(state.Launcher!=null && SlingGearPart.Flask(state.Item)
                ? "Breaks on impact. Coats a direct hit and spills the rest." : preview.Outcome);
            if (state.Mode == ThrowMode.Measured || IsMeasuredFollowup)
                details.Add($"Prepared throw: +{ThrowingRules.MeasuredPenetrationBonus} penetration and cap against the selected target.");
            // The overlay carries the color key. Leave a complete cancel hint
            // in Focus instead of clipping a second copy on short sidebars.
            details.Add(NativeGamepadInput.ShowHints ? "A / RT: confirm | B: cancel" : "Enter: confirm | Esc: cancel");
            var focus = new LookSnapshot(intent.X, intent.Y, preview.AimLabel,
                IsMeasuredFollowup || state.Mode == ThrowMode.Measured ? ThrowPhaseText() : heading,
                details, intent.Target, cell);
            _worldCursorState.SetThrowPreview(state.GroundAim, state.Focused, preview, focus);
            ZoneRenderer?.SetLookSnapshot(focus);
            ZoneRenderer?.SetWorldCursorState(_worldCursorState,PlayerEntity);
        }

        bool ThrowControlsContainMouse()
            => _throwControlsRect.Contains(new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y));

        bool RenderThrowControls()
        {
            if(_inputState!=InputState.ThrowTargeting || _pendingThrowTarget==null || !isActiveAndEnabled)return false;
            var camera=Camera.main;var viewport=camera!=null?camera.pixelRect:new Rect(0,0,Screen.width*.7f,Screen.height*.8f);
            if(_throwControlStyle==null)
            {
                _throwControlStyle=new GUIStyle(GUIStyle.none){fontSize=14,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(5,5,4,4)};
                _throwControlStyle.normal.background=null;_throwControlStyle.hover.background=null;
                _throwControlStyle.active.background=null;_throwControlStyle.focused.background=null;
                _throwControlStyle.normal.textColor=_throwControlStyle.hover.textColor=new Color(.8f,.94f,.79f);
                _throwControlStyle.active.textColor=Color.white;
                _throwLegendStyle=new GUIStyle(GUI.skin.label){fontSize=12,alignment=TextAnchor.MiddleLeft};
                _throwLegendStyle.normal.textColor=new Color(.78f,.85f,.78f);
            }
            float width=Mathf.Min(viewport.width-12,640);
            bool measured=IsMeasuredFollowup || _pendingThrowTarget.Mode==ThrowMode.Measured;
            float extra=measured?24:0;
            _throwControlsRect=new Rect(viewport.x+6,Screen.height-viewport.y-82-extra,width,76+extra);
            ThrowPanel(_throwControlsRect,new Color(.025f,.055f,.05f,.97f),new Color(.22f,.38f,.3f));
            float contentY=_throwControlsRect.y+extra;
            if(measured)GUI.Label(new Rect(_throwControlsRect.x+8,_throwControlsRect.y+3,width-16,21),ThrowPhaseText(),_throwLegendStyle);
            bool pad=NativeGamepadInput.ShowHints;
            string aim=(_pendingThrowTarget.GroundAim?"Ground":"Body")+" ["+(pad?"Y":"Tab")+"]";
            float buttonWidth=Mathf.Min(180,(width-16)/3);
            bool ModeButton(Rect box,string label)
            {
                ThrowPanel(box,new Color(.05f,.12f,.10f),new Color(.38f,.68f,.48f));
                return GUI.Button(box,label,_throwControlStyle);
            }
            if(IsMeasuredFollowup)
                GUI.Label(new Rect(_throwControlsRect.x+8,contentY+3,width-16,25),"Item and target locked. Cancel to choose another target.",_throwLegendStyle);
            else if(ModeButton(new Rect(_throwControlsRect.x+4,contentY+3,buttonWidth,25),aim))ToggleThrowAim();
            bool focusable=ThrowingRules.CanFocus(PlayerEntity,_pendingThrowTarget.Item);
            if(focusable && ModeButton(new Rect(_throwControlsRect.x+8+buttonWidth,contentY+3,buttonWidth,25),
                (_pendingThrowTarget.Focused?"Focused":"Broad")+" ["+(pad?"LB":"F")+"]"))ToggleThrowFocus();
            GUI.Label(new Rect(_throwControlsRect.x+8,contentY+30,width-16,21),ThrowActionHint(pad),_throwLegendStyle);
            GUI.Label(new Rect(_throwControlsRect.x+8,contentY+51,width-16,21),
                "Cyan: route / splash | Yellow: rest | Red: contact | Magenta: push",_throwLegendStyle);
            return true;
        }
        static void ThrowPanel(Rect box,Color fill,Color border)
        {
            var old=GUI.color;GUI.color=border;GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=fill;GUI.DrawTexture(new Rect(box.x+1,box.y+1,box.width-2,box.height-2),Texture2D.whiteTexture);GUI.color=old;
        }

    }
}
