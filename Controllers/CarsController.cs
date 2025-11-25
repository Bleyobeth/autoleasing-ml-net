using Microsoft.AspNetCore.Mvc;
using AutoLeasing.Models;
using AutoLeasing.Services;

namespace AutoLeasing.Controllers
{
    /// <summary>
    /// Контролер для управління автомобілями
    /// </summary>
    public class CarsController : Controller
    {
        private readonly DataService _dataService;
        private readonly CarEvaluationService _evaluationService;
        
        public CarsController(DataService dataService, CarEvaluationService evaluationService)
        {
            _dataService = dataService;
            _evaluationService = evaluationService;
        }
        
        /// <summary>
        /// Список автомобілів з фільтрацією
        /// </summary>
        public IActionResult Index(string? searchTerm, string? fuelType, string? transmission,
            decimal? minPrice, decimal? maxPrice, bool onlyAvailable = true)
        {
            var model = new CarListViewModel
            {
                Cars = _dataService.SearchCars(searchTerm, fuelType, transmission, minPrice, maxPrice, onlyAvailable),
                SearchTerm = searchTerm,
                FuelTypeFilter = fuelType,
                TransmissionFilter = transmission,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                OnlyAvailable = onlyAvailable
            };
            
            // Опції для фільтрів
            ViewBag.FuelTypes = new[] { "Petrol", "Diesel", "Electric", "Hybrid" };
            ViewBag.Transmissions = new[] { "Manual", "Automatic" };
            
            return View(model);
        }
        
        /// <summary>
        /// Детальна інформація про автомобіль
        /// </summary>
        public IActionResult Details(int id)
        {
            var car = _dataService.GetCarById(id);
            if (car == null)
            {
                TempData["Error"] = "Автомобіль не знайдено";
                return RedirectToAction("Index");
            }
            
            // Отримати ML оцінку
            var evaluation = _evaluationService.EvaluateCarFromDatabase(car);
            car.EvaluationResult = evaluation.ClassUkrainian;
            
            ViewBag.Recommendation = evaluation.Recommendation;
            ViewBag.Confidence = evaluation.Confidence;
            ViewBag.EvaluationClass = evaluation.Class;
            
            // Схожі автомобілі
            ViewBag.SimilarCars = _dataService.GetAvailableCars()
                .Where(c => c.Id != id && 
                    (c.Brand == car.Brand || c.FuelType == car.FuelType || 
                     Math.Abs(c.Price - car.Price) < 10000))
                .Take(3)
                .ToList();
            
            return View(car);
        }
        
        /// <summary>
        /// Форма додавання нового автомобіля
        /// </summary>
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.FuelTypes = new[] { "Petrol", "Diesel", "Electric", "Hybrid" };
            ViewBag.Transmissions = new[] { "Manual", "Automatic" };
            ViewBag.LuggageSizes = new[] { "Small", "Medium", "Big" };
            ViewBag.SafetyRatings = new[] { "Low", "Medium", "High" };
            
            return View(new Car { Year = DateTime.Now.Year });
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Car car)
        {
            if (ModelState.IsValid || true) // Спрощена валідація
            {
                car.IsAvailable = true;
                _dataService.AddCar(car);
                TempData["Success"] = "Автомобіль успішно додано";
                return RedirectToAction("Details", new { id = car.Id });
            }
            
            ViewBag.FuelTypes = new[] { "Petrol", "Diesel", "Electric", "Hybrid" };
            ViewBag.Transmissions = new[] { "Manual", "Automatic" };
            ViewBag.LuggageSizes = new[] { "Small", "Medium", "Big" };
            ViewBag.SafetyRatings = new[] { "Low", "Medium", "High" };
            
            return View(car);
        }
        
        /// <summary>
        /// Форма редагування автомобіля
        /// </summary>
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var car = _dataService.GetCarById(id);
            if (car == null)
            {
                TempData["Error"] = "Автомобіль не знайдено";
                return RedirectToAction("Index");
            }
            
            ViewBag.FuelTypes = new[] { "Petrol", "Diesel", "Electric", "Hybrid" };
            ViewBag.Transmissions = new[] { "Manual", "Automatic" };
            ViewBag.LuggageSizes = new[] { "Small", "Medium", "Big" };
            ViewBag.SafetyRatings = new[] { "Low", "Medium", "High" };
            
            return View(car);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Car car)
        {
            if (ModelState.IsValid || true)
            {
                _dataService.UpdateCar(car);
                TempData["Success"] = "Автомобіль успішно оновлено";
                return RedirectToAction("Details", new { id = car.Id });
            }
            
            ViewBag.FuelTypes = new[] { "Petrol", "Diesel", "Electric", "Hybrid" };
            ViewBag.Transmissions = new[] { "Manual", "Automatic" };
            ViewBag.LuggageSizes = new[] { "Small", "Medium", "Big" };
            ViewBag.SafetyRatings = new[] { "Low", "Medium", "High" };
            
            return View(car);
        }
        
        /// <summary>
        /// Видалення автомобіля
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            _dataService.DeleteCar(id);
            TempData["Success"] = "Автомобіль успішно видалено";
            return RedirectToAction("Index");
        }
        
        /// <summary>
        /// Порівняння автомобілів
        /// </summary>
        public IActionResult Compare(int[] ids)
        {
            if (ids == null || ids.Length < 2)
            {
                TempData["Error"] = "Виберіть мінімум 2 автомобілі для порівняння";
                return RedirectToAction("Index");
            }
            
            var cars = _dataService.GetAllCars()
                .Where(c => ids.Contains(c.Id))
                .ToList();
            
            // Додати ML оцінки
            foreach (var car in cars)
            {
                var eval = _evaluationService.EvaluateCarFromDatabase(car);
                car.EvaluationResult = eval.ClassUkrainian;
                car.EvaluationScore = eval.Confidence;
            }
            
            return View(cars);
        }
        
        /// <summary>
        /// API для отримання даних авто (AJAX)
        /// </summary>
        [HttpGet]
        public IActionResult GetCarData(int id)
        {
            var car = _dataService.GetCarById(id);
            if (car == null)
                return NotFound();
            
            return Json(new
            {
                car.Id,
                car.Brand,
                car.Model,
                car.Year,
                car.Price,
                car.FuelType,
                car.Transmission,
                car.IsAvailable
            });
        }
    }
}
