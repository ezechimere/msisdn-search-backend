using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MsisdnSearchApi.Models
{
    [Table("msisdn_records")]
    public class MsisdnRecord
    {
        [Key]
        [Column("id")]
        public long Id { get; set; }

        [Required]
        [StringLength(11, MinimumLength = 11)]
        [Column("msisdn")]
        public string Msisdn { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Column("state")]
        public string State { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}