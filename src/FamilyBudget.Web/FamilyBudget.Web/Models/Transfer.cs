using System.ComponentModel.DataAnnotations;

namespace FamilyBudget.Web.Models
{
    public class Transfer
    {
        public int Id { get; set; }
        [Required] public int FromAccountId { get; set; }
        [Required] public int ToAccountId { get; set; }
        [Range(0.01, 100000000)] public decimal Amount { get; set; }
        [Required] public DateTime Date { get; set; }
        [MaxLength(120)] public string? Note { get; set; }
    }
}


