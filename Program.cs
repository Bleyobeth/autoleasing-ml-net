using AutoLeasing.Services;

var builder = WebApplication.CreateBuilder(args);

// Додавання сервісів
builder.Services.AddControllersWithViews();

// Налаштування сесій
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Реєстрація власних сервісів
builder.Services.AddSingleton<DataService>();
builder.Services.AddSingleton<CarEvaluationService>();

var app = builder.Build();

// Конвеєр обробки запитів
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Ініціалізація ML моделі при старті
var evaluationService = app.Services.GetRequiredService<CarEvaluationService>();
Console.WriteLine($"ML Model initialized. Metrics: {evaluationService.GetModelMetrics()}");

app.Run();
