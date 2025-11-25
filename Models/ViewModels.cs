namespace AutoLeasing.Models
{
    /// <summary>
    /// ViewModel для головної сторінки
    /// </summary>
    public class HomeViewModel
    {
        public int TotalCars { get; set; }
        public int AvailableCars { get; set; }
        public int TotalClients { get; set; }
        public int ActiveContracts { get; set; }
        public List<Car> FeaturedCars { get; set; } = new();
        public List<LeaseContract> RecentContracts { get; set; } = new();
    }
    
    /// <summary>
    /// ViewModel для списку автомобілів
    /// </summary>
    public class CarListViewModel
    {
        public List<Car> Cars { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string? FuelTypeFilter { get; set; }
        public string? TransmissionFilter { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool OnlyAvailable { get; set; } = true;
    }
    
    /// <summary>
    /// ViewModel для створення договору
    /// </summary>
    public class CreateContractViewModel
    {
        public int ClientId { get; set; }
        public int CarId { get; set; }
        public DateTime StartDate { get; set; } = DateTime.Now;
        public int LeasePeriodMonths { get; set; } = 12;
        public decimal DownPaymentPercentage { get; set; } = 10;
        public string? Notes { get; set; }
        
        public List<Client> AvailableClients { get; set; } = new();
        public List<Car> AvailableCars { get; set; } = new();
        
        // Розрахункові поля
        public decimal CalculatedMonthlyPayment { get; set; }
        public decimal CalculatedDownPayment { get; set; }
        public decimal CalculatedTotalAmount { get; set; }
    }
    
    /// <summary>
    /// ViewModel для статистики
    /// </summary>
    public class StatisticsViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int ContractsThisMonth { get; set; }
        public decimal AverageContractValue { get; set; }
        public string MostPopularBrand { get; set; } = string.Empty;
        public List<MonthlyStats> MonthlyStatistics { get; set; } = new();
    }
    
    public class MonthlyStats
    {
        public string Month { get; set; } = string.Empty;
        public int ContractsCount { get; set; }
        public decimal Revenue { get; set; }
    }
    
    /// <summary>
    /// Дані сесії користувача
    /// </summary>
    public class UserSession
    {
        public int? CurrentClientId { get; set; }
        public string? CurrentClientName { get; set; }
        public List<int> ViewedCars { get; set; } = new();
        public List<int> FavoriteCars { get; set; } = new();
        public DateTime SessionStart { get; set; } = DateTime.Now;
    }
}
