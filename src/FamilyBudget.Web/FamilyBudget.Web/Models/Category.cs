using System.ComponentModel.DataAnnotations;


namespace FamilyBudget.Web.Models;


public class Category
{
    public int Id { get; set; }
    [Required]
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;


    [Required, MaxLength(60)]
    [RegularExpression(@"^[^<>]*$")]
    public string Name { get; set; } = string.Empty;


    public bool IsIncome { get; set; }
}