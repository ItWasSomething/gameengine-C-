using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Flappy;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--self-test")) return SelfTest();
        if (args.Length == 2 && args[0] == "--cover")
        {
            using var bitmap = new Bitmap(GameState.Width, GameState.Height);
            using var graphics = Graphics.FromImage(bitmap);
            Art.Draw(graphics, new GameState(), 0, false, 0);
            bitmap.Save(args[1], ImageFormat.Png); return 0;
        }
        ApplicationConfiguration.Initialize(); Application.Run(new GameWindow()); return 0;
    }
    static int SelfTest()
    {
        int failures = 0;
        void Check(string name, bool result) { Console.WriteLine($"{(result ? "PASS" : "FAIL")} {name}"); if (!result) failures++; }
        var state = new GameState();
        state.Step(1); Check("ready state does not simulate", state.BirdY == 300 && state.Phase == Phase.Ready);
        state.Flap(); state.Step(1f / 120); Check("flap starts play and rises", state.Phase == Phase.Playing && state.BirdY < 300);
        for (int i = 0; i < 400; i++) state.Step(1f / 120);
        Check("gravity eventually ends flight", state.Phase == Phase.Dead);
        state.Flap(); Check("restart resets score and pipes", state.Phase == Phase.Ready && state.Score == 0 && state.Pipes.Count == 0);
        state.Flap(); state.Pipes.Clear(); state.Pipes.Add(new Pipe(130, 500)); state.Step(0.001f);
        Check("pipe collision ends run", state.Phase == Phase.Dead);
        state.Reset(); state.Flap(); state.Pipes.Clear(); state.Pipes.Add(new Pipe(20, 300)); state.Step(0.001f);
        Check("passing pipe adds one point", state.Score == 1 && state.Phase == Phase.Playing);
        state.Step(0.001f); Check("same pipe never scores twice", state.Score == 1);
        state.Reset(); state.Flap(); state.Pipes.Clear(); state.Pipes.Add(new Pipe(130, 300)); state.Step(0.001f);
        Check("safe gap permits flight", state.Phase == Phase.Playing);
        Console.WriteLine($"RESULT: {8 - failures} passed, {failures} failed"); return failures == 0 ? 0 : 1;
    }
}

sealed class GameWindow : Form
{
    readonly GameState state = new(Environment.TickCount);
    readonly System.Windows.Forms.Timer timer = new() { Interval = 8 };
    readonly Stopwatch watch = Stopwatch.StartNew();
    double previous, accumulator;
    bool paused;
    int best;
    readonly string bestFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyEngine", "FlappyBird", "best.txt");
    public GameWindow()
    {
        Text = "Flappy Bird | MyEngine Games"; ClientSize = new Size(480, 720);
        MinimumSize = new Size(350, 520); DoubleBuffered = true; BackColor = Color.FromArgb(13, 26, 44);
        StartPosition = FormStartPosition.CenterScreen; KeyPreview = true;
        try { if (File.Exists(bestFile)) int.TryParse(File.ReadAllText(bestFile), out best); } catch (IOException) { }
        KeyDown += (_, e) => {
            if (e.KeyCode is Keys.Space or Keys.Up) { if (!paused) state.Flap(); e.Handled = true; e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.R) { state.Reset(); paused = false; }
            if (e.KeyCode is Keys.P or Keys.Escape) paused = !paused;
        };
        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left && !paused) state.Flap(); };
        Deactivate += (_, _) => { if (state.Phase == Phase.Playing) paused = true; };
        timer.Tick += (_, _) => TickGame(); timer.Start();
    }
    void TickGame()
    {
        double now = watch.Elapsed.TotalSeconds; accumulator += Math.Min(now - previous, 0.1); previous = now;
        while (accumulator >= 1.0 / 120) { if (!paused) state.Step(1f / 120); accumulator -= 1.0 / 120; }
        if (state.Score > best)
        {
            best = state.Score;
            try { Directory.CreateDirectory(Path.GetDirectoryName(bestFile)!); File.WriteAllText(bestFile, best.ToString()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        float scale = Math.Min(ClientSize.Width / 480f, ClientSize.Height / 720f);
        e.Graphics.TranslateTransform((ClientSize.Width - 480 * scale) / 2, (ClientSize.Height - 720 * scale) / 2);
        e.Graphics.ScaleTransform(scale, scale); e.Graphics.SetClip(new Rectangle(0, 0, 480, 720));
        Art.Draw(e.Graphics, state, best, paused, (float)watch.Elapsed.TotalSeconds);
    }
    protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
}

static class Art
{
    static Color Sky = Color.FromArgb(14, 29, 48), Mint = Color.FromArgb(119, 240, 190), Gold = Color.FromArgb(255, 212, 111);
    public static void Draw(Graphics g, GameState state, int best, bool paused, float time)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var bg = new LinearGradientBrush(new Rectangle(0, 0, 480, 720), Sky, Color.FromArgb(37, 78, 91), 90);
        g.FillRectangle(bg, 0, 0, 480, 720);
        using var star = new SolidBrush(Color.FromArgb(90, 220, 243, 238));
        for (int i = 0; i < 34; i++) g.FillEllipse(star, (i * 79 + 27) % 480, (i * 113 + 40) % 510, i % 3 == 0 ? 3 : 2, 2);
        using var moon = new SolidBrush(Color.FromArgb(245, 233, 193)); g.FillEllipse(moon, 350, 85, 55, 55);
        using var hill = new SolidBrush(Color.FromArgb(36, 79, 87));
        for (int i = 0; i < 5; i++) g.FillEllipse(hill, i * 180 - 120 - state.Distance * 0.12f % 180, 490 + i % 2 * 30, 320, 260);
        foreach (var pipe in state.Pipes) DrawPipe(g, pipe.X, pipe.GapY);
        if (state.Phase == Phase.Ready) { DrawPipe(g, 365, 375); DrawPipe(g, -50, 350); }
        using var ground = new SolidBrush(Color.FromArgb(16, 39, 47)); g.FillRectangle(ground, 0, GameState.Floor, 480, 70);
        using var edge = new SolidBrush(Mint); g.FillRectangle(edge, 0, GameState.Floor, 480, 4);
        using var line = new Pen(Color.FromArgb(46, 76, 80), 2);
        for (int i = -1; i < 18; i++) { float x = i * 32 - state.Distance % 32; g.DrawLine(line, x, 672, x + 18, 690); }
        float y = state.Phase == Phase.Ready ? 325 + MathF.Sin(time * 3) * 6 : state.BirdY;
        var saved = g.Save(); g.TranslateTransform(GameState.BirdX, y);
        if (state.Phase != Phase.Ready) g.RotateTransform(Math.Clamp(state.Velocity * 0.08f, -22, 75));
        using var body = new SolidBrush(Gold); using var wing = new SolidBrush(Color.FromArgb(245, 161, 69));
        using var ink = new SolidBrush(Sky); using var white = new SolidBrush(Color.White);
        g.FillEllipse(body, -19, -15, 38, 30); g.FillEllipse(wing, -20, -2, 22, 13);
        g.FillEllipse(white, 4, -12, 15, 17); g.FillEllipse(ink, 12, -7, 5, 7);
        g.FillPolygon(wing, [new PointF(15, 1), new PointF(29, 7), new PointF(15, 10)]); g.Restore(saved);
        Text(g, "MYENGINE GAMES / ARCADE", 22, 22, 10, Mint);
        if (state.Phase == Phase.Ready)
        {
            Text(g, "FLAPPY", 25, 125, 52, Color.White, true); Text(g, "BIRD", 25, 187, 52, Gold, true);
            Text(g, "A LITTLE BIRD. ONE MORE TRY.", 29, 261, 10, Mint);
            Panel(g, 35, 425, 410, 153);
            Center(g, "SPACE / CLICK TO FLY", 449, 18, Color.White, true);
            Center(g, "Slip through the pipes. Chase your best.", 485, 12, Mint);
            Center(g, "SPACE / UP / CLICK   ·   P PAUSE   ·   R RESET", 532, 9, Color.FromArgb(170, 197, 196));
        }
        else
        {
            Center(g, state.Score.ToString(), 60, 52, Color.White, true);
            Text(g, "BEST " + best, 365, 24, 10, Mint);
            if (state.Phase == Phase.Dead)
            {
                Panel(g, 35, 240, 410, 230); Center(g, "ONE MORE TRY?", 268, 27, Gold, true);
                Center(g, $"SCORE {state.Score}    /    BEST {best}", 328, 17, Color.White, true);
                Center(g, "Space or click to reset", 395, 12, Mint);
            }
        }
        if (paused) { Panel(g, 65, 280, 350, 140); Center(g, "PAUSED", 303, 30, Gold, true); Center(g, "P / ESC TO RESUME", 369, 11, Mint); }
        Center(g, "FLAP. DODGE. REPEAT.", 700, 9, Mint);
    }
    static void DrawPipe(Graphics g, float x, float gapY)
    {
        using var fill = new SolidBrush(Color.FromArgb(58, 155, 128)); using var light = new SolidBrush(Mint);
        using var shade = new SolidBrush(Color.FromArgb(33, 94, 83)); using var border = new Pen(Color.FromArgb(12, 37, 39), 3);
        float top = gapY - GameState.Gap / 2, bottom = gapY + GameState.Gap / 2;
        foreach (var rect in new[] { new RectangleF(x, -5, GameState.PipeWidth, top + 5), new RectangleF(x, bottom, GameState.PipeWidth, GameState.Floor - bottom) })
        {
            g.FillRectangle(fill, rect); g.FillRectangle(light, rect.X + 8, rect.Y, 9, rect.Height);
            g.FillRectangle(shade, rect.Right - 14, rect.Y, 14, rect.Height); g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
        }
        g.FillRectangle(light, x - 5, top - 22, GameState.PipeWidth + 10, 22); g.DrawRectangle(border, x - 5, top - 22, GameState.PipeWidth + 10, 22);
        g.FillRectangle(light, x - 5, bottom, GameState.PipeWidth + 10, 22); g.DrawRectangle(border, x - 5, bottom, GameState.PipeWidth + 10, 22);
    }
    static void Panel(Graphics g, int x, int y, int w, int h)
    {
        using var fill = new SolidBrush(Color.FromArgb(245, 13, 28, 44)); using var pen = new Pen(Mint, 2);
        g.FillRectangle(fill, x, y, w, h); g.DrawRectangle(pen, x, y, w, h);
    }
    static void Text(Graphics g, string text, float x, float y, float size, Color color, bool bold = false)
    {
        using var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color); g.DrawString(text, font, brush, x, y);
    }
    static void Center(Graphics g, string text, float y, float size, Color color, bool bold = false)
    {
        using var font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color); using var format = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(text, font, brush, new RectangleF(0, y, 480, 90), format);
    }
}
