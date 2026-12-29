return !EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode
   && typeof(CavesOfOoo.Core.IDescribeState).IsAssignableFrom(typeof(CavesOfOoo.Core.ContainerLoadPart));
