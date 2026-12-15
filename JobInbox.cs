using System;
using System.Linq;
using System.Collections.Generic;
namespace BimBatch2024;
internal sealed class QueuedJob
{
    internal string Id = Guid.NewGuid().ToString("N");
    internal BatchRequest Request;
    internal NativePlan Plan;
    internal ReferenceCommand Reference;
    internal string DocumentToken;
    internal string State = "queued";
    internal object Report;
}

internal sealed class BridgeCallException : InvalidOperationException
{
    internal string Code { get; }
    internal BridgeCallException(string code, string message) : base(message) { Code = code; }
}

internal static class JobInbox
{
    internal static readonly object gate = new object();
    internal static readonly List<QueuedJob> jobs = new List<QueuedJob>();
    internal static QueuedJob Take()
    {
        lock (gate)
        {
            var job = jobs.Find(item => item.State == "queued");
            if (job != null) job.State = "received";
            return job;
        }
    }

    internal static void Report(QueuedJob job, string state, List<RowResult> rows, List<string> warnings = null)
    {
        if (job == null) return;
        lock (gate)
        {
            job.State = state;
            job.Report = new { total = rows?.Count ?? 0,
                counts = rows?.GroupBy(row => row.Status).ToDictionary(group => group.Key, group => group.Count()),
                rows = rows?.Where(row => row.Status != "ready" && row.Status != "pending_load").Take(200).ToList(),
                warnings = warnings?.Distinct().Take(25).ToList() };
        }
    }

    internal static void ReportReference(QueuedJob job, string state, object output)
    {
        if (job == null) return;
        lock (gate) { job.State = state; job.Report = output; }
    }

}
