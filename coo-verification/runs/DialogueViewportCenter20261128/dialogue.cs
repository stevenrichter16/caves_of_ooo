var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new {open=input.DialogueUI.IsOpen,state=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",flags).GetValue(input).ToString(),text=CavesOfOoo.Core.ConversationManager.CurrentText,node=CavesOfOoo.Core.ConversationManager.CurrentNode?.ID,choices=CavesOfOoo.Core.ConversationManager.VisibleChoices.Select(c=>c.Text).ToArray(),last=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(3).ToArray()};
