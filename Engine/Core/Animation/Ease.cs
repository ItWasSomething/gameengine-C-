using System.Numerics;

namespace Engine.Core;

// The classic Robert Penner easing curves, by name. Each one maps "how far
// through the animation we are" (t, 0..1) to "how far the value has moved"
// (0..1, but Back and Elastic deliberately overshoot past 1 or below 0).
//
// Used by keyframes (the Animation panel's presets), Tween, and anything else
// that wants a nicer motion than a straight line.
public enum Ease
{
    Linear,
    InSine, OutSine, InOutSine,
    InQuad, OutQuad, InOutQuad,
    InCubic, OutCubic, InOutCubic,
    InQuart, OutQuart, InOutQuart,
    InExpo, OutExpo, InOutExpo,
    InBack, OutBack, InOutBack,
    InElastic, OutElastic, InOutElastic,
    InBounce, OutBounce, InOutBounce,
}

public static class EaseFunctions
{
    private const float BackC1 = 1.70158f;
    private const float BackC2 = BackC1 * 1.525f;
    private const float BackC3 = BackC1 + 1f;

    public static float Evaluate(Ease ease, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return ease switch
        {
            Ease.Linear => t,

            Ease.InSine => 1 - MathF.Cos(t * MathF.PI / 2),
            Ease.OutSine => MathF.Sin(t * MathF.PI / 2),
            Ease.InOutSine => -(MathF.Cos(MathF.PI * t) - 1) / 2,

            Ease.InQuad => t * t,
            Ease.OutQuad => 1 - (1 - t) * (1 - t),
            Ease.InOutQuad => t < 0.5f ? 2 * t * t : 1 - MathF.Pow(-2 * t + 2, 2) / 2,

            Ease.InCubic => t * t * t,
            Ease.OutCubic => 1 - MathF.Pow(1 - t, 3),
            Ease.InOutCubic => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2,

            Ease.InQuart => t * t * t * t,
            Ease.OutQuart => 1 - MathF.Pow(1 - t, 4),
            Ease.InOutQuart => t < 0.5f ? 8 * t * t * t * t : 1 - MathF.Pow(-2 * t + 2, 4) / 2,

            Ease.InExpo => t == 0 ? 0 : MathF.Pow(2, 10 * t - 10),
            Ease.OutExpo => t == 1 ? 1 : 1 - MathF.Pow(2, -10 * t),
            Ease.InOutExpo => t == 0 ? 0 : t == 1 ? 1 : t < 0.5f ? MathF.Pow(2, 20 * t - 10) / 2 : (2 - MathF.Pow(2, -20 * t + 10)) / 2,

            // Back: pulls back before going (In) or overshoots and settles (Out).
            Ease.InBack => BackC3 * t * t * t - BackC1 * t * t,
            Ease.OutBack => 1 + BackC3 * MathF.Pow(t - 1, 3) + BackC1 * MathF.Pow(t - 1, 2),
            Ease.InOutBack => t < 0.5f
                ? MathF.Pow(2 * t, 2) * ((BackC2 + 1) * 2 * t - BackC2) / 2
                : (MathF.Pow(2 * t - 2, 2) * ((BackC2 + 1) * (t * 2 - 2) + BackC2) + 2) / 2,

            // Elastic: a spring that wobbles around the target.
            Ease.InElastic => t is 0 or 1 ? t : -MathF.Pow(2, 10 * t - 10) * MathF.Sin((t * 10 - 10.75f) * (MathF.Tau / 3)),
            Ease.OutElastic => t is 0 or 1 ? t : MathF.Pow(2, -10 * t) * MathF.Sin((t * 10 - 0.75f) * (MathF.Tau / 3)) + 1,
            Ease.InOutElastic => t is 0 or 1 ? t : t < 0.5f
                ? -(MathF.Pow(2, 20 * t - 10) * MathF.Sin((20 * t - 11.125f) * (MathF.Tau / 4.5f))) / 2
                : MathF.Pow(2, -20 * t + 10) * MathF.Sin((20 * t - 11.125f) * (MathF.Tau / 4.5f)) / 2 + 1,

            // Bounce: hits the target and bounces a few times, like a dropped ball.
            Ease.InBounce => 1 - OutBounce(1 - t),
            Ease.OutBounce => OutBounce(t),
            Ease.InOutBounce => t < 0.5f ? (1 - OutBounce(1 - 2 * t)) / 2 : (1 + OutBounce(2 * t - 1)) / 2,

            _ => t,
        };
    }

    private static float OutBounce(float t)
    {
        const float n1 = 7.5625f, d1 = 2.75f;
        if (t < 1 / d1) return n1 * t * t;
        if (t < 2 / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
        if (t < 2.5f / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
        return n1 * (t -= 2.625f / d1) * t + 0.984375f;
    }

    // A CSS-style cubic bezier timing curve from (0,0) to (1,1) with control
    // points p1 and p2 — the same thing After Effects' keyframe "influence"
    // handles describe. x is time, y is progress. We know x (the time) and
    // need y, but the curve is defined by a parameter s, not by x — so first
    // solve x(s) = x for s (Newton's method, with bisection as a fallback),
    // then evaluate y(s).
    public static float CubicBezier(Vector2 p1, Vector2 p2, float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        // Linear handles: skip the solve (and its tiny numerical error).
        if (MathF.Abs(p1.X - p1.Y) < 1e-5f && MathF.Abs(p2.X - p2.Y) < 1e-5f) return x;

        float s = x;
        for (int i = 0; i < 8; i++)
        {
            float error = Bezier(p1.X, p2.X, s) - x;
            if (MathF.Abs(error) < 1e-5f) return Bezier(p1.Y, p2.Y, s);
            float slope = BezierSlope(p1.X, p2.X, s);
            if (MathF.Abs(slope) < 1e-6f) break;
            s -= error / slope;
        }

        // Newton didn't converge (a very flat spot): bisect instead. x(s)
        // always increases because handle x values are kept inside 0..1.
        float lo = 0, hi = 1;
        s = x;
        for (int i = 0; i < 30; i++)
        {
            float bx = Bezier(p1.X, p2.X, s);
            if (MathF.Abs(bx - x) < 1e-5f) break;
            if (bx < x) lo = s; else hi = s;
            s = (lo + hi) / 2;
        }
        return Bezier(p1.Y, p2.Y, s);
    }

    // One coordinate of a cubic bezier with end points 0 and 1.
    private static float Bezier(float c1, float c2, float s)
    {
        float inv = 1 - s;
        return 3 * inv * inv * s * c1 + 3 * inv * s * s * c2 + s * s * s;
    }

    private static float BezierSlope(float c1, float c2, float s)
    {
        float inv = 1 - s;
        return 3 * inv * inv * c1 + 6 * inv * s * (c2 - c1) + 3 * s * s * (1 - c2);
    }
}
