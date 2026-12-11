using Billetterie.Application.DTOs;
using Billetterie.Application.Features.TypesBillets;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/types-billets")]
    [ApiController]
    public class TypesBilletsController : ControllerBase
    {
        private readonly ISender sender;

        public TypesBilletsController(ISender sender)
        {
            this.sender = sender;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TypeBilletDto>> GetById(int id)
        {
            return Ok(await sender.Send(new GetTypeBilletByIdQuery(id)));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<ActionResult<TypeBilletDto>> Create(TypeBilletCreateDto dto)
        {
            var typeBillet = await sender.Send(new CreateTypeBilletCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = typeBillet.Id }, typeBillet);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, TypeBilletUpdateDto dto)
        {
            await sender.Send(new UpdateTypeBilletCommand(id, dto));
            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await sender.Send(new DeleteTypeBilletCommand(id));
            return NoContent();
        }
    }
}
