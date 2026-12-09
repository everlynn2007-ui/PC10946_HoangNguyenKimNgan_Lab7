using System.Security.Claims;
using GameApi.DTOs;
using GameApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/characters")]
[Authorize]
public class CharactersController : ControllerBase
{
    private readonly CharacterService service;

    public CharactersController(CharacterService service)
    {
        this.service = service;
    }

    private int CurrentAccountId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Token thiếu NameIdentifier"));

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<CharacterResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine()
    {
        return Ok(await service.GetMineAsync(CurrentAccountId));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCharacterRequest request)
    {
        CharacterResponse? response = await service.CreateAsync(CurrentAccountId, request);
        return response is null
            ? BadRequest(new { message = "Lớp nhân vật không tồn tại" })
            : StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCharacterRequest request)
    {
        CharacterResponse? response = await service.UpdateAsync(CurrentAccountId, id, request);
        return response is null
            ? NotFound(new { message = "Không tìm thấy nhân vật của bạn" })
            : Ok(response);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await service.DeleteAsync(CurrentAccountId, id);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy nhân vật của bạn" });
    }

    [HttpPost("{id:int}/level-up")]
    public async Task<IActionResult> LevelUp(int id)
    {
        try
        {
            CharacterResponse? response = await service.LevelUpAsync(CurrentAccountId, id);
            return response is null
                ? NotFound(new { message = "Không tìm thấy nhân vật của bạn" })
                : Ok(response);
        }
        catch (InvalidOperationException exception) when (exception.Message == "MAX_LEVEL")
        {
            return Conflict(new { message = "Nhân vật đã đạt cấp tối đa (100)" });
        }
    }
}
