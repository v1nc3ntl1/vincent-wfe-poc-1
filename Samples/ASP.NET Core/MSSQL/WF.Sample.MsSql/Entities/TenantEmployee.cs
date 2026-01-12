using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace WF.Sample.MsSql.Entities
{
    [Table("TenantEmployee")]
    public class TenantEmployee
    {
        public Guid Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid TenantId { get; set; }

        public Employee Employee { get; set; }
        public Tenant Tenant { get; set; }
    }
}