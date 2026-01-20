using System;
using System.Collections.Generic;
using System.Text;

namespace WF.Sample.Business.Model
{
    public class TenantWorkflowSchemeModel
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string Name { get; set; }
        public string SchemeCode { get; set; }
    }
}
