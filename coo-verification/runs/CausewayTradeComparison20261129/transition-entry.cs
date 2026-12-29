var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var input=typeof(CavesOfOoo.Rendering.InputHandler);
var normal=input.GetMethod("HandleZoneTransition",f);
var core=input.GetMethod("CompleteZoneTransition",f);
if(normal==null || normal.GetParameters().Length!=1 || core==null || core.GetParameters().Length!=2)
    throw new InvalidOperationException("Ordinary and conditional travel entry points are not both compiled");
return new {normal=normal.GetParameters().Length,core=core.GetParameters().Length,editorPlaying=EditorApplication.isPlaying};
