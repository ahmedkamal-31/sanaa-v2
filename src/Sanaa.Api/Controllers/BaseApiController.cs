using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Sanaa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    protected bool IsInRole(string role) => UserRole == role;
}
