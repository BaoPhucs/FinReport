using FinReport.Core.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Application
{
    public interface IBackgroundJobQueue
    {
        Task EnqueueAsync(ReportAnalysisJob job);
        Task<ReportAnalysisJob?> DequeueAsync();
    }
}
