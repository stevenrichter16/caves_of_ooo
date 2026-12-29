return CavesOfOoo.Diagnostics.Diag.Snapshot(2048).Where(e=>e.Category=="gas"&&e.Kind=="DirectedCloudMoved").TakeLast(8).ToArray();
