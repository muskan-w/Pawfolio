using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using pawfolio_webapp.Data;
using pawfolio_webapp.Models;

namespace pawfolio_webapp.Controllers
{
    [Authorize(Roles = "VeterinaryProfessional")]
    public class VeterinaryProfessionalsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinaryProfessionalsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var vetInfo = string.IsNullOrEmpty(userId)
                ? null
                : await _context.VetInfos.FindAsync(userId);

            if (vetInfo?.ApprovalStatus != "Approved")
            {
                return RedirectToPage("/Account/Auth/PendingApproval", new { area = "Identity" });
            }

            var relationships = await _context.VetPetRelationships
                .AsNoTracking()
                .Include(relationship => relationship.Pet)
                .Where(relationship => relationship.VetId == userId && relationship.Status == Status.Active)
                .OrderBy(relationship => relationship.Pet.Name)
                .ToListAsync();

            return View(relationships);
        }
    }
}
