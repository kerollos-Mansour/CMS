using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Clinical_Management_System.Data;
using Clinical_Management_System.Models.DB_Entities;
using Clinical_Management_System.ViewModel;
using System.Security.Claims;

namespace Clinical_Management_System.Controllers
{
	public class PrescriptionsController : Controller
	{
		private readonly ApplicationDbContext _context;

		public PrescriptionsController(ApplicationDbContext context)
		{
			_context = context;
		}

		public async Task<IActionResult> Index()
		{
			var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
			
			var prescriptions = _context.Prescriptions
				.Include(p => p.Appointment)
					.ThenInclude(d => d.Doctor)
				.Where(p => p.Appointment != null && 
						   (p.Appointment.PatientId == userId || p.Appointment.DoctorId == userId));
			
			return View(await prescriptions.ToListAsync());
		}

		public async Task<IActionResult> Details(int? id)
		{
			if (id == null)
			{
				return NotFound();
			}

			var prescription = await _context.Prescriptions
				.Include(p => p.Appointment).ThenInclude(a => a.Doctor)
				.Include(p => p.Appointment).ThenInclude(a => a.Patient)
				.Include(p => p.Medicines)
				.FirstOrDefaultAsync(m => m.PrescriptionId == id);
			if (prescription == null)
			{
				return NotFound();
			}

			return View(prescription);
		}

		public IActionResult Create(int? appointmentId)
		{
			var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
			var takenAppointmentIds = _context.Prescriptions.Select(p => p.AppointmentId).ToList();
			
			var query = _context.Appointments
				.Include(a => a.Patient)
				.Where(a => a.DoctorId == userId);

			// If we have a specific appointmentId, we want to make sure it's in the list even if it was "taken"
			if (appointmentId.HasValue)
			{
				query = query.Where(a => !takenAppointmentIds.Contains(a.AppointementId) || a.AppointementId == appointmentId.Value);
			}
			else
			{
				query = query.Where(a => !takenAppointmentIds.Contains(a.AppointementId));
			}

			PrescriptionVM prescriptionVM = new()
			{
				Appointments = query.Select(a => new SelectListItem
					{
						Value = a.AppointementId.ToString(),
						Text = $"{a.Patient.FirstName} {a.Patient.LastName} - {a.Reason}"
					}).ToList(),
				DateTime = DateTime.Now,
				AppointmentId = appointmentId ?? 0
			};

			return View(prescriptionVM);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create(PrescriptionVM prescriptionVM)
		{
			if (ModelState.IsValid)
			{
				var prescription = new Prescription
				{
					PrescriptionId = prescriptionVM.PrescriptionId,
					AppointmentId = prescriptionVM.AppointmentId.Value,
					DateTime = prescriptionVM.DateTime,
					DiagnosisName = prescriptionVM.DiagnosisName,
				};

				_context.Add(prescription);
				await _context.SaveChangesAsync();
				return RedirectToAction(nameof(Details), new { id = prescription.PrescriptionId });
			}

			var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
			var takenAppointmentIds = await _context.Prescriptions
				.Select(p => p.AppointmentId)
				.ToListAsync();

			prescriptionVM.Appointments = await _context.Appointments
				.Include(a => a.Patient)
				.Where(a => a.DoctorId == userId && !takenAppointmentIds.Contains(a.AppointementId))
				.Select(a => new SelectListItem
				{
					Value = a.AppointementId.ToString(),
					Text = $"{a.Patient.FirstName} {a.Patient.LastName} - {a.Reason}"
				}).ToListAsync();

			return View(prescriptionVM);
		}



		public async Task<IActionResult> Edit(int? id)
		{

			if (id == null)
			{
				return NotFound();
			}
			var prescription = await _context.Prescriptions.FindAsync(id);
			if (prescription == null)
			{
				return NotFound();
			}
			var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
			var takenAppointmentIds = _context.Prescriptions
				.Where(p => p.PrescriptionId != id) // Exclude current prescription when editing
				.Select(p => p.AppointmentId)
				.ToList();

			PrescriptionVM prescriptionVM = new()
			{
				PrescriptionId = prescription.PrescriptionId,
				DiagnosisName = prescription.DiagnosisName,
				DateTime = prescription.DateTime,
				AppointmentId = prescription.AppointmentId,
				Appointments = _context.Appointments
					.Include(a => a.Patient)
					.Where(a => a.DoctorId == userId && (!takenAppointmentIds.Contains(a.AppointementId) || a.AppointementId == prescription.AppointmentId))
					.Select(a => new SelectListItem
					{
						Value = a.AppointementId.ToString(),
						Text = $"{a.Patient.FirstName} {a.Patient.LastName} - {a.Reason}"
					}).ToList(),
			};

			return View(prescriptionVM);

		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(int id, PrescriptionVM prescriptionVM)
		{
			if (id != prescriptionVM.PrescriptionId)
			{
				return NotFound();
			}

			if (ModelState.IsValid)
			{
				try
				{
					var prescription = await _context.Prescriptions.FindAsync(id);
					if (prescription == null)
					{
						return NotFound();
					}

					prescription.AppointmentId = prescriptionVM.AppointmentId.Value;
					prescription.DateTime = prescriptionVM.DateTime;
					prescription.DiagnosisName = prescriptionVM.DiagnosisName;

					_context.Update(prescription); 
					await _context.SaveChangesAsync(); 
				}
				catch (DbUpdateConcurrencyException)
				{
					if (!PrescriptionExists(prescriptionVM.PrescriptionId))
					{
						return NotFound();
					}
					else
					{
						throw;
					}
				}
				return RedirectToAction(nameof(Index));
			}

			var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
			var takenAppointmentIds = _context.Prescriptions
				.Where(p => p.PrescriptionId != id)
				.Select(p => p.AppointmentId)
				.ToList();

			prescriptionVM.Appointments = _context.Appointments
				.Include(a => a.Patient)
				.Where(a => a.DoctorId == userId && (!takenAppointmentIds.Contains(a.AppointementId) || a.AppointementId == prescriptionVM.AppointmentId))
				.Select(a => new SelectListItem
				{
					Value = a.AppointementId.ToString(),
					Text = $"{a.Patient.FirstName} {a.Patient.LastName} - {a.Reason}"
				}).ToList();

			return View(prescriptionVM);
		}


		// GET: Prescriptions/Delete/5
		public async Task<IActionResult> Delete(int? id)
		{
			if (id == null)
			{
				return NotFound();
			}

			var prescription = await _context.Prescriptions
				.Include(p => p.Appointment)
				.FirstOrDefaultAsync(m => m.PrescriptionId == id);
			if (prescription == null)
			{
				return NotFound();
			}

			return View(prescription);
		}

		// POST: Prescriptions/Delete/5
		[HttpPost, ActionName("Delete")]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> DeleteConfirmed(int id)
		{
			var prescription = await _context.Prescriptions.FindAsync(id);
			if (prescription != null)
			{
				_context.Prescriptions.Remove(prescription);
			}

			await _context.SaveChangesAsync();
			return RedirectToAction(nameof(Index));
		}

		private bool PrescriptionExists(int id)
		{
			return _context.Prescriptions.Any(e => e.PrescriptionId == id);
		}
	}
}
