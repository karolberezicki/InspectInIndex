using System.ComponentModel.DataAnnotations;

namespace InspectInIndex.Sample.Models;

public class LoginViewModel
{
    [Required]
    public string Username { get; set; }

    [Required]
    public string Password { get; set; }
}
