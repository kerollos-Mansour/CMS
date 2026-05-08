using Clinical_Management_System.Data;
using Clinical_Management_System.DbInitializer;
using Clinical_Management_System.Models;
using Clinical_Management_System.Models.DB_Entities;
using Clinical_Management_System.Utitlity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clinical_Management_System.DBInitializer
{
    public class DBInitializer : IDBInitializer
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public DBInitializer(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        public void Initialize()
        {
            try
            {
                if (_context.Database.GetPendingMigrations().Count() > 0)
                {
                    _context.Database.Migrate();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error applying migrations: {ex.Message}");
                return;
            }

            // 1. Create roles if they don't exist
            if (!_roleManager.RoleExistsAsync(Sd.Role_Admin).GetAwaiter().GetResult())
            {
                _roleManager.CreateAsync(new IdentityRole(Sd.Role_Admin)).GetAwaiter().GetResult();
                _roleManager.CreateAsync(new IdentityRole(Sd.Role_Doctor)).GetAwaiter().GetResult();
                _roleManager.CreateAsync(new IdentityRole(Sd.Role_Patient)).GetAwaiter().GetResult();
            }

            // 2. Seed Admin
            if (_userManager.FindByEmailAsync("admin@clinicflow.com").GetAwaiter().GetResult() == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = "admin@clinicflow.com",
                    Email = "admin@clinicflow.com",
                    FirstName = "System",
                    LastName = "Administrator",
                    PhoneNumber = "01000000000",
                    StreetName = "Main Admin St",
                    Government = "Cairo",
                    City = "Maadi",
                    NationalId = "11111111111111",
                    BuildingNum = 1,
                    Floor = 1
                };
                _userManager.CreateAsync(admin, "Pass123#").GetAwaiter().GetResult();
                _userManager.AddToRoleAsync(admin, Sd.Role_Admin).GetAwaiter().GetResult();
            }

            // 3. Seed Specializations
            var requiredSpecs = new[] { "Cardiology", "Pediatrics", "Dermatology", "Neurology" };
            foreach (var specName in requiredSpecs)
            {
                if (!_context.Specializations.Any(s => s.SpecializationName == specName))
                {
                    _context.Specializations.Add(new Specialization { SpecializationName = specName });
                }
            }
            _context.SaveChanges();

            // 4. Seed Doctors, Clinics, and Schedules
            var doctorsList = new List<Doctor>();
            var doctorData = new[] { 
                (Email: "doctor1@clinic.com", First: "Ahmed", Last: "Zaki", Spec: "Cardiology"), 
                (Email: "doctor2@clinic.com", First: "Mona", Last: "Salem", Spec: "Pediatrics"), 
                (Email: "doctor3@clinic.com", First: "Omar", Last: "Khattab", Spec: "Neurology") 
            };

            foreach (var data in doctorData)
            {
                var existingDoc = (Doctor)_userManager.FindByEmailAsync(data.Email).GetAwaiter().GetResult();
                if (existingDoc == null)
                {
                    var spec = _context.Specializations.FirstOrDefault(s => s.SpecializationName == data.Spec);
                    if (spec == null) continue; // Safety check
                    var doctor = new Doctor
                    {
                        UserName = data.Email,
                        Email = data.Email,
                        FirstName = data.First,
                        LastName = data.Last,
                        PhoneNumber = "0123456789",
                        StreetName = "Medical District",
                        Government = "Cairo",
                        City = "Maadi",
                        NationalId = "2900101000000" + (doctorsList.Count + 1),
                        BuildingNum = 10,
                        Floor = 2,
                        SpecializationId = spec.SpecializationId
                    };

                    var result = _userManager.CreateAsync(doctor, "Pass123#").GetAwaiter().GetResult();
                    if (result.Succeeded)
                    {
                        _userManager.AddToRoleAsync(doctor, Sd.Role_Doctor).GetAwaiter().GetResult();
                        doctorsList.Add(doctor);

                        // Seed Clinic
                        var clinic = new Clinic
                        {
                            City = "Maadi",
                            Government = "Cairo",
                            StreetName = "Road 9",
                            BuildingNum = 5,
                            Floor = 1,
                            OpenTime = new TimeSpan(9, 0, 0),
                            CloseTime = new TimeSpan(21, 0, 0),
                            DoctorId = doctor.Id
                        };
                        _context.Clinics.Add(clinic);

                        // Seed Schedules
                        for (int d = 1; d <= 3; d++)
                        {
                            _context.Schedule.Add(new Schedule
                            {
                                DoctorId = doctor.Id,
                                AvailableDateTime = DateTime.Today.AddDays(d).AddHours(10),
                                Status = "Available"
                            });
                            _context.Schedule.Add(new Schedule
                            {
                                DoctorId = doctor.Id,
                                AvailableDateTime = DateTime.Today.AddDays(d).AddHours(16),
                                Status = "Available"
                            });
                        }
                    }
                }
                else
                {
                    doctorsList.Add(existingDoc);
                }
            }
            _context.SaveChanges();

            // 5. Seed Patient
            Patient patient;
            var existingPatient = (Patient)_userManager.FindByEmailAsync("patient@clinic.com").GetAwaiter().GetResult();
            if (existingPatient == null)
            {
                patient = new Patient
                {
                    UserName = "patient@clinic.com",
                    Email = "patient@clinic.com",
                    FirstName = "Jane",
                    LastName = "Smith",
                    PhoneNumber = "01122334455",
                    StreetName = "Hope St",
                    Government = "Giza",
                    City = "October",
                    NationalId = "29505051234567",
                    BuildingNum = 20,
                    Floor = 5
                };
                var result = _userManager.CreateAsync(patient, "Pass123#").GetAwaiter().GetResult();
                if (result.Succeeded)
                {
                    _userManager.AddToRoleAsync(patient, Sd.Role_Patient).GetAwaiter().GetResult();
                    
                    // Seed Allergy and Chronic Disease
                    _context.Allergies.Add(new Allergy { Name = "Penicillin", PatientId = patient.Id });
                    _context.ChronicDiseases.Add(new ChronicDisease { Name = "Diabetes", PatientId = patient.Id });
                }
            }
            else
            {
                patient = existingPatient;
            }
            _context.SaveChanges();

            // 6. Seed a completed Appointment and Prescription
            if (!_context.Appointments.Any(a => a.PatientId == patient.Id))
            {
                var doctor = doctorsList.First();
                var clinic = _context.Clinics.First(c => c.DoctorId == doctor.Id);
                var schedule = _context.Schedule.First(s => s.DoctorId == doctor.Id);

                var appointment = new Appointment
                {
                    Type = "Checkup",
                    Reason = "Annual routine check",
                    Notes = "Patient is doing fine",
                    Status = "Completed",
                    DoctorId = doctor.Id,
                    PatientId = patient.Id,
                    ClinicId = clinic.ClinicId,
                    ScheduleId = schedule.Id,
                    CreatedBy = "System"
                };
                _context.Appointments.Add(appointment);
                _context.SaveChanges();

                // Seed Prescription for this appointment
                var prescription = new Prescription
                {
                    DiagnosisName = "General Fatigue",
                    DateTime = DateTime.Now,
                    AppointmentId = appointment.AppointementId
                };
                _context.Prescriptions.Add(prescription);
                _context.SaveChanges();

                // Seed Medicines for this prescription
                _context.Medicines.AddRange(new List<Medicine>
                {
                    new Medicine { 
                        MedicineName = "Panadol", 
                        Dose = "500mg", 
                        Duration = "3 days", 
                        Repeat = 3, 
                        PrescriptionId = prescription.PrescriptionId 
                    },
                    new Medicine { 
                        MedicineName = "Vitamin C", 
                        Dose = "1000mg", 
                        Duration = "7 days", 
                        Repeat = 1, 
                        PrescriptionId = prescription.PrescriptionId 
                    }
                });
                _context.SaveChanges();
            }
        }
    }
}