using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RcsPunjabCoperateSociety.Models
{
    [Table("audit_types_master")]
    public class AuditTypeMaster
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string? Name { get; set; }

        [Column("hindi_name")]
        public string? HindiName { get; set; }

        [Column("local_name")]
        public string? LocalName { get; set; }
    }
}
