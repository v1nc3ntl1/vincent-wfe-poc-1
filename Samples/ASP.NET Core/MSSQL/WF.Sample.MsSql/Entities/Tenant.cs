using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace WF.Sample.MsSql.Entities
{
    [Table("Tenant")]
    public class Tenant
    {
        public Guid TenantId { get; set; }
        public string TenantName { get; set; }

        public ICollection<TenantEmployee> TenantEmployees { get; set; }
        public ICollection<TenantWorkflowScheme> TenantWorkflowSchemes { get; set; }
    }
}