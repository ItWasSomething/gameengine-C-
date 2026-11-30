# 3D player movement

`SampleProject/Assets/Scripts/PlayerMovement3D.cs` is a hot-reloadable sample
component, available as **Scripts → Player Movement 3D** in Add Component.

1. Open SampleProject in the editor.
2. Create/select a cube or capsule and place its feet on the floor (for a default
   two-metre capsule on Y=0, its origin is Y=1).
3. Add **Player Movement 3D**. Avoid attaching Bouncer or another position-driving
   component to the same object.
4. Optionally drag a camera Transform into **Movement Reference** for movement
   relative to that camera's horizontal facing. Leave empty for +Z world forward.
5. Press Play and click the Game view to give the game input focus.

Controls: WASD or arrow keys move, either Shift sprints, Space jumps. Movement
accelerates/decelerates, diagonal input is normalised, and the object smoothly
turns toward the requested direction. Speed, turning, gravity and jump height
are editable in the Inspector. Disable Face Movement for a camera/player rig
whose rotation is controlled by another script.

This is a transform-based starter controller, not a rigidbody or mesh-collision
controller. Its flat floor is the object's starting world Y. It cannot stand on
raised platforms, detect walls/slopes, or fall from ledges. It does not add mouse
look or camera following. Copy the script to another project's Assets/Scripts
to reuse it; existing scenes are not changed automatically.

Headless behaviour checks:

```powershell
dotnet run --project Tests/Movement3D/Movement3D.Checks.csproj
```

The current workspace's unfinished animation files reference a missing
`Animator` type, which blocks rebuilding Engine independently of this script.
To check against the existing last-built Engine.dll while that work is unfinished:

```powershell
dotnet run --project Tests/Movement3D/Movement3D.Checks.csproj -p:EngineAssemblyPath=C:\Users\OMEN\Documents\myengine\Engine\bin\Debug\net10.0\Engine.dll
```

That validates the script against the existing assembly; it does not establish
that the current complete engine source builds successfully.
