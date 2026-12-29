var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var menu=input.WorldActionMenuUI;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var type=menu.GetType();
return new {open=menu.IsOpen,title=(string)type.GetMethod("BuildTitle",flags).Invoke(menu,null),
            lines=((System.Collections.Generic.List<string>)type.GetField("_statusLines",flags).GetValue(menu)).ToArray()};
