using AutoMapper;
using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Billetterie.Application.Interfaces;
using Billetterie.Application.Common;
using Billetterie.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/artistes")]
    [ApiController]
    public class ArtistesController : ControllerBase
    {
        private readonly IArtisteRepository artisteRepository;
        private readonly IMapper mapper;
        private readonly IUnitOfWork unitOfWork;
        private readonly IWebHostEnvironment env;

        public ArtistesController(IArtisteRepository artisteRepository, IMapper mapper, IUnitOfWork unitOfWork, IWebHostEnvironment env)
        {
            this.artisteRepository = artisteRepository;
            this.mapper = mapper;
            this.unitOfWork = unitOfWork;
            this.env = env;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<ArtisteDto>>> Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            var result = await artisteRepository.GetPagedAsync(page, pageSize);
            return Ok(result.ConvertItems<ArtisteDto>(items => mapper.Map<List<ArtisteDto>>(items)));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ArtisteDto>> GetById(int id)
        {
            var artiste = await artisteRepository.GetByIdAsync(id);
            if (artiste == null) return NotFound();

            return Ok(mapper.Map<ArtisteDto>(artiste));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<ActionResult<ArtisteDto>> Create(ArtisteCreateDto dto)
        {
            var artiste = mapper.Map<Artiste>(dto);
            await artisteRepository.AddAsync(artiste);
            await unitOfWork.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = artiste.Id }, mapper.Map<ArtisteDto>(artiste));
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, ArtisteCreateDto dto)
        {
            var artiste = await artisteRepository.GetByIdAsync(id);
            if (artiste == null) return NotFound();

            var ancienneImage = artiste.ImageUrl;
            mapper.Map(dto, artiste);
            await artisteRepository.UpdateAsync(artiste);
            await unitOfWork.SaveChangesAsync();

            // L'ancienne photo n'est plus utilisée : on la supprime du disque
            if (ancienneImage != artiste.ImageUrl) DeleteLocalImage(ancienneImage);

            return NoContent();
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var artiste = await artisteRepository.GetByIdAsync(id);
            if (artiste == null) return NotFound();

            if (await artisteRepository.HasEvenementsAsync(id))
            {
                return Problem(
                    detail: "Cet artiste est lié à des événements : modifiez-les d'abord.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var image = artiste.ImageUrl;
            await artisteRepository.DeleteAsync(id);
            await unitOfWork.SaveChangesAsync();
            DeleteLocalImage(image);

            return NoContent();
        }

        // Supprime une photo envoyée depuis l'application (dossier wwwroot/uploads uniquement)
        private void DeleteLocalImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/")) return;

            var root = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var path = Path.Combine(root, "uploads", Path.GetFileName(imageUrl));
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }
    }
}