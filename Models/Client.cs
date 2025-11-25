namespace AutoLeasing.Models
{
    /// <summary>
    /// Модель клієнта автолізингу
    /// </summary>
    public class Client
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string DriverLicenseNumber { get; set; } = string.Empty;
        public DateTime DriverLicenseIssueDate { get; set; }
        public decimal MonthlyIncome { get; set; }
        public string EmploymentStatus { get; set; } = string.Empty; // Employed, Self-Employed, Unemployed
        public DateTime RegistrationDate { get; set; } = DateTime.Now;
        
        public string FullName => $"{FirstName} {LastName}";
        
        // Розрахунок стажу водія
        public int DrivingExperienceYears => (int)((DateTime.Now - DriverLicenseIssueDate).TotalDays / 365);
    }
}
