using System.Numerics;

namespace Engine.Core;

// Smooths out motion that happens in FixedUpdate.
//
// The problem: FixedUpdate runs at a fixed 60 Hz, but frames are drawn at
// whatever rate the monitor runs (75, 144...). Some frames get zero fixed
// steps, some get two, so an object moved only in FixedUpdate visibly
// stutters — it moves in uneven jumps.
//
// The fix (same idea as Unity's Rigidbody "Interpolate"): remember where the
// object was *before* the last fixed step and where it is *after*, then
// draw it part-way between the two, by how far we are into the next step
// (Scene.fixedInterpolationAlpha). The object is drawn up to one fixed step
// behind its real position — about 16 ms, too little to notice — and in
// exchange moves perfectly evenly.
//
// The Scene puts the real ("true") pose back before scripts run each frame,
// so your code always reads and writes the real position; only rendering
// sees the in-between one. Moving the object from Update or the Inspector
// counts as a teleport: interpolation restarts from there.
[AddComponentMenu("Physics/Transform Interpolation")]
[DisallowMultipleComponent]
public sealed class TransformInterpolation : Behaviour
{
    [Tooltip("Also interpolate rotation, not just position.")]
    public bool interpolateRotation = true;

    private Vector3 _previousPosition, _truePosition, _shownPosition;
    private Quaternion _previousRotation, _trueRotation, _shownRotation;
    private bool _hasPose;     // false until the first fixed step
    private bool _showing;     // true while the transform holds the in-between pose

    // Start of a frame: give scripts back the real pose. If something moved
    // the transform since we set the in-between pose, that move wins.
    internal void RestoreTruePose()
    {
        if (!_showing) return;
        _showing = false;
        var t = transform;
        if (t.localPosition != _shownPosition || t.localRotation != _shownRotation)
        {
            _hasPose = false;   // teleported: start over from here
            return;
        }
        t.localPosition = _truePosition;
        if (interpolateRotation) t.localRotation = _trueRotation;
    }

    // Right before each fixed step: the "from" pose.
    internal void BeginFixedStep()
    {
        _previousPosition = transform.localPosition;
        _previousRotation = transform.localRotation;
        _hasPose = true;
    }

    // End of a frame: the "to" pose is wherever the object ended up; show
    // the blend of the two.
    internal void ShowInterpolatedPose(float alpha)
    {
        if (!_hasPose || !isActiveAndEnabled) return;
        var t = transform;
        _truePosition = t.localPosition;
        _trueRotation = t.localRotation;
        _shownPosition = Vector3.Lerp(_previousPosition, _truePosition, alpha);
        _shownRotation = interpolateRotation ? Quaternion.Slerp(_previousRotation, _trueRotation, alpha) : _trueRotation;
        t.localPosition = _shownPosition;
        if (interpolateRotation) t.localRotation = _shownRotation;
        // Read back: the setter normalizes the quaternion, and the teleport
        // check above compares against exactly what the transform holds.
        _shownRotation = t.localRotation;
        _showing = true;
    }

    // Forget everything (the editor calls this after rewinding the scene).
    internal void ResetInterpolation()
    {
        _hasPose = false;
        _showing = false;
    }
}
