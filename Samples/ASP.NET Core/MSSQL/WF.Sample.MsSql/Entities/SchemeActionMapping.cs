using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WF.Sample.MsSql
{
    [Table("SchemeActionMapping")]
    public class SchemeActionMapping
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [MaxLength(256)]
        public string SchemeCode { get; set; }

        [Required]
        [MaxLength(256)]
        public string ActionName { get; set; }

        public bool IsEnabled { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }
    }
}
