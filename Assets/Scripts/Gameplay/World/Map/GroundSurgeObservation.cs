using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Player-visible evidence from one surge. Other charged cells resolve in the
    /// same flood, so only follow steps the flood took from a fresh, visible spell seed.</summary>
    internal sealed class GroundSurgeObservation
    {
        private readonly Zone _zone;
        private readonly HashSet<int> _wave = new HashSet<int>();
        // Null denotes a direct wave seed. On a branch, remember the first conductor it crossed.
        private readonly Dictionary<int, string> _routes = new Dictionary<int, string>();
        private readonly List<DischargeWitness> _witnesses = new List<DischargeWitness>();

        internal GroundSurgeObservation(Zone zone, List<Point> line)
        {
            _zone = zone;
            foreach (var point in line)
            {
                if (!CellStatusReadout.IsDisclosedCell(zone, zone.GetCell(point.X, point.Y))) break;
                int key = point.Y * Zone.Width + point.X;
                _wave.Add(key);
                if (zone.TileState.Charge(point.X, point.Y) == 0) _routes.Add(key, null);
            }
        }

        internal void Spread(int from, int to, int x, int y)
        {
            // A tile that discharged in round one can be reached from a different seed
            // in round two. Its current incoming edge replaces the earlier one.
            _routes.Remove(to);
            if (!_routes.TryGetValue(from, out string first)) return;
            string medium = VisibleMedium(x, y, null);
            if (medium != null) _routes.Add(to, _wave.Contains(to) ? first : first ?? medium);
        }

        internal DischargeWitness Discharge(int x, int y, string coating)
        {
            int key = y * Zone.Width + x;
            if (!_routes.TryGetValue(key, out string first)) return null;
            if (_zone.TileState.Charge(x, y) == 0) _routes.Remove(key);
            string medium = VisibleMedium(x, y, coating);
            if (medium == null) return null;
            var witness = new DischargeWitness(first, medium);
            _witnesses.Add(witness);
            return witness;
        }

        private string VisibleMedium(int x, int y, string coating)
        {
            var cell = _zone.GetCell(x, y);
            if (!CellStatusReadout.IsDisclosedCell(_zone, cell)) return null;
            var layers = _zone.TileState.Get(x, y)?.Coatings;
            if (layers != null)
                foreach (var layer in layers)
                {
                    if (layer.Turns <= 0 || MorrowfastSceneRuntime.RiverCoatingBelowDeck(cell, layer)) continue;
                    if (coating == null ? TilePropagationSystem.ConductsCharge(LiquidRegistry.Get(layer.Id)) : layer.Id == coating)
                        return TileStateCatalog.DisplayName(layer.Id);
                }
            if (coating == null)
                foreach (var owner in cell.Occupants)
                    if (owner.GetPart<RenderPart>()?.Visible == true
                        && owner.GetPart<MaterialPart>()?.Conductivity >= TilePropagationSystem.ConductiveThreshold)
                        return "conductive ground";
            return null;
        }

        internal string Describe()
        {
            DischargeWitness best = null;
            foreach (var witness in _witnesses)
                if (best == null || witness.Priority > best.Priority) best = witness;
            return best?.Describe();
        }

        internal sealed class DischargeWitness
        {
            private readonly string _first, _medium;
            private string _creature;
            private bool _hurt;

            internal DischargeWitness(string first, string medium)
            {
                _first = first;
                _medium = medium;
            }

            internal void RecordContact(string name, int damage)
            {
                if (_creature != null && (_hurt || damage <= 0)) return;
                _creature = name;
                _hurt = damage > 0;
            }

            internal int Priority => (_hurt ? 6 : _creature != null ? 3 : 0)
                + (_first == null ? 0 : _first == _medium ? 1 : 2);

            internal string Describe()
            {
                string path = _first == null ? "Sparks flash in the " + _medium
                    : _first == _medium ? "Sparks spread through the " + _medium
                    : "Sparks spread through the " + _first + " into the " + _medium;
                if (_creature == null) return path + ". No creature is visibly struck there.";
                return path + (_hurt ? ", shocking " : ", reaching ") + _creature + ".";
            }
        }
    }
}
