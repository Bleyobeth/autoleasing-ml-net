using Microsoft.AspNetCore.Mvc;
using AutoLeasing.Models;
using AutoLeasing.Services;

namespace AutoLeasing.Controllers
{
    /// <summary>
    /// Контролер для управління договорами лізингу
    /// </summary>
    public class ContractsController : Controller
    {
        private readonly DataService _dataService;
        private readonly CarEvaluationService _evaluationService;
        
        public ContractsController(DataService dataService, CarEvaluationService evaluationService)
        {
            _dataService = dataService;
            _evaluationService = evaluationService;
        }
        
        /// <summary>
        /// Список договорів
        /// </summary>
        public IActionResult Index(string? status)
        {
            var contracts = _dataService.GetAllContracts();
            
            if (!string.IsNullOrEmpty(status))
            {
                contracts = contracts.Where(c => c.Status == status).ToList();
            }
            
            ViewBag.StatusFilter = status;
            ViewBag.Statuses = new[] { "Active", "Completed", "Cancelled" };
            
            return View(contracts);
        }
        
        /// <summary>
        /// Детальна інформація про договір
        /// </summary>
        public IActionResult Details(int id)
        {
            var contract = _dataService.GetContractById(id);
            if (contract == null)
            {
                TempData["Error"] = "Договір не знайдено";
                return RedirectToAction("Index");
            }
            
            // ML оцінка авто в договорі
            if (contract.Car != null)
            {
                var eval = _evaluationService.EvaluateCarFromDatabase(contract.Car);
                ViewBag.CarEvaluation = eval.ClassUkrainian;
                ViewBag.CarRecommendation = eval.Recommendation;
            }
            
            return View(contract);
        }
        
        /// <summary>
        /// Форма створення нового договору
        /// </summary>
        [HttpGet]
        public IActionResult Create(int? clientId, int? carId)
        {
            var model = new CreateContractViewModel
            {
                AvailableClients = _dataService.GetAllClients(),
                AvailableCars = _dataService.GetAvailableCars(),
                StartDate = DateTime.Now,
                LeasePeriodMonths = 12,
                DownPaymentPercentage = 10
            };
            
            if (clientId.HasValue)
                model.ClientId = clientId.Value;
            
            if (carId.HasValue)
                model.CarId = carId.Value;
            
            return View(model);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(CreateContractViewModel model)
        {
            var car = _dataService.GetCarById(model.CarId);
            var client = _dataService.GetClientById(model.ClientId);
            
            if (car == null)
            {
                ModelState.AddModelError("CarId", "Автомобіль не знайдено");
            }
            else if (!car.IsAvailable)
            {
                ModelState.AddModelError("CarId", "Автомобіль недоступний для лізингу");
            }
            
            if (client == null)
            {
                ModelState.AddModelError("ClientId", "Клієнта не знайдено");
            }
            
            if (ModelState.IsValid || (car != null && client != null))
            {
                // Розрахунок платежів
                var downPayment = car!.Price * (model.DownPaymentPercentage / 100);
                var remainingAmount = car.Price - downPayment;
                var monthlyPayment = remainingAmount / model.LeasePeriodMonths;
                // Додаємо відсоток за лізинг (8% річних)
                monthlyPayment *= 1 + (0.08m / 12);
                
                var contract = new LeaseContract
                {
                    ClientId = model.ClientId,
                    CarId = model.CarId,
                    StartDate = model.StartDate,
                    EndDate = model.StartDate.AddMonths(model.LeasePeriodMonths),
                    LeasePeriodMonths = model.LeasePeriodMonths,
                    DownPayment = downPayment,
                    MonthlyPayment = Math.Round(monthlyPayment, 2),
                    Notes = model.Notes,
                    Status = "Active"
                };
                
                _dataService.AddContract(contract);
                TempData["Success"] = "Договір лізингу успішно створено";
                return RedirectToAction("Details", new { id = contract.Id });
            }
            
            model.AvailableClients = _dataService.GetAllClients();
            model.AvailableCars = _dataService.GetAvailableCars();
            return View(model);
        }
        
        /// <summary>
        /// Калькулятор лізингу (AJAX)
        /// </summary>
        [HttpPost]
        public IActionResult Calculate(int carId, int months, decimal downPaymentPercent)
        {
            var car = _dataService.GetCarById(carId);
            if (car == null)
                return Json(new { error = "Автомобіль не знайдено" });
            
            var downPayment = car.Price * (downPaymentPercent / 100);
            var remainingAmount = car.Price - downPayment;
            var monthlyPayment = remainingAmount / months;
            monthlyPayment *= 1 + (0.08m / 12); // 8% річних
            var totalAmount = downPayment + (monthlyPayment * months);
            
            return Json(new
            {
                carPrice = car.Price,
                downPayment = Math.Round(downPayment, 2),
                monthlyPayment = Math.Round(monthlyPayment, 2),
                totalAmount = Math.Round(totalAmount, 2),
                interestPaid = Math.Round(totalAmount - car.Price, 2)
            });
        }
        
        /// <summary>
        /// Скасування договору
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id)
        {
            var contract = _dataService.GetContractById(id);
            if (contract == null)
            {
                TempData["Error"] = "Договір не знайдено";
                return RedirectToAction("Index");
            }
            
            _dataService.CancelContract(id);
            TempData["Success"] = "Договір успішно скасовано";
            return RedirectToAction("Details", new { id });
        }
        
        /// <summary>
        /// Завершення договору
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Complete(int id)
        {
            var contract = _dataService.GetContractById(id);
            if (contract == null)
            {
                TempData["Error"] = "Договір не знайдено";
                return RedirectToAction("Index");
            }
            
            contract.Status = "Completed";
            _dataService.UpdateContract(contract);
            
            // Повернути авто в доступні
            if (contract.Car != null)
            {
                contract.Car.IsAvailable = true;
                _dataService.UpdateCar(contract.Car);
            }
            
            TempData["Success"] = "Договір успішно завершено";
            return RedirectToAction("Details", new { id });
        }
        
        /// <summary>
        /// Друк договору
        /// </summary>
        public IActionResult Print(int id)
        {
            var contract = _dataService.GetContractById(id);
            if (contract == null)
            {
                TempData["Error"] = "Договір не знайдено";
                return RedirectToAction("Index");
            }
            
            return View(contract);
        }
    }
}
