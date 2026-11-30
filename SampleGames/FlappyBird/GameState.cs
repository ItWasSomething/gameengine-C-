namespace Flappy;

public enum Phase { Ready, Playing, Dead }
public sealed class Pipe(float x, float gapY)
{
    public float X = x;
    public float GapY = gapY;
    public bool Counted;
}

// Pure game rules: no window or drawing dependencies.
public sealed class GameState(int seed = 42)
{
    public const int Width = 480, Height = 720, Floor = 650;
    public const float BirdX = 140, Radius = 15, PipeWidth = 76, Gap = 184;
    private readonly Random random = new(seed);
    public Phase Phase { get; private set; }
    public float BirdY { get; private set; } = 300;
    public float Velocity { get; private set; }
    public int Score { get; private set; }
    public float Distance { get; private set; }
    public List<Pipe> Pipes { get; } = [];

    public void Reset()
    {
        Phase = Phase.Ready; BirdY = 300; Velocity = 0; Score = 0; Distance = 0; Pipes.Clear();
    }
    public void Flap()
    {
        if (Phase == Phase.Dead) { Reset(); return; }
        if (Phase == Phase.Ready) { Phase = Phase.Playing; Pipes.Add(new Pipe(Width + 60, 320)); }
        Velocity = -345;
    }
    public void Step(float dt)
    {
        if (Phase != Phase.Playing || dt <= 0) return;
        float speed = 170 + Math.Min(Score * 2, 40);
        Distance += speed * dt;
        BirdY += Velocity * dt + 0.5f * 1050 * dt * dt;
        Velocity += 1050 * dt;
        foreach (var pipe in Pipes)
        {
            pipe.X -= speed * dt;
            if (!pipe.Counted && pipe.X + PipeWidth < BirdX - Radius) { pipe.Counted = true; Score++; }
            float nearestX = Math.Clamp(BirdX, pipe.X, pipe.X + PipeWidth);
            float dx = BirdX - nearestX;
            float topDistance = Math.Max(0, BirdY - (pipe.GapY - Gap / 2));
            float bottomDistance = Math.Max(0, pipe.GapY + Gap / 2 - BirdY);
            if (dx * dx + topDistance * topDistance < Radius * Radius ||
                dx * dx + bottomDistance * bottomDistance < Radius * Radius) Phase = Phase.Dead;
        }
        if (Pipes.Count > 0 && Pipes[^1].X < Width - 180)
            Pipes.Add(new Pipe(Width + 60, random.Next(200, 450)));
        Pipes.RemoveAll(p => p.X + PipeWidth < -10);
        if (BirdY - Radius < 0 || BirdY + Radius >= Floor) { BirdY = Math.Clamp(BirdY, Radius, Floor - Radius); Phase = Phase.Dead; }
    }
}
