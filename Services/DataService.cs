using AutoLeasing.Models;
using Newtonsoft.Json;

namespace AutoLeasing.Services
{
    /// <summary>
    /// Сервіс для роботи з даними (збереження у JSON файлах)
    /// </summary>
    public class DataService
    {
        private readonly string _dataPath;
        private readonly string _carsFile;
        private readonly string _clientsFile;
        private readonly string _contractsFile;
        
        private List<Car> _cars;
        private List<Client> _clients;
        private List<LeaseContract> _contracts;
        
        public DataService(IWebHostEnvironment env)
        {
            _dataPath = Path.Combine(env.ContentRootPath, "Data");
            _carsFile = Path.Combine(_dataPath, "cars.json");
            _clientsFile = Path.Combine(_dataPath, "clients.json");
            _contractsFile = Path.Combine(_dataPath, "contracts.json");
            
            if (!Directory.Exists(_dataPath))
                Directory.CreateDirectory(_dataPath);
            
            LoadData();
        }
        
        private void LoadData()
        {
            _cars = LoadFromFile<List<Car>>(_carsFile) ?? InitializeCars();
            _clients = LoadFromFile<List<Client>>(_clientsFile) ?? InitializeClients();
            _contracts = LoadFromFile<List<LeaseContract>>(_contractsFile) ?? new List<LeaseContract>();
        }
        
        private T? LoadFromFile<T>(string path)
        {
            if (!File.Exists(path)) return default;
            var json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<T>(json);
        }
        
        private void SaveToFile<T>(string path, T data)
        {
            var json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(path, json);
        }
        
        #region Cars
        
        public List<Car> GetAllCars() => _cars;
        
        public List<Car> GetAvailableCars() => _cars.Where(c => c.IsAvailable).ToList();
        
        public Car? GetCarById(int id) => _cars.FirstOrDefault(c => c.Id == id);
        
        public List<Car> SearchCars(string? searchTerm, string? fuelType, string? transmission, 
            decimal? minPrice, decimal? maxPrice, bool onlyAvailable)
        {
            var query = _cars.AsQueryable();
            
            if (onlyAvailable)
                query = query.Where(c => c.IsAvailable);
            
            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(c => 
                    c.Brand.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    c.Model.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            
            if (!string.IsNullOrEmpty(fuelType))
                query = query.Where(c => c.FuelType == fuelType);
            
            if (!string.IsNullOrEmpty(transmission))
                query = query.Where(c => c.Transmission == transmission);
            
            if (minPrice.HasValue)
                query = query.Where(c => c.Price >= minPrice.Value);
            
            if (maxPrice.HasValue)
                query = query.Where(c => c.Price <= maxPrice.Value);
            
            return query.ToList();
        }
        
        public void AddCar(Car car)
        {
            car.Id = _cars.Any() ? _cars.Max(c => c.Id) + 1 : 1;
            _cars.Add(car);
            SaveToFile(_carsFile, _cars);
        }
        
        public void UpdateCar(Car car)
        {
            var index = _cars.FindIndex(c => c.Id == car.Id);
            if (index >= 0)
            {
                _cars[index] = car;
                SaveToFile(_carsFile, _cars);
            }
        }
        
        public void DeleteCar(int id)
        {
            _cars.RemoveAll(c => c.Id == id);
            SaveToFile(_carsFile, _cars);
        }
        
        #endregion
        
        #region Clients
        
        public List<Client> GetAllClients() => _clients;
        
        public Client? GetClientById(int id) => _clients.FirstOrDefault(c => c.Id == id);
        
        public Client? GetClientByEmail(string email) => 
            _clients.FirstOrDefault(c => c.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        
        public void AddClient(Client client)
        {
            client.Id = _clients.Any() ? _clients.Max(c => c.Id) + 1 : 1;
            client.RegistrationDate = DateTime.Now;
            _clients.Add(client);
            SaveToFile(_clientsFile, _clients);
        }
        
        public void UpdateClient(Client client)
        {
            var index = _clients.FindIndex(c => c.Id == client.Id);
            if (index >= 0)
            {
                _clients[index] = client;
                SaveToFile(_clientsFile, _clients);
            }
        }
        
        public void DeleteClient(int id)
        {
            _clients.RemoveAll(c => c.Id == id);
            SaveToFile(_clientsFile, _clients);
        }
        
        #endregion
        
        #region Contracts
        
        public List<LeaseContract> GetAllContracts()
        {
            foreach (var contract in _contracts)
            {
                contract.Client = GetClientById(contract.ClientId);
                contract.Car = GetCarById(contract.CarId);
            }
            return _contracts;
        }
        
        public List<LeaseContract> GetActiveContracts() => 
            GetAllContracts().Where(c => c.Status == "Active").ToList();
        
        public LeaseContract? GetContractById(int id)
        {
            var contract = _contracts.FirstOrDefault(c => c.Id == id);
            if (contract != null)
            {
                contract.Client = GetClientById(contract.ClientId);
                contract.Car = GetCarById(contract.CarId);
            }
            return contract;
        }
        
        public List<LeaseContract> GetContractsByClient(int clientId) =>
            GetAllContracts().Where(c => c.ClientId == clientId).ToList();
        
        public void AddContract(LeaseContract contract)
        {
            contract.Id = _contracts.Any() ? _contracts.Max(c => c.Id) + 1 : 1;
            contract.CreatedDate = DateTime.Now;
            contract.TotalAmount = contract.CalculateTotalAmount();
            _contracts.Add(contract);
            
            // Позначити авто як недоступне
            var car = GetCarById(contract.CarId);
            if (car != null)
            {
                car.IsAvailable = false;
                UpdateCar(car);
            }
            
            SaveToFile(_contractsFile, _contracts);
        }
        
        public void UpdateContract(LeaseContract contract)
        {
            var index = _contracts.FindIndex(c => c.Id == contract.Id);
            if (index >= 0)
            {
                _contracts[index] = contract;
                SaveToFile(_contractsFile, _contracts);
            }
        }
        
        public void CancelContract(int id)
        {
            var contract = _contracts.FirstOrDefault(c => c.Id == id);
            if (contract != null)
            {
                contract.Status = "Cancelled";
                
                // Повернути авто в доступні
                var car = GetCarById(contract.CarId);
                if (car != null)
                {
                    car.IsAvailable = true;
                    UpdateCar(car);
                }
                
                SaveToFile(_contractsFile, _contracts);
            }
        }
        
        #endregion
        
        #region Statistics
        
        public StatisticsViewModel GetStatistics()
        {
            var contracts = GetAllContracts();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            
            return new StatisticsViewModel
            {
                TotalRevenue = contracts.Where(c => c.Status != "Cancelled").Sum(c => c.TotalAmount),
                ContractsThisMonth = contracts.Count(c => 
                    c.CreatedDate.Month == currentMonth && c.CreatedDate.Year == currentYear),
                AverageContractValue = contracts.Any() ? 
                    contracts.Where(c => c.Status != "Cancelled").Average(c => c.TotalAmount) : 0,
                MostPopularBrand = _cars.GroupBy(c => c.Brand)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault()?.Key ?? "N/A",
                MonthlyStatistics = GetMonthlyStats()
            };
        }
        
        private List<MonthlyStats> GetMonthlyStats()
        {
            return _contracts
                .Where(c => c.Status != "Cancelled")
                .GroupBy(c => new { c.CreatedDate.Year, c.CreatedDate.Month })
                .OrderByDescending(g => g.Key.Year).ThenByDescending(g => g.Key.Month)
                .Take(6)
                .Select(g => new MonthlyStats
                {
                    Month = $"{g.Key.Month:00}/{g.Key.Year}",
                    ContractsCount = g.Count(),
                    Revenue = g.Sum(c => c.TotalAmount)
                })
                .ToList();
        }
        
        #endregion
        
        #region Initial Data
        
        private List<Car> InitializeCars()
        {
            var cars = new List<Car>
            {
                new Car { Id = 1, Brand = "Toyota", Model = "Camry", Year = 2023, Price = 35000, 
                    Mileage = 15000, FuelType = "Petrol", Transmission = "Automatic", Doors = 4, 
                    Persons = 5, LuggageSize = "Big", SafetyRating = "High", MaintenanceCost = 1200,
                    Description = "Надійний седан бізнес-класу з відмінною економічністю" },
                    
                new Car { Id = 2, Brand = "BMW", Model = "X5", Year = 2022, Price = 65000, 
                    Mileage = 25000, FuelType = "Diesel", Transmission = "Automatic", Doors = 5, 
                    Persons = 5, LuggageSize = "Big", SafetyRating = "High", MaintenanceCost = 2500,
                    Description = "Преміальний позашляховик з потужним двигуном" },
                    
                new Car { Id = 3, Brand = "Volkswagen", Model = "Golf", Year = 2023, Price = 28000, 
                    Mileage = 10000, FuelType = "Petrol", Transmission = "Manual", Doors = 5, 
                    Persons = 5, LuggageSize = "Medium", SafetyRating = "High", MaintenanceCost = 900,
                    Description = "Компактний та економічний хетчбек" },
                    
                new Car { Id = 4, Brand = "Tesla", Model = "Model 3", Year = 2023, Price = 45000, 
                    Mileage = 8000, FuelType = "Electric", Transmission = "Automatic", Doors = 4, 
                    Persons = 5, LuggageSize = "Medium", SafetyRating = "High", MaintenanceCost = 400,
                    Description = "Інноваційний електромобіль з автопілотом" },
                    
                new Car { Id = 5, Brand = "Mercedes-Benz", Model = "E-Class", Year = 2022, Price = 55000, 
                    Mileage = 30000, FuelType = "Hybrid", Transmission = "Automatic", Doors = 4, 
                    Persons = 5, LuggageSize = "Big", SafetyRating = "High", MaintenanceCost = 2200,
                    Description = "Елегантний седан преміум-класу" },
                    
                new Car { Id = 6, Brand = "Honda", Model = "CR-V", Year = 2023, Price = 32000, 
                    Mileage = 12000, FuelType = "Petrol", Transmission = "Automatic", Doors = 5, 
                    Persons = 5, LuggageSize = "Big", SafetyRating = "High", MaintenanceCost = 1000,
                    Description = "Практичний та надійний кросовер" },
                    
                new Car { Id = 7, Brand = "Audi", Model = "A4", Year = 2022, Price = 42000, 
                    Mileage = 20000, FuelType = "Diesel", Transmission = "Automatic", Doors = 4, 
                    Persons = 5, LuggageSize = "Medium", SafetyRating = "High", MaintenanceCost = 1800,
                    Description = "Спортивний седан з повним приводом" },
                    
                new Car { Id = 8, Brand = "Hyundai", Model = "Tucson", Year = 2023, Price = 30000, 
                    Mileage = 5000, FuelType = "Hybrid", Transmission = "Automatic", Doors = 5, 
                    Persons = 5, LuggageSize = "Medium", SafetyRating = "Medium", MaintenanceCost = 800,
                    Description = "Сучасний гібридний кросовер" },
                    
                new Car { Id = 9, Brand = "Ford", Model = "Focus", Year = 2021, Price = 22000, 
                    Mileage = 35000, FuelType = "Petrol", Transmission = "Manual", Doors = 5, 
                    Persons = 5, LuggageSize = "Medium", SafetyRating = "Medium", MaintenanceCost = 700,
                    Description = "Доступний сімейний автомобіль" },
                    
                new Car { Id = 10, Brand = "Kia", Model = "Sportage", Year = 2023, Price = 33000, 
                    Mileage = 8000, FuelType = "Diesel", Transmission = "Automatic", Doors = 5, 
                    Persons = 5, LuggageSize = "Big", SafetyRating = "High", MaintenanceCost = 900,
                    Description = "Стильний кросовер з великим багажником" }
            };
            
            SaveToFile(_carsFile, cars);
            return cars;
        }
        
        private List<Client> InitializeClients()
        {
            var clients = new List<Client>
            {
                new Client { Id = 1, FirstName = "Олександр", LastName = "Петренко", 
                    Email = "petrenko@email.com", Phone = "+380501234567", 
                    Address = "м. Київ, вул. Хрещатик, 1", DateOfBirth = new DateTime(1985, 5, 15),
                    DriverLicenseNumber = "AAA123456", DriverLicenseIssueDate = new DateTime(2005, 6, 20),
                    MonthlyIncome = 50000, EmploymentStatus = "Employed" },
                    
                new Client { Id = 2, FirstName = "Марія", LastName = "Коваленко", 
                    Email = "kovalenko@email.com", Phone = "+380672345678", 
                    Address = "м. Львів, вул. Шевченка, 25", DateOfBirth = new DateTime(1990, 8, 22),
                    DriverLicenseNumber = "BBB234567", DriverLicenseIssueDate = new DateTime(2010, 3, 15),
                    MonthlyIncome = 45000, EmploymentStatus = "Self-Employed" },
                    
                new Client { Id = 3, FirstName = "Іван", LastName = "Сидоренко", 
                    Email = "sydorenko@email.com", Phone = "+380933456789", 
                    Address = "м. Одеса, вул. Дерибасівська, 10", DateOfBirth = new DateTime(1978, 12, 3),
                    DriverLicenseNumber = "CCC345678", DriverLicenseIssueDate = new DateTime(1998, 9, 10),
                    MonthlyIncome = 75000, EmploymentStatus = "Employed" },
                    
                new Client { Id = 4, FirstName = "Анна", LastName = "Мельник", 
                    Email = "melnyk@email.com", Phone = "+380504567890", 
                    Address = "м. Харків, пр. Науки, 50", DateOfBirth = new DateTime(1995, 3, 28),
                    DriverLicenseNumber = "DDD456789", DriverLicenseIssueDate = new DateTime(2015, 7, 5),
                    MonthlyIncome = 35000, EmploymentStatus = "Employed" },
                    
                new Client { Id = 5, FirstName = "Дмитро", LastName = "Бондаренко", 
                    Email = "bondarenko@email.com", Phone = "+380675678901", 
                    Address = "м. Дніпро, вул. Центральна, 100", DateOfBirth = new DateTime(1982, 7, 10),
                    DriverLicenseNumber = "EEE567890", DriverLicenseIssueDate = new DateTime(2002, 11, 25),
                    MonthlyIncome = 60000, EmploymentStatus = "Self-Employed" }
            };
            
            SaveToFile(_clientsFile, clients);
            return clients;
        }
        
        #endregion
    }
}
