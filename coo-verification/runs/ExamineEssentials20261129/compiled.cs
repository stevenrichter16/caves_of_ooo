return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=typeof(CavesOfOoo.Core.AnnouncementDocument).GetProperty("HasDetails")!=null,
    privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
