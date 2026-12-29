return EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode ? ""
    : typeof(CavesOfOoo.Core.CollectorBarterPart).Assembly.ManifestModule.ModuleVersionId.ToString();
