var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.InventoryUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var pop=ui.GetType().GetField("_itemActionPopup",f).GetValue(ui);
var text=ui.GetComponentsInChildren<CavesOfOoo.Rendering.SkillScreenText>(false).Select(t=>t.Content).Where(t=>t.Length<65).TakeLast(18).ToArray();
return new { labels=text,picker=pop?.GetType().GetField("InBodyPartPicker",f).GetValue(pop), cursor=pop?.GetType().GetField("BodyPartCursor",f).GetValue(pop), confirm=ui.GetType().GetField("_displaceConfirm",f).GetValue(ui)!=null };
