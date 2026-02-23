using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Web.Core.Entities
{
    public class AppUser:IdentityUser
    {
        public string? ResetPasswordOTP { get; set; }
        public DateTime? ResetPasswordOTPExpired { get; set; }
    }
}
