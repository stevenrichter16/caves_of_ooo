using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using UnityEngine;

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

        public void Dispose()
        {
            registry.Clear();
            foreach (var pair in previous) registry.Add(pair.Key, pair.Value);
            typeof(LiquidRegistry).GetField("_initialized", Fields).SetValue(null, initialized);
        }
    }
}
