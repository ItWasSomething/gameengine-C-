using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Server.Auth;
using Server.Data;

namespace Server.Api;

// Star ratings and "report this game" — both added in the refinement that
// followed the design review (see docs/assessment, feedback register F07/F08).
//
//   PUT    /api/games/{slug}/rating   { stars: 1-5 }   rate (or change your rating)
//   DELETE /api/games/{slug}/rating                    remove your rating
//   POST   /api/games/{slug}/report   { reason, details }
//   GET    /api/reports?open=true                      admin: the report queue
//   POST   /api/reports/{id}/resolve  { resolved }     admin: close / reopen
public static class CommunityEndpoints
{
    public const int MaxReportDetails = 1000;

    public static void MapCommunityEndpoints(this WebApplication app)
    {
        var games = app.MapGroup("/api/games");
        games.MapPut("/{slug}/rating", Rate).RequireAuthorization().RequireRateLimiting("write");
        games.MapDelete("/{slug}/rating", Unrate).RequireAuthorization();
        games.MapPost("/{slug}/report", ReportGame).RequireAuthorization().RequireRateLimiting("write");

        app.MapGet("/api/reports", ListReports).RequireAuthorization();
        app.MapPost("/api/reports/{id:int}/resolve", Resolve).RequireAuthorization();
    }

    // ---- Ratings ------------------------------------------------------------------------

    public static async Task<RatingSummary> Summary(AppDb db, int gameId, int? me)
    {
        var ratings = db.Ratings.Where(r => r.GameId == gameId);
        int count = await ratings.CountAsync();
        double? average = count == 0 ? null : Math.Round(await ratings.AverageAsync(r => r.Stars), 2);
        int? mine = me == null ? null : await ratings.Where(r => r.UserId == me).Select(r => (int?)r.Stars).FirstOrDefaultAsync();
        return new RatingSummary(average, count, mine);
    }

    private static async Task<IResult> Rate(string slug, RatingRequest body, AppDb db, ClaimsPrincipal user)
    {
        if (body.Stars is < 1 or > 5) return GameEndpoints.Problem("Pick between 1 and 5 stars.");
        var game = await db.Games.Where(g => g.Slug == slug).Select(g => new { g.Id, g.OwnerId }).FirstOrDefaultAsync();
        if (game == null) return Results.NotFound();
        int me = user.UserId();
        // Rating your own game would let every creator start at 5 stars.
        if (game.OwnerId == me) return GameEndpoints.Problem("You can't rate your own game.");

        var existing = await db.Ratings.FindAsync(me, game.Id);
        if (existing == null) db.Ratings.Add(new Rating { UserId = me, GameId = game.Id, Stars = body.Stars });
        else { existing.Stars = body.Stars; existing.UpdatedAt = DateTime.UtcNow; }
        await db.SaveChangesAsync();
        return Results.Ok(await Summary(db, game.Id, me));
    }

    private static async Task<IResult> Unrate(string slug, AppDb db, ClaimsPrincipal user)
    {
        int gameId = await db.Games.Where(g => g.Slug == slug).Select(g => g.Id).FirstOrDefaultAsync();
        if (gameId == 0) return Results.NotFound();
        int me = user.UserId();
        await db.Ratings.Where(r => r.GameId == gameId && r.UserId == me).ExecuteDeleteAsync();
        return Results.Ok(await Summary(db, gameId, me));
    }

    // ---- Reports ------------------------------------------------------------------------

    private static async Task<IResult> ReportGame(string slug, ReportRequest body, AppDb db, ClaimsPrincipal user)
    {
        string reason = (body.Reason ?? "").Trim().ToLowerInvariant();
        if (!Report.Reasons.Contains(reason)) return GameEndpoints.Problem("Choose a reason for the report.");
        string details = (body.Details ?? "").Trim();
        if (details.Length > MaxReportDetails) return GameEndpoints.Problem($"Details can be at most {MaxReportDetails} characters.");
        if (reason == "other" && details.Length == 0) return GameEndpoints.Problem("Tell us what's wrong in the details box.");

        var game = await db.Games.Where(g => g.Slug == slug).Select(g => new { g.Id, g.OwnerId }).FirstOrDefaultAsync();
        if (game == null) return Results.NotFound();
        int me = user.UserId();
        if (game.OwnerId == me) return GameEndpoints.Problem("You can't report your own game — edit or delete it instead.");

        // One report per person per game. Reporting again updates it and,
        // if an admin had closed it, reopens it (something changed).
        var existing = await db.Reports.FirstOrDefaultAsync(r => r.GameId == game.Id && r.ReporterId == me);
        if (existing == null)
            db.Reports.Add(new Report { GameId = game.Id, ReporterId = me, Reason = reason, Details = details });
        else
        {
            existing.Reason = reason;
            existing.Details = details;
            existing.CreatedAt = DateTime.UtcNow;
            existing.ResolvedAt = null;
        }
        await db.SaveChangesAsync();
        return Results.Ok(new { reported = true });
    }

    private static async Task<IResult> ListReports(AppDb db, ClaimsPrincipal user, IConfiguration config, bool open = true)
    {
        if (!Admins.IsAdmin(user, config)) return Results.Forbid();
        var q = db.Reports.AsQueryable();
        if (open) q = q.Where(r => r.ResolvedAt == null);
        var list = await q.OrderByDescending(r => r.CreatedAt).Take(200)
            .Select(r => new ReportDto(r.Id, r.Game.Slug, r.Game.Title,
                new UserSummary(r.Game.Owner.Username, r.Game.Owner.DisplayName == "" ? r.Game.Owner.Username : r.Game.Owner.DisplayName, r.Game.Owner.AvatarUrl),
                new UserSummary(r.Reporter.Username, r.Reporter.DisplayName == "" ? r.Reporter.Username : r.Reporter.DisplayName, r.Reporter.AvatarUrl),
                r.Reason, r.Details, r.CreatedAt, r.ResolvedAt,
                r.Game.Reports.Count(x => x.ResolvedAt == null)))
            .ToListAsync();
        return Results.Ok(list);
    }

    private static async Task<IResult> Resolve(int id, ResolveReportRequest body, AppDb db, ClaimsPrincipal user, IConfiguration config)
    {
        if (!Admins.IsAdmin(user, config)) return Results.Forbid();
        var report = await db.Reports.FindAsync(id);
        if (report == null) return Results.NotFound();
        report.ResolvedAt = body.Resolved ? DateTime.UtcNow : null;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
