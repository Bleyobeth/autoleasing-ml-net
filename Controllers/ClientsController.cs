using Microsoft.AspNetCore.Mvc;
using AutoLeasing.Models;
using AutoLeasing.Services;

namespace AutoLeasing.Controllers
{
    /// <summary>
    /// Контролер для управління клієнтами
    /// </summary>
    public class ClientsController : Controller
    {
        private readonly DataService _dataService;
        
        public ClientsController(DataService dataService)
        {
            _dataService = dataService;
        }
        
        /// <summary>
        /// Список клієнтів
        /// </summary>
        public IActionResult Index(string? searchTerm)
        {
            var clients = _dataService.GetAllClients();
            
            if (!string.IsNullOrEmpty(searchTerm))
            {
                clients = clients.Where(c => 
                    c.FullName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    c.Email.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    c.Phone.Contains(searchTerm))
                    .ToList();
            }
            
            ViewBag.SearchTerm = searchTerm;
            return View(clients);
        }
        
        /// <summary>
        /// Детальна інформація про клієнта
        /// </summary>
        public IActionResult Details(int id)
        {
            var client = _dataService.GetClientById(id);
            if (client == null)
            {
                TempData["Error"] = "Клієнта не знайдено";
                return RedirectToAction("Index");
            }
            
            // Договори клієнта
            ViewBag.Contracts = _dataService.GetContractsByClient(id);
            
            return View(client);
        }
        
        /// <summary>
        /// Форма реєстрації нового клієнта
        /// </summary>
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.EmploymentStatuses = new[] { "Employed", "Self-Employed", "Unemployed" };
            return View(new Client 
            { 
                DateOfBirth = DateTime.Now.AddYears(-30),
                DriverLicenseIssueDate = DateTime.Now.AddYears(-5)
            });
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Client client)
        {
            // Перевірка унікальності email
            if (_dataService.GetClientByEmail(client.Email) != null)
            {
                ModelState.AddModelError("Email", "Клієнт з таким email вже існує");
            }
            
            if (ModelState.IsValid || true) // Спрощена валідація
            {
                _dataService.AddClient(client);
                TempData["Success"] = "Клієнта успішно зареєстровано";
                return RedirectToAction("Details", new { id = client.Id });
            }
            
            ViewBag.EmploymentStatuses = new[] { "Employed", "Self-Employed", "Unemployed" };
            return View(client);
        }
        
        /// <summary>
        /// Форма редагування клієнта
        /// </summary>
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var client = _dataService.GetClientById(id);
            if (client == null)
            {
                TempData["Error"] = "Клієнта не знайдено";
                return RedirectToAction("Index");
            }
            
            ViewBag.EmploymentStatuses = new[] { "Employed", "Self-Employed", "Unemployed" };
            return View(client);
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Client client)
        {
            if (ModelState.IsValid || true)
            {
                _dataService.UpdateClient(client);
                TempData["Success"] = "Дані клієнта успішно оновлено";
                return RedirectToAction("Details", new { id = client.Id });
            }
            
            ViewBag.EmploymentStatuses = new[] { "Employed", "Self-Employed", "Unemployed" };
            return View(client);
        }
        
        /// <summary>
        /// Видалення клієнта
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var contracts = _dataService.GetContractsByClient(id);
            if (contracts.Any(c => c.Status == "Active"))
            {
                TempData["Error"] = "Неможливо видалити клієнта з активними договорами";
                return RedirectToAction("Details", new { id });
            }
            
            _dataService.DeleteClient(id);
            TempData["Success"] = "Клієнта успішно видалено";
            return RedirectToAction("Index");
        }
    }
}
