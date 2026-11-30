namespace Server.Data;

// The database tables. EF Core turns each class into a table and each
// navigation property (e.g. Game.Owner) into a foreign key.

public class User
{
    public int Id { get; set; }
    // Null for accounts made with the Development-only "dev login".
    public long? GitHubId { get; set; }
    public required string Username { get; set; }
    public string DisplayName { get; set; } = "";
    public string AvatarUrl { get; set; } = "";
    public string Bio { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Game> Games { get; set; } = new();
}

public class Game
{
    public int Id { get; set; }
    // URL-friendly unique name: "/games/my-cool-game".
    public required string Slug { get; set; }
    public required string Title { get; set; }
    public string Tagline { get; set; } = "";
    public string Description { get; set; } = "";
    // Path relative to the uploads folder, e.g. "images/3f2a....png".
    public string? CoverPath { get; set; }
    public int DownloadCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public List<GameTag> Tags { get; set; } = new();
    public List<Screenshot> Screenshots { get; set; } = new();
    public List<GameVersion> Versions { get; set; } = new();
    public List<Like> Likes { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    public List<Rating> Ratings { get; set; } = new();
    public List<Report> Reports { get; set; } = new();
}

// A 1–5 star rating. Added after design review (Түвшинжаргал asked for
// ratings, not just likes): a like says "I enjoyed it", a rating says how
// much. One per user per game, like Like — the composite key enforces it.
public class Rating
{
    public int UserId { get; set; }
    public int GameId { get; set; }
    public int Stars { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// "Report this game" — also from design review. Uploads are Windows .exe
// builds, so players need a way to flag a broken, unsafe or stolen game
// for the site admins (Site:Admins in config). One open report per user
// per game: reporting again updates the existing report instead of
// letting one person flood the queue.
public class Report
{
    public static readonly string[] Reasons = ["broken", "malware", "inappropriate", "stolen", "other"];

    public int Id { get; set; }
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public int ReporterId { get; set; }
    public User Reporter { get; set; } = null!;
    public required string Reason { get; set; }
    public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

public class GameTag
{
    public int GameId { get; set; }
    public required string Name { get; set; }
}

public class Screenshot
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public required string Path { get; set; }
    public int Order { get; set; }
}

// One uploaded build. A game's newest version is what the big Download
// button gives you; older ones stay downloadable from the version list.
public class GameVersion
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public required string Version { get; set; }
    public string Changelog { get; set; } = "";
    public required string FilePath { get; set; }
    public long SizeBytes { get; set; }
    public int Downloads { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Like
{
    public int UserId { get; set; }
    public int GameId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Comment
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string Body { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// A long-lived login for the editor's Publish button. Only a SHA-256 hash
// of the token is stored, so a leaked database doesn't leak working tokens.
public class ApiToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string TokenHash { get; set; }
    public string Name { get; set; } = "MyEngine Editor";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }
}
