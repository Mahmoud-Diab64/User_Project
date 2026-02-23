using e_commerce.app.Services.ExternalService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using Web.App.DTOs;
using Web.App.Intarfeces;
using Web.App.Services;
using Web.Core.Entities;

namespace Web.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly GetTokenService _getTokenService;
        private readonly GoogleTokenValidator _googleTokenValidator;
        private readonly SendEmailService _sendEmailService;
        private readonly IAuthService _authService;
        public AccountController(UserManager<AppUser> userManager,GetTokenService getTokenService, SendEmailService sendEmailService, GoogleTokenValidator googleTokenValidator, IAuthService authService)
        {
            _userManager = userManager;
            _getTokenService = getTokenService;
            _sendEmailService = sendEmailService;
            _googleTokenValidator = googleTokenValidator;
            _authService = authService;
        }
        [HttpPost("Register")]
        public async Task<IActionResult> Register(RegisterDTO registerDTO) {

            if (!ModelState.IsValid) {

                return BadRequest();
            }
            var user = new AppUser { 
            UserName= registerDTO.UserName,
            Email=registerDTO.Email,
           PhoneNumber=registerDTO.PhoneNumber,
            };
            var result=await _userManager.CreateAsync(user,registerDTO.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            var token=await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var ConfirmationLink = $"{Request.Scheme}://{Request.Host}/api/account/confirm-email?email={user.Email}&code={code}";
            _sendEmailService.SendEmail(user.Email,"Confirm Your Account", $"Hello {user.UserName},<br/><br/>Please confirm your account by clicking <a href='{ConfirmationLink}'>here</a>.<br/><br/>Thank you!");
            return Ok(
                new
                {
                    Message = "Please Confirm Your Email To Register Account"

                }

                );
            

        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO dto)
        {
            var result = await _authService.LoginAsync(dto);
            return Ok(result);
        }
        [HttpGet("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(string Email,string code) {

            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(code))
                return BadRequest("Invalid email or code.");
            var user = await _userManager.FindByEmailAsync(Email);
            if (user == null) {
                return BadRequest("User Not Found");
            }
            var decodeToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            var result = await _userManager.ConfirmEmailAsync(user, decodeToken);
            if (result.Succeeded)
                return Ok("Email confirmed successfully.");

            return BadRequest("Email confirmation failed.");


        }
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgetPassword(string Email) {

            if (!ModelState.IsValid) { 
            return BadRequest(); 
            }
            var user = await _userManager.FindByEmailAsync(Email);
            if (user == null) {

                return Ok();
            }
            var otp = new Random().Next(100000, 999999).ToString();
            user.ResetPasswordOTP = otp;
            user.ResetPasswordOTPExpired=DateTime.Now.AddMinutes(10);
            await _userManager.UpdateAsync(user);
            _sendEmailService.SendEmail(
                      user.Email,
                "Reset Password OTP",
                $"Your OTP code is: <b>{otp}</b><br/>Valid for 10 minutes.");
            return Ok("OTP sent to your email");
        }
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(string Email, string otp, string NewPassword)
        {
            var user = await _userManager.FindByEmailAsync(Email);
            if (user == null) { 
            
            return NotFound("User Not Found");
            }
            if (user.ResetPasswordOTP != otp)
                return BadRequest("Invalid OTP");

            if (user.ResetPasswordOTPExpired < DateTime.UtcNow)
                return BadRequest("OTP expired");
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }
            user.ResetPasswordOTP = null;
            user.ResetPasswordOTPExpired = null;
            await _userManager.UpdateAsync(user);
            return Ok("Password reset successfully");

        }
        [HttpDelete("Delete-Account")]
        [Authorize]
        public async Task<IActionResult> DeleteAccount() {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);


            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) {

                return NotFound("User Not Found");
            }
            var result= await _userManager.DeleteAsync(user);
            if (!result.Succeeded) {

                return BadRequest(result.Errors);
            }
            return Ok("User Deleted");
        
        
        }
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request)
        {
            var payload = await _googleTokenValidator.ValidateAsync(request.IdToken);
            var user = await _userManager.FindByEmailAsync(payload.Email);

            if (user == null)
            {
                user = new AppUser
                {
                    Email = payload.Email,
                    UserName = payload.Email,
                    EmailConfirmed = true
                };
                await _userManager.CreateAsync(user);
                var loginInfo = new UserLoginInfo(
                    "Google",
                    payload.Subject,
                    "Google");

                await _userManager.AddLoginAsync(user, loginInfo);
            }
            var token = _getTokenService.GetToken(user);

            return Ok(new { token });
        }
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(string refreshToken)
        {
            var result = await _authService.RefreshTokenAsync(refreshToken);
            return Ok(result);
        }
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(string refreshToken)
        {
            await _authService.LogoutAsync(refreshToken);
            return Ok();
        }

    }
}
