using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace CavesOfOoo.Core
{
    public static partial class SaveGraphSerializer
    {
        // A Beating crossing saves every visited floor, including earlier
        // regions. Reuse a block only during this capture, for a plain floor
        // with the same three concrete data parts and the same ordered tags.
        // IDs, entity tokens and owner order always go through the live writer.
        internal sealed class TerrainBodies
        {
            static readonly bool supported = Plain(typeof(RenderPart), 13) && Plain(typeof(PhysicsPart), 9) &&
                Plain(typeof(ExaminablePart), 1);
            readonly Dictionary<(string blueprint, int? surface), Sample> samples = new();

            static bool Plain(Type type, int fields)
            {
                // A new saved field, custom writer or nontrivial hook automatically
                // restores the full path. The snapshot names every existing field.
                var signature = new[] { typeof(SaveWriter) };
                return !typeof(ISaveSerializable).IsAssignableFrom(type)
                    && type.GetMethod(nameof(Part.OnBeforeSave), signature)?.DeclaringType == typeof(Part)
                    && type.GetMethod(nameof(Part.OnAfterSave), signature)?.DeclaringType == typeof(Part)
                    && GetSerializablePublicFields(type, null).Length == fields;
            }

            internal bool TryWrite(Entity owner, SaveWriter writer)
            {
                if (!supported || owner.BlueprintName is not { Length: > 0 and <= 128 } name ||
                    owner.Parts.Count != 3 || owner.Tags is not { Count: <= 6 } || !owner.HasTag("Terrain") ||
                    owner.Properties?.Count != 0 || owner.IntProperties is not { Count: <= 1 } || owner.Statistics.Count != 0 ||
                    owner.Parts[0] is not RenderPart r || r.GetType() != typeof(RenderPart) ||
                    !string.IsNullOrEmpty(r.VisualID) ||
                    owner.Parts[1] is not PhysicsPart p || p.GetType() != typeof(PhysicsPart) ||
                    p.InInventory != null || p.Equipped != null ||
                    owner.Parts[2] is not ExaminablePart e || e.GetType() != typeof(ExaminablePart)) return false;
                // The first floor visited often carries a site-specific skin.
                // Keep it out of the plain-floor slot. A saved wear value is
                // part of the key, including the distinction between 0 and absent.
                int? surface = null;
                foreach (var property in owner.IntProperties)
                {
                    if (property.Key != BeatingPassageBuilder.Surface) return false;
                    surface = property.Value;
                }
                if (!samples.TryGetValue((name, surface), out var sample))
                {
                    if (samples.Count == 32 || e.Text is { Length: > 2048 }) return false;
                    using var buffer = new MemoryStream();
                    WriteEntityContents(owner, new SaveWriter(buffer));
                    sample = buffer.Length <= 4096 ? new Sample(owner, r, p, e, buffer.ToArray()) : null;
                    samples.Add((name, surface), sample);
                }
                if (sample == null || !sample.Matches(owner, r, p, e)) return false;
                writer.WriteBytes(sample.Bytes);
                return true;
            }

            sealed class Sample
            {
                internal readonly byte[] Bytes;
                readonly KeyValuePair<string, string>[] tags;
                readonly string display, glyph, color, background, variants, detail, tileColor, tile, visual, variant;
                readonly EntityVisualFacing facing;
                readonly int layer, weight, throwBase, height, intercept;
                readonly bool visible, solid, takeable;
                readonly string category, text;

                internal Sample(Entity owner, RenderPart r, PhysicsPart p, ExaminablePart e, byte[] bytes)
                {
                    Bytes = bytes;
                    tags = new KeyValuePair<string, string>[owner.Tags.Count];
                    int i = 0;
                    foreach (var pair in owner.Tags) tags[i++] = pair;
                    display = r.DisplayName; glyph = r.RenderString; color = r.ColorString;
                    background = r.BackgroundColor; variants = r.GlyphVariants; detail = r.DetailColor;
                    tileColor = r.TileColor; tile = r.Tile; visual = r.VisualID; variant = r.VisualVariant;
                    facing = r.VisualFacing; layer = r.RenderLayer; visible = r.Visible;
                    solid = p.Solid; weight = p.Weight; takeable = p.Takeable; category = p.Category;
                    throwBase = BitConverter.SingleToInt32Bits(p.ThrowBase);
                    height = BitConverter.SingleToInt32Bits(p.ThrowHeight);
                    intercept = p.ThrowIntercept; text = e.Text;
                }

                internal bool Matches(Entity owner, RenderPart r, PhysicsPart p, ExaminablePart e)
                {
                    if (tags.Length != owner.Tags.Count) return false;
                    int i = 0;
                    foreach (var pair in owner.Tags)
                    {
                        if (tags[i].Key != pair.Key || tags[i].Value != pair.Value) return false;
                        i++;
                    }
                    return display == r.DisplayName && glyph == r.RenderString && color == r.ColorString &&
                        background == r.BackgroundColor && variants == r.GlyphVariants && detail == r.DetailColor &&
                        tileColor == r.TileColor && tile == r.Tile && visual == r.VisualID && variant == r.VisualVariant &&
                        facing == r.VisualFacing && layer == r.RenderLayer && visible == r.Visible &&
                        solid == p.Solid && weight == p.Weight && takeable == p.Takeable && category == p.Category &&
                        throwBase == BitConverter.SingleToInt32Bits(p.ThrowBase) &&
                        height == BitConverter.SingleToInt32Bits(p.ThrowHeight) &&
                        intercept == p.ThrowIntercept && text == e.Text;
                }
            }
        }

        private sealed class SerializableFieldWriter
        {
            internal readonly byte[] EncodedName;
            internal readonly Action<object, SaveWriter> WriteCurrentValue;
            internal SerializableFieldWriter(FieldInfo field)
            {
                EncodedName = EncodeMetadataString(field.Name);
                WriteCurrentValue = DirectFieldWriter(field) ?? ReflectionFieldWriter(field);
            }
        }

        private static readonly Dictionary<Type, SerializableFieldWriter[]> PublicWriterCache = new Dictionary<Type, SerializableFieldWriter[]>();
        private static readonly Dictionary<Type, SerializableFieldWriter[]> EffectWriterCache = new Dictionary<Type, SerializableFieldWriter[]>();
        private static readonly Dictionary<Type, SerializableFieldWriter[]> GoalWriterCache = new Dictionary<Type, SerializableFieldWriter[]>();
        private static readonly Dictionary<FieldInfo, SerializableFieldWriter> FieldWriterCache = new Dictionary<FieldInfo, SerializableFieldWriter>();
        private static readonly Dictionary<Type, byte[]> EncodedTypeNameCache = new Dictionary<Type, byte[]>();

        private static SerializableFieldWriter[] GetSerializableFieldWriters(Type type, Func<FieldInfo, bool> include)
        {
            // Arbitrary predicates can close over mutable values. Only the fixed
            // serializer categories have reusable field-list plans.
            var cache = include == null ? PublicWriterCache
                : ReferenceEquals(include, EffectFieldFilter) ? EffectWriterCache
                : ReferenceEquals(include, GoalFieldFilter) ? GoalWriterCache : null;
            if (cache == null)
            {
                // Match the existing metadata API: caller-supplied predicates
                // execute outside our lock and may make other metadata queries.
                var selected = GetSerializablePublicFields(type, include);
                lock (FieldCacheGate) return CreateFieldWriterPlan(selected);
            }
            lock (FieldCacheGate)
            {
                if (cache.TryGetValue(type, out var existing)) return existing;
                var plan = CreateFieldWriterPlan(GetSerializablePublicFields(type, include));
                cache.Add(type, plan);
                return plan;
            }
        }

        private static SerializableFieldWriter[] CreateFieldWriterPlan(FieldInfo[] fields)
        {
            var plan = new SerializableFieldWriter[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                if (!FieldWriterCache.TryGetValue(fields[i], out var fieldWriter))
                {
                    fieldWriter = new SerializableFieldWriter(fields[i]);
                    FieldWriterCache.Add(fields[i], fieldWriter);
                }
                plan[i] = fieldWriter;
            }
            return plan;
        }

        private static byte[] EncodeMetadataString(string value)
        {
            // Use the existing writer itself so null flags, UTF-8 fallback and
            // 7-bit byte lengths cannot drift from the format being preserved.
            using (var stream = new MemoryStream())
            {
                new SaveWriter(stream).WriteString(value);
                return stream.ToArray();
            }
        }

        private static void WriteTypeName(Type type, SaveWriter writer)
        {
            if (writer.UseLegacyFieldWriters) { writer.WriteString(GetTypeName(type)); return; }
            byte[] bytes;
            lock (FieldCacheGate)
            {
                if (!EncodedTypeNameCache.TryGetValue(type, out bytes))
                {
                    bytes = EncodeMetadataString(GetTypeName(type));
                    EncodedTypeNameCache.Add(type, bytes);
                }
            }
            writer.WriteBytes(bytes);
        }

        private static Action<object, SaveWriter> ReflectionFieldWriter(FieldInfo field)
        {
            // Classify the scalar type once even when a new/unrecognized field
            // needs reflection to read it. Nested framing stays on the proven path.
            Type type = field.FieldType;
            if (type == typeof(int)) return (obj, writer) => writer.Write((int)field.GetValue(obj));
            if (type == typeof(long)) return (obj, writer) => writer.Write((long)field.GetValue(obj));
            if (type == typeof(float)) return (obj, writer) => writer.Write((float)field.GetValue(obj));
            if (type == typeof(double)) return (obj, writer) => writer.Write((double)field.GetValue(obj));
            if (type == typeof(bool)) return (obj, writer) => writer.Write((bool)field.GetValue(obj));
            if (type == typeof(char)) return (obj, writer) => writer.Write((char)field.GetValue(obj));
            if (type == typeof(string)) return (obj, writer) => writer.WriteString((string)field.GetValue(obj));
            if (type == typeof(Guid)) return (obj, writer) => writer.WriteGuid((Guid)field.GetValue(obj));
            if (type.IsEnum) return (obj, writer) => writer.Write(Convert.ToInt32(field.GetValue(obj)));
            if (type == typeof(Entity)) return (obj, writer) => writer.WriteEntityReference((Entity)field.GetValue(obj));
            return (obj, writer) => WriteFieldValue(type, field.GetValue(obj), writer);
        }

        private static Action<object, SaveWriter> DirectFieldWriter(FieldInfo field)
        {
            // Ordinary C# accessors work on Mono and AOT without expression/IL
            // compilation. Match declaring type as well as name: derived fields
            // may shadow a base field. Newly added fields automatically fall back.
            if (field.DeclaringType == typeof(RenderPart))
            {
                switch (field.Name)
                {
                    case nameof(RenderPart.DisplayName): return (o, w) => w.WriteString(((RenderPart)o).DisplayName);
                    case nameof(RenderPart.RenderString): return (o, w) => w.WriteString(((RenderPart)o).RenderString);
                    case nameof(RenderPart.ColorString): return (o, w) => w.WriteString(((RenderPart)o).ColorString);
                    case nameof(RenderPart.BackgroundColor): return (o, w) => w.WriteString(((RenderPart)o).BackgroundColor);
                    case nameof(RenderPart.GlyphVariants): return (o, w) => w.WriteString(((RenderPart)o).GlyphVariants);
                    case nameof(RenderPart.DetailColor): return (o, w) => w.WriteString(((RenderPart)o).DetailColor);
                    case nameof(RenderPart.TileColor): return (o, w) => w.WriteString(((RenderPart)o).TileColor);
                    case nameof(RenderPart.Tile): return (o, w) => w.WriteString(((RenderPart)o).Tile);
                    case nameof(RenderPart.VisualID): return (o, w) => w.WriteString(((RenderPart)o).VisualID);
                    case nameof(RenderPart.VisualVariant): return (o, w) => w.WriteString(((RenderPart)o).VisualVariant);
                    case nameof(RenderPart.VisualFacing): return (o, w) => w.Write((int)((RenderPart)o).VisualFacing);
                    case nameof(RenderPart.RenderLayer): return (o, w) => w.Write(((RenderPart)o).RenderLayer);
                    case nameof(RenderPart.Visible): return (o, w) => w.Write(((RenderPart)o).Visible);
                }
            }
            if (field.DeclaringType == typeof(PhysicsPart))
            {
                switch (field.Name)
                {
                    case nameof(PhysicsPart.Solid): return (o, w) => w.Write(((PhysicsPart)o).Solid);
                    case nameof(PhysicsPart.Weight): return (o, w) => w.Write(((PhysicsPart)o).Weight);
                    case nameof(PhysicsPart.Takeable): return (o, w) => w.Write(((PhysicsPart)o).Takeable);
                    case nameof(PhysicsPart.ThrowBase): return (o, w) => w.Write(((PhysicsPart)o).ThrowBase);
                    case nameof(PhysicsPart.ThrowHeight): return (o, w) => w.Write(((PhysicsPart)o).ThrowHeight);
                    case nameof(PhysicsPart.ThrowIntercept): return (o, w) => w.Write(((PhysicsPart)o).ThrowIntercept);
                    case nameof(PhysicsPart.Category): return (o, w) => w.WriteString(((PhysicsPart)o).Category);
                    case nameof(PhysicsPart.InInventory): return (o, w) => w.WriteEntityReference(((PhysicsPart)o).InInventory);
                    case nameof(PhysicsPart.Equipped): return (o, w) => w.WriteEntityReference(((PhysicsPart)o).Equipped);
                }
            }
            if (field.DeclaringType == typeof(ExaminablePart) && field.Name == nameof(ExaminablePart.Text))
                return (o, w) => w.WriteString(((ExaminablePart)o).Text);
            if (field.DeclaringType == typeof(ThermalPart))
            {
                switch (field.Name)
                {
                    case nameof(ThermalPart.Temperature): return (o, w) => w.Write(((ThermalPart)o).Temperature);
                    case nameof(ThermalPart.FlameTemperature): return (o, w) => w.Write(((ThermalPart)o).FlameTemperature);
                    case nameof(ThermalPart.VaporTemperature): return (o, w) => w.Write(((ThermalPart)o).VaporTemperature);
                    case nameof(ThermalPart.FreezeTemperature): return (o, w) => w.Write(((ThermalPart)o).FreezeTemperature);
                    case nameof(ThermalPart.BrittleTemperature): return (o, w) => w.Write(((ThermalPart)o).BrittleTemperature);
                    case nameof(ThermalPart.HeatCapacity): return (o, w) => w.Write(((ThermalPart)o).HeatCapacity);
                    case nameof(ThermalPart.AmbientDecayRate): return (o, w) => w.Write(((ThermalPart)o).AmbientDecayRate);
                    case nameof(ThermalPart.AmbientTemperature): return (o, w) => w.Write(((ThermalPart)o).AmbientTemperature);
                }
            }
            return null;
        }
    }
}
