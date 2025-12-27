using System;
using System.Collections.Generic;

namespace Domain
{
    public class ActionActivityReport
    {
        public string Id { get; set; } = string.Empty;
        public string ActionId { get; set; } = string.Empty;
        public string ActionActivityId { get; set; } = string.Empty;
        public ActionReportSummary Summary { get; set; } = new();
        public List<CycleReportItem> Cycles { get; set; } = new();
    }

    public class ActionReportSummary
    {
        public int Total { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public int Remained { get; set; }
    }

    public class CycleReportItem
    {
        public int CycleIndex { get; set; }
        public int AttemptNumber { get; set; }
        public string Status { get; set; } = string.Empty; // succeeded or failed
    }
}

