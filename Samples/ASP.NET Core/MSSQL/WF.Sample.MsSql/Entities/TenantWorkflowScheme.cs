using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace WF.Sample.MsSql.Entities
{
    [Table("TenantWorkflowScheme")]
    public class TenantWorkflowScheme
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string SchemeCode { get; set; }

        public Tenant Tenant { get; set; }
        public WorkflowScheme WorkflowScheme { get; set; }
    }
}