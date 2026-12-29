using System;
using System.Collections;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;

// Disposable player only. Run last, after the simulated crowd has finished.
// Unlike the direct strike probe, arrow input here pays the normal world turn.
public sealed partial class FrameStudy
{
    IEnumerator TurnStudy()
    {
        if (compare) yield break;
        var zone = input.CurrentZone;
        foreach (var actor in pack)
            if (actor != null && zone.GetEntityCell(actor) != null) zone.RemoveEntity(actor);

        foreach (var weapon in new[] { "Dagger", "LongSword" })
        {
            string label = weapon == "Dagger" ? "turn-dagger" : "turn-sword";
            var trial = BumpTurns(label, weapon);
            // A different revision may have different gear or terrain. Keep
            // the earlier samples usable even if this optional probe fails.
            while (true)
            {
                bool more;
                try { more = trial.MoveNext(); }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[FrameStudy] Skipped {label}: {ex.Message}");
                    break;
                }
                if (!more) break;
                yield return trial.Current;
            }
        }
    }

    IEnumerator BumpTurns(string label, string blueprint)
    {
        const int count = 5;
        var player = input.PlayerEntity;
        var zone = input.CurrentZone;
        var at = zone.GetEntityCell(player);
        Cell contact = null;
        Key direction = Key.None;
        foreach (var (dx, dy, key) in new[] { (1, 0, Key.RightArrow), (-1, 0, Key.LeftArrow),
            (0, 1, Key.DownArrow), (0, -1, Key.UpArrow) })
        {
            var candidate = zone.GetCell(at.X + dx, at.Y + dy);
            if (candidate == null || !candidate.IsVisible || candidate.BlocksMovement()) continue;
            contact = candidate;
            direction = key;
            break;
        }
        if (contact == null) throw new InvalidOperationException($"No clear cardinal cell near {at}");
        var bag = player.GetPart<InventoryPart>();
        // The opening kit already has a dagger. An extra copy can merge
        // into it, leaving the newly created object outside the inventory.
        var weapon = bag.GetAllEquipped().Find(item => item.BlueprintName == blueprint)
            ?? bag.Objects.Find(item => item.BlueprintName == blueprint);
        bool added = weapon == null;
        if (added) weapon = input.EntityFactory.CreateEntity(blueprint);
        var enemy = input.EntityFactory.CreateEntity("GinFrog");
        var rng = typeof(InputHandler).GetField("_combatRng", BindingFlags.NonPublic | BindingFlags.Instance);
        var previousRng = rng.GetValue(input);
        int strikes = 0, poses = 0;
        void Observe(Entity source, Entity recipient, Zone here)
        {
            if (source != player || recipient != enemy || here != zone) return;
            ++strikes;
            if (actors && actors.ActiveMeleeWeaponKey == blueprint) ++poses;
        }

        try
        {
            if (added && !bag.AddObject(weapon))
                throw new InvalidOperationException($"Could not carry {blueprint}, load {bag.GetCarriedWeight()}/{bag.MaxWeight}");
            if (!InventorySystem.IsEquipped(player, weapon))
            {
                var equip = InventorySystem.ExecuteCommand(new EquipCommand(weapon), player, zone);
                if (!equip.Success) throw new InvalidOperationException($"Equip {blueprint}: {equip.ErrorMessage}");
            }
            var hp = enemy.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 10000;
            if (!zone.AddEntity(enemy, contact.X, contact.Y))
                throw new InvalidOperationException("Cannot place opponent");
            enemy.GetPart<BrainPart>().SetPersonallyHostile(player, alertAllies: false);
            if (!FactionManager.IsHostile(player, enemy))
                throw new InvalidOperationException("Opponent protected by truce");

            rng.SetValue(input, new System.Random(65));
            EntityVisualHooks.AttackCallback += Observe;
            ZoneRenderHooks.MarkFullDirty("Study");
            int taps = 0;
            bool release = false;
            double due = 0;
            var sample = Study(label, 5.5);
            while (sample.MoveNext())
            {
                if (phase == label)
                {
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (due == 0) due = now + .1;
                    if (release) { Tap(Key.None); release = false; }
                    else if (taps < count && now >= due)
                    {
                        if (zone.GetEntityCell(player) != at || zone.GetEntityCell(enemy) != contact ||
                            !contact.IsVisible || !FactionManager.IsHostile(player, enemy)) break;
                        Tap(direction);
                        ++taps;
                        release = true;
                        due = now + 1;
                    }
                }
                yield return sample.Current;
            }
            if (phase == label) throw new InvalidOperationException("Opponent left contact");
            int paid = 0;
            for (int i = 1; i < n; i++)
                if (rows[i, 14 + (int)Section.AttackCore] > 0 && rows[i, 14 + (int)Section.Input] > 0
                    && rows[i, 14 + (int)Section.Turns] > 0 && rows[i, 2] > rows[i - 1, 2]) ++paid;
            string summary = $"[FrameStudy] {label}: inputs={taps} playerStrikes={strikes} weaponPoses={poses} paidFrames={paid}";
            if (strikes == count && poses == count && paid == count) Debug.Log(summary);
            else Debug.LogWarning(summary + " (incomplete)");
        }
        finally
        {
            phase = null;
            Tap(Key.None);
            EntityVisualHooks.AttackCallback -= Observe;
            rng.SetValue(input, previousRng);
            if (zone.GetEntityCell(enemy) != null) zone.RemoveEntity(enemy);
            if (InventorySystem.IsEquipped(player, weapon)) InventorySystem.UnequipItem(player, weapon);
            if (added && bag.Objects.Contains(weapon)) bag.RemoveObject(weapon);
        }
    }
}
