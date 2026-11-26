using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sanaa.Api.Models;
using Sanaa.Api.Services;

namespace Sanaa.Api.Controllers;

[Authorize]
[Route("api/users")]
public class UsersController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly FileStorageService _files;
    public UsersController(UserManager<ApplicationUser> users, FileStorageService files) { _users = users; _files = files; }

    public record UpdateMeRequest(string? FullName, string? Phone);
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    [HttpPut("me")]
    public async Task<ActionResult> UpdateMe(UpdateMeRequest req)
    {
        var user = await _users.FindByIdAsync(UserId.ToString());
        if (user == null) return Unauthorized();
        if (!string.IsNullOrWhiteSpace(req.FullName)) user.FullName = req.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(req.Phone)) user.PhoneNumber = req.Phone.Trim();
        await _users.UpdateAsync(user);
        return NoContent();
    }

    [HttpPost("me/image")]
    public async Task<ActionResult> UploadImage(IFormFile file)
    {
        var user = await _users.FindByIdAsync(UserId.ToString());
        if (user == null) return Unauthorized();
        var url = await _files.SaveImageAsync(file, "profiles");
        _files.Delete(user.ProfileImageUrl);
        user.ProfileImageUrl = url;
        await _users.UpdateAsync(user);
        return Ok(new { url });
    }

    [HttpPost("me/change-password")]
    public async Task<ActionResult> ChangePassword(ChangePasswordRequest req)
    {
        var user = await _users.FindByIdAsync(UserId.ToString());
        if (user == null) return Unauthorized();
        var result = await _users.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { error = new { code = "password_change_failed", message = string.Join(" | ", result.Errors.Select(e => e.Description)) } });
        return NoContent();
    }
}
