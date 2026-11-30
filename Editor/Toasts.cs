using System.Numerics;
using ImGuiNET;

namespace Editor;

public enum ToastKind { Info, Success, Warning, Error }

// Small notices that slide in at the bottom-right ("Saved Main.scene",
// "Scripts compiled", "Build finished") and fade away by themselves. The
// Console has the full log; a toast is the "yes, that worked" you'd
// otherwise have to go and look for.
//
// Anything can call Toasts.Show; EditorApp draws them once per frame, on the
// foreground draw list so they sit above every panel.
public static class Toasts
{
    private sealed class Toast
    {
        public required string Text;
        public required ToastKind Kind;
        public double Born;
        public double Lifetime;
        public float Y;          // animated vertical slot, so the stack slides instead of jumping
        public int Count = 1;    // repeats of the same message collapse into "×3"
    }

    private static readonly List<Toast> Active = new();
    // Its own clock rather than ImGui.GetTime(), so Show() is safe to call
    // with no UI running (headless tests, or before the first frame).
    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    private const int MaxVisible = 4;
    private const float Width = 300, SlideIn = 0.22f, FadeOut = 0.35f;

    public static void Show(string text, ToastKind kind = ToastKind.Info, double seconds = 2.6)
    {
        double now = Clock.Elapsed.TotalSeconds;
        // The same message again (saving twice quickly) refreshes the old one.
        if (Active.LastOrDefault() is { } last && last.Text == text && last.Kind == kind && now - last.Born < last.Lifetime)
        {
            last.Born = now - SlideIn;   // stay fully slid in, restart the clock
            last.Count++;
            return;
        }
        Active.Add(new Toast { Text = text, Kind = kind, Born = now, Lifetime = seconds, Y = -1 });
        if (Active.Count > MaxVisible) Active.RemoveAt(0);
    }

    public static void Draw(float bottomMargin)
    {
        if (Active.Count == 0) return;
        double now = Clock.Elapsed.TotalSeconds;
        Active.RemoveAll(t => now - t.Born > t.Lifetime);

        var viewport = ImGui.GetMainViewport();
        var dl = ImGui.GetForegroundDrawList(viewport);
        float dt = MathF.Min(ImGui.GetIO().DeltaTime, 0.1f);
        float lineHeight = ImGui.GetTextLineHeight();
        float height = lineHeight + 18;
        float baseY = viewport.WorkPos.Y + viewport.WorkSize.Y - bottomMargin - 12;

        // Newest at the bottom; older ones stacked above it.
        for (int i = 0; i < Active.Count; i++)
        {
            var toast = Active[i];
            int slot = Active.Count - 1 - i;
            float targetY = baseY - (slot + 1) * (height + 6);
            toast.Y = toast.Y < 0 ? targetY : toast.Y + (targetY - toast.Y) * (1 - MathF.Exp(-18 * dt));

            float age = (float)(now - toast.Born);
            float slide = Engine.Easing.OutCubic(Math.Clamp(age / SlideIn, 0, 1));
            float alpha = Math.Clamp((float)(toast.Lifetime - age) / FadeOut, 0, 1) * slide;
            float x = viewport.WorkPos.X + viewport.WorkSize.X - 12 - Width + (1 - slide) * 40;

            var min = new Vector2(x, toast.Y);
            var max = min + new Vector2(Width, height);
            var accent = toast.Kind switch
            {
                ToastKind.Error => EditorTheme.Error,
                ToastKind.Warning => EditorTheme.Warning,
                ToastKind.Success => EditorTheme.Accent,
                _ => EditorTheme.TextDim,
            };
            // Same hard offset shadow as the website's cards.
            dl.AddRectFilled(min + new Vector2(3), max + new Vector2(3), Widgets.U32(new Vector4(0, 0, 0, 0.6f * alpha)));
            dl.AddRectFilled(min, max, Widgets.U32(EditorTheme.WithAlpha(EditorTheme.Bg2, alpha)));
            dl.AddRect(min, max, Widgets.U32(EditorTheme.WithAlpha(EditorTheme.Border, alpha)));
            dl.AddRectFilled(min, new Vector2(min.X + 3, max.Y), Widgets.U32(EditorTheme.WithAlpha(accent, alpha)));

            string text = toast.Count > 1 ? $"{toast.Text}  ×{toast.Count}" : toast.Text;
            dl.PushClipRect(min, max - new Vector2(8, 0), true);
            dl.AddText(min + new Vector2(14, 9), Widgets.U32(EditorTheme.WithAlpha(EditorTheme.Text, alpha)), text);
            dl.PopClipRect();
        }
    }
}
