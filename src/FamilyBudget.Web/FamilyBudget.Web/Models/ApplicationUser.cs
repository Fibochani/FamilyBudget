using System.ComponentModel.DataAnnotations;


namespace FamilyBudget.Web.Models;


public class ApplicationUser
{
    public int Id { get; set; }


    [Required, MaxLength(100)]
    [RegularExpression(@"^[^<>]*$")]
    public string Username { get; set; } = string.Empty;


    [Required] public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
    [Required] public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();


    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}