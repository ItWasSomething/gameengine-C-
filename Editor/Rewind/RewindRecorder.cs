using System.Collections;
using System.Numerics;
using System.Reflection;
using Engine.Core;

namespace Editor.Rewind;

// The time-rewind debugger's memory: while the game plays, every frame's
// state is recorded, so you can pause and drag a timeline backwards to see
// exactly what happened — then press Play to carry on from that moment.
//
// What a frame records: every field of every component, *including private
// ones* (a script's `_phase` or `_landings` counter), plus each GameObject's
// active flag, plus Time. That's more than the scene file saves (it only
// keeps public/[SerializeField] fields), and it's why resuming from a past
// frame continues the game correctly instead of resetting script state.
//
// Restoring is done in place when the same objects still exist — the
// fields are simply written back. If objects were created or destroyed
// since (a bullet spawned, an enemy died), the scene *structure* differs,
// so it's first rebuilt from a JSON snapshot taken when that structure
// first appeared, and then the fields are written into the rebuilt copies.
// A JSON snapshot is only taken when the structure changes, so most frames
// cost just a list of field values.
//
// Not rewound: running coroutines, Destroy(obj, delay) timers, static
// fields, and objects held in fields that aren't engine objects, lists,
// dictionaries or [Serializable] classes (those are shared, not copied).
public sealed class RewindRecorder
{
    private readonly List<RecordedFrame> _frames = new();
    private SceneStructure? _lastStructure;
    private volatile bool _errorThisFrame;

    // How much history to keep, in seconds of real time.
    public float BufferSeconds = 20f;
    public bool Enabled = true;

    // Which recorded frame is on screen. Count - 1 means "the present".
    public int Cursor { get; private set; } = -1;

    public int Count => _frames.Count;
    public IReadOnlyList<RecordedFrame> Frames => _frames;
    public bool IsBehindLive => Cursor >= 0 && Cursor < _frames.Count - 1;
    public long ApproximateBytes { get; private set; }

    public RewindRecorder()
    {
        // Mark frames where an error was logged, so the timeline can show
        // "something went wrong here" and you can jump straight to it.
        Engine.Log.MessageLogged += entry => { if (entry.Level == Engine.LogLevel.Error) _errorThisFrame = true; };
    }

    public void Clear()
    {
        _frames.Clear();
        _lastStructure = null;
        Cursor = -1;
        ApproximateBytes = 0;
        _errorThisFrame = false;
    }

    // ---- Recording ---------------------------------------------------------------

    // Call once after every frame the game actually advanced.
    public void Record(Scene scene)
    {
        if (!Enabled) { _errorThisFrame = false; return; }
        if (IsBehindLive) DiscardFuture();   // the timeline branches here

        int hash = StructureHash(scene);
        bool structureChanged = _lastStructure == null || _lastStructure.Hash != hash;
        if (structureChanged)
            _lastStructure = new SceneStructure(hash, SceneSerializer.SceneToJson(scene));

        var frame = Capture(scene, _lastStructure!);
        frame.HadError = _errorThisFrame;
        frame.StructureChanged = structureChanged;
        _errorThisFrame = false;
        _frames.Add(frame);
        ApproximateBytes += frame.Bytes + (structureChanged ? _lastStructure!.Json.Length * 2 : 0);

        // Drop the oldest frames once they're older than the buffer.
        int drop = 0;
        while (drop < _frames.Count - 1 && frame.UnscaledTime - _frames[drop].UnscaledTime > BufferSeconds) drop++;
        if (drop > 0)
        {
            for (int i = 0; i < drop; i++)
                ApproximateBytes -= _frames[i].Bytes + (_frames[i].StructureChanged ? _frames[i].Structure.Json.Length * 2 : 0);
            _frames.RemoveRange(0, drop);
        }
        Cursor = _frames.Count - 1;
    }

    // Forget every frame after the one on screen — resuming from the past
    // makes a new future.
    public void DiscardFuture()
    {
        if (!IsBehindLive) return;
        int from = Cursor + 1;
        for (int i = from; i < _frames.Count; i++)
            ApproximateBytes -= _frames[i].Bytes + (_frames[i].StructureChanged ? _frames[i].Structure.Json.Length * 2 : 0);
        _frames.RemoveRange(from, _frames.Count - from);
        _lastStructure = _frames[Cursor].Structure;
    }

    private static RecordedFrame Capture(Scene scene, SceneStructure structure)
    {
        var objects = new List<GameObjectState>();
        var components = new List<ComponentState>();
        int bytes = 64;
        foreach (var go in scene.AllGameObjects())
        {
            objects.Add(new GameObjectState(go.instanceId, go.activeSelf, go.transform.position));
            bytes += 40;
            foreach (var c in go.components)
            {
                var fields = StateFields.For(c.GetType());
                var values = new object?[fields.Length];
                for (int i = 0; i < fields.Length; i++) values[i] = StateFields.Copy(fields[i].GetValue(c), null, 0);
                components.Add(new ComponentState(c.instanceId, c.GetType(), c is MonoBehaviour { started: true }, values));
                bytes += 48 + fields.Length * 24;
            }
        }
        return new RecordedFrame
        {
            Structure = structure,
            Time = Time.time,
            UnscaledTime = Time.unscaledTime,
            TimeScale = Time.timeScale,
            FrameCount = Time.frameCount,
            FixedAccumulator = scene.fixedAccumulator,
            Objects = objects.ToArray(),
            Components = components.ToArray(),
            Bytes = bytes,
        };
    }

    // Changes whenever an object or component is added, removed, reparented
    // or reordered — anything an in-place restore can't undo.
    private static int StructureHash(Scene scene)
    {
        var hash = new HashCode();
        foreach (var go in scene.AllGameObjects())
        {
            hash.Add(go.instanceId);
            hash.Add(go.transform.parent?.gameObject.instanceId ?? Guid.Empty);
            foreach (var c in go.components)
            {
                hash.Add(c.instanceId);
                hash.Add(c.GetType());
            }
        }
        return hash.ToHashCode();
    }

    // ---- Restoring ------------------------------------------------------------------

    // Puts frame `index` back on screen. Returns the scene to show — the
    // same one, or a rebuilt copy if objects were created/destroyed since.
    public Scene Show(Scene scene, int index)
    {
        if (_frames.Count == 0) return scene;
        index = Math.Clamp(index, 0, _frames.Count - 1);
        var frame = _frames[index];
        Cursor = index;

        var target = scene;
        if (StructureHash(scene) != frame.Structure.Hash)
        {
            target = SceneSerializer.SceneFromJson(frame.Structure.Json);
            target.name = scene.name;
            target.path = scene.path;
            target.ResumeWithoutLifecycle();
        }

        var live = new Dictionary<Guid, EngineObject>();
        foreach (var go in target.AllGameObjects())
        {
            live[go.instanceId] = go;
            foreach (var c in go.components) live[c.instanceId] = c;
        }
        // References to engine objects are re-pointed by id, so after a
        // rebuild they land on the rebuilt copies.
        Func<EngineObject, EngineObject> remap = obj => live.TryGetValue(obj.instanceId, out var found) ? found : obj;

        foreach (var state in frame.Objects)
            if (live.GetValueOrDefault(state.Id) is GameObject go) go.SetActiveSilently(state.Active);
        foreach (var state in frame.Components)
        {
            if (live.GetValueOrDefault(state.Id) is not Component c || c.GetType() != state.Type) continue;
            var fields = StateFields.For(state.Type);
            for (int i = 0; i < fields.Length; i++) fields[i].SetValue(c, StateFields.Copy(state.Values[i], remap, 0));
            if (c is MonoBehaviour mb) mb.started = state.Started;
        }

        Time.time = frame.Time;
        Time.unscaledTime = frame.UnscaledTime;
        Time.timeScale = frame.TimeScale;
        Time.frameCount = frame.FrameCount;
        target.fixedAccumulator = frame.FixedAccumulator;
        return target;
    }

    // The index of the latest frame at or before real time `unscaledTime`.
    public int IndexAtTime(float unscaledTime)
    {
        int lo = 0, hi = _frames.Count - 1, best = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (_frames[mid].UnscaledTime <= unscaledTime) { best = mid; lo = mid + 1; }
            else hi = mid - 1;
        }
        return best;
    }
}

public sealed class SceneStructure(int hash, string json)
{
    public int Hash { get; } = hash;
    public string Json { get; } = json;
}

public sealed class RecordedFrame
{
    public required SceneStructure Structure;
    public required float Time, UnscaledTime, TimeScale, FixedAccumulator;
    public required int FrameCount;
    public required GameObjectState[] Objects;
    public required ComponentState[] Components;
    public required int Bytes;
    public bool HadError;
    public bool StructureChanged;   // objects were created/destroyed on this frame
}

public readonly record struct GameObjectState(Guid Id, bool Active, Vector3 WorldPosition);
public readonly record struct ComponentState(Guid Id, Type Type, bool Started, object?[] Values);

// Which fields make up a component's state, and how to copy their values
// so a recording isn't changed by the game continuing to run.
internal static class StateFields
{
    private static readonly Dictionary<Type, FieldInfo[]> Cache = new();
    private static readonly MethodInfo MemberwiseCloneMethod =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private const int MaxDepth = 6;

    // Every instance field declared below Component (so the engine's own
    // bookkeeping — gameObject, awoken, instanceId — isn't touched), minus:
    //   readonly fields        can't be reassigned (MonoBehaviour's coroutine list, Transform's children)
    //   delegates/events       bound to a specific instance; restoring them would call the wrong object
    //   Transform._parent      hierarchy is "structure", restored by rebuilding
    //   MonoBehaviour.started  recorded separately
    public static FieldInfo[] For(Type type)
    {
        if (Cache.TryGetValue(type, out var cached)) return cached;
        var list = new List<FieldInfo>();
        for (var t = type; t != null && t != typeof(Component); t = t.BaseType)
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (f.IsInitOnly || IsDelegate(f.FieldType)) continue;
                if (f.FieldType.IsArray && IsDelegate(f.FieldType.GetElementType()!)) continue;
                if (t == typeof(Transform) && f.Name == "_parent") continue;
                if (t == typeof(MonoBehaviour) && f.Name == "started") continue;
                list.Add(f);
            }
        return Cache[type] = list.ToArray();
    }

    // Forget cached fields of script types from an unloaded assembly (hot reload).
    public static void ClearCache() => Cache.Clear();

    private static bool IsDelegate(Type t) => typeof(Delegate).IsAssignableFrom(t);

    // A copy deep enough that later changes to the live value don't leak
    // into the recording. Value types and strings are already copies; engine
    // objects are references by design (optionally re-pointed by `remap`).
    public static object? Copy(object? value, Func<EngineObject, EngineObject>? remap, int depth)
    {
        switch (value)
        {
            case null: return null;
            case EngineObject obj: return remap != null ? remap(obj) : obj;
            case string: return value;
        }
        var type = value.GetType();
        if (type.IsValueType || depth > MaxDepth) return value;

        if (value is Array array)
        {
            var clone = (Array)array.Clone();
            if (!type.GetElementType()!.IsValueType)
                for (int i = 0; i < clone.Length; i++) clone.SetValue(Copy(clone.GetValue(i), remap, depth + 1), i);
            return clone;
        }
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            if (definition == typeof(List<>))
            {
                var source = (IList)value;
                var clone = (IList)Activator.CreateInstance(type, source.Count)!;
                foreach (var item in source) clone.Add(Copy(item, remap, depth + 1));
                return clone;
            }
            if (definition == typeof(Dictionary<,>))
            {
                var source = (IDictionary)value;
                var clone = (IDictionary)Activator.CreateInstance(type)!;
                foreach (DictionaryEntry e in source) clone[Copy(e.Key, remap, depth + 1)!] = Copy(e.Value, remap, depth + 1);
                return clone;
            }
        }
        // Your own [Serializable] classes (like Material): copy field by field.
        // Framework types are left shared — copying a Random or a Stream
        // field-by-field would be meaningless.
        if (type.IsDefined(typeof(SerializableAttribute), false) && !(type.Namespace?.StartsWith("System") ?? false))
        {
            var clone = MemberwiseCloneMethod.Invoke(value, null)!;
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.FieldType.IsValueType) f.SetValue(clone, Copy(f.GetValue(clone), remap, depth + 1));
            return clone;
        }
        return value;
    }
}
