using Microsoft.AspNetCore.Mvc;
using AutoLeasing.Models;
using AutoLeasing.Services;

namespace AutoLeasing.Controllers
{
    /// <summary>
    /// Контролер для ML оцінки автомобілів
    /// Реалізує основний ML функціонал застосунку
    /// </summary>
    public class EvaluationController : Controller
    {
        private readonly CarEvaluationService _evaluationService;
        private readonly DataService _dataService;
        
        public EvaluationController(CarEvaluationService evaluationService, DataService dataService)
        {
            _evaluationService = evaluationService;
            _dataService = dataService;
        }
        
        /// <summary>
        /// Головна сторінка оцінки - форма для введення характеристик
        /// </summary>
        [HttpGet]
        public IActionResult Index()
        {
            var model = new CarEvaluationViewModel();
            ViewBag.ModelMetrics = _evaluationService.GetModelMetrics();
            return View(model);
        }
        
        /// <summary>
        /// Обробка форми оцінки
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(CarEvaluationViewModel model)
        {
            var result = _evaluationService.EvaluateCar(model);
            ViewBag.ModelMetrics = _evaluationService.GetModelMetrics();
            ViewBag.ShowResult = true;
            return View(result);
        }
        
        /// <summary>
        /// AJAX оцінка
        /// </summary>
        [HttpPost]
        public IActionResult EvaluateAjax([FromBody] CarEvaluationViewModel model)
        {
            var result = _evaluationService.EvaluateCar(model);
            return Json(new
            {
                predictedClass = result.PredictedClass,
                predictedClassUkrainian = result.PredictedClassUkrainian,
                recommendation = result.Recommendation,
                confidence = result.Confidence
            });
        }
        
        /// <summary>
        /// Масова оцінка всіх автомобілів з бази
        /// </summary>
        public IActionResult EvaluateAll()
        {
            var cars = _dataService.GetAllCars();
            var results = new List<CarEvaluationResult>();
            
            foreach (var car in cars)
            {
                var eval = _evaluationService.EvaluateCarFromDatabase(car);
                results.Add(new CarEvaluationResult
                {
                    Car = car,
                    EvaluationClass = eval.Class,
                    EvaluationClassUkrainian = eval.ClassUkrainian,
                    Recommendation = eval.Recommendation,
                    Confidence = eval.Confidence
                });
            }
            
            // Сортування за рекомендацією (кращі зверху)
            var sortOrder = new Dictionary<string, int>
            {
                { "vgood", 1 },
                { "good", 2 },
                { "acc", 3 },
                { "unacc", 4 }
            };
            
            results = results
                .OrderBy(r => sortOrder.GetValueOrDefault(r.EvaluationClass ?? "unacc", 5))
                .ToList();
            
            ViewBag.TotalCars = cars.Count;
            ViewBag.VeryGoodCount = results.Count(r => r.EvaluationClass == "vgood");
            ViewBag.GoodCount = results.Count(r => r.EvaluationClass == "good");
            ViewBag.AcceptableCount = results.Count(r => r.EvaluationClass == "acc");
            ViewBag.UnacceptableCount = results.Count(r => r.EvaluationClass == "unacc");
            
            return View(results);
        }
        
        /// <summary>
        /// Порівняльна оцінка обраних автомобілів
        /// </summary>
        public IActionResult Compare(int[] ids)
        {
            if (ids == null || ids.Length < 2)
            {
                TempData["Error"] = "Виберіть мінімум 2 автомобілі для порівняння";
                return RedirectToAction("EvaluateAll");
            }
            
            var results = new List<CarEvaluationResult>();
            
            foreach (var id in ids)
            {
                var car = _dataService.GetCarById(id);
                if (car != null)
                {
                    var eval = _evaluationService.EvaluateCarFromDatabase(car);
                    results.Add(new CarEvaluationResult
                    {
                        Car = car,
                        EvaluationClass = eval.Class,
                        EvaluationClassUkrainian = eval.ClassUkrainian,
                        Recommendation = eval.Recommendation,
                        Confidence = eval.Confidence
                    });
                }
            }
            
            return View(results);
        }
        
        /// <summary>
        /// Інформація про ML модель
        /// </summary>
        public IActionResult ModelInfo()
        {
            ViewBag.ModelMetrics = _evaluationService.GetModelMetrics();
            ViewBag.DatasetInfo = new
            {
                Name = "UCI Car Evaluation Dataset",
                Url = "https://archive.ics.uci.edu/dataset/19/car+evaluation",
                Features = new[]
                {
                    "buying - ціна покупки (vhigh, high, med, low)",
                    "maint - вартість обслуговування (vhigh, high, med, low)",
                    "doors - кількість дверей (2, 3, 4, 5more)",
                    "persons - кількість пасажирів (2, 4, more)",
                    "lug_boot - розмір багажника (small, med, big)",
                    "safety - рівень безпеки (low, med, high)"
                },
                Classes = new[]
                {
                    "unacc - неприйнятно",
                    "acc - прийнятно",
                    "good - добре",
                    "vgood - дуже добре"
                },
                Algorithm = "SDCA Maximum Entropy (Multiclass Classification)",
                Framework = "ML.NET 3.0"
            };
            
            return View();
        }
        
        /// <summary>
        /// Рекомендації для клієнта на основі його побажань
        /// </summary>
        [HttpGet]
        public IActionResult Recommend()
        {
            return View(new CarRecommendationRequest());
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Recommend(CarRecommendationRequest request)
        {
            var cars = _dataService.GetAvailableCars();
            var recommendations = new List<CarRecommendation>();
            
            foreach (var car in cars)
            {
                var eval = _evaluationService.EvaluateCarFromDatabase(car);
                var score = CalculateRecommendationScore(car, request, eval.Class ?? "unacc");
                
                recommendations.Add(new CarRecommendation
                {
                    Car = car,
                    EvaluationClass = eval.Class ?? "Unknown",
                    EvaluationClassUkrainian = eval.ClassUkrainian,
                    RecommendationScore = score,
                    MatchReasons = GetMatchReasons(car, request)
                });
            }
            
            ViewBag.Recommendations = recommendations
                .OrderByDescending(r => r.RecommendationScore)
                .Take(5)
                .ToList();
            
            return View(request);
        }
        
        private float CalculateRecommendationScore(Car car, CarRecommendationRequest request, string evalClass)
        {
            float score = 0;
            
            // Базовий бал від ML оцінки
            score += evalClass switch
            {
                "vgood" => 40,
                "good" => 30,
                "acc" => 20,
                _ => 5
            };
            
            // Бюджет
            if (car.Price <= request.MaxBudget)
                score += 20;
            else if (car.Price <= request.MaxBudget * 1.1m)
                score += 10;
            
            // Тип палива
            if (string.IsNullOrEmpty(request.PreferredFuelType) || 
                car.FuelType.Equals(request.PreferredFuelType, StringComparison.OrdinalIgnoreCase))
                score += 15;
            
            // Коробка передач
            if (string.IsNullOrEmpty(request.PreferredTransmission) || 
                car.Transmission.Equals(request.PreferredTransmission, StringComparison.OrdinalIgnoreCase))
                score += 10;
            
            // Кількість місць
            if (car.Persons >= request.MinPersons)
                score += 10;
            
            // Безпека
            if (request.SafetyPriority && car.SafetyRating == "High")
                score += 15;
            
            return score;
        }
        
        private List<string> GetMatchReasons(Car car, CarRecommendationRequest request)
        {
            var reasons = new List<string>();
            
            if (car.Price <= request.MaxBudget)
                reasons.Add("✓ В межах бюджету");
            
            if (string.IsNullOrEmpty(request.PreferredFuelType) || 
                car.FuelType.Equals(request.PreferredFuelType, StringComparison.OrdinalIgnoreCase))
                reasons.Add($"✓ Тип палива: {car.FuelType}");
            
            if (car.Persons >= request.MinPersons)
                reasons.Add($"✓ {car.Persons} місць");
            
            if (request.SafetyPriority && car.SafetyRating == "High")
                reasons.Add("✓ Високий рівень безпеки");
            
            return reasons;
        }
    }
    
    /// <summary>
    /// Результат оцінки автомобіля
    /// </summary>
    public class CarEvaluationResult
    {
        public Car Car { get; set; } = new();
        public string? EvaluationClass { get; set; }
        public string? EvaluationClassUkrainian { get; set; }
        public string? Recommendation { get; set; }
        public float? Confidence { get; set; }
    }
    
    /// <summary>
    /// Запит на рекомендацію автомобіля
    /// </summary>
    public class CarRecommendationRequest
    {
        public decimal MaxBudget { get; set; } = 40000;
        public string? PreferredFuelType { get; set; }
        public string? PreferredTransmission { get; set; }
        public int MinPersons { get; set; } = 4;
        public bool SafetyPriority { get; set; } = true;
    }
    
    /// <summary>
    /// Рекомендація автомобіля
    /// </summary>
    public class CarRecommendation
    {
        public Car Car { get; set; } = new();
        public string EvaluationClass { get; set; } = string.Empty;
        public string? EvaluationClassUkrainian { get; set; }
        public float RecommendationScore { get; set; }
        public List<string> MatchReasons { get; set; } = new();
    }
}
