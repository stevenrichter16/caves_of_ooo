using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    // A sealed part can retain a historical field in the same slot and
    // under its original name without exposing it as mutable public state.
    // ReadPublicFields already resolves private fields by name.
    [AttributeUsage(AttributeTargets.Field, Inherited = false)]
    internal sealed class SavedSnapshotAttribute : Attribute { }

    public interface ISaveSerializable
    {
        void Save(SaveWriter writer);
        void Load(SaveReader reader);
    }

    public sealed class SaveWriter
    {
        public const int Magic = 0x304F4F43; // COO0
        // v3 → v4: added WorldMap.Visited[,] fog-of-war bitmap.
        // v4 → v5: added Zone.AmbientLevel (Felling W0.2) — ambient
        //   light became a property of the place, so it has to survive
        //   the zone that owns it. ReadHeader's check is strict
        //   equality, so this rejects every v4 save; accepted pre-1.0,
        //   and the Felling overhaul is a new-world change regardless
        //   (an old save carries the old noise-generated map).
        // v5 → v6: added Zone.UrquBleedLevel (Felling W1, cold-eye
        //   finding). Documented as mirroring AmbientLevel, and AmbientLevel
        //   persists — a field that silently reset to 0 on every load would
        //   be a data-loss trap the day W7 gives it a writer. Same pre-1.0
        //   acceptance as v4→v5.
        // v6 → v7: HearthPatchPart's public fields changed shape
        //   (RepLoss/WarDeclared deleted — the ledger became the war
        //   latch, W5 fix wave). ReadPublicFields cannot SKIP an
        //   unknown field name — ReadFieldValue's SkipValue path never
        //   consumes the value bytes — so a v6 save containing the
        //   catacomb floor would misalign the stream mid-load and fail
        //   on garbage. The strict gate turns a corrupt load into an
        //   honest rejection. (Close-out 🔴; the durable fix — a
        //   self-describing field format that CAN skip — is a v8
        //   project, noted in Docs/FELLING-W5-PLAN.md.)
        // Bumping is acceptable on a feature branch;
        // older saves will be rejected by ReadHeader's strict check.
        // v8: one authoritative skill rank; redundant SkillList cache removed.
        // User-approved clean break: older saves intentionally rejected.
        public const int FormatVersion = 8;
        // A zone with an upper floor has a second set of canonical Cell records.
        // Old worlds stay byte-compatible until a raised surface is generated.
        public const int UpperFormatVersion = 9;
        // Terrain and combat history are independent capabilities. Versions 8/9
        // stay readable and remain the output for sessions without any fights.
        internal const int CombatFormat = 10, UpperCombatFormat = 11;
        internal static bool HasUpper(int version) => version == UpperFormatVersion || version == UpperCombatFormat;
        internal static bool HasCombat(int version) => version == CombatFormat || version == UpperCombatFormat;
        internal int WireVersion { get; private set; } = UpperFormatVersion;

        private readonly BinaryWriter _writer;
        private readonly Dictionary<Entity, int> _entityTokens = new Dictionary<Entity, int>();
        private readonly List<Entity> _entityQueue = new List<Entity>();
        private int _nextEntityToken = 1;
        private int _bodyWriteIndex;

        // Writer-local diagnostic arm for exact-byte/throughput comparison.
        // Gameplay uses the default cached writer path; no process-global mode.
        internal bool UseLegacyFieldWriters { get; set; }

        public SaveWriter(Stream stream)
        {
            _writer = new BinaryWriter(stream);
        }

        public void WriteHeader(string gameVersion) => WriteHeader(gameVersion,false);

        internal void WriteHeader(string gameVersion,bool upper, bool combat = false)
        {
            WireVersion = combat ? (upper ? UpperCombatFormat : CombatFormat) : (upper ? UpperFormatVersion : FormatVersion);
            Write(Magic);
            Write(WireVersion);
            WriteString(gameVersion);
        }

        internal static int CheckValue(string name)
        {
            unchecked
            {
                int hash = 17;
                for (int i = 0; i < name.Length; i++)
                    hash = hash * 31 + name[i];
                return hash;
            }
        }

        public void WriteCheck(string name) => Write(CheckValue(name));

        // Extension payloads and pre-encoded immutable metadata; legacy bytes stay unchanged.
        internal void WriteBytes(byte[] bytes) => _writer.Write(bytes);

        public void Write(int value) => _writer.Write(value);
        public void Write(long value) => _writer.Write(value);
        public void Write(float value) => _writer.Write(value);
        public void Write(double value) => _writer.Write(value);
        public void Write(bool value) => _writer.Write(value);
        public void Write(char value) => _writer.Write(value);

        public void WriteString(string value)
        {
            _writer.Write(value != null);
            if (value != null)
                _writer.Write(value);
        }

        public void WriteGuid(Guid value) => WriteString(value.ToString("N"));

        public void WriteColor(Color color)
        {
            Write(color.r);
            Write(color.g);
            Write(color.b);
            Write(color.a);
        }

        public void WriteEntityReference(Entity entity)
        {
            if (entity == null)
            {
                Write(0);
                return;
            }

            if (!_entityTokens.TryGetValue(entity, out int token))
            {
                token = _nextEntityToken++;
                _entityTokens[entity] = token;
                _entityQueue.Add(entity);
            }

            Write(token);
        }

        public void WriteQueuedEntityBodies()
        {
            WriteCheck("EntityBodies.Begin");
            while (_bodyWriteIndex < _entityQueue.Count)
            {
                Entity entity = _entityQueue[_bodyWriteIndex++];
                Write(_entityTokens[entity]);
                SaveGraphSerializer.SaveEntityBody(entity, this);
            }
            Write(0);
            WriteCheck("EntityBodies.End");
        }
    }

    public sealed class SaveReader
    {
        private readonly BinaryReader _reader;
        private readonly Dictionary<int, Entity> _entityTokens = new Dictionary<int, Entity>();
        private readonly List<Entity> _loadedEntities = new List<Entity>();
        internal IReadOnlyList<Entity> LoadedEntities => _loadedEntities;

        public readonly EntityFactory Factory;
        public OverworldZoneManager ZoneManager { get; private set; }

        public SaveReader(Stream stream, EntityFactory factory)
        {
            _reader = new BinaryReader(stream);
            Factory = factory;
        }

        internal int WireVersion { get; private set; } = SaveWriter.UpperFormatVersion;

        internal int CombatCount;
        public void ReadHeader()
        {
            int magic = ReadInt();
            if (magic != SaveWriter.Magic)
                throw new InvalidDataException("Save file has an invalid magic header.");

            int version = ReadInt();
            if (version != SaveWriter.FormatVersion && version != SaveWriter.UpperFormatVersion && !SaveWriter.HasCombat(version))
                throw new InvalidDataException($"Unsupported save format version {version}.");
            WireVersion=version;

            ReadString();
        }

        public void ExpectCheck(string name)
        {
            if (ReadInt() != SaveWriter.CheckValue(name))
                throw new InvalidDataException($"Save section check failed: {name}.");
        }

        internal byte[] ReadBytesExactly(int count)
        {
            byte[] bytes = _reader.ReadBytes(count);
            if (bytes.Length != count) throw new EndOfStreamException("Truncated save byte payload.");
            return bytes;
        }

        public int ReadInt() => _reader.ReadInt32();
        public long ReadLong() => _reader.ReadInt64();
        public float ReadFloat() => _reader.ReadSingle();
        public double ReadDouble() => _reader.ReadDouble();
        public bool ReadBool() => _reader.ReadBoolean();
        public char ReadChar() => _reader.ReadChar();

        public string ReadString()
        {
            return _reader.ReadBoolean() ? _reader.ReadString() : null;
        }

        public Guid ReadGuid()
        {
            string value = ReadString();
            return string.IsNullOrEmpty(value) ? Guid.Empty : new Guid(value);
        }

        public Color ReadColor()
        {
            return new Color(ReadFloat(), ReadFloat(), ReadFloat(), ReadFloat());
        }

        public Entity ReadEntityReference()
        {
            int token = ReadInt();
            if (token == 0)
                return null;

            if (!_entityTokens.TryGetValue(token, out Entity entity))
            {
                entity = new Entity { ContentFactory = Factory };
                _entityTokens[token] = entity;
            }

            return entity;
        }

        /// <summary>Read a standalone token graph and complete both load-hook phases.</summary>
        public void ReadEntityBodies() => ReadEntityBodies(runLoadHooks: true);

        internal void ReadEntityBodies(bool runLoadHooks)
        {
            ExpectCheck("EntityBodies.Begin");
            while (true)
            {
                int token = ReadInt();
                if (token == 0)
                    break;

                if (!_entityTokens.TryGetValue(token, out Entity entity))
                {
                    entity = new Entity { ContentFactory = Factory };
                    _entityTokens[token] = entity;
                }

                SaveGraphSerializer.LoadEntityBody(entity, this);
                _loadedEntities.Add(entity);
            }
            ExpectCheck("EntityBodies.End");
            if (runLoadHooks) RunLoadHooks();
        }

        // Session loading calls this only after all parser and section checks pass.
        internal void RunLoadHooks()
        {
            // Token graphs have passed EntityBodies.End; sessions additionally
            // finish their footer and saved-plan validation before arriving here.
            // Reserve the whole decoded graph before any hook can create items.
            // Doing this during body reads would mutate QuickLoad's live factory
            // even if a later parser check rejected the save.
            if (Factory != null)
                for (int i = 0; i < _loadedEntities.Count; i++)
                    Factory.ReserveLoadedIdentity(_loadedEntities[i].ID);

            for (int i = 0; i < _loadedEntities.Count; i++)
            {
                CuttingToolPart.UpgradeLoadedDefinition(_loadedEntities[i],Factory);
                AnvilWorkPart.UpgradeLoadedDefinition(_loadedEntities[i], Factory);
                HearthGlowPart.UpgradeLoadedDefinition(_loadedEntities[i], Factory);
                HearthRestPart.UpgradeFieldFire(_loadedEntities[i], Factory);
                var parts = _loadedEntities[i].Parts;
                for (int p = 0; p < parts.Count; p++)
                    parts[p].OnAfterLoad(this);

                var effects = _loadedEntities[i].GetPart<StatusEffectsPart>()?.GetAllEffects();
                if (effects != null)
                {
                    for (int e = 0; e < effects.Count; e++)
                        effects[e].OnAfterLoad(this);
                }
            }

            for (int i = 0; i < _loadedEntities.Count; i++)
            {
                var parts = _loadedEntities[i].Parts;
                for (int p = 0; p < parts.Count; p++)
                    parts[p].FinalizeLoad(this);

                var effects = _loadedEntities[i].GetPart<StatusEffectsPart>()?.GetAllEffects();
                if (effects != null)
                {
                    for (int e = 0; e < effects.Count; e++)
                        effects[e].FinalizeLoad(this);
                }
            }
        }

        public void SetZoneManager(OverworldZoneManager zoneManager)
        {
            ZoneManager = zoneManager;
        }

        public Zone FindZone(string zoneID)
        {
            if (string.IsNullOrEmpty(zoneID) || ZoneManager == null)
                return null;
            ZoneManager.CachedZones.TryGetValue(zoneID, out Zone zone);
            return zone;
        }
    }

    [Serializable]
    public class SaveGameInfo
    {
        public int SaveVersion;
        public string GameVersion;
        public string GameID;
        public string PlayerName;
        public string PlayerDisplayName;
        public int PlayerLevel;
        public string ActiveZoneID;
        public string ActiveZoneDisplayLabel;
        public int Turn;
        public string SaveTimestampUtc;
        public string HPSummary;
        public string Glyph;
        public string Color;
    }

    public sealed class GameSessionState
    {
        public int SaveVersion = SaveWriter.FormatVersion;
        public string GameID;
        public string GameVersion;
        public int WorldSeed;
        public string ActiveZoneID;
        public Entity Player;
        public Entity World;
        public OverworldZoneManager ZoneManager;
        public TurnManager TurnManager;
        public int SelectedHotbarSlot;

        public static GameSessionState Capture(
            string gameID,
            string gameVersion,
            OverworldZoneManager zoneManager,
            TurnManager turnManager,
            Entity player,
            int selectedHotbarSlot = 0,
            Entity world = null)
        {
            return new GameSessionState
            {
                GameID = string.IsNullOrEmpty(gameID) ? Guid.NewGuid().ToString("N") : gameID,
                GameVersion = gameVersion ?? Application.version,
                WorldSeed = zoneManager != null ? zoneManager.WorldSeed : 0,
                ActiveZoneID = zoneManager?.ActiveZone?.ZoneID,
                Player = player,
                World = world,
                ZoneManager = zoneManager,
                TurnManager = turnManager,
                SelectedHotbarSlot = selectedHotbarSlot
            };
        }

        public void Save(SaveWriter writer)
        {
            World = LocalPeople.BindForSave(ZoneManager, World);
            World = LairStacks.BindForSave(ZoneManager, World);
            World = SpreadRareEncounterPlan.BindForSave(ZoneManager, World);
            World = SpreadWayhousePlan.BindForSave(ZoneManager, World);
            World = SpreadExplorationPlan.BindForSave(ZoneManager, World);
            World = PeatWorksMap.BindForSave(ZoneManager, World);
            HouseDramaRuntime.BindForSave(World, ZoneManager);
            WorldClock.SaveCalendar(TurnManager, World ?? Player);
            bool upper=false;
            if (ZoneManager!=null)
                foreach (var zone in ZoneManager.CachedZones.Values)
                    if (zone.UpperLayout!=null) { upper=true; break; }
            writer.WriteHeader(GameVersion, upper, CombatHistory.Count > 0);
            SaveVersion = writer.WireVersion;
            writer.WriteCheck("GameSession.Begin");
            writer.Write(writer.WireVersion);
            writer.WriteString(GameID);
            writer.WriteString(GameVersion);
            writer.Write(WorldSeed);
            writer.WriteString(ActiveZoneID);
            writer.Write(SelectedHotbarSlot);

            writer.WriteCheck("Player");
            writer.WriteEntityReference(Player);

            writer.WriteCheck("World");
            writer.WriteEntityReference(World);

            writer.WriteCheck("ZoneManager");
            SaveGraphSerializer.SaveOverworldZoneManager(ZoneManager, writer);

            writer.WriteCheck("TurnManager");
            SaveGraphSerializer.SaveTurnManager(TurnManager, writer);

            writer.WriteCheck("MessageLog");
            SaveGraphSerializer.SaveMessageLog(writer);
            if (SaveWriter.HasCombat(writer.WireVersion)) CombatHistory.Write(writer);

            writer.WriteCheck("PlayerReputation");
            SaveGraphSerializer.SavePlayerReputation(writer);

            writer.WriteQueuedEntityBodies();
            SessionTileStateSerializer.Write(ZoneManager, writer);
            writer.WriteCheck("GameSession.End");
        }

        public static GameSessionState Load(SaveReader reader)
        {
            reader.ReadHeader();
            reader.ExpectCheck("GameSession.Begin");

            var state = new GameSessionState();
            state.SaveVersion = reader.ReadInt();
            if(state.SaveVersion != reader.WireVersion)
                throw new InvalidDataException("Session save version differs from header.");
            state.GameID = reader.ReadString();
            state.GameVersion = reader.ReadString();
            state.WorldSeed = reader.ReadInt();
            state.ActiveZoneID = reader.ReadString();
            state.SelectedHotbarSlot = reader.ReadInt();

            reader.ExpectCheck("Player");
            state.Player = reader.ReadEntityReference();

            reader.ExpectCheck("World");
            state.World = reader.ReadEntityReference();

            reader.ExpectCheck("ZoneManager");
            state.ZoneManager = SaveGraphSerializer.LoadOverworldZoneManager(reader, activate: false);

            reader.ExpectCheck("TurnManager");
            state.TurnManager = SaveGraphSerializer.LoadTurnManager(reader, activate: false);

            reader.ExpectCheck("MessageLog");
            var messages = SaveGraphSerializer.ReadMessageLog(reader);
            var fights = SaveWriter.HasCombat(reader.WireVersion) ? CombatHistory.Read(reader) : null;

            reader.ExpectCheck("PlayerReputation");
            var reputation = SaveGraphSerializer.ReadPlayerReputation(reader);

            reader.ReadEntityBodies(runLoadHooks: false);
            // Body fields now exist. Every load hook observes the complete physical
            // index, while parser/rebuild failure still leaves the live session intact.
            if(state.ZoneManager?.CachedZones != null)
                foreach(var zone in state.ZoneManager.CachedZones.Values)
                {
                    // The first anchor pass uses forward references. Only now
                    // are blueprints available for foundation validation.
                    if (zone.UpperLayout!=null)
                        foreach (var deck in zone.UpperCells)
                        {
                            var ground=zone.GetCell(deck.X,deck.Y);
                            if (!ground.IsFoundation || Zone.DuneFoundation(ground) || Zone.FirebreakFoundation(ground)) continue;
                            foreach (var owner in ground.Objects)
                                if (owner?.BlueprintName!="Grass" && !Zone.SaltFoundation(ground,owner) &&
                                    !Zone.RimBankFoundation(ground,owner) && !Zone.ProduceFoundation(ground,owner) &&
                                    !Zone.SkyFoundation(ground,owner) && !Zone.WoodFoundation(ground,owner) && !Zone.SprayFoundation(ground,owner) && !Zone.PorticoFoundation(ground,owner) && !Zone.WaystationFoundation(ground,owner))
                                    throw new InvalidDataException("Occupied upper foundation.");
                        }
                    zone.RebuildEntityCellsFromCells();
                }
            var tileSnapshot = SessionTileStateSerializer.ReadOptionalAndEnd(state.ZoneManager, reader);
            tileSnapshot?.Apply();

            LairStacks.Restore(state.ZoneManager, state.World);
            PeatWorksMap.Restore(state.ZoneManager, state.World);
            WorldClock.LoadCalendar(state.TurnManager, state.World ?? state.Player);
            if (state.ZoneManager != null)
            {
                state.ZoneManager.RareEncounters = SpreadRareEncounterPlan.Restore(state.World);
                state.ZoneManager.Wayhouse = SpreadWayhousePlan.Restore(state.World);
                state.ZoneManager.Wayhouse.RestoreInstalledGraph(state.ZoneManager,state.World);
                state.ZoneManager.Exploration = SpreadExplorationPlan.Restore(state.ZoneManager,state.World);
            }
            // Parser failures leave the live session untouched. Load-hook or
            // bootstrap application exceptions are separate from this boundary.
            state.TurnManager?.Activate();
            state.ZoneManager?.SettlementManager?.Activate();
            messages.Apply(fights);
            PlayerReputation.Restore(reputation);
            HouseDramaRuntime.Restore(state);
            // Transient presentation is reconstructed by OnAfterLoad and zone activation.
            AsciiFxBus.Clear();
            SpellFxBus.Clear();
            reader.RunLoadHooks();
            // Hooks may deliberately change restored tiles. Preserve their
            // completed result across reconstruction-only pool projections.
            if (tileSnapshot != null)
                tileSnapshot = SessionTileStateSerializer.Capture(state.ZoneManager);
            SaveGraphSerializer.RebuildLoadedWorld(state, reader.LoadedEntities);
            // Scene migrations may AddEntity and project a liquid pool. The
            // post-hook snapshot, including deliberately erased coatings, wins.
            tileSnapshot?.Apply();
            state.TurnManager?.ReconcileLoadedJourneys(state.ZoneManager);
            state.TurnManager?.ReconcileLoadedInput();
            return state;
        }

        public SaveGameInfo CreateInfo()
        {
            string display = Player?.GetDisplayName() ?? "Player";
            Stat hp = Player?.GetStat("Hitpoints");
            return new SaveGameInfo
            {
                SaveVersion = SaveVersion,
                GameVersion = GameVersion,
                GameID = GameID,
                PlayerName = Player?.BlueprintName ?? "Player",
                PlayerDisplayName = display,
                PlayerLevel = Player?.GetStatValue("Level", 1) ?? 1,
                ActiveZoneID = ActiveZoneID,
                ActiveZoneDisplayLabel = ActiveZoneID,
                Turn = TurnManager?.TickCount ?? 0,
                SaveTimestampUtc = DateTime.UtcNow.ToString("O"),
                HPSummary = hp != null ? $"{hp.Value}/{hp.Max}" : "",
                Glyph = Player?.GetPart<RenderPart>()?.RenderString ?? "",
                Color = Player?.GetPart<RenderPart>()?.ColorString ?? ""
            };
        }
    }

    public static class SaveGameService
    {
        private const string PrimaryName = "Primary";
        private const string QuickName = "Quick";
        private const string DefaultGameID = "Default";

        private static Func<GameSessionState> _captureCurrent;
        private static Action<GameSessionState> _applyLoaded;
        private static string _activeGameID = DefaultGameID;
        private static string _newGameID;
        private static bool _startingNewGame;
        private static string _saveRootOverride;
        private static readonly BackgroundSaveQueue<CapturedSave> PendingSaves = new BackgroundSaveQueue<CapturedSave>(CommitCapturedSave);

        // The buffer is transferred from a private MemoryStream and is never exposed
        // or reused. Only detached strings/bytes cross to the worker, never state/Parts.
        private sealed class CapturedSave
        {
            internal readonly string GameID, Name, SavePath, MetadataPath, Metadata;
            internal readonly byte[] Buffer;
            internal readonly int Length;
            internal readonly double CaptureMilliseconds;
            // Worker-owned measurements are published through queue completion fencing.
            internal double CompressionMilliseconds, CommitMilliseconds;
            internal CapturedSave(string gameID, string name, string savePath, string metadataPath,
                string metadata, byte[] buffer, int length, double captureMilliseconds)
            { GameID = gameID; Name = name; SavePath = savePath; MetadataPath = metadataPath;
              Metadata = metadata; Buffer = buffer; Length = length; CaptureMilliseconds = captureMilliseconds; }
        }

        /// <summary>Latest caller-thread serialization/metadata duration, available
        /// immediately after capture. Does not include worker or queue waiting.</summary>
        public static double LastCaptureMilliseconds { get; private set; }
        /// <summary>Latest completed save stages, published only by main-thread operations.</summary>
        public static SavePerformanceSample LastCompletedSavePerformance { get; private set; }
        /// <summary>True while an autosave is writing, queued, or awaiting completion delivery.</summary>
        public static bool HasPendingSave => PendingSaves.HasPending;
        private static readonly HashSet<string> DeferredStableSlots = new HashSet<string>(StringComparer.Ordinal);
        private static bool _deferredStableQuick;

        /// <summary>Overrides all implicit save paths and boot discovery for an
        /// isolated runtime. Null/empty uses the normal persistent Saves directory.
        /// The owner must restore the previous override after its runtime stops.</summary>
        public static string SaveRootOverride
        {
            get => _saveRootOverride;
            set { FlushPendingSaves(); _saveRootOverride = value; }
        }
        private static string SavesRoot => string.IsNullOrEmpty(SaveRootOverride)
            ? Path.Combine(Application.persistentDataPath, "Saves") : SaveRootOverride;

        /// <summary>Registers the current runtime and its independently known fresh
        /// identity. Replaces pending identity even when omitted; leaves the active
        /// load binding intact so the boot menu can still Continue a prior save.</summary>
        public static void RegisterRuntime(Func<GameSessionState> captureCurrent, Action<GameSessionState> applyLoaded, string newGameID = null)
        {
            FlushPendingSaves();
            DeferredStableSlots.Clear(); _deferredStableQuick = false;
            _captureCurrent = captureCurrent;
            _applyLoaded = applyLoaded;
            _newGameID = newGameID;
        }

        /// <summary>Chooses the registered fresh session before capturing or
        /// writing its initial Quick checkpoint. False means checkpoint failure;
        /// the fresh identity remains selected, including capture exceptions and
        /// mismatches. A missing registration gets one cached fallback identity.</summary>
        public static bool BeginNewGame()
        {
            if (ActionResolutionGuard.IsUnstable || MeleeStrikeScope.IsResolving) return false;
            if (_startingNewGame) return false;
            FlushPendingSaves();
            _startingNewGame = true;
            if (string.IsNullOrEmpty(_newGameID)) _newGameID = Guid.NewGuid().ToString("N");
            string expectedID = _newGameID;
            _activeGameID = expectedID;
            try
            {
                GameSessionState state = _captureCurrent?.Invoke();
                if (state == null) return false;
                if (string.IsNullOrEmpty(state.GameID)) state.GameID = expectedID;
                if (!string.Equals(state.GameID, expectedID, StringComparison.Ordinal)) return false;
                _activeGameID = expectedID;
                return SaveCapturedState(QuickName, state);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Save] Initial checkpoint failed: {ex}");
                return false;
            }
            finally { _activeGameID = expectedID; _startingNewGame = false; }
        }

        public static void SetActiveGameID(string gameID)
        {
            if (!string.IsNullOrEmpty(gameID))
            {
                FlushPendingSaves();
                _activeGameID = gameID;
            }
        }

        /// <summary>PlayerPrefs key holding the last game ID a save was
        /// written under — the fast path for boot-time rediscovery.</summary>
        public const string LastGameIDPrefsKey = "CavesOfOoo.LastGameID";

        /// <summary>
        /// ALPHA save-lifeline: scan a saves root for the game directory
        /// whose Quick save is newest. Every boot used to mint a fresh
        /// GUID game ID and nothing ever called SetActiveGameID, so
        /// every save was orphaned after an app restart. Returns the
        /// directory name (game ID) or null when nothing loadable
        /// exists. Directories with metadata but no actual .sav.gz
        /// (crash mid-save) and malformed metadata are skipped.
        /// </summary>
        public static string DiscoverLatestGameID(string savesRoot)
        {
            if (string.IsNullOrEmpty(savesRoot) || !Directory.Exists(savesRoot))
                return null;

            string bestID = null;
            DateTime bestStamp = DateTime.MinValue;
            foreach (string dir in Directory.GetDirectories(savesRoot))
            {
                string meta = Path.Combine(dir, QuickName + ".json");
                string save = Path.Combine(dir, QuickName + ".sav.gz");
                if (!File.Exists(meta) || !File.Exists(save))
                    continue;
                try
                {
                    var info = JsonUtility.FromJson<SaveGameInfo>(File.ReadAllText(meta));
                    if (info == null) continue;
                    DateTime stamp;
                    if (!DateTime.TryParse(info.SaveTimestampUtc, null,
                        System.Globalization.DateTimeStyles.RoundtripKind, out stamp))
                        continue;
                    if (stamp > bestStamp)
                    {
                        bestStamp = stamp;
                        bestID = Path.GetFileName(dir);
                    }
                }
                catch
                {
                    // Malformed metadata must not break discovery.
                }
            }
            return bestID;
        }

        /// <summary>
        /// Boot-time wiring: point the active game ID at the most recent
        /// save so Continue/QuickLoad find it. PlayerPrefs fast path
        /// first (written on every save), full directory scan as the
        /// fallback (prefs cleared, dir deleted, first run after this
        /// fix). No-op when no save exists anywhere.
        /// </summary>
        public static void ResolveActiveGameIDOnBoot()
        {
            string root = SavesRoot;

            string pref = PlayerPrefs.GetString(LastGameIDPrefsKey, null);
            if (!string.IsNullOrEmpty(pref)
                && File.Exists(Path.Combine(root, pref, QuickName + ".sav.gz")))
            {
                SetActiveGameID(pref);
                return;
            }

            string discovered = DiscoverLatestGameID(root);
            if (!string.IsNullOrEmpty(discovered))
                SetActiveGameID(discovered);
        }

        public static bool SavePrimary() => SaveSlot(PrimaryName);
        public static bool QuickSave() => SaveSlot(QuickName);
        public static bool LoadPrimary() => LoadSlot(PrimaryName);
        public static bool QuickLoad() => LoadSlot(QuickName);
        public static bool HasPrimarySave() => HasSave(PrimaryName);
        public static bool HasQuickSave() => HasSave(QuickName);

        public static SaveGameInfo GetSaveInfo(string name)
        {
            string path = GetMetadataPath(name);
            if (!File.Exists(path))
                return null;
            return JsonUtility.FromJson<SaveGameInfo>(File.ReadAllText(path));
        }

        /// <summary>Capture the current checkpoint on the caller/main thread and
        /// queue detached bytes. True means accepted, not durable. Rapid requests
        /// retain the active write and newest pending capture; intermediate pending
        /// checkpoints may be superseded. Pump or flush reports durable completion.</summary>
        public static bool RequestQuickSave()
        {
            if (ActionResolutionGuard.IsUnstable)
            { _deferredStableQuick = true; return true; }
            if(MeleeStrikeScope.IsResolving)return false;
            try
            {
                PumpPendingSaves();
                GameSessionState state = _captureCurrent?.Invoke();
                if (state == null) return false;
                if (string.IsNullOrEmpty(state.GameID)) state.GameID = _activeGameID;
                // A caller that changes identity without re-registering still cannot
                // coalesce away another game's accepted checkpoint.
                if (!string.Equals(_activeGameID, state.GameID, StringComparison.Ordinal)) FlushPendingSaves();
                _activeGameID = state.GameID;
                PendingSaves.Enqueue(CaptureSave(QuickName, state));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Save] Autosave capture failed: {ex}");
                return false;
            }
        }

        /// <summary>Publish completed autosaves on the main thread, without waiting
        /// for in-flight work. Call once per frame even while gameplay is paused.</summary>
        public static void PumpPendingSaves() => PendingSaves.Pump(PublishAutosave);

        /// <summary>Wait for every accepted checkpoint before load, reset, runtime
        /// replacement or quit. False reports any newly delivered write failure;
        /// the last valid checkpoint remains available for recovery.</summary>
        public static bool FlushPendingSaves() => PendingSaves.Flush(PublishAutosave);

        private static void PublishAutosave(CapturedSave save, Exception error)
        {
            PublishSavePerformance(save, error == null);
            if (error != null)
            {
                Debug.LogError($"[Save] Save of slot '{save.Name}' failed: {error}");
                MessageLog.Add("Autosave failed.");
                return;
            }
            RememberSavedGame(save.GameID);
            MessageLog.Add("Autosaved.");
        }

        public static bool SaveSlot(string name)
        {
            if (ActionResolutionGuard.IsUnstable)
            { DeferredStableSlots.Add(name); return true; }
            if(MeleeStrikeScope.IsResolving)return false;
            FlushPendingSaves();
            try
            {
                GameSessionState state = _captureCurrent?.Invoke();
                if (state == null) return false;
                if (string.IsNullOrEmpty(state.GameID)) state.GameID = _activeGameID;
                _activeGameID = state.GameID;
                return SaveCapturedState(name, state);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Save] Save of slot '{name}' failed: {ex}");
                return false;
            }
        }

        /// <summary>Capture accepted transient requests only after gameplay and
        /// native action debt settle. A pending request stores no transient graph.
        /// Callers must settle their owner turn before calling this method.</summary>
        public static bool FlushStableRequests()
        {
            if (ActionResolutionGuard.IsUnstable || MeleeStrikeScope.IsResolving) return false;
            var slots = new List<string>(DeferredStableSlots);
            bool quick = _deferredStableQuick;
            DeferredStableSlots.Clear(); _deferredStableQuick = false;
            bool succeeded = true;
            foreach (var name in slots) succeeded &= SaveSlot(name);
            if (quick && !slots.Contains(QuickName)) succeeded &= RequestQuickSave();
            return succeeded;
        }

        private static CapturedSave CaptureSave(string name, GameSessionState state)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            string savePath = GetSavePath(name, state.GameID);
            string metadataPath = GetMetadataPath(name, state.GameID);
            using (var stream = new MemoryStream())
            {
                state.Save(new SaveWriter(stream));
                string metadata = JsonUtility.ToJson(state.CreateInfo(), prettyPrint: true);
                timer.Stop();
                LastCaptureMilliseconds = timer.Elapsed.TotalMilliseconds;
                return new CapturedSave(state.GameID, name, savePath, metadataPath, metadata,
                    stream.GetBuffer(), checked((int)stream.Length), LastCaptureMilliseconds);
            }
        }

        // Worker-safe: only owned bytes, strings, gzip, clocks and file operations.
        private static void CommitCapturedSave(CapturedSave save)
        {
            using (var compressed = new MemoryStream())
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
                        gzip.Write(save.Buffer, 0, save.Length);
                }
                finally { save.CompressionMilliseconds = timer.Elapsed.TotalMilliseconds; }
                timer.Restart();
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(save.SavePath));
                    WriteSaveAtomically(save.SavePath, output => compressed.WriteTo(output));
                    WriteTextAtomically(save.MetadataPath, save.Metadata);
                }
                finally { save.CommitMilliseconds = timer.Elapsed.TotalMilliseconds; }
            }
        }

        private static void PublishSavePerformance(CapturedSave save, bool succeeded)
        {
            LastCompletedSavePerformance = new SavePerformanceSample(save.CaptureMilliseconds,
                save.CompressionMilliseconds, save.CommitMilliseconds, save.Length, succeeded);
        }

        private static void RememberSavedGame(string gameID)
        {
            PlayerPrefs.SetString(LastGameIDPrefsKey, gameID);
            PlayerPrefs.Save();
        }

        private static bool SaveCapturedState(string name, GameSessionState state)
        {
            CapturedSave save = null;
            try
            {
                save = CaptureSave(name, state);
                CommitCapturedSave(save);
                RememberSavedGame(save.GameID);
                PublishSavePerformance(save, true);
                return true;
            }
            catch (Exception ex)
            {
                if (save != null) PublishSavePerformance(save, false);
                Debug.LogError($"[Save] Save of slot '{name}' failed: {ex}");
                return false;
            }
        }

        public static bool LoadSlot(string name)
        {
            if (ActionResolutionGuard.IsUnstable || MeleeStrikeScope.IsResolving) return false;
            FlushPendingSaves();
            if (_applyLoaded == null)
                return false;

            string path = GetSavePath(name);
            if (!File.Exists(path))
                return false;

            // ALPHA save-lifeline (verifier finding): without this
            // try/catch, a genuinely corrupted save file was an UNHANDLED
            // exception inside InputHandler.Update — the "save may be
            // corrupted" messaging downstream was unreachable. A failed
            // deserialize now reports false so callers can tell the
            // player. (A failure inside _applyLoaded can leave partially
            // applied state; that is still strictly better than an
            // exception escaping the input loop, and the death screen
            // keeps [R] available.)
            try
            {
                EntityFactory factory = _captureCurrent?.Invoke()?.ZoneManager?.Factory;
                GameSessionState state = LoadState(path, factory);
                _activeGameID = string.IsNullOrEmpty(state.GameID) ? _activeGameID : state.GameID;
                _applyLoaded(state);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Save] Load of slot '{name}' failed: {ex.Message}");
                return false;
            }
        }

        public static GameSessionState LoadState(string path, EntityFactory factory)
        {
            ValidateGzipHeader(path);
            using (var file = File.OpenRead(path))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
            {
                var reader = new SaveReader(gzip, factory);
                return GameSessionState.Load(reader);
            }
        }

        public static bool HasSave(string name)
        {
            // This gates explicit load actions, including the first accepted
            // checkpoint after an initial disk failure. Resolve it before saying no.
            FlushPendingSaves();
            return File.Exists(GetSavePath(name));
        }

        private static string GetSavePath(string name)
        {
            return GetSavePath(name, _activeGameID);
        }

        private static string GetMetadataPath(string name)
        {
            return GetMetadataPath(name, _activeGameID);
        }

        private static string GetSavePath(string name, string gameID)
        {
            return Path.Combine(SavesRoot, gameID ?? DefaultGameID, name + ".sav.gz");
        }

        private static string GetMetadataPath(string name, string gameID)
        {
            return Path.Combine(SavesRoot, gameID ?? DefaultGameID, name + ".json");
        }

        private static void WriteSaveAtomically(string path, Action<Stream> write)
        {
            string tmp = path + ".tmp";
            try
            {
                using (var file = File.Create(tmp))
                {
                    write(file);
                    file.Flush(flushToDisk: true);
                }
                ValidateGzipHeader(tmp);
                ReplaceCompletedFile(tmp, path);
            }
            catch
            {
                // Before replacement, the current destination is still the newest
                // valid checkpoint. Never roll it back to a potentially stale .bak.
                TryDeleteTemporaryFile(tmp);
                throw;
            }
        }

        private static void WriteTextAtomically(string path, string contents)
        {
            string tmp = path + ".tmp";
            try
            {
                using (var file = File.Create(tmp))
                {
                    using (var writer = new StreamWriter(file, new System.Text.UTF8Encoding(false), 1024, leaveOpen: true))
                        writer.Write(contents ?? string.Empty);
                    file.Flush(flushToDisk: true);
                }
                ReplaceCompletedFile(tmp, path);
            }
            catch { TryDeleteTemporaryFile(tmp); throw; }
        }

        private static void ReplaceCompletedFile(string tmp, string path)
        {
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
            else File.Move(tmp, path);
        }

        private static void TryDeleteTemporaryFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { /* Preserve the original write failure; next write retries this temp. */ }
        }

        private static void ValidateGzipHeader(string path)
        {
            using (var file = File.OpenRead(path))
            {
                if (file.Length < 2 || file.ReadByte() != 0x1f || file.ReadByte() != 0x8b)
                    throw new InvalidDataException("Save file is not gzip-compressed.");
            }
        }
    }

    public static partial class SaveGraphSerializer
    {
        private static readonly object FieldCacheGate = new object();
        private static readonly Dictionary<Type, FieldInfo[]> PublicFieldCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly Dictionary<Type, FieldInfo[]> EffectFieldCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly Dictionary<Type, FieldInfo[]> GoalFieldCache = new Dictionary<Type, FieldInfo[]>();
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> ReadFieldCache = new Dictionary<Type, Dictionary<string, FieldInfo>>();
        private static readonly Func<FieldInfo, bool> EffectFieldFilter = field => field.Name != nameof(Effect.Owner) && field.Name != nameof(Effect.Duration);
        // Keep the flat goal schema byte-compatible. Older goals without
        // a remembered floor naturally load with WalkLevel.Ground.
        private static readonly Func<FieldInfo, bool> GoalFieldFilter = field =>
            (field.DeclaringType!=typeof(KillGoal) || field.Name!=nameof(KillGoal.LastSeenLevel))
            && SavedGoalField(field);
        private static readonly Func<FieldInfo, bool> SavedGoalField = field =>
            field.Name != nameof(GoalHandler.ParentBrain) && field.Name != nameof(GoalHandler.ParentHandler)
            && !typeof(Delegate).IsAssignableFrom(field.FieldType);

        public static void SaveEntityBody(Entity entity, SaveWriter writer)
        {
            writer.WriteCheck("Entity.Begin");
            writer.WriteString(entity.ID);
            writer.WriteString(entity.BlueprintName);
            WriteStringDictionary(entity.Tags, writer);
            WriteStringDictionary(entity.Properties, writer);
            WriteIntDictionary(entity.IntProperties, writer);

            writer.Write(entity.Statistics.Count);
            foreach (var kvp in entity.Statistics)
            {
                writer.WriteString(kvp.Key);
                SaveStat(kvp.Value, writer);
            }

            writer.Write(entity.Parts.Count);
            for (int i = 0; i < entity.Parts.Count; i++)
                SavePart(entity.Parts[i], writer);
            writer.WriteCheck("Entity.End");
        }

        public static void LoadEntityBody(Entity entity, SaveReader reader)
        {
            reader.ExpectCheck("Entity.Begin");
            entity.ID = reader.ReadString();
            // Older stack splits could be saved without an identity. Repair body reads
            // before load hooks; retain every existing opaque ID and the v7 wire format.
            if (string.IsNullOrEmpty(entity.ID)) entity.ID = Guid.NewGuid().ToString("N");
            entity.BlueprintName = reader.ReadString();
            entity.Tags = ReadStringDictionary(reader);
            // W6.5: this newly authored classification must reach old saved
            // flora too. Merge only Vegetation, never overwrite saved tags.
            // Dip (what a supply would soak bone in) reaches older supplies the same way.
            if (entity.BlueprintName != null && reader.Factory != null
                && reader.Factory.Blueprints.TryGetValue(entity.BlueprintName, out var blueprint))
            {
                if (blueprint.Tags.ContainsKey("Vegetation")) entity.Tags["Vegetation"] = "";
                if (blueprint.Tags.TryGetValue(BoneDipping.DipTag, out string dip)) entity.Tags[BoneDipping.DipTag] = dip;
            }
            entity.Properties = ReadStringDictionary(reader);
            entity.IntProperties = ReadIntDictionary(reader);

            entity.Statistics.Clear();
            int statCount = reader.ReadInt();
            for (int i = 0; i < statCount; i++)
            {
                string key = reader.ReadString();
                Stat stat = LoadStat(reader);
                stat.Owner = entity;
                entity.Statistics[key] = stat;
            }

            entity.Parts.Clear();
            int partCount = reader.ReadInt();
            HashSet<Type> skillTypes = null;
            for (int i = 0; i < partCount; i++)
            {
                Part part = LoadPart(reader);
                if (part == null)
                    continue;
                // The Part is the authoritative rank owner. Reject duplicates
                // while decoding, before a session publishes globals or load hooks.
                if (part is CavesOfOoo.Skills.BaseSkillPart
                    && !(skillTypes ??= new HashSet<Type>()).Add(part.GetType()))
                    throw new InvalidDataException("Duplicate saved skill: " + part.GetType().Name);
                part.ParentEntity = entity;
                entity.Parts.Add(part);
            }
            reader.ExpectCheck("Entity.End");
            OriginalEnemyIdentity.EntityBody(entity);
            RestoreWorkerHealthLimit(entity, reader.Factory);
            CookablePart.RestoreLakePerchRecipe(entity, reader.Factory);
            HarvestablePart.RestoreChopSalvage(entity, reader.Factory);
            HarvestablePart.RestoreBrushGathering(entity, reader.Factory);
            CarriedStorage.RestoreBasket(entity, reader.Factory);
            RestoreStructurePrice(entity, reader.Factory);
            RestoreWoodenClub(entity, reader.Factory);
            PreparationRecipePart.RestoreFlaskRecipes(entity);
            RestoreWardOilRecipeParts(entity, reader.Factory);
        }

        // These two wooden weapons formerly had composition for repairs but
        // neither reactive part. Preserve custom builds and all saved heat.
        private static void RestoreWoodenClub(Entity item, EntityFactory factory)
        {
            if (item.BlueprintName is not ("Cudgel" or "CurationSaltRake") || factory == null
                || item.HasPart<MaterialPart>() || item.HasPart<ThermalPart>() || item.HasPart<WeaponAssemblyPart>()
                || !item.HasTag("Item") || item.HasTag("Creature") || item.HasTag("Terrain")
                || !item.HasPart<MeleeWeaponPart>() || item.GetPart<PhysicsPart>()?.Takeable != true
                || item.GetPart<CompositionPart>()?.MaterialsRaw != "Wood") return;
            var wood = factory.AuthoredPart<MaterialPart>(item.BlueprintName);
            var heat = factory.AuthoredPart<ThermalPart>(item.BlueprintName);
            if (wood?.MaterialID != "Wood" || heat == null) return;
            item.AddPart(wood);
            item.AddPart(heat);
        }

        // Saved bodies replace blueprint parts. Keep each piece and its actual
        // condition, adding just the catalogue value absent from early walls and doors.
        private static void RestoreStructurePrice(Entity entity, EntityFactory factory)
        {
            string kind = entity.BlueprintName switch
            {
                "HingedTimberDoor" => CampKinds.Door,
                "TimberWallPanel" => CampKinds.Wall,
                _ => null
            };
            if (kind == null || entity.HasPart<CommercePart>()
                || entity.GetPart<PackableFixturePart>()?.Kind != kind
                || !entity.HasTag("Item") || entity.HasTag("Creature") || entity.HasTag("Terrain")
                || !entity.HasPart<DestructiblePart>() || factory?.Blueprints == null
                || !factory.Blueprints.TryGetValue(entity.BlueprintName, out var blueprint) || blueprint?.Parts == null
                || !blueprint.Parts.TryGetValue("Commerce", out var fields) || fields == null
                || !fields.TryGetValue("Value", out var price) || !int.TryParse(price, out var value) || value <= 0) return;
            entity.AddPart(new CommercePart { Value = value });
        }

        private static void RestoreWardOilRecipeParts(Entity entity, EntityFactory factory)
        {
            if (entity.BlueprintName is not (MaterialProcessInputPart.WardOilSource or "LanternOilRecipe")
                || !entity.HasTag("Item") || entity.HasTag("Creature") || entity.HasTag("Terrain")
                || entity.GetPart<PhysicsPart>() is not { Takeable: true } || factory?.Blueprints == null
                || !factory.Blueprints.TryGetValue(entity.BlueprintName, out var blueprint) || blueprint?.Parts == null) return;

            const string recipe = MaterialProcessInputPart.WardOilRecipeId;
            if (entity.BlueprintName == MaterialProcessInputPart.WardOilSource
                && !entity.HasPart<MaterialProcessInputPart>()
                && blueprint.Parts.TryGetValue("MaterialProcessInput", out var source)
                && source.TryGetValue(nameof(MaterialProcessInputPart.ProcessIds), out var ids) && ids == recipe)
                entity.AddPart(new MaterialProcessInputPart { ProcessIds = recipe });
            else if (entity.BlueprintName == "LanternOilRecipe" && !entity.HasPart<RecipeBookPart>()
                && blueprint.Parts.TryGetValue("RecipeBook", out var book)
                && book.TryGetValue(nameof(RecipeBookPart.RecipeIds), out var lessons) && lessons == recipe)
                entity.AddPart(new RecipeBookPart { RecipeIds = recipe });
        }

        // These residents shipped with a generic 999 HP limit. Keep their actual
        // injuries, any previously gained health, and individually altered limits.
        private static void RestoreWorkerHealthLimit(Entity entity, EntityFactory factory)
        {
            if (entity.GetStat("Hitpoints") is not { Max: 999 } hp) return;
            int limit;
            if (entity.BlueprintName == "Creature")
            {
                // Both local producers and the curer were founded from Creature.
                if (!entity.HasTag("MeatCurer") && (entity.GetPart<LocalProducerPart>() is not { } job
                    || string.IsNullOrEmpty(job.MerchantID) || LocalRecipe.For(job.Goods) == null)) return;
                limit = 20;
            }
            else
            {
                if (entity.BlueprintName is not ("GleanersPorter" or "CinderholdWorkshopPorter" or "WaysideClayPorter"
                    or "GleanersWellSteward" or "WaysideClaySupplier" or "WaysideKitchenHand")
                    || factory == null || !factory.Blueprints.TryGetValue(entity.BlueprintName, out var blueprint)
                    || !blueprint.Stats.TryGetValue("Hitpoints", out var definition) || definition.Max <= 0) return;
                limit = definition.Max;
            }
            hp.Max = Math.Min(hp.Max, Math.Max(limit, Math.Max(hp.BaseValue, hp.Value)));
        }

        public static void SaveOverworldZoneManager(OverworldZoneManager manager, SaveWriter writer)
        {
            writer.Write(manager != null);
            if (manager == null)
                return;

            writer.Write(manager.WorldSeed);
            writer.WriteString(manager.ActiveZone?.ZoneID);
            SaveWorldMap(manager.WorldMap, writer);

            writer.Write(manager.CachedZones.Count);
            foreach (var kvp in manager.CachedZones)
            {
                writer.WriteString(kvp.Key);
                SaveZone(kvp.Value, writer);
            }

            var connections = manager.GetConnectionSnapshot();
            writer.Write(connections.Count);
            foreach (var kvp in connections)
            {
                writer.WriteString(kvp.Key);
                writer.Write(kvp.Value.Count);
                for (int i = 0; i < kvp.Value.Count; i++)
                    SaveZoneConnection(kvp.Value[i], writer);
            }

            SaveSettlementManager(manager.SettlementManager, writer);
        }

        public static OverworldZoneManager LoadOverworldZoneManager(SaveReader reader)
            => LoadOverworldZoneManager(reader, activate: true);

        internal static OverworldZoneManager LoadOverworldZoneManager(SaveReader reader, bool activate)
        {
            if (!reader.ReadBool())
                return null;

            int seed = reader.ReadInt();
            string activeZoneID = reader.ReadString();
            WorldMap worldMap = LoadWorldMap(reader);

            int zoneCount = reader.ReadInt();
            var zones = new Dictionary<string, Zone>(zoneCount);
            for (int i = 0; i < zoneCount; i++)
            {
                string key = reader.ReadString();
                zones[key] = LoadZone(reader);
            }

            int connKeys = reader.ReadInt();
            var connections = new Dictionary<string, List<ZoneConnection>>(connKeys);
            for (int i = 0; i < connKeys; i++)
            {
                string key = reader.ReadString();
                int count = reader.ReadInt();
                var list = new List<ZoneConnection>(count);
                for (int c = 0; c < count; c++)
                    list.Add(LoadZoneConnection(reader));
                connections[key] = list;
            }

            SettlementManager settlements = LoadSettlementManager(reader);
            var manager = new OverworldZoneManager(reader.Factory, seed, activate: false, restoring: true);
            manager.ReplaceLoadedOverworldState(worldMap, settlements, null);
            manager.ReplaceLoadedState(zones, activeZoneID, connections);
            reader.SetZoneManager(manager);
            if (activate) manager.SettlementManager.Activate();
            return manager;
        }

        public static void RebuildLoadedWorld(GameSessionState state)
            => RebuildLoadedWorld(state, null);

        internal static void RebuildLoadedWorld(GameSessionState state, IReadOnlyList<Entity> loadedEntities)
        {
            if (state == null) return;
            var zones = state.ZoneManager?.CachedZones;
            if (zones != null)
            {
                foreach (var zone in zones.Values)
                {
                    zone.RebuildEntityCellsFromCells();
                    // The first attach precedes entity body hydration. A saved grove
                    // can already be on screen when Continue returns, with no re-entry.
                    FruitingBoughPart.Bind(state.ZoneManager, zone);
                    RiverClayShelfPart.Bind(state.ZoneManager, zone);
                    PeatCapPart.Bind(state.ZoneManager, zone);
                    ReedNurseryPart.Bind(state.ZoneManager, zone);
                    PeatShelfPart.Bind(state.ZoneManager, zone);
                    FirmMirePart.Bind(state.ZoneManager, zone);
                    RainShootPart.Bind(state.ZoneManager, zone);
                    ScouredCampPart.Bind(state.ZoneManager, zone);
                }
                LocalPeople.Restore(state.ZoneManager, state.World);
                // Continue can open directly beside a buyer without passing through
                // zone-entry restock. Restore the local orders without rotating stock.
                if (state.ZoneManager.ActiveZone is { } market)
                    foreach (var trader in market.GetReadOnlyEntitiesWithPart<TraderPart>())
                        PlaceDemands.Ensure(trader, market);
                if (zones.TryGetValue(WorldMap.StartingZoneID, out var sillZone))
                {
                    CivilianAidPart.BindSillResident(sillZone, state.ZoneManager);
                    SillArmorerEntrance.Restore(state.ZoneManager, sillZone);
                }
                if(zones.TryGetValue(MultiCellPilotRuntime.ZoneID,out var pilotZone))
                    MultiCellPilotRuntime.UpgradeCachedZone(pilotZone,state.ZoneManager.Factory);
                // The active loaded zone may render without another GetZone call.
                // Upgrade only the canonical saved Felling POI after identities
                // and cell indexes are resolved; unknown saved occupants survive.
                if (state.ZoneManager.WorldMap.GetPOI(FellingSiteBuilder.WorldX, FellingSiteBuilder.WorldY)?.Type == POIType.FellingSite
                    && zones.TryGetValue(FellingSiteBuilder.ZoneID, out var fellingZone))
                {
                    FellingSceneRuntime.UpgradeCachedZone(fellingZone, state.ZoneManager.Factory);
                    if (ReferenceEquals(state.ZoneManager.ActiveZone, fellingZone))
                        FellingScenePopulation.RegisterActiveFauna(fellingZone, state.TurnManager);
                }
                if (state.ZoneManager.WorldMap.GetPOI(MorrowfastSceneRuntime.WorldX, MorrowfastSceneRuntime.WorldY)?.Profile == "Morrowfast"
                    && zones.TryGetValue(MorrowfastSceneRuntime.ZoneID, out var morrowfastZone))
                {
                    MorrowfastSceneRuntime.UpgradeCachedZone(morrowfastZone, state.ZoneManager.Factory);
                    if (ReferenceEquals(state.ZoneManager.ActiveZone, morrowfastZone))
                        MorrowfastSceneRuntime.RegisterActiveActors(morrowfastZone, state.TurnManager);
                    if (zones.TryGetValue(RepairCultivationSite.ZoneID, out var allotment)
                        && ReferenceEquals(state.ZoneManager.ActiveZone, allotment))
                    {
                        WestBankProduceCourierPart.EnsureFieldCourier(allotment, morrowfastZone, state.ZoneManager.Factory);
                        var runner = WestBankProduceOrderPart.AtCounter(morrowfastZone)?.FieldCourier;
                        if (LocalGatheringClaims.Alive(runner) && WorldResourceActions.Ground(runner, allotment))
                            state.TurnManager?.AddEntity(runner);
                    }
                }
                if (zones.TryGetValue(GantryCompositionPlan.ZoneID, out var gantryZone))
                    RestoredPlaceRestPart.BindGantry(gantryZone);
                // Entity bodies are now resolved. Repair derived map appearance
                // without creating an uncached map or clearing saved occupants.
                if (zones.TryGetValue(WorldMap.WorldMapZoneID, out var mapZone))
                    new WorldMapZoneBuilder(state.ZoneManager.WorldMap).RefreshAppearance(mapZone);
            }

            // Full-session loads include every token, even wholly unplaced
            // linked entities. Manual rebuilds cover the placed world/player.
            // Snapshot before cleanup: message observers may mutate membership.
            if (loadedEntities == null)
            {
                var snapshot = new List<Entity>();
                if (zones != null)
                    foreach (var kvp in zones) snapshot.AddRange(kvp.Value.GetReadOnlyEntities());
                if (state.Player != null) snapshot.Add(state.Player);
                loadedEntities = snapshot;
            }
            // Bootstrap still owns the discarded session's clock until the
            // loaded state is applied. Repair messages belong to this save.
            var previousTickProvider = MessageLog.TickProvider;
            MessageLog.TickProvider = () => state.TurnManager?.TickCount ?? 0;
            try
            {
                for (int i = 0; i < loadedEntities.Count; i++)
                {
                    var entity = loadedEntities[i];
                    if (!entity.HasPart<DragPart>() && !entity.HasPart<DraggedPart>()) continue;
                    Zone placedZone = null;
                    if (zones != null)
                        foreach (var kvp in zones)
                            if (kvp.Value.GetEntityCell(entity) != null) { placedZone = kvp.Value; break; }
                    DragSystem.ValidateEntity(entity, placedZone);
                }
            }
            finally
            {
                MessageLog.TickProvider = previousTickProvider;
            }
        }

        public static void SaveTurnManager(TurnManager turnManager, SaveWriter writer)
        {
            if (turnManager?.HasUnsettledWalkingCost == true)
                throw new InvalidOperationException("The walking action must finish before its turn can be saved.");
            writer.Write(turnManager != null);
            if (turnManager == null)
                return;

            writer.Write(turnManager.TickCount);
            writer.Write(turnManager.WaitingForInput);
            writer.WriteEntityReference(turnManager.CurrentActor);

            List<TurnManager.SavedTurnEntry> entries = turnManager.GetSavedEntries();
            writer.Write(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                writer.WriteEntityReference(entries[i].Entity);
                writer.Write(entries[i].Energy);
            }
        }

        public static TurnManager LoadTurnManager(SaveReader reader)
            => LoadTurnManager(reader, activate: true);

        internal static TurnManager LoadTurnManager(SaveReader reader, bool activate)
        {
            if (!reader.ReadBool())
                return null;

            int tick = reader.ReadInt();
            bool waiting = reader.ReadBool();
            Entity current = reader.ReadEntityReference();
            int count = reader.ReadInt();
            var entries = new List<TurnManager.SavedTurnEntry>(count);
            for (int i = 0; i < count; i++)
            {
                entries.Add(new TurnManager.SavedTurnEntry
                {
                    Entity = reader.ReadEntityReference(),
                    Energy = reader.ReadInt()
                });
            }

            var turnManager = new TurnManager(activate);
            turnManager.RestoreSavedState(tick, waiting, current, entries);
            return turnManager;
        }

        public static void SaveMessageLog(SaveWriter writer)
        {
            List<MessageLog.Entry> entries = MessageLog.GetAllEntries();
            writer.Write(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                writer.WriteString(entries[i].Text);
                writer.Write(entries[i].Tick);
                writer.Write(entries[i].Serial);
            }

            List<string> announcements = MessageLog.GetPendingAnnouncementsSnapshot();
            writer.Write(announcements.Count);
            for (int i = 0; i < announcements.Count; i++)
                writer.WriteString(announcements[i]);

            writer.Write(MessageLog.FlashStamp);
            writer.Write(MessageLog.NextSerialValue);
        }

        public static void LoadMessageLog(SaveReader reader) => ReadMessageLog(reader).Apply();

        internal sealed class LoadedMessageLog
        {
            internal List<MessageLog.Entry> Entries;
            internal List<string> Announcements;
            internal int Flash, NextSerial;
            internal void Apply(List<CombatInteraction> history = null) => MessageLog.RestoreSession(Entries, Announcements, Flash, NextSerial, history);
        }

        internal static LoadedMessageLog ReadMessageLog(SaveReader reader)
        {
            int count = reader.ReadInt();
            var entries = new List<MessageLog.Entry>(count);
            for (int i = 0; i < count; i++)
            {
                entries.Add(new MessageLog.Entry(
                    reader.ReadString(),
                    reader.ReadInt(),
                    reader.ReadInt()));
            }

            int announcementCount = reader.ReadInt();
            var announcements = new List<string>(announcementCount);
            for (int i = 0; i < announcementCount; i++)
                announcements.Add(reader.ReadString());

            int flash = reader.ReadInt();
            int nextSerial = reader.ReadInt();
            return new LoadedMessageLog { Entries = entries, Announcements = announcements, Flash = flash, NextSerial = nextSerial };
        }

        public static void SavePlayerReputation(SaveWriter writer)
        {
            WriteIntDictionary(PlayerReputation.GetAll(), writer);
        }

        public static void LoadPlayerReputation(SaveReader reader)
        {
            PlayerReputation.Restore(ReadPlayerReputation(reader));
        }

        internal static Dictionary<string, int> ReadPlayerReputation(SaveReader reader) => OriginalEnemyIdentity.Reputation(ReadIntDictionary(reader));

        private static void SaveZone(Zone zone, SaveWriter writer)
        {
            writer.WriteString(zone.ZoneID);
            writer.WriteColor(zone.AmbientTint);
            // W0.2 — ambient is per-zone now, and OnZoneGenerated runs
            // only at generation: without this, every loaded zone would
            // silently revert to the default brightness.
            writer.Write(zone.AmbientLevel);
            // W1 — Urqu-bleed is a property of the place too. Persisted
            // now, while it is still always 0, so the W7 writer inherits a
            // field that keeps its value rather than one that looks like it
            // does (Docs/FELLING-W1-W2-PLAN.md §2.3).
            writer.Write(zone.UrquBleedLevel);
            writer.Write(zone.EntityVersion);
            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                    SaveCell(zone.Cells[x, y], writer);
            }
            if (SaveWriter.HasUpper(writer.WireVersion))
                WriteUpperCells(zone,writer);
            else if (zone.UpperLayout!=null)
                throw new InvalidDataException("An upper floor requires the extended zone format.");
        }

        private static void WriteUpperCells(Zone zone,SaveWriter writer)
        {
            var plan=zone.UpperLayout;
            writer.Write(plan?.Count ?? 0);
            if (plan==null) return;
            foreach (var cell in zone.UpperCells)
            {
                plan.TrySupport(cell.X,cell.Y,out var support);
                writer.Write(cell.X);
                writer.Write(cell.Y);
                writer.Write((int)support);
                SaveCell(cell,writer);
            }
            writer.Write(plan.StairCount);
            foreach (var cell in zone.UpperCells)
            {
                if (!plan.TryStair(cell.X,cell.Y,out var foot)) continue;
                writer.Write(foot.x);
                writer.Write(foot.y);
                writer.Write(cell.X);
                writer.Write(cell.Y);
            }
        }

        private static void ReadUpperCells(Zone zone,SaveReader reader)
        {
            int count=reader.ReadInt();
            if (count==0) return;
            if (count<0 || count>Zone.Width*Zone.Height)
                throw new InvalidDataException("Invalid upper floor size.");
            var layout=new UpperLevelLayout();
            var saved=new Cell[count];
            for (int i=0;i<count;i++)
            {
                int x=reader.ReadInt(),y=reader.ReadInt(),kind=reader.ReadInt();
                if ((uint)kind>(uint)UpperSupport.Span || !layout.TryAddSurface(x,y,(UpperSupport)kind))
                    throw new InvalidDataException("Invalid or duplicate upper support.");
                saved[i]=new Cell(x,y,zone,WalkLevel.Upper);
                LoadCell(saved[i],reader);
            }
            int stairs=reader.ReadInt();
            if (stairs<0 || stairs>count) throw new InvalidDataException("Invalid stair count.");
            for (int i=0;i<stairs;i++)
                if (!layout.TryAddStair(reader.ReadInt(),reader.ReadInt(),reader.ReadInt(),reader.ReadInt()))
                    throw new InvalidDataException("Invalid upper stair.");
            if (!zone.InstallUpperLevel(layout,true)) throw new InvalidDataException("Invalid upper floor.");
            foreach (var old in saved)
            {
                var cell=zone.GetCell(old.X,old.Y,WalkLevel.Upper);
                cell.IsInterior=old.IsInterior;
                cell.IsVisible=old.IsVisible;
                cell.Explored=old.Explored;
                cell.Objects=old.Objects;
            }
        }

        private static Zone LoadZone(SaveReader reader)
        {
            string zoneID = reader.ReadString();
            var zone = new Zone(zoneID);
            zone.AmbientTint = reader.ReadColor();
            zone.AmbientLevel = reader.ReadFloat();
            zone.UrquBleedLevel = reader.ReadFloat();
            int version = reader.ReadInt();
            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                    LoadCell(zone.Cells[x, y], reader);
            }
            if (SaveWriter.HasUpper(reader.WireVersion)) ReadUpperCells(zone,reader);
            zone.SetEntityVersionForLoad(version);
            zone.RebuildEntityCellsFromCells();
            return zone;
        }

        private static void SaveCell(Cell cell, SaveWriter writer)
        {
            writer.Write(cell.Explored);
            writer.Write(cell.IsVisible);
            writer.Write(cell.IsInterior);
            writer.Write(cell.Objects.Count);
            for (int i = 0; i < cell.Objects.Count; i++)
                writer.WriteEntityReference(cell.Objects[i]);
        }

        private static void LoadCell(Cell cell, SaveReader reader)
        {
            cell.Explored = reader.ReadBool();
            cell.IsVisible = reader.ReadBool();
            cell.IsInterior = reader.ReadBool();
            cell.Objects.Clear();
            int count = reader.ReadInt();
            if (count<0) throw new InvalidDataException("Invalid cell object count.");
            for (int i = 0; i < count; i++)
                cell.Objects.Add(reader.ReadEntityReference());
        }

        private static void SaveWorldMap(WorldMap map, SaveWriter writer)
        {
            writer.Write(map != null);
            if (map == null)
                return;

            writer.Write(map.Seed);
            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    writer.Write((int)map.Tiles[x, y]);
                    SavePointOfInterest(map.POIs[x, y], writer);
                }
            }
            // FormatVersion 4: Visited bitmap for fog-of-war.
            // Written in row-major order matching the Tiles loop above.
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    writer.Write(map.Visited[x, y]);
        }

        private static WorldMap LoadWorldMap(SaveReader reader)
        {
            if (!reader.ReadBool())
                return null;

            var map = new WorldMap(reader.ReadInt());
            for (int x = 0; x < WorldMap.Width; x++)
            {
                for (int y = 0; y < WorldMap.Height; y++)
                {
                    map.Tiles[x, y] = (BiomeType)reader.ReadInt();
                    map.POIs[x, y] = LoadPointOfInterest(reader);
                }
            }
            // FormatVersion 4: Visited bitmap. ReadHeader's strict
            // version check at SaveReader.ReadHeader (line ~131) means
            // we only reach here for v4+ saves, so the bitmap is always
            // present.
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    map.Visited[x, y] = reader.ReadBool();
            // W4.7 close-out 🔴 — Place.Profile is AUTHORED data that the
            // POI stream never carried, so a loaded world generated
            // profiled villages PLAIN (Cinderhold with no post, the
            // Drowned Ledger with no camp). Re-derive from the authoring
            // table rather than bumping the format: the table is the
            // source of truth, and this also heals saves already written.
            map.RehydrateAuthoredProfiles();
            // W5.7 close-out 🟡 — same lesson, second table: authored
            // sinkhole mouths exist only in SinkholeSites.All, which
            // fresh worldgen stamps and the POI stream never carried
            // for saves older than the site. Without this, a world
            // saved before a mouth was authored never grows it —
            // Ginmere stays unreachable in every pre-W5.6 world, which
            // is the exact "stored, not shipped" defect W5.6 closed.
            // Never overwrites: an existing POI (of any type) wins.
            map.RehydrateAuthoredSinkholes();
            map.RehydrateFellingSite();
            map.RehydrateRoot();
            map.RehydrateMorrowfast();
            map.RehydrateMultiCellPilot();
            return map;
        }

        private static void SavePointOfInterest(PointOfInterest poi, SaveWriter writer)
        {
            writer.Write(poi != null);
            if (poi == null)
                return;
            writer.Write((int)poi.Type);
            writer.WriteString(poi.Name);
            writer.WriteString(poi.Faction);
            writer.Write(poi.Tier);
            writer.WriteString(poi.BossBlueprint);
        }

        private static PointOfInterest LoadPointOfInterest(SaveReader reader)
        {
            if (!reader.ReadBool())
                return null;
            return new PointOfInterest(
                (POIType)reader.ReadInt(),
                OriginalEnemyIdentity.PlaceName(reader.ReadString()),
                OriginalEnemyIdentity.Faction(reader.ReadString()),
                reader.ReadInt(),
                OriginalEnemyIdentity.Blueprint(reader.ReadString()));
        }

        private static void SaveZoneConnection(ZoneConnection conn, SaveWriter writer)
        {
            writer.WriteString(conn.SourceZoneID);
            writer.Write(conn.SourceX);
            writer.Write(conn.SourceY);
            writer.WriteString(conn.TargetZoneID);
            writer.Write(conn.TargetX);
            writer.Write(conn.TargetY);
            writer.WriteString(conn.Type);
        }

        private static ZoneConnection LoadZoneConnection(SaveReader reader)
        {
            return new ZoneConnection
            {
                SourceZoneID = reader.ReadString(),
                SourceX = reader.ReadInt(),
                SourceY = reader.ReadInt(),
                TargetZoneID = reader.ReadString(),
                TargetX = reader.ReadInt(),
                TargetY = reader.ReadInt(),
                Type = reader.ReadString()
            };
        }

        private static void SaveSettlementManager(SettlementManager manager, SaveWriter writer)
        {
            writer.Write(manager != null);
            if (manager == null)
                return;

            var settlements = manager.GetAllSettlementsSnapshot();
            writer.Write(settlements.Count);
            foreach (var kvp in settlements)
            {
                writer.WriteString(kvp.Key);
                SaveSettlementState(kvp.Value, writer);
            }
        }

        private static SettlementManager LoadSettlementManager(SaveReader reader)
        {
            if (!reader.ReadBool())
                return null;

            int count = reader.ReadInt();
            var settlements = new Dictionary<string, SettlementState>(count);
            for (int i = 0; i < count; i++)
                settlements[reader.ReadString()] = LoadSettlementState(reader);

            var manager = new SettlementManager(null, null, activate: false);
            manager.RestoreSettlements(settlements);
            return manager;
        }

        // Reserve an entry in the existing settlement string section. Earlier
        // saves have no entry, and the binary layout and framing stay the same.
        private const string WeirContractDuePrefix = "@TineWeirContractDue:";

        private static void SaveSettlementState(SettlementState state, SaveWriter writer)
        {
            writer.WriteString(state.SettlementId);
            writer.WriteString(state.SettlementName);
            writer.Write(state.LastAdvancedTurn);

            writer.Write(state.Sites.Count);
            foreach (var kvp in state.Sites)
            {
                writer.WriteString(kvp.Key);
                SaveRepairableSiteState(kvp.Value, writer);
            }

            List<string> conditions = state.GetConditionsSnapshot();
            if (state.WeirContractDueTick is int due)
                conditions.Add(WeirContractDuePrefix + due.ToString(CultureInfo.InvariantCulture));
            writer.Write(conditions.Count);
            for (int i = 0; i < conditions.Count; i++)
                writer.WriteString(conditions[i]);

            List<string> pending = state.GetPendingMessagesSnapshot();
            writer.Write(pending.Count);
            for (int i = 0; i < pending.Count; i++)
                writer.WriteString(pending[i]);
        }

        private static SettlementState LoadSettlementState(SaveReader reader)
        {
            var state = new SettlementState
            {
                SettlementId = reader.ReadString(),
                SettlementName = reader.ReadString(),
                LastAdvancedTurn = reader.ReadInt()
            };

            int siteCount = reader.ReadInt();
            var sites = new Dictionary<string, RepairableSiteState>(siteCount);
            for (int i = 0; i < siteCount; i++)
                sites[reader.ReadString()] = LoadRepairableSiteState(reader);

            int conditionCount = reader.ReadInt();
            var conditions = new List<string>(conditionCount);
            for (int i = 0; i < conditionCount; i++)
            {
                string entry = reader.ReadString();
                if (state.SettlementId == TineCompositionPlan.ZoneID && entry != null
                    && entry.StartsWith(WeirContractDuePrefix, StringComparison.Ordinal))
                {
                    if (int.TryParse(entry.Substring(WeirContractDuePrefix.Length), NumberStyles.None,
                        CultureInfo.InvariantCulture, out int due)) state.WeirContractDueTick = due;
                    continue;
                }
                conditions.Add(entry);
            }

            int pendingCount = reader.ReadInt();
            var pending = new List<string>(pendingCount);
            for (int i = 0; i < pendingCount; i++)
                pending.Add(reader.ReadString());

            state.RestoreCollections(sites, conditions, pending);
            return state;
        }

        private static void SaveRepairableSiteState(RepairableSiteState site, SaveWriter writer)
        {
            writer.WriteString(site.SiteId);
            writer.Write((int)site.SiteType);
            writer.Write((int)site.ProblemType);
            writer.Write((int)site.Stage);
            writer.Write(site.Severity);
            writer.Write((int)site.ResolvedByMethod);
            writer.Write(site.ResolvedAtTurn);
            writer.Write(site.RelapseAtTurn.HasValue);
            if (site.RelapseAtTurn.HasValue)
                writer.Write(site.RelapseAtTurn.Value);
            writer.Write((int)site.OutcomeTier);
        }

        private static RepairableSiteState LoadRepairableSiteState(SaveReader reader)
        {
            var site = new RepairableSiteState
            {
                SiteId = reader.ReadString(),
                SiteType = (RepairableSiteType)reader.ReadInt(),
                ProblemType = (RepairProblemType)reader.ReadInt(),
                Stage = (RepairStage)reader.ReadInt(),
                Severity = reader.ReadInt(),
                ResolvedByMethod = (RepairMethodId)reader.ReadInt(),
                ResolvedAtTurn = reader.ReadInt()
            };
            site.RelapseAtTurn = reader.ReadBool() ? reader.ReadInt() : (int?)null;
            site.OutcomeTier = (RepairOutcomeTier)reader.ReadInt();
            return site;
        }

        private static void SaveStat(Stat stat, SaveWriter writer)
        {
            writer.WriteString(stat.Name);
            writer.WriteString(stat.sValue);
            writer.Write(stat.BaseValue);
            writer.Write(stat.Bonus);
            writer.Write(stat.Penalty);
            writer.Write(stat.Boost);
            writer.Write(stat.Min);
            writer.Write(stat.Max);
        }

        private static Stat LoadStat(SaveReader reader)
        {
            return new Stat
            {
                Name = reader.ReadString(),
                sValue = reader.ReadString(),
                BaseValue = reader.ReadInt(),
                Bonus = reader.ReadInt(),
                Penalty = reader.ReadInt(),
                Boost = reader.ReadInt(),
                Min = reader.ReadInt(),
                Max = reader.ReadInt()
            };
        }

        private static void SavePart(Part part, SaveWriter writer)
        {
            WriteTypeName(part.GetType(), writer);
            part.OnBeforeSave(writer);

            if (part is StatusEffectsPart status)
                SaveStatusEffectsPart(status, writer);
            else if (part is BitLockerPart bits)
                SaveBitLockerPart(bits, writer);
            else if (part is InventoryPart inventory)
                SaveInventoryPart(inventory, writer);
            else if (part is ActivatedAbilitiesPart abilities)
                SaveActivatedAbilitiesPart(abilities, writer);
            else if (part is Body body)
                SaveBody(body, writer);
            else if (part is BrainPart brain)
                SaveBrainPart(brain, writer);
            else if (part is ISaveSerializable serializable)
                serializable.Save(writer);
            else
                WritePublicFields(part, writer);

            part.OnAfterSave(writer);
        }

        private static Part LoadPart(SaveReader reader)
        {
            Type type = ResolveType(reader.ReadString());
            if (type == null || type.IsAbstract || !typeof(Part).IsAssignableFrom(type))
                return null;

            var part = (Part)Activator.CreateInstance(type);
            if (part is StatusEffectsPart status)
                LoadStatusEffectsPart(status, reader);
            else if (part is BitLockerPart bits)
                LoadBitLockerPart(bits, reader);
            else if (part is InventoryPart inventory)
                LoadInventoryPart(inventory, reader);
            else if (part is ActivatedAbilitiesPart abilities)
                LoadActivatedAbilitiesPart(abilities, reader);
            else if (part is Body body)
                LoadBody(body, reader);
            else if (part is BrainPart brain)
                LoadBrainPart(brain, reader);
            else if (part is ISaveSerializable serializable)
                serializable.Load(reader);
            else
                ReadPublicFields(part, reader);

            if(part is CavesOfOoo.Skills.BaseSkillPart skill &&
                (skill.Rank < 0 || skill.BonusRank < 0 || (skill.Rank == 0 && skill.BonusRank == 0)
                || skill.Rank > CavesOfOoo.Skills.SkillRanks.Maximum(skill.GetType().Name)))
                throw new InvalidDataException("Invalid saved skill rank: "+skill.GetType().Name);
            return part;
        }

        private static void SaveStatusEffectsPart(StatusEffectsPart part, SaveWriter writer)
        {
            IReadOnlyList<Effect> effects = part.GetAllEffects();
            writer.Write(effects.Count);
            for (int i = 0; i < effects.Count; i++)
                SaveEffect(effects[i], writer);
        }

        private static void LoadStatusEffectsPart(StatusEffectsPart part, SaveReader reader)
        {
            int count = reader.ReadInt();
            var effects = new List<Effect>(count);
            for (int i = 0; i < count; i++)
                effects.Add(LoadEffect(reader));
            part.RestoreEffectsForLoad(effects);
        }

        private static void SaveEffect(Effect effect, SaveWriter writer)
        {
            WriteTypeName(effect.GetType(), writer);
            effect.OnBeforeSave(writer);
            writer.Write(effect.Duration);
            WritePublicFields(effect, writer, EffectFieldFilter);
            if (SaveWriter.HasCombat(writer.WireVersion)) CombatHistory.SaveOrigins(writer, effect);
            effect.OnAfterSave(writer);
        }

        private static Effect LoadEffect(SaveReader reader)
        {
            Type type = ResolveType(reader.ReadString());
            if (type == null || type.IsAbstract || !typeof(Effect).IsAssignableFrom(type))
                return null;

            // Bypass constructors via FormatterServices — many concrete effects
            // (SmolderingEffect, FrozenEffect, PoisonedEffect, ...) declare
            // parameterized constructors only. Activator.CreateInstance(type)
            // would throw MissingMethodException for those, breaking save load
            // for any creature with a status effect. Field-level deserialization
            // below restores the state the constructor would have set, so
            // skipping ctor invocation is safe.
            var effect = (Effect)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
            effect.Duration = reader.ReadInt();
            ReadPublicFields(effect, reader);
            if (SaveWriter.HasCombat(reader.WireVersion)) CombatHistory.ReadOrigins(reader, effect);
            return effect;
        }

        private static void SaveBitLockerPart(BitLockerPart part, SaveWriter writer)
        {
            var bits = part.GetBitsSnapshot();
            writer.Write(bits.Count);
            foreach (var kvp in bits)
            {
                writer.Write(kvp.Key);
                writer.Write(kvp.Value);
            }

            var recipes = new List<string>(part.GetKnownRecipes());
            writer.Write(recipes.Count);
            for (int i = 0; i < recipes.Count; i++)
                writer.WriteString(recipes[i]);
        }

        private static void LoadBitLockerPart(BitLockerPart part, SaveReader reader)
        {
            int bitCount = reader.ReadInt();
            var bits = new Dictionary<char, int>(bitCount);
            for (int i = 0; i < bitCount; i++)
                bits[reader.ReadChar()] = reader.ReadInt();

            int recipeCount = reader.ReadInt();
            var recipes = new List<string>(recipeCount);
            for (int i = 0; i < recipeCount; i++)
                recipes.Add(reader.ReadString());

            part.RestoreBitsAndRecipes(bits, recipes);
        }

        private static void SaveInventoryPart(InventoryPart part, SaveWriter writer)
        {
            writer.Write(part.MaxWeight);
            writer.Write(part.Objects.Count);
            for (int i = 0; i < part.Objects.Count; i++)
                writer.WriteEntityReference(part.Objects[i]);

            writer.Write(part.EquippedItems.Count);
            foreach (var kvp in part.EquippedItems)
            {
                writer.WriteString(kvp.Key);
                writer.WriteEntityReference(kvp.Value);
            }
        }

        private static void LoadInventoryPart(InventoryPart part, SaveReader reader)
        {
            part.MaxWeight = reader.ReadInt();
            part.Objects.Clear();
            int count = reader.ReadInt();
            for (int i = 0; i < count; i++)
                part.Objects.Add(reader.ReadEntityReference());

            part.EquippedItems.Clear();
            int equippedCount = reader.ReadInt();
            for (int i = 0; i < equippedCount; i++)
                part.EquippedItems[reader.ReadString()] = reader.ReadEntityReference();
        }

        private static void SaveActivatedAbilitiesPart(ActivatedAbilitiesPart part, SaveWriter writer)
        {
            writer.Write(part.AbilityList.Count);
            for (int i = 0; i < part.AbilityList.Count; i++)
                WritePublicFields(part.AbilityList[i], writer);

            writer.Write(part.SlotAssignments?.Length ?? 0);
            if (part.SlotAssignments != null)
            {
                for (int i = 0; i < part.SlotAssignments.Length; i++)
                    writer.WriteGuid(part.SlotAssignments[i]);
            }
        }

        private static void LoadActivatedAbilitiesPart(ActivatedAbilitiesPart part, SaveReader reader)
        {
            part.AbilityByGuid.Clear();
            part.AbilityList.Clear();
            int count = reader.ReadInt();
            for (int i = 0; i < count; i++)
            {
                var ability = new ActivatedAbility();
                ReadPublicFields(ability, reader);
                part.AbilityList.Add(ability);
                part.AbilityByGuid[ability.ID] = ability;
            }

            int slots = reader.ReadInt();
            part.SlotAssignments = new Guid[ActivatedAbilitiesPart.SlotCount];
            for (int i = 0; i < slots; i++)
            {
                Guid id = reader.ReadGuid();
                if (i < part.SlotAssignments.Length)
                    part.SlotAssignments[i] = id;
            }
            part.MigrateLegacyAssignments();
        }

        private static void SaveBody(Body body, SaveWriter writer)
        {
            SaveBodyPart(body.GetBody(), writer);
            writer.Write(body.DismemberedParts.Count);
            for (int i = 0; i < body.DismemberedParts.Count; i++)
            {
                SaveBodyPart(body.DismemberedParts[i].Part, writer);
                writer.Write(body.DismemberedParts[i].ParentPartID);
                writer.Write(body.DismemberedParts[i].OriginalPosition);
            }
        }

        private static void LoadBody(Body body, SaveReader reader)
        {
            body.SetBody(LoadBodyPart(reader));
            body.DismemberedParts.Clear();
            int count = reader.ReadInt();
            for (int i = 0; i < count; i++)
            {
                body.DismemberedParts.Add(new DismemberedPart
                {
                    Part = LoadBodyPart(reader),
                    ParentPartID = reader.ReadInt(),
                    OriginalPosition = reader.ReadInt()
                });
            }
        }

        private static void SaveBodyPart(BodyPart part, SaveWriter writer)
        {
            writer.Write(part != null);
            if (part == null)
                return;

            writer.WriteString(part.Type);
            writer.WriteString(part.VariantType);
            writer.WriteString(part.Description);
            writer.WriteString(part.DescriptionPrefix);
            writer.WriteString(part.Name);
            writer.WriteString(part.SupportsDependent);
            writer.WriteString(part.DependsOn);
            writer.WriteString(part.RequiresType);
            writer.WriteString(part.Manager);
            writer.Write(part.Category);
            writer.Write(part._Laterality);
            writer.Write(part.RequiresLaterality);
            writer.Write(part.Mobility);
            writer.Write(part.TargetWeight);
            writer.Write(part.Flags);
            writer.Write(part.Position);
            writer.WriteString(part.DefaultBehaviorBlueprint);
            writer.Write(part.ID);
            writer.WriteEntityReference(part._Equipped);
            writer.WriteEntityReference(part._Cybernetics);
            writer.WriteEntityReference(part._DefaultBehavior);

            writer.Write(part.Parts?.Count ?? 0);
            if (part.Parts != null)
            {
                for (int i = 0; i < part.Parts.Count; i++)
                    SaveBodyPart(part.Parts[i], writer);
            }
        }

        private static BodyPart LoadBodyPart(SaveReader reader)
        {
            if (!reader.ReadBool())
                return null;

            var part = new BodyPart
            {
                Type = reader.ReadString(),
                VariantType = reader.ReadString(),
                Description = reader.ReadString(),
                DescriptionPrefix = reader.ReadString(),
                Name = reader.ReadString(),
                SupportsDependent = reader.ReadString(),
                DependsOn = reader.ReadString(),
                RequiresType = reader.ReadString(),
                Manager = reader.ReadString(),
                Category = reader.ReadInt(),
                _Laterality = reader.ReadInt(),
                RequiresLaterality = reader.ReadInt(),
                Mobility = reader.ReadInt(),
                TargetWeight = reader.ReadInt(),
                Flags = reader.ReadInt(),
                Position = reader.ReadInt(),
                DefaultBehaviorBlueprint = OriginalEnemyIdentity.Blueprint(reader.ReadString())
            };
            part.ID = reader.ReadInt();
            part._Equipped = reader.ReadEntityReference();
            part._Cybernetics = reader.ReadEntityReference();
            part._DefaultBehavior = reader.ReadEntityReference();

            int childCount = reader.ReadInt();
            if (childCount > 0)
                part.Parts = new List<BodyPart>(childCount);

            for (int i = 0; i < childCount; i++)
            {
                BodyPart child = LoadBodyPart(reader);
                if (child == null)
                    continue;
                child.ParentPart = part;
                part.Parts.Add(child);
            }
            return part;
        }

        private static void SaveBrainPart(BrainPart brain, SaveWriter writer)
        {
            writer.Write(brain.SightRadius);
            writer.Write(brain.Wanders);
            writer.Write(brain.WandersRandomly);
            writer.Write(brain.FleeThreshold);
            writer.Write(brain.Passive);
            writer.Write((int)brain.CurrentState);
            writer.WriteEntityReference(brain.Target);
            writer.Write(brain.InConversation);
            writer.Write(brain.PersonalEnemies.Count);
            foreach (Entity enemy in brain.PersonalEnemies)
                writer.WriteEntityReference(enemy);
            writer.WriteString(brain.CurrentZone?.ZoneID);
            writer.Write(brain.StartingCellX);
            writer.Write(brain.StartingCellY);
            writer.Write(brain.Staying);
            writer.WriteString(brain.LastThought);
            writer.Write(brain.ThinkOutLoud);

            // Followers F.1.3 — leader/follower data substrate.
            // PartyLeader is a public Entity field → token-system ref.
            // PartyMembers is a HashSet<Entity> → length-prefixed loop.
            // SL.8 contract: identity preserved across save graph.
            writer.WriteEntityReference(brain.PartyLeader);
            writer.Write(brain.PartyMembers.Count);
            foreach (Entity member in brain.PartyMembers)
                writer.WriteEntityReference(member);

            List<GoalHandler> goals = brain.GetGoalsSnapshot();
            int serializableCount = 0;
            for (int i = 0; i < goals.Count; i++)
            {
                if (goals[i] != null && goals[i].GetType().Name != "DelegateGoal")
                    serializableCount++;
            }

            writer.Write(serializableCount);
            for (int i = 0; i < goals.Count; i++)
            {
                if (goals[i] == null || goals[i].GetType().Name == "DelegateGoal")
                    continue;
                SaveGoal(goals[i], writer);
            }
        }

        private static void LoadBrainPart(BrainPart brain, SaveReader reader)
        {
            brain.SightRadius = reader.ReadInt();
            brain.Wanders = reader.ReadBool();
            brain.WandersRandomly = reader.ReadBool();
            brain.FleeThreshold = reader.ReadFloat();
            brain.Passive = reader.ReadBool();
            brain.CurrentState = (AIState)reader.ReadInt();
            brain.Target = reader.ReadEntityReference();
            brain.InConversation = reader.ReadBool();
            brain.PersonalEnemies.Clear();
            int enemyCount = reader.ReadInt();
            for (int i = 0; i < enemyCount; i++)
            {
                Entity enemy = reader.ReadEntityReference();
                if (enemy != null)
                    brain.PersonalEnemies.Add(enemy);
            }
            brain.CurrentZone = reader.FindZone(reader.ReadString());
            brain.StartingCellX = reader.ReadInt();
            brain.StartingCellY = reader.ReadInt();
            brain.Staying = reader.ReadBool();
            brain.LastThought = reader.ReadString();
            brain.ThinkOutLoud = reader.ReadBool();
            brain.Rng = new System.Random();

            // Followers F.1.3 — mirror the save-side write at line 1432.
            // PartyLeader entity ref then PartyMembers count + each entity ref.
            // ReadPublicFields can't be used here because BrainPart has an
            // explicit handler; field order must match the save side exactly.
            brain.PartyLeader = reader.ReadEntityReference();
            brain.PartyMembers.Clear();
            int memberCount = reader.ReadInt();
            for (int i = 0; i < memberCount; i++)
            {
                Entity member = reader.ReadEntityReference();
                if (member != null)
                    brain.PartyMembers.Add(member);
            }

            int goalCount = reader.ReadInt();
            var goals = new List<GoalHandler>(goalCount);
            for (int i = 0; i < goalCount; i++)
            {
                GoalHandler goal = LoadGoal(reader);
                if (goal == null)
                    continue;
                goal.ParentHandler = goals.Count > 0 ? goals[goals.Count - 1] : null;
                goals.Add(goal);
            }
            brain.RestoreGoalsForLoad(goals);
        }

        private static void SaveGoal(GoalHandler goal, SaveWriter writer)
        {
            WriteTypeName(goal.GetType(), writer);
            writer.Write(goal.Age);
            bool raised = SaveWriter.HasUpper(writer.WireVersion) &&
                goal is KillGoal { LastSeenLevel: WalkLevel.Upper };
            WritePublicFields(goal, writer, raised ? SavedGoalField : GoalFieldFilter);
        }

        private static GoalHandler LoadGoal(SaveReader reader)
        {
            Type type = ResolveType(reader.ReadString());
            if (type == null || type.IsAbstract || !typeof(GoalHandler).IsAssignableFrom(type) || type.Name == "DelegateGoal")
                return null;

            // Bypass constructors via FormatterServices — most concrete goals
            // (LayRuneGoal, MoveToGoal, WaitGoal, KillGoal, FleeGoal,
            // DisposeOfCorpseGoal, ...) declare parameterized constructors
            // only. Activator.CreateInstance(type) would throw
            // MissingMethodException for those, breaking save load for any
            // NPC with goals on the stack. Field-level deserialization below
            // restores the state the constructor would have set, so skipping
            // ctor invocation is safe.
            var goal = (GoalHandler)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
            goal.Age = reader.ReadInt();
            ReadPublicFields(goal, reader);
            return goal;
        }

        private static void WritePublicFields(object obj, SaveWriter writer, Func<FieldInfo, bool> include = null)
        {
            if (writer.UseLegacyFieldWriters)
            {
                FieldInfo[] fields = GetSerializablePublicFields(obj.GetType(), include);
                writer.Write(fields.Length);
                for (int i = 0; i < fields.Length; i++)
                {
                    writer.WriteString(fields[i].Name);
                    WriteFieldValue(fields[i].FieldType, fields[i].GetValue(obj), writer);
                }
                return;
            }

            var plan = GetSerializableFieldWriters(obj.GetType(), include);
            writer.Write(plan.Length);
            for (int i = 0; i < plan.Length; i++)
            {
                writer.WriteBytes(plan[i].EncodedName);
                plan[i].WriteCurrentValue(obj, writer);
            }
        }

        private static void ReadPublicFields(object obj, SaveReader reader)
        {
            int count = reader.ReadInt();
            Type type = obj.GetType();
            for (int i = 0; i < count; i++)
            {
                string name = reader.ReadString();
                FieldInfo field = GetField(type, name);
                Type fieldType = field != null ? field.FieldType : typeof(object);
                object value = ReadFieldValue(fieldType, reader);
                if (field != null && !field.IsInitOnly && value != SkipValue.Instance)
                    field.SetValue(obj, value);
            }
        }

        private static FieldInfo[] GetSerializablePublicFields(Type type, Func<FieldInfo, bool> include)
        {
            FieldInfo[] fields;
            lock (FieldCacheGate)
            {
                if (!PublicFieldCache.TryGetValue(type, out fields))
                {
                    var result = new List<FieldInfo>();
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (!field.IsPublic && !field.IsDefined(typeof(SavedSnapshotAttribute), false)) continue;
                        if (field.IsStatic || field.IsInitOnly || Attribute.IsDefined(field, typeof(NonSerializedAttribute))) continue;
                        if (field.Name == nameof(Part.ParentEntity)
                            || (field.Name == nameof(Effect.Owner) && field.FieldType == typeof(Entity))) continue;
                        if (CanSerializeType(field.FieldType)) result.Add(field);
                    }
                    fields = result.ToArray();
                    PublicFieldCache[type] = fields;
                }
                if (include == null) return fields;
                // Arbitrary caller predicates may close over mutable state. Cache
                // only the two fixed serializer categories, never delegate results generally.
                Dictionary<Type, FieldInfo[]> cache = ReferenceEquals(include, EffectFieldFilter) ? EffectFieldCache
                    : ReferenceEquals(include, GoalFieldFilter) ? GoalFieldCache : null;
                if (cache != null)
                {
                    if (!cache.TryGetValue(type, out var filtered))
                    { filtered = Array.FindAll(fields, field => include(field)); cache[type] = filtered; }
                    return filtered;
                }
            }
            return Array.FindAll(fields, field => include(field));
        }

        private static FieldInfo GetField(Type type, string name)
        {
            lock (FieldCacheGate)
            {
                if (!ReadFieldCache.TryGetValue(type, out var fields))
                { fields = new Dictionary<string, FieldInfo>(StringComparer.Ordinal); ReadFieldCache[type] = fields; }
                if (fields.TryGetValue(name, out var known)) return known;
                for (Type current = type; current != null; current = current.BaseType)
                {
                    FieldInfo field = current.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (field != null) { fields[name] = field; return field; }
                }
                fields[name] = null;
                return null;
            }
        }

        private static bool CanSerializeType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type.IsPrimitive || type == typeof(string) || type == typeof(Guid) || type.IsEnum)
                return true;
            if (type == typeof(Entity))
                return true;
            if (typeof(Delegate).IsAssignableFrom(type) || typeof(UnityEngine.Object).IsAssignableFrom(type))
                return false;
            if (type.IsArray)
                return CanSerializeType(type.GetElementType());
            if (typeof(IList).IsAssignableFrom(type))
                return true;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>))
                return true;
            if (type.IsClass && type.GetConstructor(Type.EmptyTypes) != null)
                return true;
            return false;
        }

        private static void WriteFieldValue(Type type, object value, SaveWriter writer)
        {
            Type nullable = Nullable.GetUnderlyingType(type);
            if (nullable != null)
            {
                writer.Write(value != null);
                if (value != null)
                    WriteFieldValue(nullable, value, writer);
                return;
            }

            if (type == typeof(int)) writer.Write((int)value);
            else if (type == typeof(long)) writer.Write((long)value);
            else if (type == typeof(float)) writer.Write((float)value);
            else if (type == typeof(double)) writer.Write((double)value);
            else if (type == typeof(bool)) writer.Write((bool)value);
            else if (type == typeof(char)) writer.Write((char)value);
            else if (type == typeof(string)) writer.WriteString((string)value);
            else if (type == typeof(Guid)) writer.WriteGuid((Guid)value);
            else if (type.IsEnum) writer.Write(Convert.ToInt32(value));
            else if (type == typeof(Entity)) writer.WriteEntityReference((Entity)value);
            else if (type.IsArray)
            {
                Array array = (Array)value;
                writer.Write(array?.Length ?? -1);
                if (array != null)
                {
                    Type elementType = type.GetElementType();
                    for (int i = 0; i < array.Length; i++)
                        WriteFieldValue(elementType, array.GetValue(i), writer);
                }
            }
            else if (typeof(IList).IsAssignableFrom(type))
            {
                IList list = (IList)value;
                writer.Write(list?.Count ?? -1);
                if (list != null)
                {
                    Type elementType = GetListElementType(type);
                    for (int i = 0; i < list.Count; i++)
                        WriteCollectionElement(elementType, list[i], writer);
                }
            }
            else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>))
            {
                IEnumerable set = (IEnumerable)value;
                if (set == null)
                {
                    writer.Write(-1);
                }
                else
                {
                    var values = new List<object>();
                    foreach (object item in set)
                        values.Add(item);

                    Type elementType = type.GetGenericArguments()[0];
                    writer.Write(values.Count);
                    for (int i = 0; i < values.Count; i++)
                        WriteCollectionElement(elementType, values[i], writer);
                }
            }
            else
            {
                WriteTypedObject(type, value, writer);
            }
        }

        private static object ReadFieldValue(Type type, SaveReader reader)
        {
            Type nullable = Nullable.GetUnderlyingType(type);
            if (nullable != null)
                return reader.ReadBool() ? ReadFieldValue(nullable, reader) : null;

            if (type == typeof(object))
                return SkipValue.Instance;
            if (type == typeof(int)) return reader.ReadInt();
            if (type == typeof(long)) return reader.ReadLong();
            if (type == typeof(float)) return reader.ReadFloat();
            if (type == typeof(double)) return reader.ReadDouble();
            if (type == typeof(bool)) return reader.ReadBool();
            if (type == typeof(char)) return reader.ReadChar();
            if (type == typeof(string)) return reader.ReadString();
            if (type == typeof(Guid)) return reader.ReadGuid();
            if (type.IsEnum) return Enum.ToObject(type, reader.ReadInt());
            if (type == typeof(Entity)) return reader.ReadEntityReference();
            if (type.IsArray)
            {
                int count = reader.ReadInt();
                if (count < 0)
                    return null;
                Type elementType = type.GetElementType();
                Array array = Array.CreateInstance(elementType, count);
                for (int i = 0; i < count; i++)
                    array.SetValue(ReadFieldValue(elementType, reader), i);
                return array;
            }
            if (typeof(IList).IsAssignableFrom(type))
            {
                int count = reader.ReadInt();
                if (count < 0)
                    return null;
                Type elementType = GetListElementType(type);
                IList list = (IList)Activator.CreateInstance(type);
                for (int i = 0; i < count; i++)
                    list.Add(ReadCollectionElement(elementType, reader));
                return list;
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>))
            {
                int count = reader.ReadInt();
                if (count < 0)
                    return null;
                Type elementType = type.GetGenericArguments()[0];
                object set = Activator.CreateInstance(type);
                MethodInfo add = type.GetMethod("Add", new[] { elementType });
                for (int i = 0; i < count; i++)
                    add.Invoke(set, new[] { ReadCollectionElement(elementType, reader) });
                return set;
            }
            return ReadTypedObject(type, reader);
        }

        private static void WriteCollectionElement(Type elementType, object value, SaveWriter writer)
        {
            if (IsSimpleValueType(elementType) || elementType == typeof(Entity))
                WriteFieldValue(elementType, value, writer);
            else
                WriteTypedObject(elementType, value, writer);
        }

        private static object ReadCollectionElement(Type elementType, SaveReader reader)
        {
            if (IsSimpleValueType(elementType) || elementType == typeof(Entity))
                return ReadFieldValue(elementType, reader);
            return ReadTypedObject(elementType, reader);
        }

        private static bool IsSimpleValueType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type.IsPrimitive || type == typeof(string) || type == typeof(Guid) || type.IsEnum;
        }

        private static void WriteTypedObject(Type declaredType, object value, SaveWriter writer)
        {
            writer.Write(value != null);
            if (value == null)
                return;

            Type actualType = value.GetType();
            bool writesConcreteType = declaredType == null || declaredType.IsAbstract || declaredType.IsInterface || actualType != declaredType;
            writer.Write(writesConcreteType);
            if (writesConcreteType)
                WriteTypeName(actualType, writer);

            if (value is Entity entity)
                writer.WriteEntityReference(entity);
            else
                WritePublicFields(value, writer);
        }

        private static object ReadTypedObject(Type declaredType, SaveReader reader)
        {
            if (!reader.ReadBool())
                return null;

            Type type = declaredType;
            if (reader.ReadBool())
                type = ResolveType(reader.ReadString());

            if (type == typeof(Entity))
                return reader.ReadEntityReference();
            if (type == null || type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
                return null;

            object obj = Activator.CreateInstance(type);
            ReadPublicFields(obj, reader);
            return obj;
        }

        private static Type GetListElementType(Type type)
        {
            if (type.IsArray)
                return type.GetElementType();
            if (type.IsGenericType)
                return type.GetGenericArguments()[0];
            return typeof(object);
        }

        private static void WriteStringDictionary(Dictionary<string, string> dict, SaveWriter writer)
        {
            writer.Write(dict?.Count ?? 0);
            if (dict == null)
                return;
            foreach (var kvp in dict)
            {
                writer.WriteString(kvp.Key);
                writer.WriteString(kvp.Value);
            }
        }

        private static Dictionary<string, string> ReadStringDictionary(SaveReader reader)
        {
            int count = reader.ReadInt();
            var dict = new Dictionary<string, string>(count);
            for (int i = 0; i < count; i++)
                dict[reader.ReadString()] = reader.ReadString();
            return dict;
        }

        private static void WriteIntDictionary(Dictionary<string, int> dict, SaveWriter writer)
        {
            writer.Write(dict?.Count ?? 0);
            if (dict == null)
                return;
            foreach (var kvp in dict)
            {
                writer.WriteString(kvp.Key);
                writer.Write(kvp.Value);
            }
        }

        private static Dictionary<string, int> ReadIntDictionary(SaveReader reader)
        {
            int count = reader.ReadInt();
            var dict = new Dictionary<string, int>(count);
            for (int i = 0; i < count; i++)
                dict[reader.ReadString()] = reader.ReadInt();
            return dict;
        }

        private static string GetTypeName(Type type) => type.AssemblyQualifiedName;

        private static Type ResolveType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return null;

            Type type = Type.GetType(typeName);
            if (type != null)
                return type;

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                type = assemblies[i].GetType(typeName);
                if (type != null)
                    return type;
            }
            return null;
        }

        private sealed class SkipValue
        {
            public static readonly SkipValue Instance = new SkipValue();
        }
    }
}
