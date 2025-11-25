using Microsoft.AspNetCore.Mvc;
using AutoLeasing.Models;
using AutoLeasing.Services;
using Newtonsoft.Json;

namespace AutoLeasing.Controllers
{
    /// <summary>
    /// Головний контролер застосунку
    /// </summary>
    public class HomeController : Controller
    {
        private readonly DataService _dataService;
        private readonly CarEvaluationService _evaluationService;
        
        public HomeController(DataService dataService, CarEvaluationService evaluationService)
        {
            _dataService = dataService;
            _evaluationService = evaluationService;
        }
        
        /// <summary>
        /// Головна сторінка з дашбордом
        /// </summary>
        public IActionResult Index()
        {
            var model = new HomeViewModel
            {
                TotalCars = _dataService.GetAllCars().Count,
                AvailableCars = _dataService.GetAvailableCars().Count,
                TotalClients = _dataService.GetAllClients().Count,
                ActiveContracts = _dataService.GetActiveContracts().Count,
                FeaturedCars = _dataService.GetAvailableCars().Take(3).ToList(),
                RecentContracts = _dataService.GetAllContracts()
                    .OrderByDescending(c => c.CreatedDate)
                    .Take(5)
                    .ToList()
            };
            
            // Оновити сесію
            UpdateSession();
            
            return View(model);
        }
        
        /// <summary>
        /// Сторінка статистики
        /// </summary>
        public IActionResult Statistics()
        {
            var model = _dataService.GetStatistics();
            ViewBag.ModelMetrics = _evaluationService.GetModelMetrics();
            return View(model);
        }
        
        /// <summary>
        /// Сторінка "Про нас"
        /// </summary>
        public IActionResult About()
        {
            return View();
        }
        
        /// <summary>
        /// Сторінка контактів
        /// </summary>
        public IActionResult Contact()
        {
            return View();
        }
        
        /// <summary>
        /// Обробка помилок
        /// </summary>
        public IActionResult Error()
        {
            return View();
        }
        
        /// <summary>
        /// Вхід в систему (спрощена авторизація через сесії)
        /// </summary>
        [HttpGet]
        public IActionResult Login()
        {
            ViewBag.Clients = _dataService.GetAllClients();
            return View();
        }
        
        [HttpPost]
        public IActionResult Login(string email)
        {
            var client = _dataService.GetClientByEmail(email);
            if (client != null)
            {
                var session = new UserSession
                {
                    CurrentClientId = client.Id,
                    CurrentClientName = client.FullName,
                    SessionStart = DateTime.Now
                };
                
                HttpContext.Session.SetString("UserSession", JsonConvert.SerializeObject(session));
                TempData["Success"] = $"Ласкаво просимо, {client.FullName}!";
                return RedirectToAction("Index");
            }
            
            TempData["Error"] = "Клієнта з такою email адресою не знайдено";
            return RedirectToAction("Login");
        }
        
        /// <summary>
        /// Вихід з системи
        /// </summary>
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("UserSession");
            TempData["Success"] = "Ви успішно вийшли з системи";
            return RedirectToAction("Index");
        }
        
        /// <summary>
        /// Додати авто до обраних (через сесію)
        /// </summary>
        [HttpPost]
        public IActionResult AddToFavorites(int carId)
        {
            var session = GetCurrentSession();
            if (!session.FavoriteCars.Contains(carId))
            {
                session.FavoriteCars.Add(carId);
                HttpContext.Session.SetString("UserSession", JsonConvert.SerializeObject(session));
            }
            return Json(new { success = true, count = session.FavoriteCars.Count });
        }
        
        /// <summary>
        /// Видалити авто з обраних
        /// </summary>
        [HttpPost]
        public IActionResult RemoveFromFavorites(int carId)
        {
            var session = GetCurrentSession();
            session.FavoriteCars.Remove(carId);
            HttpContext.Session.SetString("UserSession", JsonConvert.SerializeObject(session));
            return Json(new { success = true, count = session.FavoriteCars.Count });
        }
        
        /// <summary>
        /// Список обраних авто
        /// </summary>
        public IActionResult Favorites()
        {
            var session = GetCurrentSession();
            var cars = _dataService.GetAllCars()
                .Where(c => session.FavoriteCars.Contains(c.Id))
                .ToList();
            return View(cars);
        }
        
        private UserSession GetCurrentSession()
        {
            var sessionData = HttpContext.Session.GetString("UserSession");
            if (string.IsNullOrEmpty(sessionData))
                return new UserSession();
            
            return JsonConvert.DeserializeObject<UserSession>(sessionData) ?? new UserSession();
        }
        
        private void UpdateSession()
        {
            var session = GetCurrentSession();
            HttpContext.Session.SetString("UserSession", JsonConvert.SerializeObject(session));
        }
    }
}
