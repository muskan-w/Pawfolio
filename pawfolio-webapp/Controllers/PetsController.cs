using pawfolio_webapp.Data;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims; // to get the current logged in user
using pawfolio_webapp.Models;
using System.Linq; // for sorting queries (LINQ)
using System.Text;
using Microsoft.AspNetCore.Authorization; // Restrict access to logged in users
using Microsoft.EntityFrameworkCore;


//TO DO
//Add .docx and .pdf file download options for pet profile
//Add ability to download pet profile with image included
//Add ability to download pet profile with vet information included

namespace pawfolio_webapp.Controllers
{
    [Authorize] // Restrict access to logged in users
    public class PetsController : Controller
    {
        private const int MaxPictureSize = 5 * 1024 * 1024;
        private readonly ApplicationDbContext _context;

        // constructor with dependency
        public PetsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET
        public IActionResult Index()
        {
            // get the current logged in user
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            // fetch list of pets that belong to this user 
            var pets = _context.Pets
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.Name)
                .ToList();

            return View(pets);
        }

        [HttpGet]
        public async Task<IActionResult> Profile(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var pet = await _context.Pets
                .Include(currentPet => currentPet.VetPetRelationships)
                    .ThenInclude(relationship => relationship.Vet)
                .Include(currentPet => currentPet.WeightHistory
                    .OrderByDescending(weightHistory => weightHistory.EnteredAtUtc)
                    .Take(5))
                .FirstOrDefaultAsync(currentPet => currentPet.Id == id && currentPet.UserId == userId);
            return pet == null ? NotFound() : View(pet);
        }

        [HttpGet]
        public IActionResult AddVeterinary(int id)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            ViewData["VeterinaryProfessionals"] = GetApprovedVeterinaryProfessionals();
            return View(new VetPetRelationship
            {
                PetId = pet.Id,
                Pet = pet
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVeterinary(int id, VetPetRelationship model)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            model.PetId = pet.Id;
            model.Pet = pet;

            if (!Enum.IsDefined(model.RelationshipType) || !Enum.IsDefined(model.AccessLevel))
            {
                ModelState.AddModelError(string.Empty, "Select valid relationship settings.");
            }
            var vet = await ApprovedVeterinaryProfessionalsQuery()
                .FirstOrDefaultAsync(user => user.Id == model.VetId);

            var existingRelationship = vet == null
                ? null
                : await _context.VetPetRelationships
                    .Where(relationship =>
                        relationship.PetId == pet.Id &&
                        relationship.VetId == vet.Id)
                    .OrderBy(relationship => relationship.Status == Status.Revoked)
                    .FirstOrDefaultAsync();

            if (vet == null)
            {
                ModelState.AddModelError(nameof(model.VetId), "Select an approved veterinary professional.");
            }
            else if (existingRelationship?.Status != Status.Revoked && existingRelationship != null)
            {
                ModelState.AddModelError(nameof(model.VetId), "This veterinary professional is already connected to the pet.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["VeterinaryProfessionals"] = GetApprovedVeterinaryProfessionals();
                return View(model);
            }

            if (existingRelationship != null)
            {
                // Reuse a revoked row so the unique (PetId, VetId) constraint
                // is respected even when the filtered-index migration is not
                // yet applied to the current database.
                existingRelationship.RelationshipType = model.RelationshipType;
                existingRelationship.AccessLevel = model.AccessLevel;
                existingRelationship.RelationshipSince = DateTime.UtcNow;
                existingRelationship.Status = Status.Active;
            }
            else
            {
                _context.VetPetRelationships.Add(new VetPetRelationship
                {
                    PetId = pet.Id,
                    VetId = vet!.Id,
                    RelationshipType = model.RelationshipType,
                    AccessLevel = model.AccessLevel,
                    Status = Status.Active
                });
            }

            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = $"{vet.FirstName} {vet.LastName} was added as a veterinary professional.";
            return RedirectToAction(nameof(Profile), new { id = pet.Id });
        }

        [HttpGet]
        public async Task<IActionResult> EditVeterinary(int id, int relationshipId)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            var relationship = await _context.VetPetRelationships
                .Include(currentRelationship => currentRelationship.Vet)
                .FirstOrDefaultAsync(currentRelationship =>
                    currentRelationship.Id == relationshipId &&
                    currentRelationship.PetId == pet.Id &&
                    currentRelationship.Status != Status.Revoked);

            if (relationship == null)
            {
                return NotFound();
            }

            relationship.Pet = pet;
            return View(relationship);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVeterinary(
            int id,
            int relationshipId,
            RelationshipType relationshipType,
            AccessLevel accessLevel)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            if (!Enum.IsDefined(relationshipType) || !Enum.IsDefined(accessLevel))
            {
                ModelState.AddModelError(string.Empty, "Select valid relationship settings.");
            }

            var relationship = await _context.VetPetRelationships
                .Include(currentRelationship => currentRelationship.Vet)
                .FirstOrDefaultAsync(currentRelationship =>
                    currentRelationship.Id == relationshipId &&
                    currentRelationship.PetId == pet.Id &&
                    currentRelationship.Status != Status.Revoked);

            if (relationship == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                relationship.Pet = pet;
                return View(relationship);
            }

            relationship.RelationshipType = relationshipType;
            relationship.AccessLevel = accessLevel;
            await _context.SaveChangesAsync();

            TempData["ProfileMessage"] = "Veterinary access settings were updated.";
            return RedirectToAction(nameof(Profile), new { id = pet.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeVeterinaryAccess(int id, int relationshipId)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            var relationship = await _context.VetPetRelationships
                .FirstOrDefaultAsync(currentRelationship =>
                    currentRelationship.Id == relationshipId && currentRelationship.PetId == pet.Id);

            if (relationship == null)
            {
                return NotFound();
            }

            relationship.Status = Status.Revoked;
            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = "Veterinary access was revoked.";
            return RedirectToAction(nameof(Profile), new { id = pet.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPicture(int id, IFormFile? picture)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            if (picture == null || picture.Length == 0)
            {
                TempData["ProfileError"] = "Choose an image to upload.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            if (picture.Length > MaxPictureSize)
            {
                TempData["ProfileError"] = "The image must be 5 MB or smaller.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            using var memoryStream = new MemoryStream();
            await picture.CopyToAsync(memoryStream);
            var imageData = memoryStream.ToArray();
            var contentType = GetImageContentType(imageData);

            if (contentType == null)
            {
                TempData["ProfileError"] = "Upload a valid PNG, JPEG, GIF, or WebP image.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            pet.ImageData = imageData;
            pet.ImageContentType = contentType;
            await _context.SaveChangesAsync();

            TempData["ProfileMessage"] = "Profile picture updated.";
            return RedirectToAction(nameof(Profile), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCareInfo(int id, string section, string? value, string? unit)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            if (value?.Length > 1000)
            {
                TempData["ProfileError"] = "Care information must be 1,000 characters or fewer.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            var careInfo = value?.Trim();
            if (string.IsNullOrEmpty(careInfo))
            {
                careInfo = null;
            }

            switch (section)
            {
                case "weight":
                    if (!double.TryParse(careInfo, out var weight) || weight <= 0 || !Enum.TryParse<Pet.WeightUnitSelection>(unit, true, out var selectedUnit))
                    {
                        TempData["ProfileError"] = "Enter a positive weight and select a valid unit.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.Weight = weight;
                    pet.WeightUnit = selectedUnit.ToString();
                    _context.PetWeightHistory.Add(new PetWeightHistory
                    {
                        PetId = pet.Id,
                        Weight = weight,
                        WeightUnit = pet.WeightUnit,
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "food":
                    pet.Food = careInfo;
                    break;
                case "medication":
                    pet.Medication = careInfo;
                    break;
                case "vaccination":
                    pet.Vaccination = careInfo;
                    break;
                default:
                    return BadRequest();
            }

            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = "Care information saved.";
            return RedirectToAction(nameof(Profile), new { id });
        }

        [HttpGet]
        public IActionResult DownloadProfile(int id)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            var contents = string.Join(Environment.NewLine,
                $"Name: {pet.Name}",
                $"Species: {pet.Species}",
                $"Breed: {pet.Breed}",
                $"Age: {pet.Age}",
                $"Gender: {pet.Gender}",
                $"Weight: {pet.Weight?.ToString("F1") ?? "Not provided"} {pet.WeightUnit ?? ""}",
                $"Food: {pet.Food ?? "Not provided"}",
                $"Medication: {pet.Medication ?? "Not provided"}",
                $"Vaccination: {pet.Vaccination ?? "Not provided"}");
            var fileName = string.Concat(pet.Name.Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = $"pet-{pet.Id}";
            }

            return File(Encoding.UTF8.GetBytes(contents), "text/plain", $"{fileName}-profile.txt");
        }

        private Pet? FindOwnedPet(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return string.IsNullOrEmpty(userId)
                ? null
                : _context.Pets.FirstOrDefault(pet => pet.Id == id && pet.UserId == userId);
        }

        private IQueryable<User> ApprovedVeterinaryProfessionalsQuery()
        {
            return _context.Users
                .Where(user => _context.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id &&
                    _context.Roles.Any(role =>
                        role.Id == userRole.RoleId &&
                        role.Name == "VeterinaryProfessional")))
                .Where(user => user.VetInfo != null && user.VetInfo.ApprovalStatus == "Approved");
        }

        private List<VeterinaryOption> GetApprovedVeterinaryProfessionals()
        {
            return ApprovedVeterinaryProfessionalsQuery()
                .OrderBy(user => user.LastName)
                .ThenBy(user => user.FirstName)
                .Select(user => new VeterinaryOption
                {
                    Id = user.Id,
                    DisplayName = user.FirstName + " " + user.LastName,
                    ClinicName = user.VetInfo!.ClinicName
                })
                .ToList();
        }

        private static string? GetImageContentType(byte[] data)
        {
            if (data.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            {
                return "image/png";
            }

            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            {
                return "image/jpeg";
            }

            if (data.AsSpan().StartsWith("GIF87a"u8) || data.AsSpan().StartsWith("GIF89a"u8))
            {
                return "image/gif";
            }

            if (data.Length >= 12 && data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            {
                return "image/webp";
            }

            return null;
        }

        // GET
        public IActionResult Create()
        {
            return View();
        }

        // POST
        [HttpPost]
        public IActionResult Create(Models.Pet pet)
        {
            if (!ModelState.IsValid)
            {
                return View(pet);
            }

            // connect the pet to the current logged in user
            pet.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier); // auto generated 

            // save to db
            _context.Pets.Add(pet);
            _context.SaveChanges();

            // refresh list
            return RedirectToAction("Index");
        }

        // GET
        public IActionResult Edit(int id)
        {
            // find pet by id
            var pet = _context.Pets.Find(id);

            // if invalid id
            if (pet == null)
            {
                return NotFound();
            }

            // show view but make sure the pet belongs to the current logged in user
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (pet.UserId != userId)
            {
                return Forbid(); // return 403 Forbidden if the pet does not belong to the user
            }

            return View(pet);
        }

        // POST
        [HttpPost]
        public IActionResult Edit(int id, Pet pet)
        {
            if (id != pet.Id)
            {
                return BadRequest();
            }

            // find the existing pet in the database
            var existingPet = _context.Pets.Find(id);

            if (existingPet == null)
            {
                return NotFound();
            }

            // check if the pet belongs to the current logged in user
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (existingPet.UserId != userId)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(pet);
            }

            // now update the existing pet's properties with the new values
            existingPet.Name = pet.Name;
            existingPet.Breed = pet.Breed;
            existingPet.Age = pet.Age;
            existingPet.Gender = pet.Gender;
            existingPet.Species = pet.Species;


            // save to db
            _context.SaveChanges();

            // refresh list
            return RedirectToAction("Index");
        }

        // GET
        public IActionResult Delete(int id)
        {
            // find pet by id
            var pet = _context.Pets.Find(id);

            // if invalid id
            if (pet == null)
            {
                return NotFound();
            }

            // make sure this pet belongs to the logged in user 
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (pet.UserId != userId)
            {
                return Forbid(); // return 403 Forbidden if the pet does not belong to the user
            }

            // delete
            _context.Pets.Remove(pet);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}
