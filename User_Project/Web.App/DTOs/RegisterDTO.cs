using System.ComponentModel;
using System.ComponentModel.DataAnnotations;


namespace Web.App.DTOs
{
    public class RegisterDTO
    {
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string UserName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
    
        public string Password { get; set; }

        [Required]
        [Compare("Password")]
        [DataType(DataType.Password)]
       

        public string ConfirmPassword { get; set; }

        [Required]
        [Phone]
        [RegularExpression("^[0-9]*$")]
        public string PhoneNumber { get; set; }
    }
}
