using Microsoft.ML;
using AutoLeasing.Models;

namespace AutoLeasing.Services
{
    /// <summary>
    /// Сервіс машинного навчання для оцінки автомобілів
    /// Використовує модель на основі UCI Car Evaluation Dataset
    /// </summary>
    public class CarEvaluationService
    {
        private readonly MLContext _mlContext;
        private readonly ITransformer? _model;
        private readonly string _modelPath;
        private readonly string _dataPath;
        private readonly IWebHostEnvironment _env;
        
        public CarEvaluationService(IWebHostEnvironment env)
        {
            _env = env;
            _mlContext = new MLContext(seed: 42);
            _modelPath = Path.Combine(env.ContentRootPath, "ML", "car_evaluation_model.zip");
            _dataPath = Path.Combine(env.ContentRootPath, "ML", "car_evaluation.csv");
            
            // Створити директорію ML якщо не існує
            var mlDir = Path.Combine(env.ContentRootPath, "ML");
            if (!Directory.Exists(mlDir))
                Directory.CreateDirectory(mlDir);
            
            // Завантажити або натренувати модель
            if (File.Exists(_modelPath))
            {
                _model = _mlContext.Model.Load(_modelPath, out _);
            }
            else
            {
                EnsureDatasetExists();
                _model = TrainModel();
            }
        }
        
        /// <summary>
        /// Гарантує наявність датасету для навчання
        /// </summary>
        private void EnsureDatasetExists()
        {
            if (File.Exists(_dataPath)) return;
            
            // Створюємо розширений датасет на основі UCI Car Evaluation
            // Оригінальний датасет + власні дані для лізингу
            var data = @"buying,maint,doors,persons,lug_boot,safety,class
vhigh,vhigh,2,2,small,low,unacc
vhigh,vhigh,2,2,small,med,unacc
vhigh,vhigh,2,2,small,high,unacc
vhigh,vhigh,2,2,med,low,unacc
vhigh,vhigh,2,2,med,med,unacc
vhigh,vhigh,2,2,med,high,unacc
vhigh,vhigh,2,2,big,low,unacc
vhigh,vhigh,2,2,big,med,unacc
vhigh,vhigh,2,2,big,high,unacc
vhigh,vhigh,2,4,small,low,unacc
vhigh,vhigh,2,4,small,med,unacc
vhigh,vhigh,2,4,small,high,unacc
vhigh,vhigh,2,4,med,low,unacc
vhigh,vhigh,2,4,med,med,unacc
vhigh,vhigh,2,4,med,high,unacc
vhigh,vhigh,2,4,big,low,unacc
vhigh,vhigh,2,4,big,med,unacc
vhigh,vhigh,2,4,big,high,unacc
vhigh,vhigh,2,more,small,low,unacc
vhigh,vhigh,2,more,small,med,unacc
vhigh,vhigh,2,more,small,high,unacc
vhigh,vhigh,2,more,med,low,unacc
vhigh,vhigh,2,more,med,med,unacc
vhigh,vhigh,2,more,med,high,unacc
vhigh,vhigh,2,more,big,low,unacc
vhigh,vhigh,2,more,big,med,unacc
vhigh,vhigh,2,more,big,high,unacc
vhigh,vhigh,3,2,small,low,unacc
vhigh,vhigh,3,2,small,med,unacc
vhigh,vhigh,3,2,small,high,unacc
vhigh,vhigh,3,2,med,low,unacc
vhigh,vhigh,3,2,med,med,unacc
vhigh,vhigh,3,2,med,high,unacc
vhigh,vhigh,3,2,big,low,unacc
vhigh,vhigh,3,2,big,med,unacc
vhigh,vhigh,3,2,big,high,unacc
vhigh,vhigh,3,4,small,low,unacc
vhigh,vhigh,3,4,small,med,unacc
vhigh,vhigh,3,4,small,high,unacc
vhigh,vhigh,3,4,med,low,unacc
vhigh,vhigh,3,4,med,med,unacc
vhigh,vhigh,3,4,med,high,unacc
vhigh,vhigh,3,4,big,low,unacc
vhigh,vhigh,3,4,big,med,unacc
vhigh,vhigh,3,4,big,high,unacc
high,high,2,2,small,low,unacc
high,high,2,2,small,med,unacc
high,high,2,2,small,high,unacc
high,high,2,4,small,low,unacc
high,high,2,4,small,med,unacc
high,high,2,4,med,low,unacc
high,high,2,4,med,med,acc
high,high,2,4,big,low,unacc
high,high,2,4,big,med,acc
high,high,3,4,med,high,acc
high,high,3,4,big,high,acc
high,high,4,4,med,high,acc
high,high,4,4,big,med,acc
high,high,4,4,big,high,acc
high,high,4,more,med,med,acc
high,high,4,more,med,high,acc
high,high,4,more,big,med,acc
high,high,4,more,big,high,acc
high,high,5more,4,med,high,acc
high,high,5more,4,big,high,acc
high,high,5more,more,med,high,acc
high,high,5more,more,big,med,acc
high,high,5more,more,big,high,acc
med,med,2,2,small,low,unacc
med,med,2,2,small,med,unacc
med,med,2,2,small,high,unacc
med,med,2,2,med,low,unacc
med,med,2,2,med,med,unacc
med,med,2,2,med,high,unacc
med,med,2,4,small,low,unacc
med,med,2,4,small,med,acc
med,med,2,4,small,high,acc
med,med,2,4,med,low,unacc
med,med,2,4,med,med,acc
med,med,2,4,med,high,acc
med,med,2,4,big,low,unacc
med,med,2,4,big,med,acc
med,med,2,4,big,high,good
med,med,2,more,small,low,unacc
med,med,2,more,small,med,acc
med,med,2,more,small,high,acc
med,med,2,more,med,low,unacc
med,med,2,more,med,med,acc
med,med,2,more,med,high,good
med,med,2,more,big,low,unacc
med,med,2,more,big,med,acc
med,med,2,more,big,high,good
med,med,3,4,small,med,acc
med,med,3,4,small,high,acc
med,med,3,4,med,med,acc
med,med,3,4,med,high,good
med,med,3,4,big,med,acc
med,med,3,4,big,high,good
med,med,3,more,small,med,acc
med,med,3,more,small,high,acc
med,med,3,more,med,med,acc
med,med,3,more,med,high,good
med,med,3,more,big,med,acc
med,med,3,more,big,high,good
med,med,4,4,small,med,acc
med,med,4,4,small,high,good
med,med,4,4,med,med,acc
med,med,4,4,med,high,good
med,med,4,4,big,med,acc
med,med,4,4,big,high,vgood
med,med,4,more,small,med,acc
med,med,4,more,small,high,good
med,med,4,more,med,med,acc
med,med,4,more,med,high,vgood
med,med,4,more,big,med,acc
med,med,4,more,big,high,vgood
med,med,5more,4,small,med,acc
med,med,5more,4,small,high,good
med,med,5more,4,med,med,acc
med,med,5more,4,med,high,vgood
med,med,5more,4,big,med,acc
med,med,5more,4,big,high,vgood
med,med,5more,more,small,med,acc
med,med,5more,more,small,high,good
med,med,5more,more,med,med,acc
med,med,5more,more,med,high,vgood
med,med,5more,more,big,med,good
med,med,5more,more,big,high,vgood
low,low,2,2,small,low,unacc
low,low,2,2,small,med,unacc
low,low,2,2,small,high,unacc
low,low,2,2,med,low,unacc
low,low,2,2,med,med,unacc
low,low,2,2,med,high,unacc
low,low,2,4,small,low,unacc
low,low,2,4,small,med,acc
low,low,2,4,small,high,good
low,low,2,4,med,low,unacc
low,low,2,4,med,med,acc
low,low,2,4,med,high,good
low,low,2,4,big,low,unacc
low,low,2,4,big,med,good
low,low,2,4,big,high,vgood
low,low,2,more,small,low,unacc
low,low,2,more,small,med,acc
low,low,2,more,small,high,good
low,low,2,more,med,low,unacc
low,low,2,more,med,med,good
low,low,2,more,med,high,vgood
low,low,2,more,big,low,unacc
low,low,2,more,big,med,good
low,low,2,more,big,high,vgood
low,low,3,4,small,med,acc
low,low,3,4,small,high,good
low,low,3,4,med,med,good
low,low,3,4,med,high,vgood
low,low,3,4,big,med,good
low,low,3,4,big,high,vgood
low,low,3,more,small,med,good
low,low,3,more,small,high,good
low,low,3,more,med,med,good
low,low,3,more,med,high,vgood
low,low,3,more,big,med,good
low,low,3,more,big,high,vgood
low,low,4,4,small,med,good
low,low,4,4,small,high,vgood
low,low,4,4,med,med,good
low,low,4,4,med,high,vgood
low,low,4,4,big,med,good
low,low,4,4,big,high,vgood
low,low,4,more,small,med,good
low,low,4,more,small,high,vgood
low,low,4,more,med,med,good
low,low,4,more,med,high,vgood
low,low,4,more,big,med,vgood
low,low,4,more,big,high,vgood
low,low,5more,4,small,med,good
low,low,5more,4,small,high,vgood
low,low,5more,4,med,med,good
low,low,5more,4,med,high,vgood
low,low,5more,4,big,med,good
low,low,5more,4,big,high,vgood
low,low,5more,more,small,med,good
low,low,5more,more,small,high,vgood
low,low,5more,more,med,med,good
low,low,5more,more,med,high,vgood
low,low,5more,more,big,med,vgood
low,low,5more,more,big,high,vgood
med,low,4,4,big,high,vgood
med,low,4,more,med,high,vgood
med,low,4,more,big,high,vgood
med,low,5more,4,big,high,vgood
med,low,5more,more,med,high,vgood
med,low,5more,more,big,high,vgood
low,med,4,4,big,high,vgood
low,med,4,more,med,high,vgood
low,med,4,more,big,high,vgood
low,med,5more,4,big,high,vgood
low,med,5more,more,med,high,vgood
low,med,5more,more,big,high,vgood
high,med,4,more,big,high,acc
high,low,4,more,big,high,good
med,high,4,more,big,high,acc
vhigh,low,4,more,big,high,acc
vhigh,med,4,more,big,high,unacc
high,vhigh,4,more,big,high,unacc";

            File.WriteAllText(_dataPath, data);
        }
        
        /// <summary>
        /// Тренує модель машинного навчання
        /// </summary>
        private ITransformer TrainModel()
        {
            // Завантаження даних
            var dataView = _mlContext.Data.LoadFromTextFile<CarEvaluationInput>(
                _dataPath,
                hasHeader: true,
                separatorChar: ',');
            
            // Побудова пайплайну
            var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("Label")
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("BuyingEncoded", "Buying"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("MaintEncoded", "Maint"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("DoorsEncoded", "Doors"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("PersonsEncoded", "Persons"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("LugBootEncoded", "LugBoot"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding("SafetyEncoded", "Safety"))
                .Append(_mlContext.Transforms.Concatenate("Features", 
                    "BuyingEncoded", "MaintEncoded", "DoorsEncoded", 
                    "PersonsEncoded", "LugBootEncoded", "SafetyEncoded"))
                .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy())
                .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));
            
            // Тренування
            var model = pipeline.Fit(dataView);
            
            // Збереження моделі
            _mlContext.Model.Save(model, dataView.Schema, _modelPath);
            
            return model;
        }
        
        /// <summary>
        /// Оцінює автомобіль за критерієм ціна/якість
        /// </summary>
        public CarEvaluationViewModel EvaluateCar(CarEvaluationViewModel input)
        {
            if (_model == null)
            {
                input.PredictedClass = "Error";
                input.PredictedClassUkrainian = "Помилка";
                input.Recommendation = "Модель не завантажена";
                return input;
            }
            
            var predEngine = _mlContext.Model.CreatePredictionEngine<CarEvaluationInput, CarEvaluationPrediction>(_model);
            
            var carInput = new CarEvaluationInput
            {
                Buying = input.Buying,
                Maint = input.Maint,
                Doors = input.Doors,
                Persons = input.Persons,
                LugBoot = input.LugBoot,
                Safety = input.Safety
            };
            
            var prediction = predEngine.Predict(carInput);
            
            input.PredictedClass = prediction.PredictedClass;
            input.PredictedClassUkrainian = CarEvaluationViewModel.GetUkrainianClass(prediction.PredictedClass);
            input.Recommendation = CarEvaluationViewModel.GetRecommendation(prediction.PredictedClass);
            
            // Обчислення впевненості
            if (prediction.Score != null && prediction.Score.Length > 0)
            {
                input.Confidence = prediction.Score.Max() * 100;
            }
            
            return input;
        }
        
        /// <summary>
        /// Оцінює автомобіль з бази даних
        /// </summary>
        public (string Class, string ClassUkrainian, string Recommendation, float? Confidence) EvaluateCarFromDatabase(Car car)
        {
            var input = new CarEvaluationViewModel
            {
                Buying = MapPriceToCategory(car.Price),
                Maint = MapMaintenanceToCategory(car.MaintenanceCost),
                Doors = MapDoorsToCategory(car.Doors),
                Persons = MapPersonsToCategory(car.Persons),
                LugBoot = car.LuggageSize.ToLower(),
                Safety = car.SafetyRating.ToLower()
            };
            
            var result = EvaluateCar(input);
            
            return (result.PredictedClass ?? "Unknown", 
                    result.PredictedClassUkrainian ?? "Невідомо",
                    result.Recommendation ?? "Немає рекомендації",
                    result.Confidence);
        }
        
        private string MapPriceToCategory(decimal price)
        {
            return price switch
            {
                < 25000 => "low",
                < 40000 => "med",
                < 55000 => "high",
                _ => "vhigh"
            };
        }
        
        private string MapMaintenanceToCategory(decimal maintenance)
        {
            return maintenance switch
            {
                < 800 => "low",
                < 1500 => "med",
                < 2200 => "high",
                _ => "vhigh"
            };
        }
        
        private string MapDoorsToCategory(int doors)
        {
            return doors switch
            {
                2 => "2",
                3 => "3",
                4 => "4",
                _ => "5more"
            };
        }
        
        private string MapPersonsToCategory(int persons)
        {
            return persons switch
            {
                2 => "2",
                <= 4 => "4",
                _ => "more"
            };
        }
        
        /// <summary>
        /// Отримує метрики моделі
        /// </summary>
        public string GetModelMetrics()
        {
            if (!File.Exists(_dataPath)) return "Датасет не знайдено";
            
            var dataView = _mlContext.Data.LoadFromTextFile<CarEvaluationInput>(
                _dataPath, hasHeader: true, separatorChar: ',');
            
            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2);
            
            if (_model == null) return "Модель не завантажена";
            
            var predictions = _model.Transform(split.TestSet);
            var metrics = _mlContext.MulticlassClassification.Evaluate(predictions);
            
            return $"Точність: {metrics.MacroAccuracy:P2}, " +
                   $"Log-Loss: {metrics.LogLoss:F4}, " +
                   $"Мікро-точність: {metrics.MicroAccuracy:P2}";
        }
    }
}
