using Insurance.Application.DTOs.UserDTO;
using Insurance.Application.Interfaces;
using Insurance.Domain.Interfaces;
using Insurance.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Insurance.Application.Services;
using System.Security.Cryptography;

namespace Insurance.API.Controllers;

[Authorize] // Ensures only authenticated users can access these endpoints
[ApiController] // Tells .NET this class handles API requests
[Route("api/[controller]")] // Sets the URL to: api/policy
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IUserRepository _userRepository;
    private readonly IMemoryCache _cache;
    private readonly IEmailService _emailService;

    public UserController(
        IUserService userService,
        IUserRepository userRepository,
        IMemoryCache cache,
        IEmailService emailService)
    {
        _userService = userService;
        _userRepository = userRepository;
        _cache = cache;
        _emailService = emailService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")] // Only Admins can access this endpoint
    public async Task<IActionResult> GetAllUsersAsync()
    {
        try
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpGet("user/{UserId}")]
    [Authorize]
    public async Task<IActionResult> GetUsersByIdAsync(int UserId)
    {
        try
        {
            User user = await _userService.GetUserByIdAsync(UserId);
            return Ok(user);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpGet("email/{email}")]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> GetUserByEmailAsync(string email)
    {
        try
        {
            User user = await _userService.GetUserByEmailAsync(email);
            return Ok(user);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }


    [HttpGet("role/{role}")]
    [Authorize(Roles = "Admin,Agent")]
    public async Task<IActionResult> GetUsersByRoleAsync(UserRole role)
    {
        try
        {
            var users = await _userService.GetUsersByRoleAsync(role);                
            return Ok(users);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }


    [HttpPost("register/customer")]
    [AllowAnonymous] // Allows unauthenticated users to access this endpoint
    public async Task<IActionResult> RegisterCustomer([FromBody] CreateCustomerDto dto)
    {
        try
        {
            if(!ModelState.IsValid)    // Checks if the incoming data is valid based on the model's data annotations
            {
                return BadRequest(ModelState);
            }

            await _userService.RegisterCustomerAsync(dto);
            return Ok("Customer registered successfully!");
                   }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message); // Catches our 18+ age or duplicate email errors
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpPost("Register/Agent")]
    [Authorize(Roles = "Agent")]
    public async Task<IActionResult> RegisterAgent(CreateAgentDto dto)
    {
        try
        {
            if(!ModelState.IsValid)    // Checks if the incoming data is valid based on the model's data annotations
            {
                return BadRequest(ModelState);
            }
             await _userService.RegisterAgentAsync(dto);
            return Ok("Agent registered successfully!");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message); // Catches our 18+ age or duplicate email errors
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }
    [HttpPost("Register/Admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RegisterAdmin(CreateAdminDto dto)
    {
        try
        {
            if (!ModelState.IsValid)    // Checks if the incoming data is valid based on the model's data annotations
            {
                return BadRequest(ModelState);
            }
            await _userService.RegisterAdminAsync(dto);
            return Ok("Admin registered successfully!");
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message); // Catches our 18+ age or duplicate email errors
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpPut("update-user")]
    [Authorize]
    public async Task<IActionResult> UpdateUserAsync([FromBody] UpdateUserDto dto)
    {
        try
        {
            await _userService.UpdateUserAsync(dto);
            return Ok($"User Updated successfully at {DateTime.UtcNow}");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePasswordDto dto)
    {
        try
        {
            await _userService.ChangePasswordAsync(dto);
            return Ok($"Password Changed successfully at {DateTime.UtcNow}");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest("Email address is required.");
        }

        var requestedEmail = email.Trim();

        User user;
        try
        {
            user = await _userService.GetUserByEmailAsync(requestedEmail);
        }
        catch (KeyNotFoundException)
        {
            return BadRequest("Email address not found.");
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var normalizedEmail = user.Email.Trim().ToLowerInvariant();
        var cacheKey = $"OTP_{normalizedEmail}";

        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(1));

        try
        {
            await _emailService.SendOtpEmailAsync(user.Email, otp);
            _cache.Set(cacheKey, otp, cacheOptions);
        }
        catch (InvalidOperationException ex)
        {
            _cache.Remove(cacheKey);
            return StatusCode(500, ex.Message);
        }
        catch (Exception)
        {
            _cache.Remove(cacheKey);
            return StatusCode(500, "Unable to send the password reset OTP.");
        }

        return Ok("A password reset OTP has been sent to your email.");
    }

    [HttpPost("verify-reset-otp")]
    [AllowAnonymous]
    public IActionResult VerifyResetOtp([FromBody] VerifyResetOtpDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        string cacheKey = $"OTP_{normalizedEmail}";
        if (!_cache.TryGetValue(cacheKey, out string storedOtp))
        {
            return BadRequest("The OTP has expired or is invalid. Please request a new one.");
        }

        if (storedOtp != dto.OTP)
        {
            return BadRequest("Invalid OTP token.");
        }

        return Ok("OTP verified.");
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        var user = await _userService.GetUserByEmailAsync(dto.Email.Trim());
        if (user == null)
        {
            return BadRequest("Invalid request.");
        }
        // 1. Attempt to fetch the OTP from RAM using the email key
        var normalizedEmail = user.Email.Trim().ToLowerInvariant();
        string cacheKey = $"OTP_{normalizedEmail}";
        if (!_cache.TryGetValue(cacheKey, out string storedOtp))
        {
            // If the key doesn't exist, it means the 1-minute timer ran out and RAM deleted it!
            return BadRequest("The OTP has expired or is invalid. Please request a new one.");
        }

        // 2. Verify if the entered OTP matches the cached OTP
        if (storedOtp != dto.OTP)
        {
            return BadRequest("Invalid OTP token.");
        }
        // 2. Secretly verify if the Token/OTP is valid (Hypothetical verification layer)
        // bool isTokenValid = await _userService.VerifyTokenAsync(user.UserId, dto.Token);
        // if (!isTokenValid) return BadRequest("Invalid or expired token.");

        user.PasswordHash = _userService.HashPassword(dto.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;


        await _userRepository.UpdateUserAsync(user); // Push changes down to repository
        _cache.Remove(cacheKey);

        return Ok("Your password has been reset successfully. You can now log in!");
    }


    [HttpDelete]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteUserAsync(int  userId)
    {
        try
        {
            await _userService.DeleteUserAsync(userId);
            return Ok($"User Deleted successfully at {DateTime.UtcNow}");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred: {ex.Message}");
        }
    }
}

