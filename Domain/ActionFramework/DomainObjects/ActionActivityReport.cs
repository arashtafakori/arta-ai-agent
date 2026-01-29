using System.Collections.Generic;

namespace Artasoft.ActionFramework.Domain
{
    public class ActionActivityReport
    {
        public string Id { get; set; } = default!;
        public string ActionId { get; set; } = default!;
        public string ActionActivityId { get; set; } = default!;
        public ActionReportSummary Summary { get; set; } = default!;
        public List<CycleReportItem> Cycles { get; set; } = new();
    }

    public class ActionReportSummary
    {
        public int Total { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public int Remained => Total - (Passed + Failed);
    }

    public class CycleReportItem
    {
        public int CycleIndex { get; set; }
        public int AttemptNumber { get; set; }
        public string Status { get; set; } = default!;
    }
}

