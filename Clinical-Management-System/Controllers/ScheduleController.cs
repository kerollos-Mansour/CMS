using Clinical_Management_System.Data;
using Clinical_Management_System.Models.DB_Entities;
using Clinical_Management_System.Utitlity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

using Clinical_Management_System.Models.Enums;

namespace Clinical_Management_System.Controllers
{
	[Authorize(Policy = Sd.Role_Doctor)]
	public class ScheduleController : Controller
	{
		private readonly ApplicationDbContext _context;

		public ScheduleController(ApplicationDbContext context)
		{
			_context = context;
		}

		// GET: Schedule
		// GET: Schedule/Index
		public async Task<IActionResult> Index()
		{
			var claimIdentity = User.Identity as ClaimsIdentity;
			var userId = claimIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

			if (userId == null)
			{
				return RedirectToAction("Login", "Account");
			}

			var schedules = await _context.Schedule
				.Where(s => s.DoctorId == userId && s.AvailableDateTime >= DateTime.Now)
				.Include(d => d.Doctor)
				.ToListAsync();

			return View(schedules);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> SmartGenerate()
		{
			var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (userId == null) return Unauthorized();

			var clinics = await _context.Clinics.Where(c => c.DoctorId == userId).ToListAsync();
			if (!clinics.Any())
			{
				TempData["Error"] = "Please setup at least one clinic first.";
				return RedirectToAction(nameof(Index));
			}

			int totalGenerated = 0;
			var startDate = DateTime.Today;
			var endDate = DateTime.Today.AddDays(7); // Default to 1 week for best practice

			for (var date = startDate; date <= endDate; date = date.AddDays(1))
			{
				foreach (var clinic in clinics)
				{
					// Check if clinic works on this specific day of the week
					bool isOpenToday = date.DayOfWeek switch
					{
						DayOfWeek.Saturday => clinic.OperatingDays.HasFlag(WorkingDays.Saturday),
						DayOfWeek.Sunday => clinic.OperatingDays.HasFlag(WorkingDays.Sunday),
						DayOfWeek.Monday => clinic.OperatingDays.HasFlag(WorkingDays.Monday),
						DayOfWeek.Tuesday => clinic.OperatingDays.HasFlag(WorkingDays.Tuesday),
						DayOfWeek.Wednesday => clinic.OperatingDays.HasFlag(WorkingDays.Wednesday),
						DayOfWeek.Thursday => clinic.OperatingDays.HasFlag(WorkingDays.Thursday),
						DayOfWeek.Friday => clinic.OperatingDays.HasFlag(WorkingDays.Friday),
						_ => false
					};

					if (!isOpenToday) continue;

					// Safeguard: Ensure duration is valid and open/close times are logical
					if (clinic.ConsultationDuration <= 0 || clinic.CloseTime <= clinic.OpenTime)
						continue;

					var currentSlotTime = clinic.OpenTime;
					int safetyCounter = 0; // Prevent infinite loops
					
					while (currentSlotTime.Add(TimeSpan.FromMinutes(clinic.ConsultationDuration)) <= clinic.CloseTime && safetyCounter < 100)
					{
						safetyCounter++;
						var slotDateTime = date.Date + currentSlotTime;

						// Don't generate for past times if today
						if (slotDateTime < DateTime.Now)
						{
							currentSlotTime = currentSlotTime.Add(TimeSpan.FromMinutes(clinic.ConsultationDuration));
							continue;
						}

						// Avoid adding duplicate slots
						var exists = await _context.Schedule.AnyAsync(s => s.DoctorId == userId && s.AvailableDateTime == slotDateTime);
						if (!exists)
						{
							_context.Schedule.Add(new Schedule
							{
								DoctorId = userId,
								AvailableDateTime = slotDateTime,
								Status = "Available"
							});
							totalGenerated++;
						}

						currentSlotTime = currentSlotTime.Add(TimeSpan.FromMinutes(clinic.ConsultationDuration));
					}
				}
			}

			if (totalGenerated > 0)
			{
				await _context.SaveChangesAsync();
				TempData["Success"] = $"Smart Schedule: Successfully generated {totalGenerated} new slots for the next 7 days based on your clinic hours.";
			}
			else
			{
				if (clinics.Any(c => c.ConsultationDuration <= 0))
				{
					TempData["Error"] = "Some clinics have a consultation duration of 0. Please go to 'Clinical Management' -> 'Clinics' and update your clinic settings first.";
				}
				else
				{
					TempData["Info"] = "No new slots were needed. Your schedule is already up to date for the next 7 days.";
				}
			}

			return RedirectToAction(nameof(Index));
		}


		// GET: Schedule/Create
		public IActionResult Create()
		{
			return View(new Clinical_Management_System.ViewModel.ScheduleCreateVM());
		}

		// POST: Schedule/Create
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(Clinical_Management_System.ViewModel.ScheduleCreateVM model)
		{
			var claimIdentity = User.Identity as ClaimsIdentity;
			var userId = claimIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

			if (userId == null)
			{
				return Unauthorized();
			}

			if (ModelState.IsValid)
			{
				if (model.EndTime <= model.StartTime)
				{
					ModelState.AddModelError("EndTime", "End Time must be after Start Time.");
					return View(model);
				}

				var currentSlotTime = model.StartTime;
				var generatedSlots = new List<Schedule>();

				while (currentSlotTime.Add(TimeSpan.FromMinutes(model.DurationMinutes)) <= model.EndTime)
				{
					var slotDateTime = model.Date.Date + currentSlotTime;
					
					// Avoid adding duplicate slots
					var exists = await _context.Schedule.AnyAsync(s => s.DoctorId == userId && s.AvailableDateTime == slotDateTime);
					if (!exists)
					{
						generatedSlots.Add(new Schedule
						{
							DoctorId = userId,
							AvailableDateTime = slotDateTime,
							Status = "Available"
						});
					}

					currentSlotTime = currentSlotTime.Add(TimeSpan.FromMinutes(model.DurationMinutes));
				}

				if (generatedSlots.Any())
				{
					await _context.Schedule.AddRangeAsync(generatedSlots);
					await _context.SaveChangesAsync();
					TempData["Success"] = $"Successfully created {generatedSlots.Count} new available slots.";
				}
				else
				{
					TempData["Warning"] = "No slots were created. They might already exist for this time period.";
				}

				return RedirectToAction(nameof(Index));
			}
			return View(model);
		}

		// GET: Schedule/Edit/5
		public async Task<IActionResult> Edit(int id)
		{
			var schedule = await _context.Schedule.FindAsync(id);
			if (schedule == null)
			{
				return NotFound();
			}
			return View(schedule);
		}

		// POST: Schedule/Edit/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(int id, Schedule schedule)
		{
			if (id != schedule.Id)
			{
				return NotFound();
			}

			var claimIdentity = User.Identity as ClaimsIdentity;
			var userId = claimIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

			// Check if the user is authenticated and set the DoctorId
			if (userId != null)
			{
				schedule.DoctorId = userId;
			}

			if (ModelState.IsValid)
			{
				try
				{
					_context.Schedule.Update(schedule);
					await _context.SaveChangesAsync();
				}
				catch (DbUpdateConcurrencyException)
				{
					if (!ScheduleExists(schedule.Id))
					{
						return NotFound();
					}
					throw;
				}
				return RedirectToAction(nameof(Index));
			}
			return View(schedule);
		}


		// GET: Schedule/Delete/5
		public async Task<IActionResult> Delete(int id)
		{
			var schedule = await _context.Schedule
										  .Include(s => s.Doctor)
										  .FirstOrDefaultAsync(m => m.Id == id);
			if (schedule == null)
			{
				return NotFound();
			}
			return View(schedule);
		}

		// POST: Schedule/Delete/5
		[HttpPost, ActionName("Delete")]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteConfirmed(int id)
		{
			var schedule = await _context.Schedule.FindAsync(id);
			if (schedule != null)
			{
				_context.Schedule.Remove(schedule);
				await _context.SaveChangesAsync();
			}
			return RedirectToAction(nameof(Index));
		}

		private bool ScheduleExists(int id)
		{
			return _context.Schedule.Any(e => e.Id == id);
		}
		[HttpGet]
		public IActionResult GetSchedulesByClinic(int clinicId)
		{
			var doctorId = _context.Clinics
				.Where(c => c.ClinicId == clinicId)
				.Select(c => c.DoctorId).FirstOrDefault();

			if (doctorId == null)
			{
				return Json(new { success = false, message = "Doctor not found for the selected clinic." });
			}
			var schedules = _context.Schedule
			.Where(s => s.DoctorId == doctorId && s.AvailableDateTime >= DateTime.Now)
			.Select(s => new
			{
				s.Id,
				AvailableDateTime = s.AvailableDateTime.ToString("yyyy-MM-dd HH:mm")
			}).ToList();
			return Json(schedules);

		}
	}
}
