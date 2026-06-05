using BaseCore.Common;
using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BaseCore.AuthService.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly FlowerContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(FlowerContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMe()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId)) return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.IsActive != true) return Unauthorized();

            return Ok(ToUserDto(user));
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var loginName = string.IsNullOrWhiteSpace(request.UserName)
                ? request.Email
                : request.UserName;

            if (string.IsNullOrWhiteSpace(loginName) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Vui lòng nhập tài khoản và mật khẩu" });

            loginName = loginName.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginName);
            if (user == null)
                return Unauthorized(new { message = "Tài khoản hoặc mật khẩu không đúng" });
            if (user.IsActive != true)
                return Unauthorized(new { message = "Tài khoản đã bị khóa" });

            var parts = user.PasswordHash.Split('.');
            if (parts.Length != 2)
                return Unauthorized(new { message = "Lỗi dữ liệu" });

            byte[] salt;
            try
            {
                salt = Convert.FromBase64String(parts[0]);
            }
            catch
            {
                return Unauthorized(new { message = "Lỗi dữ liệu" });
            }

            if (!TokenHelper.IsValidPassword(request.Password, salt, parts[1]))
                return Unauthorized(new { message = "Tài khoản hoặc mật khẩu không đúng" });

            return Ok(ToAuthResponse(user));
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email)
                || string.IsNullOrWhiteSpace(request.Password)
                || string.IsNullOrWhiteSpace(request.FullName))
            {
                return BadRequest(new { message = "Vui lòng nhập đầy đủ thông tin" });
            }

            var email = request.Email.Trim();
            if (await _context.Users.AnyAsync(u => u.Email == email))
                return BadRequest(new { message = "Email đã tồn tại" });

            string hash = TokenHelper.HashPassword(request.Password, out byte[] salt);
            var newUser = new User
            {
                Email = email,
                FullName = request.FullName.Trim(),
                PasswordHash = Convert.ToBase64String(salt) + "." + hash,
                Phone = request.Phone?.Trim(),
                Role = "Customer",
                CreatedDate = DateTime.Now,
                IsActive = true
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            return Ok(ToAuthResponse(newUser));
        }

        private string CreateToken(User user)
        {
            string secretKey = _configuration["Jwt:SecretKey"]
                ?? "YourSecretKeyForAuthenticationShouldBeLongEnough";

            return TokenHelper.GenerateToken(
                secretKey,
                480,
                user.UserId.ToString(),
                user.FullName,
                user.Role ?? "Customer");
        }

        private object ToAuthResponse(User user)
        {
            return new
            {
                token = CreateToken(user),
                userId = user.UserId,
                username = user.Email,
                name = user.FullName,
                email = user.Email,
                role = user.Role ?? "Customer",
                user = ToUserDto(user)
            };
        }

        private static object ToUserDto(User user)
        {
            return new
            {
                userId = user.UserId,
                fullName = user.FullName,
                email = user.Email,
                role = user.Role,
                phone = user.Phone,
                avatar = user.Avatar
            };
        }
    }

    public class LoginRequest
    {
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class RegisterRequest
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
    }
}
