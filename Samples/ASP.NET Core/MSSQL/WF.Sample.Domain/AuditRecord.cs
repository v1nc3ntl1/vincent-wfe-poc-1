using System;
using System.Collections.Generic;
using System.Text;

namespace WF.Sample.Domain
{
    public class AuditRecord
    {
        public Guid Id { get; set; }
        public string ActionName { get; set; }
        public string ProcessId { get; set; }
        public string UserId { get; set; }
        public DateTime Timestamp { get; set; }
        public string AdditionalInfo { get; set; }

        public string TenantId { get; set; }

        public override string ToString()
        {
            return $"AuditRecord: Id={Id}, ActionName={ActionName}, ProcessId={ProcessId}, UserId={UserId}, Timestamp={Timestamp:O}, TenantId={TenantId}, AdditionalInfo={AdditionalInfo}";
        }
    }
}
