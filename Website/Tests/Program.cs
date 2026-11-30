using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Server.Auth;
using Server.Data;
using Server.Storage;

// Dependency-free executable test cases. Nonzero exit means failure.
int passed = 0, failed = 0;
async Task Check(string id, Func<Task> test)
{
    try { await test(); Console.WriteLine($"PASS {id}"); passed++; }
    catch (Exception ex) { Console.WriteLine($"FAIL {id}: {ex.Message}"); failed++; }
}
void Assert(bool value, string reason) { if (!value) throw new Exception(reason); }
IFormFile FileOf(byte[] bytes, string name = "upload.bin") =>
    new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
string root = Path.Combine(Path.GetTempPath(), "myengine-checks-" + Guid.NewGuid().ToString("N"));
var files = new FileStore(root);
try
{
    await Check("UTC01 empty build rejected", async () => Assert((await files.SaveBuildAsync(FileOf([]))).Error != null, "Accepted empty upload"));
    await Check("UTC02 fake zip rejected", async () => Assert((await files.SaveBuildAsync(FileOf([1, 2, 3, 4], "game.zip"))).Error != null, "Trusted extension"));
    await Check("UTC03 zip signature accepted and original name ignored", async () => {
        var result = await files.SaveBuildAsync(FileOf([0x50, 0x4b, 3, 4], "../../escape.zip"));
        Assert(result.Error == null && result.Path!.StartsWith("builds/") && !result.Path.Contains("escape"), "Unsafe stored name");
        Assert(System.IO.File.Exists(files.FullPath(result.Path!)), "File not saved");
    });
    await Check("UTC04 fake image rejected", async () => Assert((await files.SaveImageAsync(FileOf([1, 2, 3], "cover.png"))).Error != null, "Trusted extension"));
    await Check("UTC05 png signature accepted", async () => Assert((await files.SaveImageAsync(FileOf([0x89, 0x50, 0x4e, 0x47, 13, 10, 26, 10, 0, 0, 0, 0]))).Path?.EndsWith(".png") == true, "PNG signature rejected"));
    await Check("UTC06 traversal rejected", () => {
        bool rejected = false;
        try { files.FullPath("../outside.zip"); } catch (InvalidOperationException) { rejected = true; }
        Assert(rejected, "Traversal permitted"); return Task.CompletedTask;
    });
    await Check("UTC07 oversized image rejected before reading", async () => {
        var oversized = new FormFile(Stream.Null, 0, FileStore.MaxImageBytes + 1, "file", "huge.png");
        Assert((await files.SaveImageAsync(oversized)).Error != null, "Oversized file accepted");
    });
    await Check("UTC08 oversized build rejected before reading", async () => {
        var oversized = new FormFile(Stream.Null, 0, FileStore.MaxBuildBytes + 1, "file", "huge.zip");
        Assert((await files.SaveBuildAsync(oversized)).Error != null, "Oversized build accepted");
    });
    await Check("UTC09 SHA256 known vector", () => {
        Assert(ApiTokenHandler.Hash("abc") == "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", "Hash mismatch");
        return Task.CompletedTask;
    });
    await Check("UTC10 token format and uniqueness", () => {
        var tokens = Enumerable.Range(0, 1000).Select(_ => ApiTokenHandler.NewToken()).ToArray();
        Assert(tokens.Distinct().Count() == 1000 && tokens.All(t => t.StartsWith("mye_") && t.Length == 47), "Token collision/format");
        return Task.CompletedTask;
    });
    await Check("UTC11 device code lookup and single-use removal", () => {
        var service = new DeviceLogin(); var request = service.Start();
        Assert(ReferenceEquals(request, service.FindByUserCode(" " + request.UserCode.ToLowerInvariant() + " ")), "Lookup failed");
        Assert(ReferenceEquals(request, service.FindByDeviceCode(request.DeviceCode)), "Secret lookup failed");
        service.Complete(request);
        Assert(service.FindByDeviceCode(request.DeviceCode) == null && service.FindByUserCode(request.UserCode) == null, "Code reusable");
        return Task.CompletedTask;
    });
    await Check("UTC12 unknown device code rejected", () => {
        var service = new DeviceLogin();
        Assert(service.FindByDeviceCode("invalid") == null && service.FindByUserCode("invalid") == null, "Unknown code resolved");
        return Task.CompletedTask;
    });
    await Check("DB01 SQLite persistence and UTC dates", async () => {
        using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options;
        using var db = new AppDb(options); await db.Database.EnsureCreatedAsync();
        var user = new User { Username = "checks" }; db.Users.Add(user); await db.SaveChangesAsync();
        db.Games.Add(new Game { Title = "Test", Slug = "test", OwnerId = user.Id }); await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var game = await db.Games.Include(g => g.Owner).SingleAsync();
        Assert(game.Owner.Username == "checks" && game.CreatedAt.Kind == DateTimeKind.Utc, "Relationship/date conversion failed");
    });
    await Check("DB02 unique slug enforced", async () => {
        using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var user = new User { Username = "checks" }; db.Users.Add(user); await db.SaveChangesAsync();
        db.Games.AddRange(new Game { Title = "A", Slug = "same", OwnerId = user.Id }, new Game { Title = "B", Slug = "same", OwnerId = user.Id });
        bool rejected = false; try { await db.SaveChangesAsync(); } catch (DbUpdateException) { rejected = true; }
        Assert(rejected, "Duplicate slug persisted");
    });
    await Check("DB03 schema upgrade adds missing tables to an older database", async () => {
        using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        using var db = new AppDb(new DbContextOptionsBuilder<AppDb>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        // Simulate a site.db made before ratings/reports existed.
        await db.Database.ExecuteSqlRawAsync("DROP TABLE Ratings; DROP TABLE Reports;");
        SchemaUpgrade.AddMissingTables(db);
        SchemaUpgrade.AddMissingTables(db);   // second run must be a no-op, not an error
        var user = new User { Username = "old" }; db.Users.Add(user); await db.SaveChangesAsync();
        var game = new Game { Title = "Old", Slug = "old", OwnerId = user.Id }; db.Games.Add(game); await db.SaveChangesAsync();
        db.Ratings.Add(new Rating { UserId = user.Id, GameId = game.Id, Stars = 5 }); await db.SaveChangesAsync();
        bool rejected = false;
        try { await db.Database.ExecuteSqlRawAsync($"INSERT INTO Ratings (UserId, GameId, Stars, CreatedAt, UpdatedAt) VALUES ({user.Id}, {game.Id + 1}, 9, '', '')"); }
        catch (SqliteException) { rejected = true; }
        Assert(rejected, "Out-of-range stars or dangling game id accepted by the recreated table");
    });
    await HttpChecks.Run(Check, root);
    await OAuthChecks.Run(Check, root);
}
finally
{
    SqliteConnection.ClearAllPools();
    // Windows can briefly retain SQLite/WAL handles after the child exits.
    for (int attempt = 0; ; attempt++)
    {
        try { Directory.Delete(root, recursive: true); break; }
        catch (IOException) when (attempt < 9) { await Task.Delay(200); }
    }
}
Console.WriteLine($"RESULT: {passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
