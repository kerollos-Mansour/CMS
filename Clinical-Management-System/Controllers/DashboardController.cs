using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Clinical_Management_System.Data;
using Clinical_Management_System.Utitlity;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace Clinical_Management_System.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (User.IsInRole(Sd.Role_Doctor))
            {
                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);

                // Doctor Stats
                var appointments = await _context.Appointments
                    .Where(a => a.DoctorId == userId)
                    .Include(a => a.Patient)
                    .Include(a => a.Schedule)
                    .ToListAsync();

                var todayAppointments = appointments
                    .Where(a => a.Schedule != null && a.Schedule.AvailableDateTime >= today && a.Schedule.AvailableDateTime < tomorrow)
                    .OrderBy(a => a.Schedule.AvailableDateTime)
                    .ToList();

                ViewBag.TotalPatients = appointments.Select(a => a.PatientId).Distinct().Count();
                ViewBag.TodayAppointmentsCount = todayAppointments.Count;
                
                var completedAppointmentIds = appointments.Where(a => a.Status == "Completed").Select(a => a.AppointementId).ToList();
                var existingPrescriptionApptIds = await _context.Prescriptions
                    .Where(p => p.AppointmentId != null && completedAppointmentIds.Contains((int)p.AppointmentId))
                    .Select(p => p.AppointmentId)
                    .ToListAsync();
                ViewBag.PendingPrescriptions = completedAppointmentIds.Count - existingPrescriptionApptIds.Count;
                
                // Chart data: Last 7 days appointments
                var last7Days = Enumerable.Range(0, 7).Select(i => today.AddDays(-6 + i)).ToList();
                var chartLabels = last7Days.Select(d => d.ToString("ddd")).ToList();
                var chartData = last7Days.Select(d => appointments.Count(a => a.Schedule != null && a.Schedule.AvailableDateTime.Date == d)).ToList();

                ViewBag.ChartLabels = chartLabels;
                ViewBag.ChartData = chartData;

                var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Id == userId);
                ViewBag.CurrentFee = doctor?.ConsultationFee ?? 0;

                return View("DoctorDashboard", todayAppointments.Take(5).ToList());
            }
            else if (User.IsInRole(Sd.Role_Patient))
            {
                // Patient Stats
                var appointments = await _context.Appointments
                    .Where(a => a.PatientId == userId)
                    .Include(a => a.Doctor)
                    .ThenInclude(d => d.Specialization)
                    .Include(a => a.Schedule)
                    .OrderBy(a => a.Schedule.AvailableDateTime)
                    .ToListAsync();

                var upcoming = appointments.FirstOrDefault(a => a.Schedule != null && a.Schedule.AvailableDateTime >= DateTime.Now && a.Status != "Cancelled");
                
                var totalPrescriptions = await _context.Prescriptions.CountAsync(p => p.Appointment.PatientId == userId);
                var totalDocuments = await _context.Documents.CountAsync(d => d.PatientId == userId);

                ViewBag.UpcomingAppointment = upcoming;
                ViewBag.TotalPrescriptions = totalPrescriptions;
                ViewBag.TotalDocuments = totalDocuments;
                ViewBag.TotalVisits = appointments.Count(a => a.Status == "Completed");

                return View("PatientDashboard", appointments.Take(5).ToList());
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize(Roles = Sd.Role_Doctor)]
        public async Task<IActionResult> UpdateFee(decimal newFee)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Id == userId);
            
            if (doctor != null)
            {
                doctor.ConsultationFee = newFee >= 0 ? newFee : 0;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Consultation fee updated successfully!";
            }
            
            return RedirectToAction("Index");
        }
    }
}
