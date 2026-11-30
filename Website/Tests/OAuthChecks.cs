using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Server.Api;
using Server.Auth;
using Server.Data;
using Server.Storage;

// Exercise the real OAuth middleware, cookies, database and publishing routes.
// Only GitHub's outbound HTTP responses are simulated; no production bypass.
static class OAuthChecks
{
    public static async Task Run(Func<string, Func<Task>, Task> check, string root)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> {
            ["GitHub:ClientId"] = "oauth-test", ["GitHub:ClientSecret"] = "test-secret",
        });
        builder.Services.AddDbContext<AppDb>(o => o.UseSqlite($"Data Source={Path.Combine(root, "oauth.db")}"));
        builder.Services.AddSingleton(new FileStore(Path.Combine(root, "oauth-uploads")));
        builder.AddSiteAuth();
        var github = new GitHubResponses();
        string? remoteError = null;
        builder.Services.PostConfigure<OAuthOptions>(AuthSetup.GitHubScheme, o => {
            o.Backchannel = new HttpClient(github);
            // HttpClient does not implement browsers' secure-cookie localhost exception.
            o.CorrelationCookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
            var failure = o.Events.OnRemoteFailure;
            o.Events.OnRemoteFailure = ctx => { remoteError = ctx.Failure?.ToString(); return failure(ctx); };
        });
        builder.Services.AddRateLimiter(o => {
            o.AddPolicy("write", _ => System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("test"));
            o.AddPolicy("upload", _ => System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("test"));
        });
        await using var app = builder.Build();
        using (var scope = app.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AppDb>().Database.EnsureCreatedAsync();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.UseCsrfHeaderCheck();
        app.MapUserEndpoints();
        app.MapGameEndpoints();
        await app.StartAsync();
        using var browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() }) {
            BaseAddress = new Uri(app.Urls.Single()),
        };
        browser.DefaultRequestHeaders.Add("X-MyEngine", "1");
        static void Assert(bool value, string reason) { if (!value) throw new Exception(reason); }
        async Task<JsonNode> Json(HttpResponseMessage response) {
            response.EnsureSuccessStatusCode();
            return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }
        async Task<string> Challenge(string next) {
            using var response = await browser.GetAsync("/auth/github?returnUrl=" + Uri.EscapeDataString(next));
            Assert(response.StatusCode == HttpStatusCode.Redirect, $"Missing GitHub redirect: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
            var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
            github.Challenge = query["code_challenge"].ToString();
            return query["state"].ToString();
        }
        try {
            await check("OAUTH01 GitHub callback creates a publishing session", async () => {
                string state = await Challenge("/new");
                using var callback = await browser.GetAsync("/signin-github?code=test-code&state=" + Uri.EscapeDataString(state));
                Assert(callback.StatusCode == HttpStatusCode.Redirect && callback.Headers.Location?.OriginalString == "/new", "OAuth callback failed: " + remoteError);
                var me = await Json(await browser.GetAsync("/api/me"));
                Assert(me["hasGitHub"]!.GetValue<bool>() && me["username"]!.GetValue<string>() == "github-creator", "GitHub identity missing");
                using var form = new MultipartFormDataContent();
                form.Add(new StringContent("GitHub published game"), "title");
                form.Add(new StringContent("1.0"), "version");
                using var bytes = new MemoryStream();
                using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, true)) {
                    using var writer = new StreamWriter(zip.CreateEntry("readme.txt").Open());
                    writer.Write("OAuth publishing fixture");
                }
                form.Add(new ByteArrayContent(bytes.ToArray()), "build", "game.zip");
                using var published = await browser.PostAsync("/api/games", form);
                Assert(published.StatusCode == HttpStatusCode.Created, await published.Content.ReadAsStringAsync());
            });
            await check("OAUTH02 GitHub session approves editor publishing", async () => {
                var device = await Json(await browser.PostAsync("/api/device/start", null));
                (await browser.PostAsJsonAsync("/api/device/approve", new { userCode = device["userCode"]!.GetValue<string>(), approve = true })).EnsureSuccessStatusCode();
                var issued = await Json(await browser.PostAsJsonAsync("/api/device/token", new { deviceCode = device["deviceCode"]!.GetValue<string>() }));
                using var editor = new HttpClient { BaseAddress = browser.BaseAddress };
                editor.DefaultRequestHeaders.Authorization = new("Bearer", issued["token"]!.GetValue<string>());
                var games = (await Json(await editor.GetAsync("/api/me/games"))).AsArray();
                Assert(games.Count == 1, "Editor cannot access GitHub creator's published game");
                using var form = new MultipartFormDataContent();
                form.Add(new StringContent("2.0"), "version");
                using var bytes = new MemoryStream();
                using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, true)) {
                    using var writer = new StreamWriter(zip.CreateEntry("readme.txt").Open());
                    writer.Write("Editor version fixture");
                }
                form.Add(new ByteArrayContent(bytes.ToArray()), "build", "game.zip");
                string slug = games[0]!["slug"]!.GetValue<string>();
                (await editor.PostAsync($"/api/games/{slug}/versions", form)).EnsureSuccessStatusCode();
            });
            await check("OAUTH03 cancellation preserves editor approval destination", async () => {
                string next = "/device?code=ABCD-EFGH";
                string state = await Challenge(next);
                using var callback = await browser.GetAsync("/signin-github?error=access_denied&state=" + Uri.EscapeDataString(state));
                var query = QueryHelpers.ParseQuery(new Uri(browser.BaseAddress!, callback.Headers.Location!).Query);
                Assert(query["githubError"] == "1" && query["next"] == next, "Publishing destination lost on retry");
            });
            await check("OAUTH04 forged callback cannot sign in", async () => {
                (await browser.PostAsync("/auth/logout", null)).EnsureSuccessStatusCode();
                await browser.GetAsync("/signin-github?code=test-code&state=forged");
                Assert((await browser.GetAsync("/api/me")).StatusCode == HttpStatusCode.Unauthorized, "Forged state authenticated");
                Assert((await browser.PostAsJsonAsync("/auth/dev-login", new { username = "bypass" })).StatusCode == HttpStatusCode.NotFound, "Dev login exposed in production");
            });
            await check("OAUTH05 repeat GitHub sign-in reuses the creator account", async () => {
                string state = await Challenge("/settings");
                using var callback = await browser.GetAsync("/signin-github?code=test-code&state=" + Uri.EscapeDataString(state));
                Assert(callback.Headers.Location?.OriginalString == "/settings", "Repeat callback failed");
                var games = (await Json(await browser.GetAsync("/api/me/games"))).AsArray();
                Assert(games.Count == 1, "Repeat sign-in lost ownership");
                using var scope = app.Services.CreateScope();
                Assert(await scope.ServiceProvider.GetRequiredService<AppDb>().Users.CountAsync() == 1, "Duplicate GitHub account created");
            });
        }
        finally { await app.StopAsync(); }
    }

    sealed class GitHubResponses : HttpMessageHandler
    {
        public string Challenge { get; set; } = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsoluteUri == "https://github.com/login/oauth/access_token") {
                var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                string challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"].ToString())));
                if (form["code"] != "test-code" || challenge != Challenge)
                    throw new Exception("Invalid OAuth code or PKCE verifier");
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { access_token = "github-test-token", token_type = "bearer" }) };
            }
            if (request.RequestUri.AbsoluteUri == "https://api.github.com/user" && request.Headers.Authorization?.Parameter == "github-test-token")
                return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = 12345, login = "github-creator", name = "Creator", avatar_url = "", bio = "" }) };
            throw new Exception("Unexpected GitHub request");
        }
    }
}
