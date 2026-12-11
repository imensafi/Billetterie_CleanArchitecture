using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Features.PointsVente;
using Billetterie.Domain.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/points-vente")]
    [ApiController]
    public class PointsVenteController : ControllerBase
    {
        private readonly ISender sender;

        public PointsVenteController(ISender sender)
        {
            this.sender = sender;
        }

        // GET api/points-vente?ville=Paris&page=1&pageSize=10
        [HttpGet]
        public async Task<ActionResult<PagedResult<PointVenteDto>>> Get(
            [FromQuery] string? ville,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetPointsVenteQuery(page, pageSize, ville)));
        }

        // GET api/points-vente/proches?latitude=34.74&longitude=10.76&limite=5&rayonKm=50
        // Sans coordonnées : utilise le domicile enregistré du spectateur connecté.
        [HttpGet("proches")]
        public async Task<ActionResult<List<PointVenteProcheDto>>> GetProches(
            [FromQuery] double? latitude,
            [FromQuery] double? longitude,
            [FromQuery] int limite = 5,
            [FromQuery] double? rayonKm = null)
        {
            return Ok(await sender.Send(new GetPointsVenteProchesQuery(latitude, longitude, limite, rayonKm)));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<PointVenteDto>> GetById(int id)
        {
            return Ok(await sender.Send(new GetPointVenteByIdQuery(id)));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<ActionResult<PointVenteDto>> Create(PointVenteCreateDto dto)
        {
            var point = await sender.Send(new CreatePointVenteCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = point.Id }, point);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, PointVenteCreateDto dto)
        {
            await sender.Send(new UpdatePointVenteCommand(id, dto));
            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await sender.Send(new DeletePointVenteCommand(id));
            return NoContent();
        }
    }
}
