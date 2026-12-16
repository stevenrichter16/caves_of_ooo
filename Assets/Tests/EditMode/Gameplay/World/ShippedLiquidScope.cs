using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using UnityEngine;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // A blueprints-only factory leaves the liquid registry dependent on test order.
    // Load the same definitions as GameBootstrap, then return the exact prior entries.
    internal sealed class ShippedLiquidScope : IDisposable
    {
        const BindingFlags Fields = BindingFlags.Static | BindingFlags.NonPublic;
        readonly Dictionary<string, LiquidDefinition> registry =
            (Dictionary<string, LiquidDefinition>)typeof(LiquidRegistry).GetField("_byId", Fields).GetValue(null);
        readonly Dictionary<string, LiquidDefinition> previous;
        readonly bool initialized = LiquidRegistry.IsInitialized;

        public ShippedLiquidScope()
        {
            previous = new Dictionary<string, LiquidDefinition>(registry);
            try
            {
                LiquidRegistry.InitializeFromJsonSources(
                    Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void CheckPoolLifetime(Zone zone, string blueprint, string liquid, bool destroy)
        {
            var pools = zone.GetAllEntities().Where(e => e.BlueprintName == blueprint).Take(2).ToArray();
            Assert.AreEqual(2, pools.Length);
            var removed = zone.GetEntityCell(pools[0]);
            var survivor = zone.GetEntityCell(pools[1]);
            Assert.AreNotSame(removed, survivor);

            // A real pool owns its layer immediately. Ticking cannot expire it.
            foreach (var cell in new[] { removed, survivor })
            {
                Assert.AreEqual(ZoneTileState.Permanent, zone.TileState.CoatingTurns(cell.X, cell.Y, liquid));
                Assert.IsFalse(zone.TileState.HasCoating(cell.X, cell.Y, "water"));
            }
            if (destroy) Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Damage(pools[0], 1000, null, zone));
            else Assert.True(zone.RemoveEntity(pools[0]));
            Assert.IsNull(zone.GetEntityCell(pools[0]));
            Assert.False(zone.TileState.HasCoating(removed.X, removed.Y, liquid));
            zone.TileState.Tick();
            Assert.AreEqual(ZoneTileState.Permanent, zone.TileState.CoatingTurns(survivor.X, survivor.Y, liquid));

            // Clear only the second coating to test its independent terrain renewal.
            Assert.True(zone.TileState.RemoveCoating(survivor.X, survivor.Y, liquid));
            Assert.False(zone.TileState.HasCoating(survivor.X, survivor.Y, liquid));
            for (int turn = 0; turn < 6; turn++)
            {
                ZoneTileStateSystem.SeedTerrainSources(zone);
                Assert.AreEqual(4, zone.TileState.CoatingTurns(survivor.X, survivor.Y, liquid));
                zone.TileState.Tick();
                Assert.AreEqual(3, zone.TileState.CoatingTurns(survivor.X, survivor.Y, liquid));
                Assert.False(zone.TileState.HasCoating(removed.X, removed.Y, liquid));
                Assert.False(zone.TileState.HasCoating(removed.X, removed.Y, "water"));
                Assert.False(zone.TileState.HasCoating(survivor.X, survivor.Y, "water"));
            }
            Assert.AreSame(survivor, zone.GetEntityCell(pools[1]));
        }

        public void Dispose()
        {
            registry.Clear();
            foreach (var pair in previous) registry.Add(pair.Key, pair.Value);
            typeof(LiquidRegistry).GetField("_initialized", Fields).SetValue(null, initialized);
        }
    }
}
