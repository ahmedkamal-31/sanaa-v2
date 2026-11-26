using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ApplicationDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(UserManager<ApplicationUser> users, ApplicationDbContext db, TokenService tokens)
    { _users = users; _db = db; _tokens = tokens; }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        var user = new ApplicationUser
        {
            UserName = req.Email.Trim(), Email = req.Email.Trim(),
            FullName = req.FullName.Trim(), PhoneNumber = req.Phone.Trim(),
            EmailConfirmed = true
        };
        var result = await _users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new { error = new { code = "register_failed", message = string.Join(" | ", result.Errors.Select(e => e.Description)) } });
        await _users.AddToRoleAsync(user, "Customer");
        return Ok(new AuthResponse(_tokens.CreateToken(user, "Customer"), ToDto(user, "Customer", null)));
    }

    [HttpPost("register-craftsman")]
    public async Task<ActionResult<AuthResponse>> RegisterCraftsman(RegisterCraftsmanRequest req)
    {
        var validCats = await _db.ServiceCategories.Where(c => req.CategoryIds.Contains(c.Id) && c.IsActive).Select(c => c.Id).ToListAsync();
        if (validCats.Count == 0)
            return BadRequest(new { error = new { code = "invalid_categories", message = "اختر تصنيف خدمة صحيحاً واحداً على الأقل" } });

        var user = new ApplicationUser
        {
            UserName = req.Email.Trim(), Email = req.Email.Trim(),
            FullName = req.FullName.Trim(), PhoneNumber = req.Phone.Trim(),
            EmailConfirmed = true
        };
        var result = await _users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            return BadRequest(new { error = new { code = "register_failed", message = string.Join(" | ", result.Errors.Select(e => e.Description)) } });
        await _users.AddToRoleAsync(user, "Craftsman");

        var profile = new CraftsmanProfile
        {
            UserId = user.Id,
            Profession = req.Profession.Trim(),
            Description = req.Description?.Trim() ?? "",
            ExperienceYears = req.ExperienceYears,
            City = req.City.Trim(),
            Area = req.Area.Trim(),
            ApprovalStatus = ApprovalStatus.Pending,
        };
        _db.CraftsmanProfiles.Add(profile);
        await _db.SaveChangesAsync();
        foreach (var catId in validCats.Distinct())
            _db.CraftsmanCategories.Add(new CraftsmanCategory { CraftsmanProfileId = profile.Id, ServiceCategoryId = catId });
        await _db.SaveChangesAsync();

        return Ok(new AuthResponse(_tokens.CreateToken(user, "Craftsman"), ToDto(user, "Craftsman", profile)));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await _users.FindByEmailAsync(req.Email.Trim());
        if (user == null || !await _users.CheckPasswordAsync(user, req.Password))
            return Unauthorized(new { error = new { code = "invalid_credentials", message = "البريد الإلكتروني أو كلمة المرور غير صحيحة" } });
        if (!user.IsActive)
            return StatusCode(403, new { error = new { code = "account_suspended", message = "هذا الحساب موقوف، تواصل مع إدارة المنصة" } });

        var roles = await _users.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Customer";
        var profile = await _db.CraftsmanProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        return Ok(new AuthResponse(_tokens.CreateToken(user, role), ToDto(user, role, profile)));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        // Rotate the security stamp: existing JWTs stop passing validation immediately.
        var user = await _users.FindByIdAsync(UserId.ToString());
        if (user != null) await _users.UpdateSecurityStampAsync(user);
        return Ok(new { message = "تم تسجيل الخروج" });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await _users.FindByIdAsync(UserId.ToString());
        if (user == null) return Unauthorized();
        var roles = await _users.GetRolesAsync(user);
        var profile = await _db.CraftsmanProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        return Ok(ToDto(user, roles.FirstOrDefault() ?? "Customer", profile));
    }

    private static UserDto ToDto(ApplicationUser u, string role, CraftsmanProfile? p) =>
        new(u.Id, u.FullName, u.Email ?? "", u.PhoneNumber, u.ProfileImageUrl, role,
            p?.Id, p?.ApprovalStatus.ToString(), u.CreatedAt, u.IsDemo);
}
