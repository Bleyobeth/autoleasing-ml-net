namespace AutoLeasing.Models
{
    /// <summary>
    /// Модель договору лізингу
    /// </summary>
    public class LeaseContract
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int CarId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal MonthlyPayment { get; set; }
        public decimal DownPayment { get; set; } // Початковий внесок
        public int LeasePeriodMonths { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Active"; // Active, Completed, Cancelled
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public string? Notes { get; set; }
        
        // Навігаційні властивості (заповнюються вручну)
        public Client? Client { get; set; }
        public Car? Car { get; set; }
        
        // Розрахунок загальної вартості
        public decimal CalculateTotalAmount()
        {
            return DownPayment + (MonthlyPayment * LeasePeriodMonths);
        }
        
        // Перевірка активності договору
        public bool IsActive => Status == "Active" && DateTime.Now >= StartDate && DateTime.Now <= EndDate;
        
        // Залишок днів до закінчення
        public int DaysRemaining => IsActive ? (int)(EndDate - DateTime.Now).TotalDays : 0;
    }
}
