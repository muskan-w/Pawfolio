using pawfolio_webapp.Data;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims; // to get the current logged in user
using pawfolio_webapp.Models;
using System.Linq; // for sorting queries (LINQ)
using System.Text;
using System.Security.Cryptography;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization; // Restrict access to logged in users
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using WordDocument = DocumentFormat.OpenXml.Wordprocessing.Document;
using RelationshipType = pawfolio_webapp.Models.RelationshipType;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;


namespace pawfolio_webapp.Controllers
{
    [Authorize] // Restrict access to logged in users
    public class PetsController : Controller
    {
        private const int MaxPictureSize = 5 * 1024 * 1024;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        // constructor with dependency
        public PetsController(
            ApplicationDbContext context,
            UserManager<User> userManager,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _context = context;
            _userManager = userManager;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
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
                .Include(currentPet => currentPet.CareHistory
                    .OrderByDescending(careHistory => careHistory.EnteredAtUtc))
                .Include(currentPet => currentPet.Comments
                    .OrderByDescending(comment => comment.CreatedAtUtc))
                    .ThenInclude(comment => comment.Author)
                .FirstOrDefaultAsync(currentPet => currentPet.Id == id);

            if (pet == null)
            {
                return NotFound();
            }

            return await CanAccessPetAsync(pet, userId)
                ? View(pet)
                : Forbid();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string? content)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var pet = await _context.Pets.FindAsync(id);
            if (pet == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("VeterinaryProfessional") || string.IsNullOrEmpty(userId) || !await HasActiveVeterinaryAccessAsync(id, userId))
            {
                return Forbid();
            }

            var commentText = content?.Trim();
            if (string.IsNullOrWhiteSpace(commentText) || commentText.Length > 4000)
            {
                TempData["ProfileError"] = "Enter a comment of 4,000 characters or fewer.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            _context.PetComments.Add(new PetComment
            {
                PetId = pet.Id,
                AuthorId = userId,
                Content = commentText,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            var owner = await _userManager.FindByIdAsync(pet.UserId ?? string.Empty);
            if (owner?.Email is not null)
            {
                await SendEmailAsync(
                    owner.Email,
                    $"New comment on {pet.Name}'s Pawfolio profile",
                    $"A veterinary professional added a new comment to {pet.Name}'s profile.");
            }

            TempData["ProfileMessage"] = "Comment added.";
            return RedirectToAction(nameof(Profile), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id, int commentId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var comment = await _context.PetComments
                .Include(currentComment => currentComment.Pet)
                .FirstOrDefaultAsync(currentComment => currentComment.Id == commentId && currentComment.PetId == id);

            if (comment == null)
            {
                return NotFound();
            }

            var isOwner = comment.Pet.UserId == userId;
            var isAuthor = comment.AuthorId == userId;
            if (!isOwner && !isAuthor)
            {
                return Forbid();
            }

            _context.PetComments.Remove(comment);
            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = "Comment deleted.";
            return RedirectToAction(nameof(Profile), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InviteVeterinary(int id, string? email)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            var normalizedEmail = email?.Trim();
            if (!new EmailAddressAttribute().IsValid(normalizedEmail))
            {
                TempData["ProfileError"] = "Enter a valid veterinary professional email address.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            var existingVet = await ApprovedVeterinaryProfessionalsQuery()
                .FirstOrDefaultAsync(user => user.Email == normalizedEmail);
            if (existingVet != null)
            {
                TempData["ProfileError"] = "This approved veterinary professional is already in Pawfolio. Use Add Veterinary instead.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            var token = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            var inviteLink = Url.PageLink(
                "/Account/Auth/Register",
                values: new { area = "Identity", email = normalizedEmail },
                protocol: Request.Scheme);

            if (!await SendEmailAsync(
                    normalizedEmail!,
                    $"Invitation to join Pawfolio for {pet.Name}",
                    $"You have been invited to join Pawfolio as a veterinary professional for {pet.Name}. Register here: {inviteLink}"))
            {
                TempData["ProfileError"] = "The invitation could not be sent. Check the email configuration and try again.";
                return RedirectToAction(nameof(Profile), new { id });
            }

            _context.VeterinaryInvites.Add(new VeterinaryInvite
            {
                PetId = pet.Id,
                InvitedByUserId = pet.UserId!,
                Email = normalizedEmail!,
                Token = token,
                ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
            });
            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = "Veterinary invitation sent.";
            return RedirectToAction(nameof(Profile), new { id });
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
        public async Task<IActionResult> SaveCareInfo(
            int id,
            string section,
            string? value,
            string? unit,
            string? frequency,
            DateTime? startDate,
            DateTime? diagnosisDate,
            bool? wasTreated,
            string? treatmentMedication,
            DateTime? administrationDate,
            DateTime? nextVaccinationDate,
            string? dosageFrequency,
            string? reason,
            string? foodType,
            string? amount,
            string? feedFrequency)
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            if (value?.Length > 2000)
            {
                TempData["ProfileError"] = "Care information must be 2,000 characters or fewer.";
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
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.Weight,
                        Value = weight.ToString(),
                        Unit = pet.WeightUnit,
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "food":
                    if (string.IsNullOrEmpty(careInfo) || foodType is not ("Wet" or "Dry") || string.IsNullOrWhiteSpace(amount) || string.IsNullOrWhiteSpace(feedFrequency))
                    {
                        TempData["ProfileError"] = "Enter the food name, type, amount with unit, and frequency.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.Food = careInfo;
                    pet.FoodType = foodType.Trim();
                    pet.FoodAmount = amount.Trim();
                    pet.FeedFrequency = feedFrequency.Trim();
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.Food,
                        Value = careInfo,
                        FoodType = pet.FoodType,
                        FoodAmount = pet.FoodAmount,
                        FeedFrequency = pet.FeedFrequency,
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "allergies":
                    if (string.IsNullOrEmpty(careInfo))
                    {
                        TempData["ProfileError"] = "Enter allergy information before saving.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.Allergies = careInfo;
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.Allergies,
                        Value = careInfo,
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "medication":
                    if (string.IsNullOrEmpty(careInfo) || !startDate.HasValue || string.IsNullOrWhiteSpace(dosageFrequency) || string.IsNullOrWhiteSpace(reason))
                    {
                        TempData["ProfileError"] = "Enter the medication, start date, dosage/frequency, and reason.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.Medication = careInfo;
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.Medication,
                        Value = careInfo,
                        StartDateUtc = startDate.Value.ToUniversalTime(),
                        DosageFrequency = dosageFrequency.Trim(),
                        Reason = reason.Trim(),
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "vaccination":
                    if (string.IsNullOrEmpty(careInfo) || !administrationDate.HasValue)
                    {
                        TempData["ProfileError"] = "Enter the vaccination and administration date.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.Vaccination = careInfo;
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.Vaccination,
                        Value = careInfo,
                        AdministrationDateUtc = administrationDate.Value.ToUniversalTime(),
                        NextVaccinationDateUtc = nextVaccinationDate?.ToUniversalTime(),
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "symptoms":
                    if (string.IsNullOrEmpty(careInfo) || !startDate.HasValue || string.IsNullOrWhiteSpace(frequency))
                    {
                        TempData["ProfileError"] = "Enter the symptom, start date, and frequency.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.SymptomTracker = careInfo;
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.SymptomTracker,
                        Value = careInfo,
                        StartDateUtc = startDate.Value.ToUniversalTime(),
                        Frequency = frequency.Trim(),
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                case "previousillnesses":
                    if (string.IsNullOrEmpty(careInfo) || !diagnosisDate.HasValue || !wasTreated.HasValue || (wasTreated.Value && string.IsNullOrWhiteSpace(treatmentMedication)))
                    {
                        TempData["ProfileError"] = "Enter the illness, diagnosis date, treatment status, and treatment medication when applicable.";
                        return RedirectToAction(nameof(Profile), new { id });
                    }

                    pet.PreviousIllnesses = careInfo;
                    _context.PetCareHistory.Add(new PetCareHistory
                    {
                        PetId = pet.Id,
                        Category = CareCategory.PreviousIllnesses,
                        Value = careInfo,
                        DiagnosisDateUtc = diagnosisDate.Value.ToUniversalTime(),
                        WasTreated = wasTreated,
                        TreatmentMedication = treatmentMedication?.Trim(),
                        EnteredAtUtc = DateTime.UtcNow
                    });
                    break;
                default:
                    return BadRequest();
            }

            await _context.SaveChangesAsync();
            TempData["ProfileMessage"] = "Care information saved.";
            return RedirectToAction(nameof(Profile), new { id });
        }

        [HttpGet]
        public IActionResult DownloadProfile(int id, string format = "txt")
        {
            var pet = FindOwnedPet(id);
            if (pet == null)
            {
                return NotFound();
            }

            var medicationDosageFrequency = _context.PetCareHistory
                .Where(history =>
                    history.PetId == pet.Id &&
                    history.Category == CareCategory.Medication)
                .OrderByDescending(history => history.EnteredAtUtc)
                .Select(history => history.DosageFrequency)
                .FirstOrDefault();

            var profileLines = new[]
            {
                $"Name: {pet.Name}",
                $"Species: {pet.Species}",
                $"Breed: {pet.Breed}",
                $"Age: {pet.Age}",
                $"Gender: {pet.Gender}",
                $"Weight: {pet.Weight?.ToString("F1") ?? "Not provided"} {pet.WeightUnit ?? ""}",
                $"Food: {pet.Food ?? "Not provided"} {pet.FoodAmount ?? ""} {pet.FeedFrequency ?? ""}",
                $"Medication: {pet.Medication ?? "Not provided"} {medicationDosageFrequency ?? "Not provided"}",
                $"Vaccination: {pet.Vaccination ?? "Not provided"}",
                $"Allergies: {pet.Allergies ?? "Not provided"}",
                $"Symptom Tracker: {pet.SymptomTracker ?? "Not provided"}",
                $"Previous Illnesses: {pet.PreviousIllnesses ?? "Not provided"}",
                $"Primary Vet Clinic: {pet.PrimaryVet ?? "Not provided"}",
                $"Clinic Contact Number: {pet.ClinicContactNumber ?? "Not provided"}"

            };
            var fileName = string.Concat(pet.Name.Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = $"pet-{pet.Id}";
            }

            switch (format.Trim().ToLowerInvariant())
            {
                case "txt":
                    return File(
                        Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, profileLines)),
                        "text/plain",
                        $"{fileName}-profile.txt");
                case "pdf":
                    return File(CreatePdf(profileLines), "application/pdf", $"{fileName}-profile.pdf");
                case "docx":
                    return File(
                        CreateDocx(profileLines),
                        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        $"{fileName}-profile.docx");
                default:
                    return BadRequest("The requested profile format is not supported.");
            }
        }

        private static byte[] CreatePdf(IEnumerable<string> profileLines)
        {
            return QuestPDF.Fluent.Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Margin(40);
                    page.Header().Text("Pet Profile").FontSize(20).Bold();
                    page.Content().Column(column =>
                    {
                        foreach (var line in profileLines)
                        {
                            column.Item().Text(line);
                        }
                    });
                    page.Footer().AlignCenter().Text(text => text.CurrentPageNumber());
                });
            }).GeneratePdf();
        }

        private static byte[] CreateDocx(IEnumerable<string> profileLines)
        {
            using var stream = new MemoryStream();
            using (var document = WordprocessingDocument.Create(
                stream,
                global::DocumentFormat.OpenXml.WordprocessingDocumentType.Document,
                true))
            {
                var mainPart = document.AddMainDocumentPart();
                var body = new Body();
                body.AppendChild(new Paragraph(
                    new Run(new Text("Pet Profile")))
                {
                    ParagraphProperties = new ParagraphProperties(
                        new ParagraphStyleId { Val = "Title" })
                });

                foreach (var line in profileLines)
                {
                    body.AppendChild(new Paragraph(new Run(new Text(line))));
                }

                mainPart.Document = new WordDocument(body);
                mainPart.Document.Save();
            }

            return stream.ToArray();
        }

        private Pet? FindOwnedPet(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return string.IsNullOrEmpty(userId)
                ? null
                : _context.Pets.FirstOrDefault(pet => pet.Id == id && pet.UserId == userId);
        }

        private async Task<bool> CanAccessPetAsync(Pet pet, string? userId)
        {
            return !string.IsNullOrEmpty(userId) &&
                (pet.UserId == userId || await HasActiveVeterinaryAccessAsync(pet.Id, userId));
        }

        private Task<bool> HasActiveVeterinaryAccessAsync(int petId, string userId)
        {
            return _context.VetPetRelationships.AnyAsync(relationship =>
                relationship.PetId == petId &&
                relationship.VetId == userId &&
                relationship.Status == Status.Active);
        }

        private async Task<bool> SendEmailAsync(string recipientEmail, string subject, string message)
        {
            var apiKey = _configuration["Smtp2Go:ApiKey"]?.Trim();
            var senderEmail = _configuration["Smtp2Go:SenderEmail"]?.Trim();
            if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(senderEmail))
            {
                return false;
            }

            var payload = new
            {
                api_key = apiKey,
                sender = senderEmail,
                to = new[] { recipientEmail },
                subject,
                text_body = message,
                html_body = $"<html><body><p>{System.Net.WebUtility.HtmlEncode(message)}</p></body></html>"
            };

            try
            {
                var httpClient = _httpClientFactory.CreateClient("Smtp2Go");
                using var response = await httpClient.PostAsJsonAsync("v3/email/send", payload);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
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
