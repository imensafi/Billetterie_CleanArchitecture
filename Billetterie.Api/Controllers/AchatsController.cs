using Billetterie.Application.Common;
using Billetterie.Application.DTOs;
using Billetterie.Application.Features.Achats;
using Billetterie.Domain.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/achats")]
    [ApiController]
    [Authorize]
    public class AchatsController : ControllerBase
    {
        private readonly ISender sender;

        public AchatsController(ISender sender)
        {
            this.sender = sender;
        }

        // GET api/achats/modes-paiement : modes proposés à l'achat
        [HttpGet("modes-paiement")]
        public ActionResult<IEnumerable<object>> GetModesPaiement()
        {
            return Ok(new[]
            {
                new { code = nameof(ModePaiement.CarteBancaire), libelle = "Carte bancaire (en ligne)", enLigne = true, necessitePointDeVente = false },
                new { code = nameof(ModePaiement.PortefeuilleMobile), libelle = "Portefeuille mobile (en ligne)", enLigne = true, necessitePointDeVente = false },
                new { code = nameof(ModePaiement.PointDeVente), libelle = "Réserver et payer au point de vente", enLigne = false, necessitePointDeVente = true }
            });
        }

        // POST api/achats : acheter (paiement en ligne simulé) ou réserver (paiement au point de vente).
        // 409 si le stock est épuisé.
        [HttpPost]
        [Authorize(Roles = AppRoles.Spectateur)]
        public async Task<ActionResult<AchatDto>> Acheter(AchatCreateDto dto)
        {
            var achat = await sender.Send(new AcheterBilletsCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = achat.Id }, achat);
        }

        // GET api/achats/mes-achats : billets achetés / réservés par le spectateur connecté
        [HttpGet("mes-achats")]
        [Authorize(Roles = AppRoles.Spectateur)]
        public async Task<ActionResult<PagedResult<AchatDto>>> GetMesAchats(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetMesAchatsQuery(page, pageSize)));
        }

        // GET api/achats : tous les achats (Admin)
        [HttpGet]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<ActionResult<PagedResult<AchatDto>>> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            return Ok(await sender.Send(new GetAllAchatsQuery(page, pageSize)));
        }

        // GET api/achats/5 : un achat (son propriétaire ou un Admin)
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AchatDto>> GetById(int id)
        {
            return Ok(await sender.Send(new GetAchatByIdQuery(id)));
        }

        // GET api/achats/5/qrcode : image PNG du QR code (son propriétaire ou un Admin)
        [HttpGet("{id:int}/qrcode")]
        [Produces("image/png")]
        public async Task<IActionResult> GetQrCode(int id)
        {
            var png = await sender.Send(new GetQrCodeAchatQuery(id));
            return File(png, "image/png");
        }

        // DELETE api/achats/5 : annuler un achat / une réservation et remettre les billets en vente
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Annuler(int id)
        {
            await sender.Send(new AnnulerAchatCommand(id));
            return NoContent();
        }

        // POST api/achats/confirmer-paiement : l'agent du point de vente scanne le QR de la réservation et encaisse (Admin)
        [HttpPost("confirmer-paiement")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<ActionResult<AchatDto>> ConfirmerPaiement(QrScanDto dto)
        {
            return Ok(await sender.Send(new ConfirmerPaiementCommand(dto.Code)));
        }

        // POST api/achats/scanner : contrôle à l'entrée ; le QR d'un billet payé n'est accepté qu'une fois (Admin)
        [HttpPost("scanner")]
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<ActionResult<AchatDto>> Scanner(QrScanDto dto)
        {
            return Ok(await sender.Send(new ScannerBilletCommand(dto.Code)));
        }
    }
}
