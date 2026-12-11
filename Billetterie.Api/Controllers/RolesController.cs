using System.Security.Claims;
using Billetterie.Application.DTOs;
using Billetterie.Domain.Models;
using Billetterie.Infrastructure.Persistence;
using Billetterie.Application.Interfaces;
using Billetterie.Application.Common;
using Billetterie.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Api.Controllers
{
    [Route("api/roles")]
    [ApiController]
    [Authorize(Roles = AppRoles.Admin)]
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<IdentityRole> roleManager;
        private readonly UserManager<ApplicationUser> userManager;

        public RolesController(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            this.roleManager = roleManager;
            this.userManager = userManager;
        }

        // GET api/roles : lister les rôles
        [HttpGet]
        public async Task<ActionResult<List<RoleDto>>> GetRoles()
        {
            var roles = await roleManager.Roles
                .OrderBy(r => r.Name)
                .Select(r => new RoleDto { Name = r.Name! })
                .ToListAsync();

            return Ok(roles);
        }

        // POST api/roles : créer un rôle
        [HttpPost]
        public async Task<ActionResult<RoleDto>> CreateRole(RoleCreateDto dto)
        {
            if (await roleManager.RoleExistsAsync(dto.Name))
            {
                return Problem(
                    detail: "Ce rôle existe déjà.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var result = await roleManager.CreateAsync(new IdentityRole(dto.Name));
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }
                return ValidationProblem(ModelState);
            }

            return Created($"api/roles/{dto.Name}", new RoleDto { Name = dto.Name });
        }

        // PUT api/roles/Organisateur : renommer un rôle (les rôles Admin et Spectateur sont protégés)
        [HttpPut("{name}")]
        public async Task<IActionResult> RenameRole(string name, RoleCreateDto dto)
        {
            if (name == AppRoles.Admin || name == AppRoles.Spectateur)
            {
                return Problem(
                    detail: "Les rôles Admin et Spectateur ne peuvent pas être modifiés.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var role = await roleManager.FindByNameAsync(name);
            if (role == null) return NotFound(new ProblemDetails { Detail = "Rôle introuvable.", Status = 404 });

            if (dto.Name == AppRoles.Admin || dto.Name == AppRoles.Spectateur
                || (!string.Equals(dto.Name, name, StringComparison.OrdinalIgnoreCase) && await roleManager.RoleExistsAsync(dto.Name)))
            {
                return Problem(
                    detail: "Un rôle portant ce nom existe déjà.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            await roleManager.SetRoleNameAsync(role, dto.Name);
            var result = await roleManager.UpdateAsync(role);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }
                return ValidationProblem(ModelState);
            }

            return NoContent();
        }

        // DELETE api/roles/Organisateur : supprimer un rôle non utilisé
        [HttpDelete("{name}")]
        public async Task<IActionResult> DeleteRole(string name)
        {
            if (name == AppRoles.Admin || name == AppRoles.Spectateur)
            {
                return Problem(
                    detail: "Les rôles Admin et Spectateur ne peuvent pas être supprimés.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var role = await roleManager.FindByNameAsync(name);
            if (role == null) return NotFound(new ProblemDetails { Detail = "Rôle introuvable.", Status = 404 });

            var utilisateurs = await userManager.GetUsersInRoleAsync(name);
            if (utilisateurs.Count > 0)
            {
                return Problem(
                    detail: $"Ce rôle est attribué à {utilisateurs.Count} utilisateur(s) : retirez-le d'abord.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var result = await roleManager.DeleteAsync(role);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return NoContent();
        }

        // POST api/roles/assign : attribuer un rôle à un utilisateur
        [HttpPost("assign")]
        public async Task<IActionResult> AssignRole(UserRoleDto dto)
        {
            var user = await userManager.FindByEmailAsync(dto.Email);
            if (user == null) return NotFound(new ProblemDetails { Detail = "Utilisateur introuvable.", Status = 404 });

            if (!await roleManager.RoleExistsAsync(dto.Role))
                return NotFound(new ProblemDetails { Detail = "Rôle introuvable.", Status = 404 });

            if (await userManager.IsInRoleAsync(user, dto.Role))
            {
                return Problem(
                    detail: "L'utilisateur possède déjà ce rôle.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var result = await userManager.AddToRoleAsync(user, dto.Role);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return NoContent();
        }

        // POST api/roles/remove : retirer un rôle à un utilisateur
        [HttpPost("remove")]
        public async Task<IActionResult> RemoveRole(UserRoleDto dto)
        {
            var user = await userManager.FindByEmailAsync(dto.Email);
            if (user == null) return NotFound(new ProblemDetails { Detail = "Utilisateur introuvable.", Status = 404 });

            if (!await userManager.IsInRoleAsync(user, dto.Role))
            {
                return Problem(
                    detail: "L'utilisateur ne possède pas ce rôle.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            // Sécurité : un admin ne peut pas se retirer son propre rôle Admin
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (dto.Role == AppRoles.Admin && user.Id == currentUserId)
            {
                return Problem(
                    detail: "Vous ne pouvez pas retirer votre propre rôle Admin.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var result = await userManager.RemoveFromRoleAsync(user, dto.Role);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return NoContent();
        }

        // GET api/roles/users : utilisateurs et leurs rôles (paginé)
        [HttpGet("users")]
        public async Task<ActionResult<PagedResult<UserDto>>> GetUsers(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize)
        {
            var result = await userManager.Users
                .OrderBy(u => u.Email)
                .ToPagedResultAsync(page, pageSize);

            var items = new List<UserDto>();
            foreach (var user in result.Items)
            {
                items.Add(new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    Nom = user.Nom,
                    Prenom = user.Prenom,
                    Roles = (await userManager.GetRolesAsync(user)).ToList()
                });
            }

            return Ok(new PagedResult<UserDto>
            {
                Items = items,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            });
        }
    }
}