namespace AutoLeasing.Models
{
    /// <summary>
    /// Модель автомобіля для лізингу
    /// </summary>
    public class Car
    {
        public int Id { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int Year { get; set; }
        public decimal Price { get; set; }
        public int Mileage { get; set; }
        public string FuelType { get; set; } = string.Empty; // Petrol, Diesel, Electric, Hybrid
        public string Transmission { get; set; } = string.Empty; // Manual, Automatic
        public int Doors { get; set; }
        public int Persons { get; set; } // Кількість місць
        public string LuggageSize { get; set; } = string.Empty; // Small, Medium, Big
        public string SafetyRating { get; set; } = string.Empty; // Low, Medium, High
        public decimal MaintenanceCost { get; set; } // Вартість обслуговування на рік
        public string ImageUrl { get; set; } = "/images/car-default.png";
        public bool IsAvailable { get; set; } = true;
        public string Description { get; set; } = string.Empty;
        
        // Для ML оцінки
        public string? EvaluationResult { get; set; }
        public float? EvaluationScore { get; set; }
    }
}
