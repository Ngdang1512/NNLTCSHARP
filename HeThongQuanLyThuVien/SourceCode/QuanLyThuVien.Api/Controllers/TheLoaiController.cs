using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Api.Authorization;
using QuanLyThuVien.Application.DTOs;
using QuanLyThuVien.Application.Interfaces;
using QuanLyThuVien.Application.Services;
using QuanLyThuVien.Domain.Enums;

namespace QuanLyThuVien.Api.Controllers;

[ApiController]
[Route("api/theloai")]
[Authorize(Roles = AccountRoles.Staff)]
[EnforceDataPermissions]
public sealed class TheLoaiController(ITheLoaiService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TheLoaiDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool includeDeleted = false,
        [FromQuery] bool onlyDeleted = false,
        CancellationToken cancellationToken = default)
    {
        if ((includeDeleted || onlyDeleted) && !User.IsInRole(AccountRoles.Librarian))
            return Forbid();
        return Ok(await service.SearchAsync(search, includeDeleted, onlyDeleted, cancellationToken));
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TheLoaiDto>> GetById(
        int id, [FromQuery] bool includeDeleted = false, CancellationToken cancellationToken = default)
    {
        if (includeDeleted && !User.IsInRole(AccountRoles.Librarian))
            return Forbid();
        var entity = await service.GetByIdAsync(id, includeDeleted, cancellationToken);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [Authorize(Roles = AccountRoles.Librarian)]
    public async Task<ActionResult<TheLoaiDto>> Create(
        [FromBody] TheLoaiWriteDto request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.MaTheLoai }, created);
        }
        catch (DuplicateTheLoaiNameException exception)
        {
            return Conflict(new ProblemDetails { Title = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AccountRoles.Librarian)]
    public async Task<ActionResult<TheLoaiDto>> Update(
        int id, [FromBody] TheLoaiWriteDto request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await service.UpdateAsync(id, request, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (DuplicateTheLoaiNameException exception)
        {
            return Conflict(new ProblemDetails { Title = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AccountRoles.Librarian)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            return await service.SoftDeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
        }
        catch (TheLoaiInUseException exception)
        {
            return Conflict(new ProblemDetails { Title = exception.Message, Status = StatusCodes.Status409Conflict });
        }
    }

    [HttpPost("{id:int}/restore")]
    [Authorize(Roles = AccountRoles.Librarian)]
    [RequireDataPermission(DataPermissions.Update)]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken) =>
        await service.RestoreAsync(id, cancellationToken) ? NoContent() : NotFound();
}
