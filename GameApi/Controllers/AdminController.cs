using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Models;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AdminService service;

    public AdminController(AdminService service)
    {
        this.service = service;
    }

    private int CurrentAccountId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Token thiếu NameIdentifier"));

    [HttpGet("topups")]
    public async Task<IActionResult> GetTopups([FromQuery] TopupStatus? status)
    {
        return Ok(await service.GetTopupsAsync(status));
    }

    [HttpPut("topups/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        AdminTopupResponse? result = await service.ApproveAsync(id, CurrentAccountId);
        if (result is null)
        {
            bool exists = (await service.GetTopupsAsync()).Any(item => item.Id == id);
            return exists
                ? Conflict(new { message = "Đơn đã được xử lý trước đó" })
                : NotFound(new { message = "Không tìm thấy đơn nạp" });
        }
        return Ok(result);
    }

    [HttpPut("topups/{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectTopupRequest request)
    {
        AdminTopupResponse? result = await service.RejectAsync(id, CurrentAccountId, request.Note.Trim());
        if (result is null)
        {
            bool exists = (await service.GetTopupsAsync()).Any(item => item.Id == id);
            return exists
                ? Conflict(new { message = "Đơn đã được xử lý trước đó" })
                : NotFound(new { message = "Không tìm thấy đơn nạp" });
        }
        return Ok(result);
    }

    [HttpGet("accounts")]
    public async Task<IActionResult> GetAccounts()
    {
        return Ok(await service.GetAccountsAsync());
    }

    [HttpGet("characters")]
    public async Task<IActionResult> GetCharacters()
    {
        return Ok(await service.GetCharactersAsync());
    }

    [HttpDelete("characters/{id:int}")]
    public async Task<IActionResult> DeleteCharacter(int id)
    {
        return await service.DeleteCharacterAsync(id)
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy nhân vật" });
    }
}
