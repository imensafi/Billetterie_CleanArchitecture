using Billetterie.Application.DTOs;
using Billetterie.Application.Features.Spectateurs;
using Billetterie.Domain.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/spectateurs")]
    [ApiController]
    [Authorize(Roles = AppRoles.Spectateur)]
    public class SpectateursController : ControllerBase
    {
        private readonly ISender sender;

        public SpectateursController(ISender sender)
        {
            this.sender = sender;
        }

        // GET api/spectateurs/moi : mon profil (avec mon domicile)
        [HttpGet("moi")]
        public async Task<ActionResult<SpectateurDto>> GetMonProfil()
        {
            return Ok(await sender.Send(new GetMonProfilQuery()));
        }

        // PUT api/spectateurs/moi/domicile : enregistre ma position pour trouver le point de vente le plus proche
        [HttpPut("moi/domicile")]
        public async Task<ActionResult<SpectateurDto>> UpdateDomicile(DomicileDto dto)
        {
            return Ok(await sender.Send(new UpdateDomicileCommand(dto)));
        }
    }
}
