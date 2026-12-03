using System;
using System.ComponentModel.DataAnnotations;

namespace backend.Models;

public class RegistrationViewModel
{
    [Required,EmailAddress]
    public string Email {get;set;}
    
    [Required]
    public string Password {get;set;}

    [Compare("Password", ErrorMessage ="Passwords do not match")]
    public string ConfirmPassword{get;set;}

}
