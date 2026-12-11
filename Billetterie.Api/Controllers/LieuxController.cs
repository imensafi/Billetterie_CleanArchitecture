using Billetterie.Application.DTOs;
using Billetterie.Application.Features.Lieux;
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
    [Route("api/lieux")]
    [ApiController]
    public class LieuxController : ControllerBase
    {
        private readonly ISender sender;

        public LieuxController(ISender sender)
        {
            this.sender = sender;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<LieuDto>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetLieuxQuery(page, pageSize)));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<LieuDto>> GetById(int id)
        {
            return Ok(await sender.Send(new GetLieuByIdQuery(id)));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<ActionResult<LieuDto>> Create(LieuCreateDto dto)
        {
            var lieu = await sender.Send(new CreateLieuCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = lieu.Id }, lieu);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, LieuCreateDto dto)
        {
            await sender.Send(new UpdateLieuCommand(id, dto));
            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await sender.Send(new DeleteLieuCommand(id));
            return NoContent();
        }
    }
}
