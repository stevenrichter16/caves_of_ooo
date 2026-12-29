var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.InventoryUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var pop=ui.GetType().GetField("_itemActionPopup",f).GetValue(ui);
if(pop==null)return new{picker=false};
var parts=pop.GetType().GetField("BodyParts",f).GetValue(pop) as System.Collections.IEnumerable;
return new{picker=(bool)pop.GetType().GetField("InBodyPartPicker",f).GetValue(pop),cursor=(int)pop.GetType().GetField("BodyPartCursor",f).GetValue(pop),choices=parts?.Cast<object>().Select(p=>p.ToString()).ToArray()};
