using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Engine.Core;

// How a keyframe moves on to the *next* keyframe (After Effects calls this
// the key's outgoing interpolation).
public enum KeyInterpolation
{
    Bezier,    // eased by the bezier handles (Easy Ease, Overshoot, custom...)
    Linear,    // constant speed
    Hold,      // stays put, then jumps to the next key's value
    Elastic,   // springs past the next value and wobbles into place
    Bounce,    // drops onto the next value and bounces
}

// What kind of value a track animates. Every value is stored as a small
// float array (a Vector3 is 3 floats, a Color 4...), so one interpolation
// routine handles all of them.
public enum ValueKind { Float, Int, Bool, Enum, Vector2, Vector3, Vector4, Color, Quaternion }

// One keyframe: a value at a moment in time, plus how to travel to the next.
//
// The two handles are the key's temporal ease, in the same units as a CSS
// cubic-bezier(): x = fraction of the segment's duration, y = fraction of
// the value change. A segment from key A to key B uses A.outHandle and
// B.inHandle as its two control points:
//
//   progress ▲          B
//            │     ╭───●   in handle (0.667, 1) → arrives gently ("ease in")
//            │   ╱
//            ●──╯          out handle (0.333, 0) → leaves gently ("ease out")
//            A ─────────▶ time
//
// Straight handles (1/3,1/3) and (2/3,2/3) give a straight line = linear.
public sealed class Keyframe
{
    public float time;
    public float[] value;
    public KeyInterpolation interpolation = KeyInterpolation.Bezier;
    public Vector2 outHandle = new(1 / 3f, 1 / 3f);
    public Vector2 inHandle = new(2 / 3f, 2 / 3f);

    public Keyframe(float time, float[] value)
    {
        this.time = time;
        this.value = value;
    }

    public Keyframe Clone() => new(time, (float[])value.Clone())
    {
        interpolation = interpolation, outHandle = outHandle, inHandle = inHandle,
    };

    public static readonly Vector2 LinearOut = new(1 / 3f, 1 / 3f);
    public static readonly Vector2 LinearIn = new(2 / 3f, 2 / 3f);
}

// One animated property: "Body/Head" → Transform → localPosition, and the
// keyframes it moves through. `path` is relative to the GameObject with the
// Animator ("" = that object itself), so a clip works on any copy of the
// same hierarchy — every instance of a prefab can play it.
public sealed class AnimationTrack
{
    public string path = "";
    public string component = "";
    public string property = "";
    public ValueKind kind;
    public List<Keyframe> keys = new();

    public int Dimensions => AnimationValues.Dimensions(kind);
    public bool IsDiscrete => kind is ValueKind.Int or ValueKind.Bool or ValueKind.Enum;

    // "Body/Head ▸ Transform.localPosition" style identity.
    public bool Matches(string path, string component, string property) =>
        this.path == path && this.component == component && this.property == property;

    public void SortKeys() => keys.Sort((a, b) => a.time.CompareTo(b.time));

    // Adds a key, or replaces the value of one already at (about) this time.
    public Keyframe SetKey(float time, float[] value, Keyframe? template = null)
    {
        var existing = keys.FirstOrDefault(k => MathF.Abs(k.time - time) < 1e-4f);
        if (existing != null)
        {
            existing.value = (float[])value.Clone();
            return existing;
        }
        var key = new Keyframe(time, (float[])value.Clone());
        if (template != null)
        {
            key.interpolation = template.interpolation;
            key.outHandle = template.outHandle;
            key.inHandle = template.inHandle;
        }
        if (IsDiscrete) key.interpolation = KeyInterpolation.Hold;
        keys.Add(key);
        SortKeys();
        return key;
    }

    // The value at `time`, written into `result` (which must have Dimensions floats).
    public void Evaluate(float time, float[] result)
    {
        int n = keys.Count;
        if (n == 0) return;
        if (time <= keys[0].time || n == 1) { Copy(keys[0].value, result); return; }
        if (time >= keys[n - 1].time) { Copy(keys[n - 1].value, result); return; }

        // Binary search for the segment [a, b] containing `time`.
        int lo = 0, hi = n - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (keys[mid].time <= time) lo = mid; else hi = mid;
        }
        var a = keys[lo];
        var b = keys[hi];
        float u = (time - a.time) / MathF.Max(b.time - a.time, 1e-6f);
        float p = SegmentProgress(a, b, u, IsDiscrete);

        for (int i = 0; i < result.Length && i < a.value.Length && i < b.value.Length; i++)
            result[i] = a.value[i] + (b.value[i] - a.value[i]) * p;
        if (kind == ValueKind.Quaternion) NormalizeQuaternion(result);
    }

    // How far (0..1, possibly overshooting) the value has travelled from key
    // a towards key b when a fraction u of the time between them has passed.
    public static float SegmentProgress(Keyframe a, Keyframe b, float u, bool discrete = false)
    {
        if (discrete) return 0;
        return a.interpolation switch
        {
            KeyInterpolation.Hold => 0,
            KeyInterpolation.Linear => u,
            KeyInterpolation.Elastic => EaseFunctions.Evaluate(Ease.OutElastic, u),
            KeyInterpolation.Bounce => EaseFunctions.Evaluate(Ease.OutBounce, u),
            _ => EaseFunctions.CubicBezier(a.outHandle, b.inHandle, u),
        };
    }

    private static void Copy(float[] from, float[] to) => Array.Copy(from, to, Math.Min(from.Length, to.Length));

    private static void NormalizeQuaternion(float[] q)
    {
        float len = MathF.Sqrt(q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3]);
        if (len < 1e-6f) return;
        for (int i = 0; i < 4; i++) q[i] /= len;
    }

    public AnimationTrack Clone() => new()
    {
        path = path, component = component, property = property, kind = kind,
        keys = keys.Select(k => k.Clone()).ToList(),
    };
}

public enum AnimationWrapMode
{
    Once,           // play to the end, then stop (and stay on the last frame)
    Loop,           // start over from the beginning
    PingPong,       // play forwards, then backwards, forever
}

// A marker on the clip's timeline: when playback passes it, the Animator
// calls a method by this name on every script of its GameObject — the way
// you'd trigger a footstep sound exactly when the foot lands.
public sealed class AnimationEvent
{
    public float time;
    public string function = "";
}

// An animation: a set of tracks that play together over `length` seconds.
// Saved as an .anim asset (JSON) in the project, edited in the Animation
// panel, played by an Animator component.
//
// Deliberately *not* [Serializable]: clips are assets, shared by reference.
// (That also keeps the rewind debugger from copying whole clips every frame.)
public sealed class AnimationClip
{
    public const string Extension = ".anim";
    public const int FormatVersion = 1;

    public string name = "New Animation";
    public float length = 2f;
    public float frameRate = 30f;
    public AnimationWrapMode wrapMode = AnimationWrapMode.Loop;
    public List<AnimationTrack> tracks = new();
    public List<AnimationEvent> events = new();

    public AnimationTrack? FindTrack(string path, string component, string property) =>
        tracks.FirstOrDefault(t => t.Matches(path, component, property));

    // Clip time for a running time, after looping / ping-ponging / clamping.
    public float WrapTime(float time)
    {
        if (length <= 0) return 0;
        switch (wrapMode)
        {
            case AnimationWrapMode.Loop:
                float m = time % length;
                return m < 0 ? m + length : m;
            case AnimationWrapMode.PingPong:
                float cycle = time % (length * 2);
                if (cycle < 0) cycle += length * 2;
                return cycle <= length ? cycle : length * 2 - cycle;
            default:
                return Math.Clamp(time, 0, length);
        }
    }

    // Snaps a time to the nearest whole frame at the clip's frame rate.
    public float SnapToFrame(float time) => MathF.Round(time * frameRate) / frameRate;

    // ---- Saving / loading (.anim JSON) ----------------------------------------

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public string ToJson() => ToJsonObject().ToJsonString(Indented);

    public JsonObject ToJsonObject() => new()
    {
        ["format"] = FormatVersion,
        ["kind"] = "animation",
        ["name"] = name,
        ["length"] = length,
        ["frameRate"] = frameRate,
        ["wrapMode"] = wrapMode.ToString(),
        ["tracks"] = new JsonArray(tracks.Select(t => (JsonNode)new JsonObject
        {
            ["path"] = t.path,
            ["component"] = t.component,
            ["property"] = t.property,
            ["kind"] = t.kind.ToString(),
            ["keys"] = new JsonArray(t.keys.Select(k => (JsonNode)new JsonObject
            {
                ["t"] = Round(k.time),
                ["v"] = new JsonArray(k.value.Select(v => (JsonNode)Round(v)).ToArray()),
                ["interp"] = k.interpolation.ToString(),
                ["out"] = new JsonArray(Round(k.outHandle.X), Round(k.outHandle.Y)),
                ["in"] = new JsonArray(Round(k.inHandle.X), Round(k.inHandle.Y)),
            }).ToArray()),
        }).ToArray()),
        ["events"] = new JsonArray(events.Select(e => (JsonNode)new JsonObject
        {
            ["t"] = Round(e.time),
            ["function"] = e.function,
        }).ToArray()),
    };

    // Six decimals is far below anything visible and keeps files diff-able.
    private static JsonNode Round(float f) => JsonValue.Create(MathF.Round(f, 6))!;

    public static AnimationClip FromJson(string json)
    {
        var clip = new AnimationClip();
        clip.ReadJson(json);
        return clip;
    }

    // Loads into *this* instance (keeps object identity — the editor's undo
    // relies on that, since Animators hold on to the clip object).
    public void ReadJson(string json)
    {
        var doc = JsonNode.Parse(json)?.AsObject() ?? throw new InvalidDataException("Empty animation file.");
        name = doc["name"]?.GetValue<string>() ?? "Animation";
        length = doc["length"]?.GetValue<float>() ?? 1f;
        frameRate = doc["frameRate"]?.GetValue<float>() ?? 30f;
        wrapMode = Enum.TryParse<AnimationWrapMode>(doc["wrapMode"]?.GetValue<string>(), true, out var w) ? w : AnimationWrapMode.Loop;
        tracks = new List<AnimationTrack>();
        events = new List<AnimationEvent>();

        if (doc["tracks"] is JsonArray trackArray)
            foreach (var tj in trackArray.OfType<JsonObject>())
            {
                var track = new AnimationTrack
                {
                    path = tj["path"]?.GetValue<string>() ?? "",
                    component = tj["component"]?.GetValue<string>() ?? "",
                    property = tj["property"]?.GetValue<string>() ?? "",
                    kind = Enum.TryParse<ValueKind>(tj["kind"]?.GetValue<string>(), true, out var k) ? k : ValueKind.Float,
                };
                if (tj["keys"] is JsonArray keyArray)
                    foreach (var kj in keyArray.OfType<JsonObject>())
                    {
                        var values = (kj["v"] as JsonArray)?.Select(n => n!.GetValue<float>()).ToArray() ?? new float[track.Dimensions];
                        var key = new Keyframe(kj["t"]?.GetValue<float>() ?? 0, values)
                        {
                            interpolation = Enum.TryParse<KeyInterpolation>(kj["interp"]?.GetValue<string>(), true, out var i) ? i : KeyInterpolation.Bezier,
                            outHandle = ReadVec2(kj["out"], Keyframe.LinearOut),
                            inHandle = ReadVec2(kj["in"], Keyframe.LinearIn),
                        };
                        track.keys.Add(key);
                    }
                track.SortKeys();
                tracks.Add(track);
            }

        if (doc["events"] is JsonArray eventArray)
            foreach (var ej in eventArray.OfType<JsonObject>())
                events.Add(new AnimationEvent { time = ej["t"]?.GetValue<float>() ?? 0, function = ej["function"]?.GetValue<string>() ?? "" });
        events.Sort((a, b) => a.time.CompareTo(b.time));
    }

    private static Vector2 ReadVec2(JsonNode? node, Vector2 fallback) =>
        node is JsonArray { Count: >= 2 } a ? new Vector2(a[0]!.GetValue<float>(), a[1]!.GetValue<float>()) : fallback;
}
