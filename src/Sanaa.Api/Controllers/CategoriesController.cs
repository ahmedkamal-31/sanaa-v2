using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sanaa.Api.Data;
using Sanaa.Api.Dtos;
using Sanaa.Api.Models;

namespace Sanaa.Api.Controllers;

public class CategoriesController : BaseApiController
{
    private readonly ApplicationDbContext _db;
    public CategoriesController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> List()
    {
        var cats = await _db.ServiceCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.Icon,
                c.Craftsmen.Count(cc => cc.CraftsmanProfile.ApprovalStatus == ApprovalStatus.Approved && cc.CraftsmanProfile.User.IsActive)))
            .ToListAsync();
        return Ok(cats);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDto>> Get(int id)
    {
        var c = await _db.ServiceCategories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (c == null) return NotFound(new { error = new { code = "not_found", message = "التصنيف غير موجود" } });
        var count = await _db.CraftsmanCategories.CountAsync(cc => cc.ServiceCategoryId == id && cc.CraftsmanProfile.ApprovalStatus == ApprovalStatus.Approved);
        return Ok(new CategoryDto(c.Id, c.Name, c.Description, c.Icon, count));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult> Create(UpsertCategoryRequest req)
    {
        var cat = new ServiceCategory { Name = req.Name.Trim(), Description = req.Description?.Trim() ?? "", Icon = req.Icon?.Trim() ?? "maintenance", IsActive = req.IsActive };
        _db.ServiceCategories.Add(cat);
        await _db.SaveChangesAsync();
        return Created($"/api/categories/{cat.Id}", new CategoryDto(cat.Id, cat.Name, cat.Description, cat.Icon, 0));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, UpsertCategoryRequest req)
    {
        var cat = await _db.ServiceCategories.FindAsync(id);
        if (cat == null) return NotFound(new { error = new { code = "not_found", message = "التصنيف غير موجود" } });
        cat.Name = req.Name.Trim();
        cat.Description = req.Description?.Trim() ?? "";
        cat.Icon = req.Icon?.Trim() ?? cat.Icon;
        cat.IsActive = req.IsActive;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var cat = await _db.ServiceCategories.FindAsync(id);
        if (cat == null) return NotFound(new { error = new { code = "not_found", message = "التصنيف غير موجود" } });
        bool inUse = await _db.CraftsmanCategories.AnyAsync(cc => cc.ServiceCategoryId == id)
                  || await _db.Bookings.AnyAsync(b => b.ServiceCategoryId == id);
        if (inUse)
        {
            cat.IsActive = false; // soft delete to preserve history
            await _db.SaveChangesAsync();
            return Ok(new { message = "تم إيقاف التصنيف لأنه مستخدم في بيانات سابقة" });
        }
        _db.ServiceCategories.Remove(cat);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
