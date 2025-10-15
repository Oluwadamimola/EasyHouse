using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using EasyHouse.Models;
using EasyHouse.Services;
using EasyHouse.Dtos;
using EasyHouse.Data;

namespace EasyHouse.Controllers;

[ApiController]
[Route("[Controller]")]

public class UserController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly JwtService _jwtService;
    public UserController(AppDbContext context, JwtService jwtService)
    {
        _context = context;
        _jwtService = jwtService;
    }

    [HttpGet("all")]
    public IActionResult GetAllUser()
    {
        var users = _context.Users
            .Select(user => new UserDto
            {
                Name = user.Name,
                Email = user.Email,
                CreatedAt = user.CreatedAt
            })
        .ToList();
        return Ok(new { Message = "Users retrieved successfully", Data = users });
    }

    [HttpGet("Profile")]
    public IActionResult GetProfile(Guid Id)
    {
        var user = _context.Users.Find(Id);
        if (user == null)
            return NotFound($"User with Id {Id} not found");
        return Ok(new
        {
            Name = user.Name,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        });
    }

    [HttpPost("Register")]
    public IActionResult Register(UserRegisterDto userRegisterDto)
    {
        var hasher = new PasswordHasher<User>();
        var user = new User
        {
            Name = userRegisterDto.Name,
            Email = userRegisterDto.Email,
            CreatedAt = userRegisterDto.CreatedAt
        };

        user.PasswordHash = hasher.HashPassword(user, userRegisterDto.Password!);

        _context.Users.Add(user);
        _context.SaveChanges();

        return Ok(new { Message = "User successfully registered" });
    }

    [HttpPost("Login")]
    public IActionResult Login(UserLoginDto userLoginDto)
    {
        var user = _context.Users.FirstOrDefault(user => user.Email == userLoginDto.Email);
        if (user == null)
            return Unauthorized("Invalid User");

        var hasher = new PasswordHasher<User>();
        var result = hasher.VerifyHashedPassword(user, user.PasswordHash!, userLoginDto.Password!);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("Invalid Email or Password");
        return Ok(new { Message = "Login successful" });
    }
    [HttpPost("forgot-password")]
    public IActionResult ForgotPassword(ForgotPasswordDto forgotPasswordDto)
    {
        var user = _context.Users.FirstOrDefault(user => user.Email == forgotPasswordDto.Email);
        if (user == null)
            return NotFound("No account found with that email");

        var token = Guid.NewGuid().ToString();
        user.ResetToken = token;
        user.ResetTokenExpires = DateTime.UtcNow.AddHours(1);

        _context.SaveChanges();

        return Ok("Password reset link sent to your email.");
    }

    [HttpPut("reset-password")]
    public IActionResult ResetPassword(ResetPasswordDto resetPasswordDto)
    {
        var user = _context.Users.FirstOrDefault(u => 
            u.ResetToken == resetPasswordDto.Token && 
            u.ResetTokenExpires > DateTime.UtcNow);

        if (user == null)
            return BadRequest("Invalid or expired reset token.");

        var hasher = new PasswordHasher<User>();
        user.PasswordHash = hasher.HashPassword(user,resetPasswordDto.NewPassword!);
        user.ResetToken = null;
        user.ResetTokenExpires = null;

        _context.SaveChanges();

        return Ok("Password reset successful.");
    }


    [HttpPut("update")]
    public IActionResult Update(Guid Id, UserUpdateDto userUpdateDto)
    {
        var user = _context.Users.Find(Id);

        if (user == null)
            return NotFound("User Not Found");

        user.Name = userUpdateDto.Name;
        user.Email = userUpdateDto.Email;

        _context.SaveChanges();
        return Ok(new
        {
            Message = "Update successful"
        });
    }

    [HttpDelete("delete")]
    public IActionResult DeleteProfile(Guid Id)
    {
        var users = _context.Users.Find(Id);
        if (users == null)
            return NotFound($"User with ID {Id} not found");

        _context.Users.Remove(users);
        _context.SaveChanges();

        return Ok(new { Message = "Account deleted successfully" });
    }
}