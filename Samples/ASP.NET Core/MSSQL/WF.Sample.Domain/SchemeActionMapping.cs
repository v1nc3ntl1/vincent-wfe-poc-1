using System;

namespace WF.Sample.Domain
{
    public class SchemeActionMapping
    {
        public Guid Id { get; set; }
        public string SchemeCode { get; set; }
        public string ActionName { get; set; }
        public bool IsEnabled { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}
