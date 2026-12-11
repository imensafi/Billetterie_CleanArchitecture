using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Controllers
{
    [Route("api/uploads")]
    [ApiController]
    [Authorize(Roles = AppRoles.Admin)]
    public class UploadsController : ControllerBase
    {
        private const long MaxBytes = 3 * 1024 * 1024; // 3 Mo
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IWebHostEnvironment env;

        public UploadsController(IWebHostEnvironment env)
        {
            this.env = env;
        }

        // POST api/uploads/images : envoie une photo (jpg, png ou webp, 3 Mo maximum)
        [HttpPost("images")]
        [RequestSizeLimit(4 * 1024 * 1024)]
        public async Task<ActionResult<UploadResultDto>> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Erreur("Aucun fichier reçu.");

            if (file.Length > MaxBytes)
                return Erreur("La photo ne doit pas dépasser 3 Mo.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return Erreur("Formats acceptés : JPG, PNG ou WEBP.");

            // On vérifie aussi le contenu réel du fichier, pas seulement son extension
            var entete = new byte[12];
            int lus;
            await using (var lecture = file.OpenReadStream())
            {
                lus = await lecture.ReadAsync(entete, 0, entete.Length);
            }
            if (!SignatureValide(entete, lus, extension))
                return Erreur("Le fichier n'est pas une image valide.");

            var root = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var dossier = Path.Combine(root, "uploads");
            Directory.CreateDirectory(dossier);

            var nom = $"{Guid.NewGuid():N}{extension}";
            await using (var ecriture = System.IO.File.Create(Path.Combine(dossier, nom)))
            {
                await file.CopyToAsync(ecriture);
            }

            return Ok(new UploadResultDto { Url = $"/uploads/{nom}" });
        }

        private ActionResult Erreur(string message)
        {
            ModelState.AddModelError("file", message);
            return ValidationProblem(ModelState);
        }

        private static bool SignatureValide(byte[] h, int longueur, string extension)
        {
            return extension switch
            {
                ".jpg" or ".jpeg" => longueur >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
                ".png" => longueur >= 4 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
                ".webp" => longueur >= 12 && h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                           && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
                _ => false
            };
        }
    }
}