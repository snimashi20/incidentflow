// Puts the rows from SeedData.cs into the database when the app starts up
// (called from Program.cs, right after EnsureCreatedAsync creates the tables).
//
// The one rule this file follows everywhere: seeding must be IDEMPOTENT -
// running it ten times must leave the database in exactly the same state as
// running it once. The backend restarts constantly during development
// (`dotnet watch` reloads on every file save), so a seeder that blindly
// inserted rows would give you 500 duplicate Marcus Webbs by lunchtime.
// That is why every insert below is guarded by "is this already there?".
using IncidentFlow.Api.Common;
using IncidentFlow.Api.Entities;
using IncidentFlow.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        bool includeDemoEmployees,
        ILogger logger,
        // Off unless the caller asks for it, so the test suite (which runs the
        // real Program.cs) keeps seeing an empty incident board and can assert
        // on exactly the incidents it created itself.
        bool includeDemoIncidents = false,
        bool refreshDemoIncidents = false)
    {
        // Departments are reference data: the app genuinely needs them to
        // work (you cannot register without picking one), so they are
        // always seeded, even when the demo employees are switched off.
        var departmentsByCode = await SeedDepartmentsAsync(db, logger);

        if (!includeDemoEmployees)
        {
            logger.LogInformation("Demo employee seeding is disabled (Seed:DemoEmployees=false) - skipping.");
            return;
        }

        await SeedEmployeesAsync(db, departmentsByCode, logger);

        // The demo incident board. Seeded after the employees, because every
        // incident points at people - a creator, a commander, task assignees
        // and comment authors.
        if (includeDemoIncidents)
        {
            await SeedDemoIncidentsAsync(db, departmentsByCode, refreshDemoIncidents, logger);
        }
    }

    // Inserts any department from SeedData that is not in the database yet,
    // and returns a Code -> Id lookup covering all of them. Existing rows
    // are left exactly as they are (we never overwrite), so renaming a
    // department by hand in the database survives a restart.
    private static async Task<Dictionary<string, int>> SeedDepartmentsAsync(AppDbContext db, ILogger logger)
    {
        var existing = await db.Departments.ToDictionaryAsync(d => d.Code, d => d);

        var added = 0;
        foreach (var seed in SeedData.Departments)
        {
            if (existing.ContainsKey(seed.Code)) continue;

            var department = new Department
            {
                Code = seed.Code,
                Name = seed.Name,
                Kind = seed.Kind,
                Description = seed.Description,
            };
            db.Departments.Add(department);
            existing[seed.Code] = department;
            added++;
        }

        if (added > 0)
        {
            // SaveChanges is what actually sends the INSERTs to Postgres,
            // and it is also what fills in each new department's Id.
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} departments.", added);
        }

        return existing.ToDictionary(pair => pair.Key, pair => pair.Value.Id);
    }

    private static async Task SeedEmployeesAsync(
        AppDbContext db, Dictionary<string, int> departmentsByCode, ILogger logger
    )
    {
        // One database round-trip to find out which of our 75 demo emails
        // already exist, instead of 75 separate "does this user exist?"
        // queries. HashSet gives fast "is this email in the list?" checks.
        var seedEmails = SeedData.Employees.Select(e => e.Email).ToList();
        var existingEmails = (await db.Users
            .Where(u => seedEmails.Contains(u.Email))
            .Select(u => u.Email)
            .ToListAsync()).ToHashSet();

        // Hashing a password with bcrypt is deliberately slow (that is the
        // whole point - it makes guessing passwords expensive). Doing it 50
        // times would add real seconds to every startup, and all the demo
        // accounts share one password anyway, so we hash it once and reuse
        // the result. Never do this for real users: each real password must
        // get its own hash, with its own random salt.
        var demoHash = PasswordHasher.Hash(SeedData.DemoPassword);

        var added = 0;
        foreach (var seed in SeedData.Employees)
        {
            if (existingEmails.Contains(seed.Email)) continue;

            // A typo in a department code in SeedData.cs would otherwise
            // show up much later as a confusing foreign-key error, so we
            // fail loudly and immediately instead.
            if (!departmentsByCode.TryGetValue(seed.DepartmentCode, out var departmentId))
            {
                throw new InvalidOperationException(
                    $"Seed employee '{seed.Email}' refers to unknown department code '{seed.DepartmentCode}'."
                );
            }

            db.Users.Add(new User
            {
                Name = seed.Name,
                Email = seed.Email,
                HashedPassword = demoHash,
                JobTitle = seed.JobTitle,
                Seniority = seed.Seniority,
                EmploymentType = seed.EmploymentType,
                DepartmentId = departmentId,
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation(
                "Seeded {Count} demo employees (password for all of them: {Password}).",
                added,
                SeedData.DemoPassword
            );
        }
    }
    // Inserts the demo incident board from SeedData.DemoIncidents, with every
    // timestamp measured backwards from the moment this runs.
    //
    // Two things worth understanding here:
    //
    // 1. IDEMPOTENCE. Like the employees above, an incident is skipped if one
    //    with the same title already exists. So restarting the backend twenty
    //    times does not give you twenty copies of the same outage.
    //
    // 2. REFRESH. The flip side of (1) is that seeded incidents age: come back
    //    a week later and the board reads as "7d ago" with every SLA clock
    //    long blown. Passing refresh: true deletes the seeded incidents and
    //    writes them again with fresh timestamps, which is what you want
    //    before recording a demo. It only ever touches incidents whose titles
    //    match SeedData.DemoIncidents - anything you created yourself is left
    //    alone.
    private static async Task SeedDemoIncidentsAsync(
        AppDbContext db, Dictionary<string, int> departmentsByCode, bool refresh, ILogger logger
    )
    {
        // Every email the seed data mentions, in one query, as an
        // email -> user lookup. The demo incidents only reference seeded
        // employees, so if these are missing there is nothing to attach an
        // incident to and we stop rather than half-build a board.
        var usersByEmail = await db.Users.ToDictionaryAsync(u => u.Email, u => u);

        var titles = SeedData.DemoIncidents.Select(i => i.Title).ToList();
        var existing = await db.Incidents.Where(i => titles.Contains(i.Title)).ToListAsync();

        if (refresh && existing.Count > 0)
        {
            // Tasks, comments, activity logs and participants are all
            // configured to cascade (see AppDbContext), so removing the
            // incident takes its whole page with it - no orphans left behind.
            db.Incidents.RemoveRange(existing);
            await db.SaveChangesAsync();
            logger.LogInformation(
                "Seed:RefreshDemoIncidents is on - removed {Count} demo incidents so they can be rewritten "
                + "with current timestamps.",
                existing.Count
            );
            existing = [];
        }

        var existingTitles = existing.Select(i => i.Title).ToHashSet();

        // One timestamp for the whole batch, so "27 minutes ago" and
        // "22 minutes ago" stay exactly five minutes apart even if the insert
        // itself takes a moment.
        var now = DateTime.UtcNow;
        var added = 0;
        var skippedForMissingPeople = 0;

        foreach (var seed in SeedData.DemoIncidents)
        {
            if (existingTitles.Contains(seed.Title)) continue;

            if (!departmentsByCode.TryGetValue(seed.DepartmentCode, out var departmentId))
            {
                throw new InvalidOperationException(
                    $"Demo incident '{seed.Title}' refers to unknown department code '{seed.DepartmentCode}'."
                );
            }

            // Demo incidents are written against the demo employees, so with
            // employee seeding switched off there is nobody to own them. Skip
            // quietly rather than crashing the backend on startup.
            if (!usersByEmail.TryGetValue(seed.CreatedByEmail, out var creator))
            {
                skippedForMissingPeople++;
                continue;
            }

            var createdAt = now.AddMinutes(-seed.CreatedMinutesAgo);
            var acknowledgedAt = seed.AcknowledgedMinutesAgo is int ackAgo
                ? now.AddMinutes(-ackAgo)
                : (DateTime?)null;

            var incident = new Incident
            {
                Title = seed.Title,
                Description = seed.Description,
                Severity = seed.Severity,
                Status = seed.Status,
                CreatedBy = creator.Id,
                DepartmentId = departmentId,
                CommanderUserId = LookupId(seed.CommanderEmail),
                AcknowledgedAt = acknowledgedAt,
                AcknowledgedBy = LookupId(seed.AcknowledgedByEmail),
                EscalatedAt = seed.EscalatedMinutesAgo is int escAgo ? now.AddMinutes(-escAgo) : null,
                ResolvedAt = seed.ResolvedMinutesAgo is int resAgo ? now.AddMinutes(-resAgo) : null,
                CreatedAt = createdAt,
                UpdatedAt = now.AddMinutes(-Math.Min(seed.CreatedMinutesAgo, 2)),
            };

            // Stamp the breach here rather than leaving it to the background
            // SLA monitor. The monitor only runs once a minute, so without
            // this the board would open with the breached incident looking
            // merely overdue for up to a minute - exactly the wrong moment if
            // you are mid-screenshot. The condition is the same one the
            // monitor applies (Common/SlaPolicy.cs), so the two agree.
            if (SlaPolicy.IsBreached(incident, now))
            {
                incident.SlaBreachedAt = SlaPolicy.AcknowledgeDeadline(incident);
            }

            foreach (var email in seed.ParticipantEmails)
            {
                if (!usersByEmail.TryGetValue(email, out var participant)) continue;
                incident.Participants.Add(new IncidentParticipant
                {
                    UserId = participant.Id,
                    // A minute after the incident opened, so the join reads as
                    // a response to it rather than as having happened first.
                    JoinedAt = createdAt.AddMinutes(1),
                });
            }

            foreach (var task in seed.Tasks)
            {
                incident.Tasks.Add(new TaskItem
                {
                    Title = task.Title,
                    Status = task.Status,
                    AssignedTo = LookupId(task.AssigneeEmail),
                    CreatedAt = createdAt.AddMinutes(1),
                    UpdatedAt = now,
                });
            }

            foreach (var comment in seed.Comments)
            {
                if (!usersByEmail.TryGetValue(comment.AuthorEmail, out var author)) continue;
                incident.Comments.Add(new Comment
                {
                    UserId = author.Id,
                    Body = comment.Body,
                    CreatedAt = now.AddMinutes(-comment.MinutesAgo),
                });
            }

            foreach (var entry in seed.Activity)
            {
                if (!usersByEmail.TryGetValue(entry.UserEmail, out var actor)) continue;
                incident.ActivityLogs.Add(new ActivityLog
                {
                    UserId = actor.Id,
                    Message = entry.Message,
                    CreatedAt = now.AddMinutes(-entry.MinutesAgo),
                });
            }

            db.Incidents.Add(incident);
            added++;
        }

        if (added > 0)
        {
            // One SaveChanges for the whole board. EF Core works out the
            // insert order itself - incidents first, then the tasks, comments
            // and logs that point at them.
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} demo incidents.", added);
        }

        if (skippedForMissingPeople > 0)
        {
            logger.LogInformation(
                "Skipped {Count} demo incidents because the demo employees they belong to are not seeded.",
                skippedForMissingPeople
            );
        }

        // A tiny local function, so the four places above that turn an
        // optional email into an optional user id all read the same way.
        int? LookupId(string? email) =>
            email is not null && usersByEmail.TryGetValue(email, out var found) ? found.Id : null;
    }
}
