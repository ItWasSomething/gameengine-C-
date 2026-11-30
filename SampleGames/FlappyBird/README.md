# Flappy Bird — local website sample

A standalone Windows arcade game for testing MyEngine Games publishing. Original
procedural artwork; no original Flappy Bird assets are included. This sample uses
Windows Forms/GDI+ and does not claim to be built using the MyEngine renderer.

Space, Up or left-click: flap/start. After a crash, press once to reset and again
to fly. P/Esc: pause/resume. R: reset. Focus loss pauses the game. Best score is
saved to `%LOCALAPPDATA%/MyEngine/FlappyBird/best.txt`.

```powershell
dotnet run --project SampleGames/FlappyBird -- --self-test
dotnet publish SampleGames/FlappyBird -c Release -r win-x64 --self-contained true -o artifacts/flappy-bird/player
```

The game uses a fixed 120 Hz simulation. Rules can be tested without opening a
window using --self-test. `--cover <path.png>` renders its real title screen to a
PNG without opening a window. Human playtesting remains separate.
