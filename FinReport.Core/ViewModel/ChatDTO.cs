using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class ChatRequest
    {
        public string Message { get; set; } 
        public Guid? CompanyId { get; set; } 
    }

    public class ChatResponse
    {
        public string Answer { get; set; } 
        public List<string> Sources { get; set; } 
    }
}
