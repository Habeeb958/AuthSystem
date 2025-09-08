using AuthService.Domain;
using AuthService.DTO;
using AuthService.DTOs;
using AuthService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace AuthService.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IJwtTokenService _jwt;
        private readonly IDatabase _redisDb;

        public AuthController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IJwtTokenService jwt,
            IConnectionMultiplexer redis
        )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwt = jwt;
            _redisDb = redis.GetDatabase(); 
        }

        
        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterDto dto)
        {
            var exists = await _userManager.FindByEmailAsync(dto.Email);
            if (exists != null)
                return BadRequest(new { message = "Email already registered" });

            var user = new AppUser
            {
                Email = dto.Email,
                UserName = dto.Email,
                FullName = dto.FullName
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Registered successfully" });
        }

       
        [HttpPost("login")]
        public async Task<ActionResult> Login(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return Unauthorized(new { message = "Invalid credentials" });

            var passOk = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
            if (!passOk.Succeeded)
                return Unauthorized(new { message = "Invalid credentials" });

            var token = _jwt.CreateToken(user);
            return Ok(new { token });
        }

        
        [Authorize]
        [HttpGet("me")]
        public ActionResult Me()
        {
            return Ok(new
            {
                id = User.FindFirst("sub")?.Value,
                email = User.Claims.FirstOrDefault(c => c.Type == "email")?.Value ?? User.Identity?.Name,
                fullName = User.Claims.FirstOrDefault(c => c.Type == "fullName")?.Value
            });
        }

        
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDTO dto, [FromServices] IEmailSender emailSender)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest(new { message = "Email not found" });

            // Generate OTP
            var otp = new Random().Next(100000, 999999).ToString();

            // ✅ Store OTP in Redis with 10-minute expiration
            await _redisDb.StringSetAsync($"reset:{dto.Email}", otp, TimeSpan.FromMinutes(10));

            // ✅ Send Email
            await emailSender.SendEmailAsync(dto.Email, "Password Reset OTP", $"Your OTP is {otp}");

            return Ok(new { message = "OTP sent successfully" });
        }

        
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
        {
            // ✅ Retrieve OTP from Redis
            var storedOtp = await _redisDb.StringGetAsync($"reset:{dto.Email}");
            if (string.IsNullOrEmpty(storedOtp))
                return BadRequest(new { message = "OTP expired or invalid" });

            if (storedOtp != dto.OTP)
                return BadRequest(new { message = "Invalid OTP" });

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest(new { message = "User not found" });

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            await _redisDb.KeyDeleteAsync($"reset:{dto.Email}");

            return Ok(new { message = "Password reset successfully" });
        }
    }
}

