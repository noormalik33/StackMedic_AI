using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using StackMedicAI.Infrastructure.Persistence;
using StackMedicAI.Infrastructure.Repositories;

namespace StackMedicAI.Tests.UnitTests.Infrastructure;

public sealed class RunHistoryQueryTests
{
    [Fact]
    public async Task OwnerScopedQueriesTranslateAndIncidentLookupBypassesRecentReportLimit()
    {
        var owner = Guid.NewGuid();
        var incident = Guid.NewGuid();
        var capture = new CaptureCommand();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=history_translation")
            .AddInterceptors(new SkipConnection(), capture).Options;
        await using var db = new AppDbContext(options);
        var reader = new RunHistoryReader(db);
        await Assert.ThrowsAsync<QueryCaptured>(() => new DashboardReader(db).ReadAsync(owner, default));
        Assert.Contains(owner, capture.Values);
        Assert.Contains("UserId", capture.Sql);
        Assert.Contains("count", capture.Sql.ToLowerInvariant());
        Assert.DoesNotContain("ResponseBody", capture.Sql);

        await Assert.ThrowsAsync<QueryCaptured>(() => reader.HistoryAsync(owner, default));
        Assert.Contains(owner, capture.Values);
        Assert.Contains("\"UserId\"", capture.Sql);
        Assert.Contains("\"TestRunId\"", capture.Sql);
        Assert.Contains("DESC", capture.Sql);

        await Assert.ThrowsAsync<QueryCaptured>(() => reader.DiagnosticsAsync(owner, null, default));
        Assert.Contains("LIMIT", capture.Sql);
        await Assert.ThrowsAsync<QueryCaptured>(() => reader.DiagnosticsAsync(owner, incident, default));
        Assert.Contains(owner, capture.Values);
        Assert.Contains(incident, capture.Values);
        Assert.Contains("\"UserId\"", capture.Sql);
        Assert.Contains("\"TestRunId\"", capture.Sql);
        Assert.Contains("\"IncidentId\"", capture.Sql);
        Assert.Contains("LEFT JOIN", capture.Sql);
        Assert.DoesNotContain("LIMIT", capture.Sql);
        Assert.DoesNotContain("ResponseBody", capture.Sql);

        await Assert.ThrowsAsync<QueryCaptured>(() => reader.IncidentsAsync(owner, incident, default));
        Assert.Contains(owner, capture.Values);
        Assert.Contains(incident, capture.Values);
        Assert.Contains("\"TestRunId\"", capture.Sql);
        Assert.Contains("\"DiagnosticReports\"", capture.Sql);
        Assert.DoesNotContain("ResponseBody", capture.Sql);
    }

    // Exercise the actual Npgsql translation without opening a database or sending SQL.
    private sealed class SkipConnection : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection,
            ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(InterceptionResult.Suppress());
    }

    private sealed class QueryCaptured : Exception { }

    private sealed class CaptureCommand : DbCommandInterceptor
    {
        public string Sql { get; private set; } = "";
        public object?[] Values { get; private set; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Sql = command.CommandText;
            Values = command.Parameters.Cast<DbParameter>().Select(x => x.Value).ToArray();
            throw new QueryCaptured();
        }
    }
}
