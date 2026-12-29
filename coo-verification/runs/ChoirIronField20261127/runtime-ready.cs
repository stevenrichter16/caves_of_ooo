var boot = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
return new { playing=EditorApplication.isPlaying, compiling=EditorApplication.isCompiling, current=boot?.CurrentZone?.ZoneID, player=boot?.PlayerEntity?.ID, hasFix=typeof(CavesOfOoo.Core.IDescribeUse).IsAssignableFrom(typeof(CavesOfOoo.Core.MineralPreparationPart)) };
