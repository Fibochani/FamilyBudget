using System.ComponentModel.DataAnnotations;


namespace FamilyBudget.Web.Models;


public class Transaction
{
    public int Id { get; set; }
    [Required]
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;


    [Required]
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;


    [Required, Range(0.01, 100000000)]
    public decimal Amount { get; set; }


    [Required]
    public DateTime Date { get; set; }


    [MaxLength(120)]
    [RegularExpression(@"^[^<>]*$")]
    public string? Note { get; set; }
}