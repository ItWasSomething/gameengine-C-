using System.Numerics;
using ImGuiNET;

namespace Editor.Panels;

// The time-rewind debugger's controls: a strip under the Scene/Game views
// showing the recorded history of the current play session.
//
//   ┌ |◀  ◀  ◀◀ hold  ▶  ▶|   frame 412 · 6.87 s           buffer [20 s] ┐
//   │ ▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓│▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░░░░ │
//   └ ticks every second · red = an error was logged · white = spawn/destroy ┘
//
// Click or drag anywhere on the track to jump to that moment (the game
// pauses). Press Play to continue from there; whatever "used to" come next
// is discarded, like undoing and typing something new.
public sealed class TimelinePanel
{
    public const string Title = "TIMELINE###Timeline";

    private readonly EditorContext _ctx;
    private bool _holdingRewind;

    public TimelinePanel(EditorContext ctx) => _ctx = ctx;

    public void Draw(float realDelta)
    {
        bool visible = EditorTheme.BeginPanel(Title, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!visible)
        {
            ImGui.End();
            ReleaseRewind();
            return;
        }

        var rewind = _ctx.Rewind;
        if (!_ctx.IsPlaying)
        {
            ReleaseRewind();
            EditorTheme.EmptyState("Time rewind",
                $"Press Play: the last {rewind.BufferSeconds:0} seconds are recorded. Pause, then drag here to scrub back through every frame, and press Play to carry on from any moment.");
            ImGui.End();
            return;
        }

        DrawControls(realDelta);
        DrawTrack();
        ImGui.End();
    }

    private void DrawControls(float realDelta)
    {
        var rewind = _ctx.Rewind;
        bool paused = _ctx.State == PlayState.Paused;
        ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(2, 2));

        if (ShapeButton("##oldest", Glyph.Oldest, "Jump to the oldest recorded frame")) _ctx.ShowRecordedFrame(0);
        ImGui.SameLine(0, 2);
        if (ShapeButton("##back", Glyph.Back, "One frame back  ( , )")) { if (!paused) _ctx.Pause(); _ctx.StepBack(); }
        ImGui.SameLine(0, 2);

        // Hold to rewind: the button reports "held" every frame it's down.
        ShapeButton("##rewind", Glyph.Rewind, "Hold to play the game backwards (or hold Ctrl+R).\nLet go and it carries on from there.", 84);
        if (ImGui.IsItemActive()) { _holdingRewind = true; _ctx.RewindLive(realDelta); }
        else ReleaseRewind();
        ImGui.SameLine(0, 2);

        if (ShapeButton("##forward", Glyph.Forward, "One frame forward  ( . )")) { if (!paused) _ctx.Pause(); _ctx.StepFrame(); }
        ImGui.SameLine(0, 2);
        if (ShapeButton("##newest", Glyph.Newest, "Jump back to the newest frame")) _ctx.ShowRecordedFrame(rewind.Count - 1);

        ImGui.SameLine(0, 16);
        ImGui.AlignTextToFramePadding();
        if (rewind.Count > 0 && rewind.Cursor >= 0)
        {
            var frame = rewind.Frames[rewind.Cursor];
            var newest = rewind.Frames[^1];
            ImGui.TextUnformatted($"frame {frame.FrameCount}");
            ImGui.SameLine(0, 8);
            ImGui.TextDisabled($"game time {frame.Time:0.00} s");
            if (rewind.IsBehindLive)
            {
                ImGui.SameLine(0, 8);
                ImGui.TextColored(EditorTheme.Warning, $"{frame.UnscaledTime - newest.UnscaledTime:0.00} s in the past");
            }
        }
        else ImGui.TextDisabled("recording...");

        // Right side: buffer length and memory use.
        string memory = $"{rewind.ApproximateBytes / (1024f * 1024f):0.0} MB";
        float right = ImGui.GetWindowWidth() - 190;
        ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX() + 12, right - ImGui.CalcTextSize(memory).X - 12));
        ImGui.TextDisabled(memory);
        ImGui.SameLine(right);
        ImGui.Checkbox("##record", ref rewind.Enabled);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Record frames while playing");
        ImGui.SameLine(0, 4);
        ImGui.SetNextItemWidth(130);
        ImGui.SliderFloat("##buffer", ref rewind.BufferSeconds, 2f, 120f, "keep %.0f s");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("How many seconds of history to keep. More = more memory.");
    }

    private void DrawTrack()
    {
        var rewind = _ctx.Rewind;
        ImGui.Dummy(new Vector2(0, 2));
        var min = ImGui.GetCursorScreenPos() + new Vector2(2, 0);
        var size = new Vector2(ImGui.GetContentRegionAvail().X - 4, Math.Clamp(ImGui.GetContentRegionAvail().Y - 6, 24, 60));
        ImGui.InvisibleButton("##track", size);
        bool hovered = ImGui.IsItemHovered();
        var max = min + size;
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(min, max, Widgets.U32(EditorTheme.Bg0));
        dl.AddRect(min, max, Widgets.U32(EditorTheme.Border));
        if (rewind.Count == 0) return;

        // The track always spans the whole buffer, so it fills up from the
        // left while recording and then scrolls.
        var frames = rewind.Frames;
        float end = frames[^1].UnscaledTime;
        float span = MathF.Max(rewind.BufferSeconds, 0.5f);
        float start = end - span;
        float X(float t) => min.X + (t - start) / span * size.X;

        // Recorded region, then one tick per second of real time.
        var recordedMin = new Vector2(X(frames[0].UnscaledTime), min.Y + 1);
        dl.AddRectFilled(recordedMin, new Vector2(max.X - 1, max.Y - 1), Widgets.U32(EditorTheme.Bg3));
        // A bright edge along the bottom reads as "this much is on tape".
        dl.AddRectFilled(new Vector2(recordedMin.X, max.Y - 3), new Vector2(max.X - 1, max.Y - 1), Widgets.U32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.5f)));
        for (float s = MathF.Ceiling(start); s <= end; s += 1f)
        {
            float x = X(s);
            dl.AddLine(new Vector2(x, max.Y - 5), new Vector2(x, max.Y - 1), Widgets.U32(EditorTheme.Border));
        }

        // Event markers. Spawns/destroys first, errors on top (they matter more).
        foreach (var f in frames)
            if (f.StructureChanged) dl.AddLine(new Vector2(X(f.UnscaledTime), min.Y + 2), new Vector2(X(f.UnscaledTime), min.Y + 6), Widgets.U32(EditorTheme.TextDim));
        foreach (var f in frames)
            if (f.HadError) dl.AddLine(new Vector2(X(f.UnscaledTime), min.Y + 1), new Vector2(X(f.UnscaledTime), max.Y - 1), Widgets.U32(EditorTheme.Error), 2);

        // The "future" you've rewound away from is dimmed.
        if (rewind.IsBehindLive && rewind.Cursor >= 0)
        {
            float cx = X(frames[rewind.Cursor].UnscaledTime);
            dl.AddRectFilled(new Vector2(cx, min.Y + 1), new Vector2(max.X - 1, max.Y - 1), Widgets.U32(new Vector4(0, 0, 0, 0.45f)));
        }

        // Playhead.
        if (rewind.Cursor >= 0)
        {
            float px = X(frames[rewind.Cursor].UnscaledTime);
            var head = Widgets.U32(_ctx.IsRewindingLive ? EditorTheme.Warning : EditorTheme.Accent);
            dl.AddLine(new Vector2(px, min.Y), new Vector2(px, max.Y), head, 2);
            dl.AddTriangleFilled(new Vector2(px - 5, min.Y), new Vector2(px + 5, min.Y), new Vector2(px, min.Y + 6), head);
        }

        // Hover readout + click/drag to scrub.
        if (hovered || ImGui.IsItemActive())
        {
            float t = start + Math.Clamp((ImGui.GetMousePos().X - min.X) / size.X, 0, 1) * span;
            int index = rewind.IndexAtTime(t);
            var f = frames[index];
            if (hovered)
            {
                float hx = X(f.UnscaledTime);
                dl.AddLine(new Vector2(hx, min.Y), new Vector2(hx, max.Y), Widgets.U32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.3f)));
                ImGui.SetTooltip($"frame {f.FrameCount}   {f.UnscaledTime - end:0.00} s" + (f.HadError ? "\nan error was logged on this frame" : ""));
            }
            if (ImGui.IsItemActive() && index != rewind.Cursor) _ctx.ShowRecordedFrame(index);
        }
    }

    private void ReleaseRewind()
    {
        if (!_holdingRewind) return;
        _holdingRewind = false;
        _ctx.EndRewindLive();
    }

    private enum Glyph { Oldest, Back, Rewind, Forward, Newest }

    // A button with its icon drawn as triangles and bars — the UI font has
    // no ◀ ▶ characters (they'd show as "?"), same reason Widgets draws its
    // icons as shapes.
    private static bool ShapeButton(string id, Glyph glyph, string tooltip, float width = 30)
    {
        bool pressed = ImGui.Button(id, new Vector2(width, 0));
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        var dl = ImGui.GetWindowDrawList();
        var c = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        uint color = Widgets.U32(ImGui.IsItemActive() ? EditorTheme.Warning : EditorTheme.Text);

        void Left(float x) => dl.AddTriangleFilled(new Vector2(x + 4, c.Y - 5), new Vector2(x + 4, c.Y + 5), new Vector2(x - 4, c.Y), color);
        void Right(float x) => dl.AddTriangleFilled(new Vector2(x - 4, c.Y - 5), new Vector2(x + 4, c.Y), new Vector2(x - 4, c.Y + 5), color);
        void Bar(float x) => dl.AddRectFilled(new Vector2(x - 1, c.Y - 5), new Vector2(x + 1, c.Y + 5), color);

        switch (glyph)
        {
            case Glyph.Oldest: Bar(c.X - 5); Left(c.X + 2); break;
            case Glyph.Back: Left(c.X); break;
            case Glyph.Forward: Right(c.X); break;
            case Glyph.Newest: Right(c.X - 2); Bar(c.X + 5); break;
            case Glyph.Rewind:
                float x0 = c.X - width / 2 + 14;
                Left(x0);
                Left(x0 + 8);
                ImGui.PushFont(EditorTheme.BoldFont);
                var ts = ImGui.CalcTextSize("HOLD");
                dl.AddText(new Vector2(x0 + 18, c.Y - ts.Y / 2), color, "HOLD");
                ImGui.PopFont();
                break;
        }
        return pressed;
    }
}
