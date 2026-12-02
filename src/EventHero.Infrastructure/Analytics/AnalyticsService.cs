using System.Globalization;
using System.Text;
using EventHero.Application.Analytics;
using EventHero.Application.Common;
using EventHero.Application.Dashboard;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Analytics;

// Day 17: the numbers the organizers learn from
public class AnalyticsService : IAnalyticsService
{
    private readonly EventHeroDbContext _db;

    public AnalyticsService(EventHeroDbContext db) => _db = db;

    public async Task<ServiceResult<AnalyticsDto>> GetAsync(Caller caller, int? eventId)
    {
        var dto = new AnalyticsDto { EventId = eventId };
        if (eventId.HasValue)
        {
            var ev = await _db.Events.FindAsync(eventId.Value);
            if (ev == null) return ServiceResult<AnalyticsDto>.NotFound("Event not found.");
            if (!caller.IsSuperAdmin && ev.AdminUserId != caller.UserId)
                return ServiceResult<AnalyticsDto>.Forbidden("You can see the numbers of your own event only.");
            dto.EventName = ev.EventName;
        }

        var reports = await Visible(caller, eventId)
            .Select(i => new { i.Category!.CategoryName, i.Priority, i.Status, Zone = i.Zone != null ? i.Zone.ZoneName : null, i.CreatedAt })
            .ToListAsync();
        AnalyticsCalculator.Fill(dto, reports
            .Select(r => new ReportFact(r.CategoryName, r.Priority, r.Status, r.Zone, Local(r.CreatedAt))).ToList());

        // Teams: when the task was given, when the team arrived, when it finished
        var teams = await _db.FieldTeams
            .Where(t => caller.IsSuperAdmin || t.Event!.AdminUserId == caller.UserId)
            .Where(t => eventId == null || t.EventId == eventId)
            .Select(t => new { t.TeamId, t.TeamName }).ToListAsync();
        var teamIds = teams.Select(t => t.TeamId).ToList();

        var tasks = await _db.Assignments.Where(a => teamIds.Contains(a.TeamId))
            .Select(a => new
            {
                a.TeamId,
                a.AssignedAt,
                a.CompletedAt,
                ArrivedAt = _db.ReportUpdates
                    .Where(u => u.IncidentId == a.IncidentId && u.NewStatus == "Arrived" && u.CreatedAt >= a.AssignedAt)
                    .Min(u => (DateTime?)u.CreatedAt)
            })
            .ToListAsync();

        dto.Teams = teams
            .Select(t => AnalyticsCalculator.Team(t.TeamId, t.TeamName, tasks.Where(x => x.TeamId == t.TeamId)
                .Select(x => new TaskFact(x.TeamId, x.AssignedAt, x.ArrivedAt, x.CompletedAt)).ToList()))
            .OrderByDescending(t => t.Tasks).ThenBy(t => t.TeamName).ToList();

        return ServiceResult<AnalyticsDto>.Ok(dto);
    }

    public async Task<ServiceResult<ExportFile>> ExportAsync(Caller caller, int? eventId, string format)
    {
        format = (format ?? "").Trim().ToLowerInvariant();
        if (format is not ("csv" or "pdf")) return ServiceResult<ExportFile>.Fail("Choose csv or pdf.");

        var result = await GetAsync(caller, eventId); // also checks who may see it
        if (!result.Succeeded)
            return result.ErrorType == ServiceError.NotFound
                ? ServiceResult<ExportFile>.NotFound(result.Error!)
                : ServiceResult<ExportFile>.Forbidden(result.Error!);

        var name = $"eventhero-reports-{DateTime.Now:yyyyMMdd-HHmm}.{format}";
        return ServiceResult<ExportFile>.Ok(format == "csv"
            ? new ExportFile(await CsvAsync(caller, eventId), "text/csv", name)
            : new ExportFile(Pdf(result.Value!), "application/pdf", name));
    }

    // ---------- files ----------

    // CSV = one line per report (opens in Excel)
    private async Task<byte[]> CsvAsync(Caller caller, int? eventId)
    {
        var rows = await Visible(caller, eventId).OrderBy(i => i.CreatedAt)
            .Select(i => new
            {
                i.ReferenceNumber, i.Title, i.Category!.CategoryName, i.Priority, i.Status,
                Zone = i.Zone != null ? i.Zone.ZoneName : "", i.CreatedAt, i.ResolvedAt
            })
            .ToListAsync();

        var csv = new StringBuilder("Reference,Title,Category,Priority,Status,Zone,Created,Resolved\r\n");
        foreach (var r in rows)
            csv.AppendJoin(',', new[]
            {
                r.ReferenceNumber, r.Title, r.CategoryName, r.Priority.ToString(), r.Status.ToString(), r.Zone,
                Stamp(r.CreatedAt), r.ResolvedAt == null ? "" : Stamp(r.ResolvedAt.Value)
            }.Select(CsvCell.Safe)).Append("\r\n");

        // The BOM tells Excel that the text is UTF-8 (Arabic titles stay readable)
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    private static byte[] Pdf(AnalyticsDto a)
    {
        var pdf = new SimplePdf();
        pdf.Title("EventHero report");
        pdf.Line($"{a.EventName} - {Stamp(a.GeneratedAt)}");
        pdf.Line($"Total {a.Total}   Resolved {a.Resolved}   Unresolved {a.Unresolved}   Rejected {a.Rejected}");

        Bars("By category", a.ByCategory);
        Bars("By priority", a.ByPriority);
        Bars("By zone", a.ByZone);
        Bars("By hour", a.ByHour.Where(h => h.Count > 0).Select(h => h with { Name = h.Name + ":00" }).ToList());

        pdf.Heading("By month");
        foreach (var m in a.Monthly) pdf.Line($"{m.Month}: {m.Total} reports, {m.Resolved} resolved");

        pdf.Heading("Teams (average minutes)");
        foreach (var t in a.Teams)
            pdf.Line($"{t.TeamName}: {t.Tasks} tasks, {t.Resolved} resolved, arrives in {Min(t.AvgResponseMinutes)}, resolves in {Min(t.AvgResolveMinutes)}");

        return pdf.Build();

        void Bars(string title, IList<CountItem> items)
        {
            pdf.Heading(title);
            if (items.Count == 0) pdf.Line("No reports yet.");
            var max = items.Count == 0 ? 0 : items.Max(i => i.Count);
            foreach (var i in items) pdf.Bar(i.Name, i.Count, max, i.Count.ToString(CultureInfo.InvariantCulture));
        }

        static string Min(double? m) => m == null ? "-" : m.Value.ToString("0.#", CultureInfo.InvariantCulture) + " min";
    }

    // ---------- helpers ----------

    // An Admin sees only the reports of their own events; the Super Admin sees all
    private IQueryable<Incident> Visible(Caller caller, int? eventId) =>
        _db.Incidents.Where(i => caller.IsSuperAdmin || i.Event!.AdminUserId == caller.UserId)
                     .Where(i => eventId == null || i.EventId == eventId);

    // The database keeps UTC; people read local time
    private static DateTime Local(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
    private static string Stamp(DateTime utc) => Local(utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
