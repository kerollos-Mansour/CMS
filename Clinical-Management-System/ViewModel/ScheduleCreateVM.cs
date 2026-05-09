using System.ComponentModel.DataAnnotations;

namespace Clinical_Management_System.ViewModel
{
    public class ScheduleCreateVM
    {
        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; } = DateTime.Today;

        [Required]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0); // 9:00 AM

        [Required]
        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(14, 0, 0); // 2:00 PM

        [Required]
        [Range(5, 120)]
        [Display(Name = "Consultation Duration (Minutes)")]
        public int DurationMinutes { get; set; } = 15;
    }
}
