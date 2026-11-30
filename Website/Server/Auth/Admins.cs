using System.Security.Claims;

namespace Server.Auth;

// Site admins = usernames listed in configuration ("Site:Admins", comma
// separated), e.g. in user-secrets or an environment variable
// Site__Admins=eddy. Deliberately not a database role: there is one or two
// moderators, and keeping it in config means nobody can grant themselves
// admin through the API.
public static class Admins
{
    public static bool IsAdmin(ClaimsPrincipal user, IConfiguration config) =>
        user.Identity?.Name is { } name && IsAdmin(name, config);

    public static bool IsAdmin(string username, IConfiguration config) =>
        (config["Site:Admins"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(username, StringComparer.OrdinalIgnoreCase);
}
