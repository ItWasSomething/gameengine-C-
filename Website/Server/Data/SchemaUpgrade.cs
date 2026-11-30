using Microsoft.EntityFrameworkCore;

namespace Server.Data;

// EnsureCreated() only builds a database that doesn't exist yet: an existing
// site.db made before Ratings/Reports were added would never get those
// tables, and the first rating would crash with "no such table".
//
// Until the site moves to EF Core migrations, this adds any *missing tables*
// (and their indexes) by taking EF's own CREATE script for the current model
// and making every statement "IF NOT EXISTS". Tables that already exist are
// left untouched, so it's safe to run on every start.
//
// Limitation, on purpose: it cannot add a new column to an existing table.
// New features therefore go in new tables (as Rating/Report do); changing an
// existing table is the point where real migrations become necessary.
public static class SchemaUpgrade
{
    public static void AddMissingTables(AppDb db)
    {
        string script = db.Database.GenerateCreateScript();
        foreach (string raw in script.Split(';'))
        {
            string sql = raw.Trim();
            if (sql.Length == 0) continue;
            sql = sql
                .Replace("CREATE TABLE \"", "CREATE TABLE IF NOT EXISTS \"")
                .Replace("CREATE UNIQUE INDEX \"", "CREATE UNIQUE INDEX IF NOT EXISTS \"")
                .Replace("CREATE INDEX \"", "CREATE INDEX IF NOT EXISTS \"");
            db.Database.ExecuteSqlRaw(sql);
        }
    }
}
