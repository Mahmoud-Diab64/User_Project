using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using Microsoft.IdentityModel;
using System.Text;
using Web.Core.Entities;
using System.IdentityModel.Tokens.Jwt;


namespace Web.App.Services
{
    public class GetTokenService
    {
        private readonly IConfiguration _configuration;
        private readonly SymmetricSecurityKey _symmetricSecurityKey;
        public GetTokenService(IConfiguration configuration)
        {
            _configuration = configuration;
            _symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JWT:Key"]));
        }
        public string GetToken(AppUser appUser) {

            List<Claim> claims = new List<Claim> {
            new Claim(ClaimTypes.NameIdentifier,appUser.Id.ToString()),
            new Claim(ClaimTypes.Email,appUser.Email),
            new Claim(ClaimTypes.Name,appUser.UserName),
            };
            var creds = new SigningCredentials(_symmetricSecurityKey, SecurityAlgorithms.HmacSha512Signature);
            var tokenDescreptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires=DateTime.Now.AddMinutes(1),
                Audience = _configuration["JWT:Audiance"],
                Issuer = _configuration["JWT:Issuar"],
                SigningCredentials= creds,
            };
            var TokenHandler= new JwtSecurityTokenHandler();
            var token = TokenHandler.CreateToken(tokenDescreptor);
            return TokenHandler.WriteToken(token); 
        }
       
    }
}
