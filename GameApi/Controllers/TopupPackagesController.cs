using GameApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameApi.Controllers;

[ApiController]
[Route("api/topup-packages")]
public class TopupPackagesController : ControllerBase
{
    private readonly TopupService service;

    public TopupPackagesController(TopupService service)
    {
        this.service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetPackages()
    {
        return Ok(await service.GetPackagesAsync());
    }
}
