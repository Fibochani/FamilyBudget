using System.ComponentModel.DataAnnotations;


namespace FamilyBudget.Web.Models;


public class Account
{
    public int Id { get; set; }
    [Required]
    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;


    [Required, MaxLength(60)]
    [RegularExpression(@"^[^<>]*$")]
    public string Name { get; set; } = string.Empty;


    [Range(0, 100000000)]
    public decimal InitialBalance { get; set; }


    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
}