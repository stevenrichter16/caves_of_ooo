using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Pause-menu dispatch and its graphics submenu. The host suppresses gameplay
    /// input while IsOpen. Return/A confirms; arrows/Dpad navigate; Escape/B backs
    /// out one page; Tab/Start closes. Presentation choices never consume a turn.
    /// Rendering and mouse hit-testing use the existing PauseMenuUI popup camera.
    /// </summary>
    public sealed class PauseMenuController
    {
        public const int SaveIndex = 0;
        public const int LoadIndex = 1;
        public const int ControlsIndex = 2;
        public const int GraphicsIndex = 3;
        public const int AudioIndex = 4;
        public const int QuitIndex = 5;
        public const int ItemCount = 6;
        public const int MusicVolumeIndex = 0, AmbienceVolumeIndex = 1, SfxVolumeIndex = 2, AudioCreditsIndex = 3, AudioBackIndex = 4;
        public const int AudioItemCount = 5;
        public const int WorldPresentationIndex = 0;
        public const int Previous3DIndex = 1;
        public const int PreviousSpritesIndex = 2;
        public const int HandheldPresetIndex = 3;
        public const int FullPresetIndex = 4;
        public const int WorldResolutionIndex = 5;
        public const int WorldShadowsIndex = 6;
        public const int WorldDetailIndex = 7;
        public const int SpellEffectsIndex = 8;
        public const int PlatformArtIndex = 9;
        public const int HoneyBankIndex = 10;
        public const int GrovelandsIndex = 11;
        public const int BeatingIndex = 12;
        public const int ItemIconsIndex = 13;
        public const int GraphicsBackIndex = 14;
        public const int GraphicsItemCount = 15;
        private static readonly float[] ResolutionChoices = { 1f, .75f, .5f };
        private static readonly string[] MainLabels = { "Save game", "Load game", "Controls", "Graphics", "Audio", "Quit" };

        /// <summary>Invoked by the Controls entry (host wires this to
        /// the ControlsReference help dump).</summary>
        public Action ShowControls;

        /// <summary>Invoked by the Quit entry (host wires this to
        /// Application.Quit; no-ops in the editor by Unity contract).</summary>
        public Action RequestQuit;

        /// <summary>Apply the runtime mode to the explicit presentation owner.
        /// An unbound menu cannot change or persist the presentation mode.</summary>
        public Action WorldPresentationChanged;

        public KeyCode OpenCloseKey = KeyCode.Tab;
        /// <summary>ALPHA onboarding: Escape aliases open/close. This
        /// RESPECTS the project's Esc-closes-the-active-modal
        /// convention (see class docstring) and adds the industry-
        /// standard Esc-opens-the-menu gesture in normal play.</summary>
        public KeyCode AltOpenCloseKey = KeyCode.Escape;
        public KeyCode ConfirmKey = KeyCode.Return;
        public KeyCode UpKey = KeyCode.UpArrow;
        public KeyCode DownKey = KeyCode.DownArrow;

        public bool IsOpen { get; private set; }
        public int SelectedIndex { get; private set; }
        /// <summary>True only while the graphics page of the open menu is active.</summary>
        public bool IsGraphicsOpen { get; private set; }
        public bool IsAudioOpen { get; private set; }
        /// <summary>Navigation and rendering bounds for the active menu page.</summary>
        public int VisibleItemCount => IsGraphicsOpen ? GraphicsItemCount : IsAudioOpen ? AudioItemCount : ItemCount;
        /// <summary>Changes when the page, open state or a chosen preference changes.
        /// Selection changes are exposed separately through SelectedIndex.</summary>
        public int ViewRevision { get; private set; }

        public void Open()
        {
            IsOpen = true;
            IsGraphicsOpen = false;
            IsAudioOpen = false;
            SelectedIndex = SaveIndex;
            ViewRevision++;
        }

        public void Close()
        {
            IsOpen = false;
            IsGraphicsOpen = false;
            IsAudioOpen = false;
            ViewRevision++;
        }

        /// <summary>Escape/B returns from graphics to its main-menu entry;
        /// on the main menu it closes. No preference or gameplay action occurs.</summary>
        public void Back()
        {
            if (!IsOpen) return;
            if (IsAudioOpen)
            {IsAudioOpen=false;SelectedIndex=AudioIndex;ViewRevision++;return;}
            if (!IsGraphicsOpen) { Close(); return; }
            IsGraphicsOpen = false;
            SelectedIndex = GraphicsIndex;
            ViewRevision++;
        }

        /// <summary>Current row text including the effective preference value;
        /// returns an empty string for indices outside the active page.</summary>
        public string GetItemLabel(int index)
        {
            if (index < 0 || index >= VisibleItemCount) return string.Empty;
            if (IsAudioOpen)
            {
                switch(index)
                {
                    case MusicVolumeIndex:return "Music: "+Mathf.RoundToInt(WorldAudioSettings.MusicVolume*100)+"%";
                    case AmbienceVolumeIndex:return "Ambience: "+Mathf.RoundToInt(WorldAudioSettings.AmbienceVolume*100)+"%";
                    case SfxVolumeIndex:return "Sound effects: "+Mathf.RoundToInt(WorldAudioSettings.SfxVolume*100)+"%";
                    case AudioCreditsIndex:return "Audio credits";
                    default:return "Back";
                }
            }
            if (!IsGraphicsOpen) return MainLabels[index];
            bool flat = WorldPresentationSettings.Mode == WorldPresentationMode.Flat16x24;
            switch (index)
            {
                case WorldPresentationIndex: return flat ? "World view: 16x24" : "World view: Previous";
                case Previous3DIndex: return "Previous 3D: " + (Village3DSettings.Enabled ? "On" : "Off");
                case PreviousSpritesIndex: return "Previous sprites: " + (WorldPresentationSettings.LegacySpritesEnabled ? "On" : "Off");
                case HandheldPresetIndex: return "Handheld preset";
                case FullPresetIndex: return "Full preset";
                case WorldResolutionIndex: return (flat ? "Previous res: " : "World resolution: ") + Mathf.RoundToInt(Village3DSettings.WorldResolutionScale * 100) + "%";
                case WorldShadowsIndex: return (flat ? "Previous shadows: " : "World shadows: ") + (Village3DSettings.ShadowsEnabled ? "On" : "Off");
                case WorldDetailIndex: return (flat ? "Previous detail: " : "World detail: ") + (Village3DSettings.LowDetail ? "Low" : "Full");
                case SpellEffectsIndex: return "Spell effects: " + SpellFxSettings.Mode;
                case PlatformArtIndex: return ArchwayArt.PlatformSetting switch
                {
                    PlatformArtMode.Polished => "Platforms: Polished",
                    PlatformArtMode.Native => "Platforms: Native 16x48",
                    PlatformArtMode.Pastoral => "Platforms: Pastoral",
                    PlatformArtMode.PastoralForms => "Platforms: Pastoral II",
                    _ => "Platforms: Original"
                };
                case HoneyBankIndex: return "Honey Bank: " + ArchwayArt.HoneyLabel;
                case GrovelandsIndex: return "Grovelands: " + (PeatWorksPalette.PolishedGrove ? "Polished" : "Original");
                case BeatingIndex: return "The Beating: " + (BeatingRelief.Polished ? "Polished" : "Original");
                case ItemIconsIndex: return "Item icons: " + (InventoryIconSettings.Enabled ? "On" : "Off");
                default: return "Back";
            }
        }

        /// <summary>
        /// Test-only setter for the selection — production code uses
        /// keyboard navigation or <see cref="HoverSelect"/>. Public
        /// (rather than internal) because the test assembly doesn't
        /// have InternalsVisibleTo configured.
        /// </summary>
        public void MoveSelectionForTest(int index)
        {
            if (index >= 0 && index < VisibleItemCount)
                SelectedIndex = index;
        }

        /// <summary>
        /// Set selection without dispatching — for mouse hover. No-op
        /// when closed or when the index is out of range.
        /// </summary>
        public void HoverSelect(int index)
        {
            if (!IsOpen) return;
            if (index < 0 || index >= VisibleItemCount) return;
            SelectedIndex = index;
        }

        /// <summary>
        /// Confirm a selection at <paramref name="index"/> — used by
        /// the UI layer for mouse clicks. Same dispatch path as Tick's
        /// Enter handler.
        /// </summary>
        public void ClickSelect(int index, ISaveLoadService service, Action<string> log)
        {
            if (!IsOpen) return;
            if (index < 0 || index >= VisibleItemCount) return;
            SelectedIndex = index;
            DispatchSelection(service, log);
        }

        /// <summary>
        /// Run one polling tick. Returns true when input was consumed
        /// (host should short-circuit subsequent bindings).
        /// </summary>
        public bool Tick(IInputProbe input, ISaveLoadService service, Action<string> log)
        {
            // Closed → only the open/close key (default Tab) is meaningful.
            if (!IsOpen)
            {
                if (input.GetKeyDown(OpenCloseKey) || input.GetKeyDown(AltOpenCloseKey))
                {
                    Open();
                    return true;
                }
                return false;
            }

            if (input.GetKeyDown(OpenCloseKey))
            {
                Close();
                return true;
            }
            if (input.GetKeyDown(AltOpenCloseKey))
            {
                Back();
                return true;
            }

            if (input.GetKeyDown(UpKey))
            {
                if (SelectedIndex > 0) SelectedIndex--;
                return true;
            }

            if (input.GetKeyDown(DownKey))
            {
                if (SelectedIndex < VisibleItemCount - 1) SelectedIndex++;
                return true;
            }

            if (IsGraphicsOpen && (SelectedIndex <= PreviousSpritesIndex
                || (SelectedIndex >= WorldResolutionIndex && SelectedIndex <= ItemIconsIndex)))
            {
                if (input.GetKeyDown(KeyCode.LeftArrow)) { ChangeGraphics(-1); return true; }
                if (input.GetKeyDown(KeyCode.RightArrow)) { ChangeGraphics(1); return true; }
            }
            if(IsAudioOpen&&SelectedIndex<=SfxVolumeIndex)
            {
                if(input.GetKeyDown(KeyCode.LeftArrow)){ChangeAudio(-1);return true;}
                if(input.GetKeyDown(KeyCode.RightArrow)){ChangeAudio(1);return true;}
            }

            if (input.GetKeyDown(ConfirmKey))
            {
                DispatchSelection(service, log);
                return true;
            }

            return false;
        }

        // ---- Dispatch ----

        private void DispatchSelection(ISaveLoadService service, Action<string> log)
        {
            if(IsAudioOpen)
            {
                if(SelectedIndex==AudioBackIndex)Back();
                else if(SelectedIndex==AudioCreditsIndex)
                {
                    var credits=Resources.Load<TextAsset>("Audio/World/CREDITS");
                    var places=Resources.Load<TextAsset>("Audio/World/PLACES-CREDITS");
                    string text=credits!=null?credits.text:"";
                    if(places!=null)text+=(text.Length>0?"\n\n":"")+places.text;
                    var atmosphere=Resources.Load<TextAsset>("Audio/World/ATMOSPHERIC-CREDITS");
                    if(atmosphere!=null)text+=(text.Length>0?"\n\n":"")+atmosphere.text;
                    var utility=Resources.Load<TextAsset>("Audio/World/UTILITY-CREDITS");
                    if(utility!=null)text+=(text.Length>0?"\n\n":"")+utility.text;
                    var regional=Resources.Load<TextAsset>("Audio/World/REGIONAL-MUSIC-CREDITS");
                    if(regional!=null)text+=(text.Length>0?"\n\n":"")+regional.text;
                    MessageLog.AddAnnouncement(text.Length>0?text:"Audio credits are unavailable.");
                    Close();
                }
                else ChangeAudio(1);
                return;
            }
            if (IsGraphicsOpen)
            {
                if (SelectedIndex == GraphicsBackIndex) Back();
                else ChangeGraphics(1);
                return;
            }
            switch (SelectedIndex)
            {
                case AudioIndex:
                    IsAudioOpen=true;SelectedIndex=MusicVolumeIndex;ViewRevision++;break;
                case GraphicsIndex:
                    IsGraphicsOpen = true;
                    SelectedIndex = WorldPresentationIndex;
                    ViewRevision++;
                    break;

                case ControlsIndex:
                    Close();
                    ShowControls?.Invoke();
                    break;

                case QuitIndex:
                    Close();
                    RequestQuit?.Invoke();
                    break;

                case SaveIndex:
                    bool saveOk = service != null && service.QuickSave();
                    log?.Invoke(saveOk ? "Game saved." : "Save failed — see console.");
                    Close();
                    break;

                case LoadIndex:
                    if (service == null || !service.HasQuickSave())
                    {
                        log?.Invoke("No save to load.");
                        // Stay open so the player can pick Save instead.
                        return;
                    }
                    bool loadOk = service.QuickLoad();
                    log?.Invoke(loadOk ? "Game loaded." : "Load failed — save may be corrupted.");
                    Close();
                    break;
            }
        }

        private void ChangeAudio(int direction)
        {
            switch(SelectedIndex)
            {
                case MusicVolumeIndex:WorldAudioSettings.MusicVolume=Mathf.Round((WorldAudioSettings.MusicVolume+direction*.1f)*100)/100;break;
                case AmbienceVolumeIndex:WorldAudioSettings.AmbienceVolume=Mathf.Round((WorldAudioSettings.AmbienceVolume+direction*.1f)*100)/100;break;
                case SfxVolumeIndex:WorldAudioSettings.SfxVolume=Mathf.Round((WorldAudioSettings.SfxVolume+direction*.1f)*100)/100;break;
                default:return;
            }
            WorldAudioSettings.Save();ViewRevision++;
        }

        private void ChangeGraphics(int direction)
        {
            switch (SelectedIndex)
            {
                case PlatformArtIndex:
                    ArchwayArt.CyclePlatforms(direction);
                    ZoneRenderHooks.MarkFullDirty("Platforms.Preview");
                    ViewRevision++;
                    return;
                case HoneyBankIndex:
                    ArchwayArt.CycleHoneyStyle(direction);
                    ZoneRenderHooks.MarkFullDirty("HoneyBank.Preview");
                    ViewRevision++;
                    return;
                case GrovelandsIndex:
                    PeatWorksPalette.PolishedGrove = !PeatWorksPalette.PolishedGrove;
                    ZoneRenderHooks.MarkFullDirty("Grovelands.Preview");
                    ViewRevision++;
                    return;
                case BeatingIndex:
                    BeatingRelief.Polished = !BeatingRelief.Polished;
                    ZoneRenderHooks.MarkFullDirty("Beating.Preview");
                    ViewRevision++;
                    return;
                case ItemIconsIndex:
                    InventoryIconSettings.Enabled = !InventoryIconSettings.Enabled;
                    InventoryIconSettings.Save();
                    ViewRevision++;
                    return;
                case WorldPresentationIndex:
                    if (WorldPresentationSettings.Toggle(WorldPresentationChanged)) ViewRevision++;
                    return;
                case Previous3DIndex:
                    if (WorldPresentationChanged == null) return;
                    bool previous3D = Village3DSettings.Enabled;
                    Village3DSettings.Enabled = !previous3D;
                    try { WorldPresentationChanged(); }
                    catch { Village3DSettings.Enabled = previous3D; throw; }
                    Village3DSettings.Save();
                    ViewRevision++;
                    return;
                case PreviousSpritesIndex:
                    if (WorldPresentationChanged == null) return;
                    bool previousSprites = WorldPresentationSettings.LegacySpritesEnabled;
                    WorldPresentationSettings.LegacySpritesEnabled = !previousSprites;
                    try { WorldPresentationChanged(); }
                    catch { WorldPresentationSettings.LegacySpritesEnabled = previousSprites; throw; }
                    WorldPresentationSettings.SaveLegacySprites();
                    ViewRevision++;
                    return;
                case HandheldPresetIndex:
                case FullPresetIndex:
                    bool handheld = SelectedIndex == HandheldPresetIndex;
                    Village3DSettings.LowDetail = handheld;
                    Village3DSettings.WorldResolutionScale = handheld ? .75f : 1f;
                    Village3DSettings.ShadowsEnabled = !handheld;
                    SpellFxSettings.Mode = handheld ? SpellFxMode.Reduced : SpellFxMode.Full;
                    break;
                case WorldResolutionIndex:
                    int current = 0;
                    for (int i = 0; i < ResolutionChoices.Length; i++)
                        if (Mathf.Approximately(Village3DSettings.WorldResolutionScale, ResolutionChoices[i]))
                            current = i;
                    Village3DSettings.WorldResolutionScale = ResolutionChoices[(current + direction + ResolutionChoices.Length) % ResolutionChoices.Length];
                    break;
                case WorldShadowsIndex:
                    Village3DSettings.ShadowsEnabled = !Village3DSettings.ShadowsEnabled;
                    break;
                case WorldDetailIndex:
                    // The menu's detail choice is independent even for legacy
                    // preferences that previously linked resolution and shadows.
                    float resolution = Village3DSettings.WorldResolutionScale;
                    bool shadows = Village3DSettings.ShadowsEnabled;
                    Village3DSettings.LowDetail = !Village3DSettings.LowDetail;
                    Village3DSettings.WorldResolutionScale = resolution;
                    Village3DSettings.ShadowsEnabled = shadows;
                    break;
                case SpellEffectsIndex:
                    int mode = Mathf.Clamp((int)SpellFxSettings.Mode, 0, 2);
                    SpellFxSettings.Mode = (SpellFxMode)((mode - direction + 3) % 3);
                    break;
                default:
                    return;
            }
            Village3DSettings.Save();
            SpellFxSettings.Save();
            ViewRevision++;
        }
    }
}
