var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
return new { paused=EditorApplication.isPaused, frame=Time.frameCount, settings=CavesOfOoo.Rendering.SpellFxSettingsPanel.IsOpen,
    focus=Application.isFocused, inputEnabled=input?.isActiveAndEnabled,
    keyboard=UnityEngine.InputSystem.Keyboard.current?.name, pad=UnityEngine.InputSystem.Gamepad.current?.name,
    update=UnityEngine.InputSystem.InputSystem.settings.updateMode.ToString() };
