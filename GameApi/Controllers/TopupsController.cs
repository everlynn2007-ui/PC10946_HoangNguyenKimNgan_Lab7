using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/topups")]
[Authorize]
public class TopupsController : ControllerBase
{
    private readonly TopupService service;

    public TopupsController(TopupService service)
    {
        this.service = service;
    }

    private int CurrentAccountId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Token thiếu NameIdentifier"));

    [HttpGet]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await service.GetMineAsync(CurrentAccountId));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTopupRequest request)
    {
        try
        {
            TopupOrderResponse? order = await service.CreateAsync(CurrentAccountId, request);
            return order is null
                ? BadRequest(new { message = "Gói nạp không tồn tại hoặc đã ngừng bán" })
                : StatusCode(StatusCodes.Status201Created, order);
        }
        catch (InvalidOperationException exception) when (exception.Message == "PACKAGE_INVALID")
        {
            return BadRequest(new { message = "Gói nạp không tồn tại hoặc đã ngừng bán" });
        }
        catch (InvalidOperationException exception) when (exception.Message == "PENDING_EXISTS")
        {
            return Conflict(new { message = "Bạn đang có đơn nạp chờ duyệt. Hãy chờ admin xử lý hoặc hủy đơn đó." });
        }
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            TopupOrderResponse? order = await service.CancelAsync(CurrentAccountId, id);
            return order is null
                ? NotFound(new { message = "Không tìm thấy đơn nạp của bạn" })
                : Ok(order);
        }
        catch (InvalidOperationException exception) when (exception.Message == "ORDER_PROCESSED")
        {
            return Conflict(new { message = "Đơn này đã được xử lý, không hủy được" });
        }
    }
}
