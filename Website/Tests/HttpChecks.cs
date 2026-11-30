using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json.Nodes;

static class HttpChecks
{
    public static async Task Run(Func<string, Func<Task>, Task> check, string root)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(); int port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
        string url = $"http://127.0.0.1:{port}";
        var start = new ProcessStartInfo("dotnet") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        string serverDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Server"));
        start.WorkingDirectory = serverDirectory;
        foreach (var arg in new[] { Path.Combine(serverDirectory, "bin", "Debug", "net10.0", "Server.dll"), "--urls", url }) start.ArgumentList.Add(arg);
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["GitHub__ClientId"] = "test-client";
        start.Environment["GitHub__ClientSecret"] = "test-secret";
        start.Environment["Site__DataPath"] = Path.Combine(root, "http-data");
        start.Environment["Site__Admins"] = "assessment-admin";
        using var process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync(), errors = process.StandardError.ReadToEndAsync();
        using var anonymous = Client(); using var owner = Client(); using var other = Client(); using var admin = Client();
        // The first-party editor sends this on device requests as well.
        anonymous.DefaultRequestHeaders.Add("X-MyEngine", "1");
        HttpClient Client() => new(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(10) };
        void Assert(bool value, string message) { if (!value) throw new Exception(message); }
        async Task<JsonNode> Json(HttpResponseMessage response) {
            response.EnsureSuccessStatusCode(); return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }
        MultipartFormDataContent Build(string title = "Assessment Test", string version = "1.0") {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(title), "title"); form.Add(new StringContent(version), "version");
            form.Add(new StringContent("platformer, demo"), "tags");
            using var buffer = new MemoryStream();
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true)) {
                using var writer = new StreamWriter(archive.CreateEntry("readme.txt").Open()); writer.Write("Assessment fixture, not an executable game.");
            }
            form.Add(new ByteArrayContent(buffer.ToArray()), "build", "test.zip"); return form;
        }
        try
        {
            bool ready = false;
            for (int attempt = 0; attempt < 100; attempt++) {
                try { if ((await anonymous.GetAsync("/api/health")).IsSuccessStatusCode) { ready = true; break; } } catch (HttpRequestException) { }
                if (process.HasExited) break;
                await Task.Delay(100);
            }
            await check("HTTP01 isolated server health", () => { Assert(ready, "Server did not start"); return Task.CompletedTask; });
            if (!ready) return;
            await check("HTTP02 anonymous identity and invalid token rejected", async () => {
                Assert((await anonymous.GetAsync("/api/me")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous identity accepted");
                using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me"); request.Headers.Authorization = new("Bearer", "invalid");
                Assert((await anonymous.SendAsync(request)).StatusCode == HttpStatusCode.Unauthorized, "Invalid bearer accepted");
            });
            owner.DefaultRequestHeaders.Add("X-MyEngine", "1"); other.DefaultRequestHeaders.Add("X-MyEngine", "1");
            await check("HTTP03 development sign-in and profile identity", async () => {
                await Json(await owner.PostAsJsonAsync("/auth/dev-login", new { username = "assessment-owner" }));
                await Json(await other.PostAsJsonAsync("/auth/dev-login", new { username = "assessment-other" }));
                Assert((await Json(await owner.GetAsync("/api/me")))["username"]!.GetValue<string>() == "assessment-owner", "Cookie identity missing");
            });
            string slug = "";
            await check("HTTP04 publish valid ZIP", async () => {
                using var form = Build(); var response = await owner.PostAsync("/api/games", form);
                Assert(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
                slug = (await Json(response))["slug"]!.GetValue<string>();
            });
            await check("HTTP05 browse search and tag filter", async () => {
                var result = await Json(await anonymous.GetAsync("/api/games?q=Assessment&tag=demo"));
                Assert(result["total"]!.GetValue<int>() == 1, "Published game missing from search");
            });
            await check("HTTP06 another user cannot edit game", async () => {
                var response = await other.PatchAsJsonAsync($"/api/games/{slug}", new { title = "Stolen" });
                Assert(response.StatusCode == HttpStatusCode.Forbidden, $"Expected 403, got {response.StatusCode}");
            });
            await check("HTTP07 cookie write without CSRF header rejected", async () => {
                owner.DefaultRequestHeaders.Remove("X-MyEngine");
                try { Assert((await owner.PatchAsJsonAsync($"/api/games/{slug}", new { title = "Unsafe" })).StatusCode == HttpStatusCode.BadRequest, "Missing header accepted"); }
                finally { owner.DefaultRequestHeaders.Add("X-MyEngine", "1"); }
            });
            await check("HTTP08 metadata validation rejects blank title", async () => {
                Assert((await owner.PatchAsJsonAsync($"/api/games/{slug}", new { title = " " })).StatusCode == HttpStatusCode.BadRequest, "Blank title accepted");
            });
            await check("HTTP09 version upload and duplicate rejection", async () => {
                using var version = Build(version: "2.0"); (await owner.PostAsync($"/api/games/{slug}/versions", version)).EnsureSuccessStatusCode();
                using var duplicate = Build(version: "2.0");
                Assert((await owner.PostAsync($"/api/games/{slug}/versions", duplicate)).StatusCode == HttpStatusCode.BadRequest, "Duplicate accepted");
            });
            await check("HTTP10 streamed download and count", async () => {
                var download = await anonymous.GetAsync($"/api/games/{slug}/download"); download.EnsureSuccessStatusCode();
                using var archive = new ZipArchive(new MemoryStream(await download.Content.ReadAsByteArrayAsync()));
                Assert(archive.GetEntry("readme.txt") != null, "ZIP bytes corrupted");
                Assert((await Json(await anonymous.GetAsync($"/api/games/{slug}")))["downloads"]!.GetValue<int>() == 1, "Count not incremented");
            });
            await check("HTTP11 repeated like remains one", async () => {
                (await other.PostAsync($"/api/games/{slug}/like", null)).EnsureSuccessStatusCode();
                (await other.PostAsync($"/api/games/{slug}/like", null)).EnsureSuccessStatusCode();
                Assert((await Json(await anonymous.GetAsync($"/api/games/{slug}")))["likes"]!.GetValue<int>() == 1, "Duplicate like counted");
            });
            await check("HTTP12 device approval bearer use and revocation", async () => {
                var device = await Json(await anonymous.PostAsync("/api/device/start", null));
                var code = device["deviceCode"]!.GetValue<string>();
                var pending = await Json(await anonymous.PostAsJsonAsync("/api/device/token", new { deviceCode = code }));
                Assert(pending["status"]!.GetValue<string>() == "pending", "Unapproved token issued");
                (await owner.PostAsJsonAsync("/api/device/approve", new { userCode = device["userCode"]!.GetValue<string>(), approve = true })).EnsureSuccessStatusCode();
                var issued = await Json(await anonymous.PostAsJsonAsync("/api/device/token", new { deviceCode = code }));
                using var editor = Client(); editor.DefaultRequestHeaders.Authorization = new("Bearer", issued["token"]!.GetValue<string>());
                (await editor.GetAsync("/api/me")).EnsureSuccessStatusCode();
                var tokens = (await Json(await owner.GetAsync("/api/me/tokens"))).AsArray();
                (await owner.DeleteAsync($"/api/me/tokens/{tokens[0]!["id"]!.GetValue<int>()}")).EnsureSuccessStatusCode();
                Assert((await editor.GetAsync("/api/me")).StatusCode == HttpStatusCode.Unauthorized, "Revoked token accepted");
            });
            await check("HTTP13 unknown API route is 404", async () => Assert((await anonymous.GetAsync("/api/not-a-route")).StatusCode == HttpStatusCode.NotFound, "SPA masked missing API"));
            await check("HTTP14 GitHub challenge uses the current origin and PKCE", async () => {
                using var browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(url) };
                using var response = await browser.GetAsync("/auth/github?returnUrl=%2Fnew");
                var redirect = response.Headers.Location;
                Assert(response.StatusCode == HttpStatusCode.Redirect && redirect?.Host == "github.com", "GitHub challenge did not redirect");
                var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(redirect!.Query);
                Assert(query["redirect_uri"] == url + "/signin-github", "Wrong OAuth callback origin");
                Assert(query["code_challenge_method"] == "S256" && query["code_challenge"].ToString().Length == 43, "PKCE missing");
                Assert(!string.IsNullOrEmpty(query["state"]) && !query.ContainsKey("client_secret"), "Unexpected OAuth challenge parameters");
            });

            // ---- Refinement after design review: star ratings (F07) and reports (F08) ----
            async Task<HttpResponseMessage> Rate(HttpClient c, string game, int stars) => await c.PutAsJsonAsync($"/api/games/{game}/rating", new { stars });
            async Task<HttpResponseMessage> ReportIt(HttpClient c, string game, string reason, string details = "") =>
                await c.PostAsJsonAsync($"/api/games/{game}/report", new { reason, details });
            await check("HTTP15 rating is one per user and can be changed", async () => {
                var first = await Json(await Rate(other, slug, 4));
                Assert(first["rating"]!.GetValue<double>() == 4 && first["ratingCount"]!.GetValue<int>() == 1 && first["myRating"]!.GetValue<int>() == 4, "First rating wrong");
                var changed = await Json(await Rate(other, slug, 2));
                Assert(changed["ratingCount"]!.GetValue<int>() == 1 && changed["rating"]!.GetValue<double>() == 2, "Changing a rating added a second one");
                var card = (await Json(await anonymous.GetAsync("/api/games?q=Assessment")))["items"]![0]!;
                Assert(card["rating"]!.GetValue<double>() == 2 && card["ratingCount"]!.GetValue<int>() == 1, "Browse card missing rating");
                var detail = await Json(await anonymous.GetAsync($"/api/games/{slug}"));
                Assert(detail["myRating"] == null, "Anonymous visitor shown someone else's rating");
            });
            await check("HTTP16 rating validation, self-rating and anonymous rejected", async () => {
                Assert((await Rate(other, slug, 0)).StatusCode == HttpStatusCode.BadRequest, "0 stars accepted");
                Assert((await Rate(other, slug, 6)).StatusCode == HttpStatusCode.BadRequest, "6 stars accepted");
                Assert((await Rate(owner, slug, 5)).StatusCode == HttpStatusCode.BadRequest, "Owner rated own game");
                Assert((await Rate(anonymous, slug, 5)).StatusCode == HttpStatusCode.Unauthorized, "Anonymous rating accepted");
                Assert((await Rate(other, "no-such-game", 3)).StatusCode == HttpStatusCode.NotFound, "Missing game not 404");
            });
            string second = "";
            await check("HTTP17 top-rated sort and rating removal", async () => {
                using var form = Build("Second Rated"); second = (await Json(await owner.PostAsync("/api/games", form)))["slug"]!.GetValue<string>();
                (await Rate(other, second, 5)).EnsureSuccessStatusCode();
                var top = (await Json(await anonymous.GetAsync("/api/games?sort=rated")))["items"]!.AsArray();
                Assert(top[0]!["slug"]!.GetValue<string>() == second, "Highest rated game not first");
                var removed = await Json(await other.DeleteAsync($"/api/games/{slug}/rating"));
                Assert(removed["ratingCount"]!.GetValue<int>() == 0 && removed["rating"] == null, "Rating not removed");
            });
            await check("HTTP18 report validation and one open report per user", async () => {
                Assert((await ReportIt(other, second, "spam")).StatusCode == HttpStatusCode.BadRequest, "Unknown reason accepted");
                Assert((await ReportIt(other, second, "other")).StatusCode == HttpStatusCode.BadRequest, "'Other' without details accepted");
                Assert((await ReportIt(other, second, "broken", new string('x', 1001))).StatusCode == HttpStatusCode.BadRequest, "Over-long details accepted");
                Assert((await ReportIt(owner, second, "broken")).StatusCode == HttpStatusCode.BadRequest, "Owner reported own game");
                Assert((await ReportIt(anonymous, second, "broken")).StatusCode == HttpStatusCode.Unauthorized, "Anonymous report accepted");
                (await ReportIt(other, second, "broken", "Crashes on start")).EnsureSuccessStatusCode();
                (await ReportIt(other, second, "malware", "Antivirus flagged it")).EnsureSuccessStatusCode();
                Assert((await Json(await other.GetAsync($"/api/games/{second}")))["reportedByMe"]!.GetValue<bool>(), "Reporter not shown their report");
                Assert(!(await Json(await anonymous.GetAsync($"/api/games/{second}")))["reportedByMe"]!.GetValue<bool>(), "Report visible to others");
            });
            await check("HTTP19 report queue is admin-only and resolvable", async () => {
                Assert((await other.GetAsync("/api/reports")).StatusCode == HttpStatusCode.Forbidden, "Non-admin read the report queue");
                admin.DefaultRequestHeaders.Add("X-MyEngine", "1");
                var me = await Json(await admin.PostAsJsonAsync("/auth/dev-login", new { username = "assessment-admin" }));
                Assert(me["isAdmin"]!.GetValue<bool>() && !(await Json(await other.GetAsync("/api/me")))["isAdmin"]!.GetValue<bool>(), "Admin flag wrong");
                var queue = (await Json(await admin.GetAsync("/api/reports"))).AsArray();
                Assert(queue.Count == 1 && queue[0]!["reason"]!.GetValue<string>() == "malware" && queue[0]!["details"]!.GetValue<string>() == "Antivirus flagged it", "Re-report did not update the single report");
                int id = queue[0]!["id"]!.GetValue<int>();
                Assert((await other.PostAsJsonAsync($"/api/reports/{id}/resolve", new { resolved = true })).StatusCode == HttpStatusCode.Forbidden, "Non-admin resolved a report");
                (await admin.PostAsJsonAsync($"/api/reports/{id}/resolve", new { resolved = true })).EnsureSuccessStatusCode();
                Assert((await Json(await admin.GetAsync("/api/reports"))).AsArray().Count == 0, "Resolved report still open");
                Assert((await Json(await admin.GetAsync("/api/reports?open=false"))).AsArray().Count == 1, "Resolved report lost");
            });
            await check("HTTP20 deleting a game removes its ratings and reports", async () => {
                (await owner.DeleteAsync($"/api/games/{second}")).EnsureSuccessStatusCode();
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(root, "http-data", "site.db")};Mode=ReadOnly;Pooling=False");
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT (SELECT COUNT(*) FROM Ratings) + (SELECT COUNT(*) FROM Reports)";
                Assert(Convert.ToInt32(await command.ExecuteScalarAsync()) == 0, "Orphaned ratings/reports left behind");
            });
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            string stderr = await errors; await output;
            if (!string.IsNullOrWhiteSpace(stderr)) Console.WriteLine("SERVER STDERR: " + stderr);
        }
    }
}
