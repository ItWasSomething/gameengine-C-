using System.Numerics;
using Engine.Core;
using Input = Engine.Input;
using Key = Silk.NET.Input.Key;

int failures = 0;
void Check(string name, Action test)
{
    Input.Reset(); Input.Enabled = true;
    try { test(); Console.WriteLine("PASS " + name); }
    catch (Exception ex) { failures++; Console.WriteLine($"FAIL {name}: {ex.Message}"); }
    finally { SceneManager.activeScene = null; Input.Reset(); }
}
void Assert(bool value, string message) { if (!value) throw new Exception(message); }
(Scene scene, GameObject player, PlayerMovement3D controller) Create()
{
    var scene = new Scene();
    var player = new GameObject("Player"); scene.AddRootGameObject(player);
    player.transform.position = new Vector3(0, 1, 0);
    var controller = player.AddComponent<PlayerMovement3D>();
    scene.Play(); scene.Tick(0f);
    return (scene, player, controller);
}
void Frame(Scene scene, float dt) { Input.BeginFrame(); scene.Tick(dt); Input.EndFrame(); }
Check("W moves along +Z at configured speed", () => {
    var (scene, player, controller) = Create(); controller.acceleration = 1000;
    Input.FeedKey(Key.W, true); Frame(scene, 0.1f);
    Assert(MathF.Abs(player.transform.position.Z - 0.5f) < 0.001f, "Unexpected travel");
});
Check("diagonal movement has no speed bonus", () => {
    var (scene, player, controller) = Create(); controller.acceleration = 1000;
    Input.FeedKey(Key.W, true); Input.FeedKey(Key.D, true); Frame(scene, 0.1f);
    var p = player.transform.position;
    Assert(MathF.Abs(new Vector2(p.X, p.Z).Length() - 0.5f) < 0.001f, "Diagonal too fast");
});
Check("Shift enables sprint", () => {
    var (scene, player, controller) = Create(); controller.acceleration = 1000;
    Input.FeedKey(Key.W, true); Input.FeedKey(Key.ShiftLeft, true); Frame(scene, 0.1f);
    Assert(MathF.Abs(player.transform.position.Z - 0.85f) < 0.001f, "Sprint multiplier incorrect");
});
Check("reference yaw rotates movement without vertical drift", () => {
    var (scene, player, controller) = Create(); controller.acceleration = 1000;
    var reference = new GameObject("Reference"); reference.transform.eulerAngles = new Vector3(30, 90, 0);
    controller.movementReference = reference.transform;
    Input.FeedKey(Key.W, true); Frame(scene, 0.1f);
    Assert(player.transform.position.X > 0.49f && MathF.Abs(player.transform.position.Y - 1) < 0.001f, "Reference movement incorrect");
});
Check("jump reaches requested height and returns to starting floor", () => {
    var (scene, player, controller) = Create();
    Input.FeedKey(Key.Space, true);
    float highest = 1;
    for (int frame = 0; frame < 120; frame++) { Frame(scene, 1f / 120); highest = MathF.Max(highest, player.transform.position.Y); }
    Assert(MathF.Abs(highest - (1 + controller.jumpHeight)) < 0.003f, "Jump apex incorrect");
    Assert(controller.IsGrounded && MathF.Abs(player.transform.position.Y - 1) < 0.001f, "Did not land or held jump repeated");
});
Check("disabled game input does not start movement", () => {
    var (scene, player, _) = Create(); Input.Enabled = false;
    Input.FeedKey(Key.W, true); Input.FeedKey(Key.Space, true); Frame(scene, 0.1f);
    Assert(player.transform.position == new Vector3(0, 1, 0), "Input leaked into unfocused game");
});
Check("released input decelerates to a stop", () => {
    var (scene, player, _) = Create(); Input.FeedKey(Key.W, true);
    for (int i = 0; i < 30; i++) Frame(scene, 1f / 60);
    Input.FeedKey(Key.W, false);
    for (int i = 0; i < 30; i++) Frame(scene, 1f / 60);
    Vector3 stopped = player.transform.position; Frame(scene, 0.1f);
    Assert(Vector3.Distance(stopped, player.transform.position) < 0.001f, "Never stopped");
});
Console.WriteLine($"RESULT: {7 - failures} passed, {failures} failed");
return failures == 0 ? 0 : 1;
