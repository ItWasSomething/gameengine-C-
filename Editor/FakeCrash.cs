using System.Numerics;
using ImGuiNET;

namespace Editor;

// Help → Do Not Press. A completely fake crash, for devlog laughs:
//
//   1. "Not Responding" (3 s) — the window fades white and the title says
//      (Not Responding), like Windows does to a hung app. Clicks are eaten.
//   2. "Recovering" (5 s)     — a spinner and a progress bar that crawls to
//      99% and gets stuck there, as they do.
//   3. The crash screen       — a sad face, a "collecting error info" counter
//      and a very official stop code.
//   4. The reveal             — "Just kidding."
//
// Nothing is actually frozen: the editor keeps running underneath (the game
// even keeps playing), nothing is touched, and Esc ends it at any moment.
// It only draws on top of everything and swallows input while it runs.
public sealed class FakeCrash
{
    private enum Stage { Off, Freeze, Recover, Crash, Reveal }

    private Stage _stage = Stage.Off;
    private double _stageStart;
    private string _stopCode = "";
    private bool _wasPlaying;

    private static readonly string[] StopCodes =
    [
        "QUACK_NOT_FOUND",
        "TOO_MANY_CUBES",
        "SEMICOLON_EXPECTED_SOMEWHERE",
        "DEVELOPER_NEEDS_SNACK",
        "IT_WORKED_ON_MY_MACHINE",
        "UNDEFINED_VIBES",
        "DELTATIME_TOO_DELTA",
    ];

    public bool IsActive => _stage != Stage.Off;

    // While "not responding", Windows appends this to the title.
    public string TitleSuffix => _stage is Stage.Freeze or Stage.Recover ? " (Not Responding)" : "";

    public void Start(bool playing)
    {
        if (IsActive) return;
        _wasPlaying = playing;
        _stopCode = StopCodes[Random.Shared.Next(StopCodes.Length)];
        Enter(Stage.Freeze);
    }

    private void Enter(Stage stage)
    {
        _stage = stage;
        _stageStart = ImGui.GetTime();
    }

    public void Draw()
    {
        if (!IsActive) return;
        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false)) { _stage = Stage.Off; return; }

        double t = ImGui.GetTime() - _stageStart;
        var viewport = ImGui.GetMainViewport();
        var min = viewport.Pos;
        var size = viewport.Size;

        // An invisible window over everything that eats every click and key,
        // so the "frozen" editor really feels frozen.
        ImGui.SetNextWindowPos(min);
        ImGui.SetNextWindowSize(size);
        ImGui.SetNextWindowFocus();
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Vector4.Zero);
        ImGui.Begin("##FakeCrash", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking |
                                   ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoNav);
        ImGui.PopStyleColor();
        ImGui.InvisibleButton("##eat", size);
        bool clicked = ImGui.IsItemClicked();

        var dl = ImGui.GetForegroundDrawList();
        var center = min + size / 2;

        switch (_stage)
        {
            case Stage.Freeze:
                // Windows-style "hung window" fade to white.
                float fade = MathF.Min(1, (float)t / 1.2f) * 0.55f;
                dl.AddRectFilled(min, min + size, U32(1, 1, 1, fade));
                if (t > 3) Enter(Stage.Recover);
                break;

            case Stage.Recover:
            {
                dl.AddRectFilled(min, min + size, U32(1, 1, 1, 0.55f));
                var box = new Vector2(420, 150);
                var bmin = center - box / 2;
                dl.AddRectFilled(bmin + new Vector2(6), bmin + box + new Vector2(6), U32(0, 0, 0, 1));
                dl.AddRectFilled(bmin, bmin + box, U32(1, 1, 1, 1));
                dl.AddRect(bmin, bmin + box, U32(0, 0, 0, 1), 0, ImDrawFlags.None, 2);
                Text(dl, bmin + new Vector2(24, 22), "MyEngine is not responding", 0, true);
                Text(dl, bmin + new Vector2(24, 50), "Trying to recover your work...", 0.35f);

                // Square spinner: one block lit, going round.
                int lit = (int)(t * 8) % 8;
                var sp = bmin + new Vector2(box.X - 60, 26);
                for (int i = 0; i < 8; i++)
                {
                    var (dx, dy) = i switch { 0 => (0, 0), 1 => (1, 0), 2 => (2, 0), 3 => (2, 1), 4 => (2, 2), 5 => (1, 2), 6 => (0, 2), _ => (0, 1) };
                    var p = sp + new Vector2(dx * 11, dy * 11);
                    dl.AddRectFilled(p, p + new Vector2(8), U32(0, 0, 0, i == lit ? 1 : 0.15f));
                }

                // Crawls to 99% and stops there. Of course.
                float progress = MathF.Min(0.99f, 1 - MathF.Exp(-(float)t * 0.9f));
                var bar = bmin + new Vector2(24, 92);
                var barSize = new Vector2(box.X - 48, 14);
                dl.AddRect(bar, bar + barSize, U32(0, 0, 0, 1), 0, ImDrawFlags.None, 2);
                dl.AddRectFilled(bar + new Vector2(3), bar + new Vector2(3 + (barSize.X - 6) * progress, barSize.Y - 3), U32(0, 0, 0, 1));
                Text(dl, bar + new Vector2(0, 22), $"{progress * 100:0}%", 0.35f);
                if (t > 5) Enter(Stage.Crash);
                break;
            }

            case Stage.Crash:
            {
                dl.AddRectFilled(min, min + size, U32(0, 0, 0, 1));
                var left = min + new Vector2(MathF.Max(40, size.X * 0.12f), MathF.Max(40, size.Y * 0.18f));
                Big(dl, left, ":(");
                Text(dl, left + new Vector2(0, 70), "MyEngine ran into a problem and needs to restart.", 1, true);
                Text(dl, left + new Vector2(0, 96), "We're just collecting some error info, and then we'll restart for you.", 0.75f);
                int percent = Math.Min(100, (int)(t * 18));
                Text(dl, left + new Vector2(0, 136), $"{percent}% complete", 1, true);
                Text(dl, left + new Vector2(0, 190), "For more information, ask the rubber duck.", 0.55f);
                Text(dl, left + new Vector2(0, 212), $"Stop code: {_stopCode}", 0.55f);
                Text(dl, left + new Vector2(0, size.Y * 0.62f - 40), "(Esc to skip)", 0.3f);
                if (percent >= 100 && t > 6.5) Enter(Stage.Reveal);
                break;
            }

            case Stage.Reveal:
            {
                float a = MathF.Min(1, (float)t / 0.3f);
                dl.AddRectFilled(min, min + size, U32(0, 0, 0, 0.92f));
                var box = new Vector2(440, 190);
                var bmin = center - box / 2;
                dl.AddRectFilled(bmin, bmin + box, U32(1, 1, 1, a));
                Big(dl, bmin + new Vector2(28, 22), "Just kidding.", dark: true, alpha: a);
                Text(dl, bmin + new Vector2(28, 76), "Nothing crashed. Nothing was lost.", 0, false, a);
                Text(dl, bmin + new Vector2(28, 98), _wasPlaying ? "Your game kept playing the whole time." : "Your scene is exactly where you left it.", 0, false, a);
                Text(dl, bmin + new Vector2(28, 146), "Click anywhere to continue.", 0.45f, false, a);
                if (clicked && t > 0.4) _stage = Stage.Off;
                break;
            }
        }

        ImGui.End();
    }

    // ---- drawing helpers ----

    private static uint U32(float r, float g, float b, float a) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));

    // gray: 0 = black … 1 = white.
    private static void Text(ImDrawListPtr dl, Vector2 p, string text, float gray, bool bold = false, float alpha = 1)
    {
        if (bold) ImGui.PushFont(EditorTheme.BoldFont);
        dl.AddText(p, U32(gray, gray, gray, alpha), text);
        if (bold) ImGui.PopFont();
    }

    private static void Big(ImDrawListPtr dl, Vector2 p, string text, bool dark = false, float alpha = 1)
    {
        ImGui.PushFont(EditorTheme.HeadingFont);
        float c = dark ? 0 : 1;
        dl.AddText(p, U32(c, c, c, alpha), text);
        ImGui.PopFont();
    }
}
