using Billetterie.Application.DTOs;
using Billetterie.Application.Features.Evenements;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Billetterie.Application.Interfaces;
using Billetterie.Application.Common;
using Billetterie.Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/evenements")]
    [ApiController]
    public class EvenementsController : ControllerBase
    {
        private readonly ISender sender;

        public EvenementsController(ISender sender)
        {
            this.sender = sender;
        }

        // GET api/evenements?q=jazz&date=2027-01-15&lieuId=1&page=1&pageSize=10
        [HttpGet]
        public async Task<ActionResult<PagedResult<EvenementDto>>> Get(
            [FromQuery] DateTime? date,
            [FromQuery] int? lieuId,
            [FromQuery] string? q,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetEvenementsQuery(date, lieuId, q, page, pageSize)));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<EvenementDetailDto>> GetById(int id)
        {
            return Ok(await sender.Send(new GetEvenementByIdQuery(id)));
        }

        // GET api/evenements/1/types-billets
        [HttpGet("{id:int}/types-billets")]
        public async Task<ActionResult<PagedResult<TypeBilletDto>>> GetTypesBillets(
            int id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetTypesBilletsEvenementQuery(id, page, pageSize)));
        }

        // GET api/evenements/1/statistiques : recettes et taux de remplissage
        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("{id:int}/statistiques")]
        public async Task<ActionResult<StatistiquesEvenementDto>> GetStatistiques(int id)
        {
            return Ok(await sender.Send(new GetStatistiquesEvenementQuery(id)));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<ActionResult<EvenementDto>> Create(EvenementCreateDto dto)
        {
            var evenement = await sender.Send(new CreateEvenementCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = evenement.Id }, evenement);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, EvenementCreateDto dto)
        {
            await sender.Send(new UpdateEvenementCommand(id, dto));
            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await sender.Send(new DeleteEvenementCommand(id));
            return NoContent();
        }
    }
}
