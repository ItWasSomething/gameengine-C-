using System.Numerics;
using System.Reflection;

namespace Engine.Core;

// Converting between real values (a Vector3, a Color, a bool...) and the
// float arrays keyframes store.
public static class AnimationValues
{
    public static int Dimensions(ValueKind kind) => kind switch
    {
        ValueKind.Vector2 => 2,
        ValueKind.Vector3 => 3,
        ValueKind.Vector4 or ValueKind.Color or ValueKind.Quaternion => 4,
        _ => 1,
    };

    // Which kind of track a C# type gets, if it can be animated at all.
    public static bool TryGetKind(Type type, out ValueKind kind)
    {
        kind = type switch
        {
            _ when type == typeof(float) || type == typeof(double) => ValueKind.Float,
            _ when type == typeof(int) => ValueKind.Int,
            _ when type == typeof(bool) => ValueKind.Bool,
            _ when type.IsEnum => ValueKind.Enum,
            _ when type == typeof(Vector2) => ValueKind.Vector2,
            _ when type == typeof(Vector3) => ValueKind.Vector3,
            _ when type == typeof(Vector4) => ValueKind.Vector4,
            _ when type == typeof(Color) => ValueKind.Color,
            _ when type == typeof(Quaternion) => ValueKind.Quaternion,
            _ => (ValueKind)(-1),
        };
        return (int)kind >= 0;
    }

    public static float[] ToFloats(object? value) => value switch
    {
        float f => new[] { f },
        double d => new[] { (float)d },
        int i => new[] { (float)i },
        bool b => new[] { b ? 1f : 0f },
        Enum e => new[] { (float)Convert.ToInt32(e) },
        Vector2 v => new[] { v.X, v.Y },
        Vector3 v => new[] { v.X, v.Y, v.Z },
        Vector4 v => new[] { v.X, v.Y, v.Z, v.W },
        Color c => new[] { c.r, c.g, c.b, c.a },
        Quaternion q => new[] { q.X, q.Y, q.Z, q.W },
        _ => new[] { 0f },
    };

    public static object FromFloats(float[] f, Type type)
    {
        float F(int i) => i < f.Length ? f[i] : 0f;
        if (type == typeof(float)) return F(0);
        if (type == typeof(double)) return (double)F(0);
        if (type == typeof(int)) return (int)MathF.Round(F(0));
        if (type == typeof(bool)) return F(0) >= 0.5f;
        if (type.IsEnum) return Enum.ToObject(type, (int)MathF.Round(F(0)));
        if (type == typeof(Vector2)) return new Vector2(F(0), F(1));
        if (type == typeof(Vector3)) return new Vector3(F(0), F(1), F(2));
        if (type == typeof(Vector4)) return new Vector4(F(0), F(1), F(2), F(3));
        if (type == typeof(Color)) return new Color(F(0), F(1), F(2), F(3));
        if (type == typeof(Quaternion)) return new Quaternion(F(0), F(1), F(2), F(3));
        throw new NotSupportedException($"Can't animate {type.Name}.");
    }

    public static bool NearlyEqual(float[] a, float[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (MathF.Abs(a[i] - b[i]) > 1e-5f) return false;
        return true;
    }

    // "X", "Y", "Z" / "R", "G", "B", "A" — names of a value's parts, for the
    // graph editor's curve labels.
    public static string ChannelName(ValueKind kind, int index) => kind switch
    {
        ValueKind.Color => "RGBA"[index].ToString(),
        ValueKind.Vector2 or ValueKind.Vector3 or ValueKind.Vector4 or ValueKind.Quaternion => "XYZW"[index].ToString(),
        _ => "",
    };
}

// One property that can be animated, found on a live object.
public sealed record AnimatableProperty(GameObject Target, Component? Component, string ComponentName,
    string Property, ValueKind Kind, Type Type)
{
    public string DisplayName => Property switch
    {
        "localPosition" => "Position",
        "localEulerAngles" => "Rotation",
        "localScale" => "Scale",
        "active" => "Active",
        "enabled" => "Enabled",
        _ => Property,
    };
}

// Connects a track ("Body/Head", "Transform", "localPosition") to the actual
// value on a live GameObject, as a getter and setter of float arrays.
// Reflection runs once when binding; after that it's delegate calls.
public sealed class PropertyAccessor
{
    public required ValueKind Kind { get; init; }
    public required Type Type { get; init; }
    public required Func<object?> Get { get; init; }
    public required Action<object> Set { get; init; }

    public float[] GetFloats() => AnimationValues.ToFloats(Get());
    public void SetFloats(float[] values) => Set(AnimationValues.FromFloats(values, Type));
}

public static class AnimationBinding
{
    // The pseudo component name used for a GameObject's own "active" flag.
    public const string GameObjectComponent = "GameObject";

    // "Body/Head" — the path from `root` down to `target` ("" = root itself).
    public static string PathFrom(GameObject root, GameObject target)
    {
        var parts = new List<string>();
        for (var t = target.transform; t != null && t != root.transform; t = t.parent)
            parts.Insert(0, t.gameObject.name);
        return string.Join('/', parts);
    }

    public static GameObject? FindByPath(GameObject root, string path) =>
        path.Length == 0 ? root : root.transform.Find(path)?.gameObject;

    // Everything on one GameObject that a keyframe can drive: the Transform's
    // position/rotation/scale, the active flag, Behaviour.enabled, and every
    // serialized field of a supported type — including fields of nested
    // [Serializable] objects ("material.color").
    public static List<AnimatableProperty> EnumerateProperties(GameObject go)
    {
        var list = new List<AnimatableProperty>
        {
            new(go, go.transform, nameof(Transform), "localPosition", ValueKind.Vector3, typeof(Vector3)),
            new(go, go.transform, nameof(Transform), "localEulerAngles", ValueKind.Vector3, typeof(Vector3)),
            new(go, go.transform, nameof(Transform), "localScale", ValueKind.Vector3, typeof(Vector3)),
            new(go, null, GameObjectComponent, "active", ValueKind.Bool, typeof(bool)),
        };
        foreach (var c in go.components)
        {
            // TODO: also skip the Animator component once it exists, so it can't animate itself.
            if (c is Transform or MissingComponent) continue;
            string typeName = c.GetType().Name;
            if (c is Behaviour) list.Add(new(go, c, typeName, "enabled", ValueKind.Bool, typeof(bool)));
            AddFields(c.GetType(), "", 0);

            void AddFields(Type type, string prefix, int depth)
            {
                foreach (var field in TypeRegistry.GetSerializedFields(type))
                {
                    if (field.HideInInspector) continue;
                    if (AnimationValues.TryGetKind(field.Type, out var kind))
                        list.Add(new(go, c, typeName, prefix + field.Name, kind, field.Type));
                    else if (depth < 2 && IsNested(field.Type))
                        AddFields(field.Type, prefix + field.Name + ".", depth + 1);
                }
            }
        }
        return list;
    }

    private static bool IsNested(Type type) =>
        !type.IsPrimitive && !type.IsEnum && type != typeof(string) && !typeof(EngineObject).IsAssignableFrom(type) &&
        !type.IsArray && !TypeRegistry.IsList(type, out _) && TypeRegistry.IsSerializableType(type);

    public static PropertyAccessor? Bind(GameObject root, AnimationTrack track) =>
        FindByPath(root, track.path) is { } target ? Bind(target, track.component, track.property) : null;

    public static PropertyAccessor? Bind(GameObject target, string componentName, string property)
    {
        if (componentName == GameObjectComponent && property == "active")
            return new PropertyAccessor
            {
                Kind = ValueKind.Bool, Type = typeof(bool),
                Get = () => target.activeSelf,
                Set = v => { if (target.activeSelf != (bool)v) target.SetActive((bool)v); },
            };

        var component = target.components.FirstOrDefault(c => c.GetType().Name == componentName);
        if (component == null) return null;

        if (component is Transform t)
            return property switch
            {
                "localPosition" => Vec3(() => t.localPosition, v => t.localPosition = v),
                "localEulerAngles" => Vec3(() => t.localEulerAngles, v => t.localEulerAngles = v),
                "localScale" => Vec3(() => t.localScale, v => t.localScale = v),
                _ => null,
            };

        if (component is Behaviour b && property == "enabled")
            return new PropertyAccessor
            {
                Kind = ValueKind.Bool, Type = typeof(bool),
                Get = () => b.enabled,
                Set = v => b.enabled = (bool)v,
            };

        // A field path like "material.color": a chain of fields to walk.
        var chain = new List<FieldInfo>();
        var type = component.GetType();
        foreach (var part in property.Split('.'))
        {
            var field = FindField(type, part);
            if (field == null) return null;
            chain.Add(field);
            type = field.FieldType;
        }
        if (!AnimationValues.TryGetKind(type, out var kind)) return null;

        return new PropertyAccessor
        {
            Kind = kind,
            Type = type,
            Get = () =>
            {
                object? current = component;
                foreach (var f in chain) current = current == null ? null : f.GetValue(current);
                return current;
            },
            Set = v => SetPath(component, chain, 0, v),
        };
    }

    private static PropertyAccessor Vec3(Func<Vector3> get, Action<Vector3> set) => new()
    {
        Kind = ValueKind.Vector3, Type = typeof(Vector3),
        Get = () => get(),
        Set = v => set((Vector3)v),
    };

    private static FieldInfo? FindField(Type type, string name)
    {
        for (var t = type; t != null && t != typeof(object); t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }

    // Sets the last field of the chain. Struct links in the middle are
    // copies, so they have to be written back on the way out.
    private static void SetPath(object target, List<FieldInfo> chain, int index, object value)
    {
        if (index == chain.Count - 1)
        {
            chain[index].SetValue(target, value);
            return;
        }
        var child = chain[index].GetValue(target);
        if (child == null) return;
        SetPath(child, chain, index + 1, value);
        if (child.GetType().IsValueType) chain[index].SetValue(target, child);
    }

    // Applies a clip at `time` to `root`'s hierarchy: every track is
    // evaluated and written to its property. Used by the editor's preview;
    // the Animator keeps its bindings cached instead of rebinding each call.
    public static void Apply(AnimationClip clip, GameObject root, float time)
    {
        foreach (var track in clip.tracks)
        {
            if (track.keys.Count == 0) continue;
            var accessor = Bind(root, track);
            if (accessor == null) continue;
            var values = new float[track.Dimensions];
            track.Evaluate(time, values);
            accessor.SetFloats(values);
        }
    }
}
