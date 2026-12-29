var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.InventoryUI;
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var list=(System.Collections.Generic.List<CavesOfOoo.Core.InventoryScreenData.EquipmentSlot>)ui.GetType().GetField("_equipSlots",f).GetValue(ui);
return new {panel=ui.GetType().GetField("_panel",f).GetValue(ui),cursor=ui.GetType().GetField("_equipCursorIndex",f).GetValue(ui),slots=list.Select((slot,index)=>new{index,id=slot.EquippedItem?.ID,name=slot.ItemName,slot.GridX,slot.GridY}).ToArray()};
