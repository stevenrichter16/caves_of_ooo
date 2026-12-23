// Private scripted camera only. Return every animated clock to its running
// position immediately after the frame. Never change a tile, rate or selection.
public sealed partial class SimulatorDriver
{
    readonly System.Collections.Generic.List<(UnityEngine.Tilemaps.Tilemap map,
        Vector3Int cell, float seconds)> sampledTiles = new();
    int matchedTiles;
    bool measuredTiles;

    void ScriptedCamera()
    {
        if (operation == null || !operation.matched || startFrame < 0 ||
            Time.frameCount - startFrame < 15 || !input.ZoneRenderer)
            return;
        ReturnClocks();
        var rng = UnityEngine.Random.state;
        int before = Tick;
        foreach (var map in UnityEngine.Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(
            FindObjectsSortMode.None))
        {
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                if (map.GetAnimationFrameCount(cell) <= 1) continue;
                sampledTiles.Add((map,cell,map.GetAnimationTime(cell)));
                map.SetAnimationFrame(cell,0);
            }
        }
        measuredTiles = true;
        matchedTiles = sampledTiles.Count;
        if (before != Tick || !rng.Equals(UnityEngine.Random.state))
            throw new Exception("Nonvisual state change");
    }

    void ReturnClocks()
    {
        foreach (var saved in sampledTiles)
            saved.map.SetAnimationTime(saved.cell,saved.seconds);
        sampledTiles.Clear();
    }
}

// Only generated, owned game settings. Never enumerate the user's preferences.
// Exact IEEE single bits are independent of the host locale or JSON precision.
public sealed partial class SimulatorDriver
{
    [Serializable] sealed class LocalSettings
    {
        public string launch;
        public int batch;
        public string[] keys;
    }

    void SettingsReceipt(Command c)
    {
        if (c.kind != "quit") return;
        var values = new System.Collections.Generic.List<string>();
        foreach (var suffix in new [] {"CrtEnabled","InventoryIcons","WorldPresentation",
            "SpriteEnvironmentEnabled","Fx.Mode","Village3D","Village3D.LowDetail","Village3D.Shadows"})
        {
            var name = "CavesOfOoo." + suffix;
            if (PlayerPrefs.HasKey(name))
                values.Add(name+"|i|"+PlayerPrefs.GetInt(name).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        foreach (var suffix in new [] {"Audio.Music","Audio.Ambience","Audio.Sfx","Fx.Speed",
            "Fx.Flash","Fx.Shake","Fx.SoundVolume","Village3D.WorldResolutionScale"})
        {
            var name = "CavesOfOoo." + suffix;
            if (PlayerPrefs.HasKey(name))
                values.Add(name+"|f|"+BitConverter.SingleToInt32Bits(PlayerPrefs.GetFloat(name))
                    .ToString("X8",System.Globalization.CultureInfo.InvariantCulture));
        }
        Write("local-settings.json",new LocalSettings { launch=launch,batch=c.batch,keys=values.ToArray() });
    }
}
