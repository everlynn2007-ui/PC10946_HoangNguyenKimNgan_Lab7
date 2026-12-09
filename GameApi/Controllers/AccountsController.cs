using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly AccountService service;

    public AccountsController(AccountService service)
    {
        this.service = service;
    }

    private int CurrentAccountId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Token thiếu NameIdentifier"));

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        AccountMeResponse? account = await service.GetMeAsync(CurrentAccountId);
        return account is null
            ? NotFound(new { message = "Không tìm thấy tài khoản" })
            : Ok(account);
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        try
        {
            await service.ChangePasswordAsync(CurrentAccountId, request);
            return NoContent();
        }
        catch (InvalidOperationException exception) when (exception.Message == "WRONG_PASSWORD")
        {
            return BadRequest(new { message = "Mật khẩu hiện tại không đúng" });
        }
    }
}
