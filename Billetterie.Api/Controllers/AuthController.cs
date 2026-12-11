using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Billetterie.Application.Interfaces;
using Billetterie.Application.Common;
using Billetterie.Infrastructure.Repositories;
using Billetterie.Infrastructure.Services;
using Billetterie.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ISpectateurRepository spectateurRepository;
        private readonly ITokenService tokenService;
        private readonly IUnitOfWork unitOfWork;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            ISpectateurRepository spectateurRepository,
            ITokenService tokenService,
            IUnitOfWork unitOfWork)
        {
            this.userManager = userManager;
            this.spectateurRepository = spectateurRepository;
            this.tokenService = tokenService;
            this.unitOfWork = unitOfWork;
        }

        // POST api/auth/register : crée le compte Identity, le rôle Spectateur et la fiche Spectateur
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                PhoneNumber = dto.Telephone,
                Nom = dto.Nom,
                Prenom = dto.Prenom
            };

            var result = await userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded) return IdentityErrors(result);

            await userManager.AddToRoleAsync(user, AppRoles.Spectateur);

            try
            {
                await spectateurRepository.AddAsync(new Spectateur
                {
                    Nom = dto.Nom,
                    Prenom = dto.Prenom,
                    Email = dto.Email,
                    Telephone = dto.Telephone,
                    UserId = user.Id
                });
                await unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // On annule la création du compte pour ne pas laisser un compte sans fiche spectateur
                await userManager.DeleteAsync(user);
                ModelState.AddModelError(nameof(dto.Email), "Un spectateur existe déjà avec cet email.");
                return ValidationProblem(ModelState);
            }

            var roles = await userManager.GetRolesAsync(user);
            return StatusCode(StatusCodes.Status201Created, BuildResponse(user, roles));
        }

        // POST api/auth/login : retourne un token JWT contenant les rôles
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            var user = await userManager.FindByEmailAsync(dto.Email);
            if (user == null || !await userManager.CheckPasswordAsync(user, dto.Password))
            {
                return Problem(
                    detail: "Email ou mot de passe incorrect.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var roles = await userManager.GetRolesAsync(user);
            return Ok(BuildResponse(user, roles));
        }

        private AuthResponseDto BuildResponse(ApplicationUser user, IList<string> roles)
        {
            var (token, expiresAt) = tokenService.CreateToken(user, roles);
            return new AuthResponseDto
            {
                Token = token,
                ExpiresAt = expiresAt,
                Email = user.Email ?? string.Empty,
                NomComplet = $"{user.Prenom} {user.Nom}".Trim(),
                Roles = roles.ToList()
            };
        }

        private ActionResult IdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }
            return ValidationProblem(ModelState);
        }
    }
}
