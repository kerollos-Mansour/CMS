using Clinical_Management_System.Data;
using Clinical_Management_System.Models.DB_Entities;
using Clinical_Management_System.Utitlity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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
