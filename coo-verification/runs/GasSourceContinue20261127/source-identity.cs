var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var effect=player.GetEffect<CavesOfOoo.Core.PoisonedByGasEffect>();
var zoneManager=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var brine=zoneManager.CachedZones["Overworld.15.8.0"];
var mire=brine.GetReadOnlyEntities().Single(e=>e.ID=="11384");
return new {current=input.CurrentZone.ZoneID, tick=input.TurnManager.TickCount, sourceId=effect?.DamageSource?.ID, actualMireId=mire.ID, sameMire=effect!=null&&System.Object.ReferenceEquals(effect.DamageSource,mire), samePatient=effect!=null&&System.Object.ReferenceEquals(effect.Owner,player), duration=effect?.Duration, damage=effect?.DamagePerTurn, hp=player.GetStatValue("Hitpoints")};
