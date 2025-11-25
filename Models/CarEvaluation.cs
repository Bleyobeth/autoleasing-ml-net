using Microsoft.ML.Data;

namespace AutoLeasing.Models
{
    /// <summary>
    /// Вхідні дані для ML моделі оцінки автомобіля
    /// Базується на UCI Car Evaluation Dataset
    /// </summary>
    public class CarEvaluationInput
    {
        [LoadColumn(0)]
        public string Buying { get; set; } = string.Empty; // vhigh, high, med, low
        
        [LoadColumn(1)]
        public string Maint { get; set; } = string.Empty; // vhigh, high, med, low
        
        [LoadColumn(2)]
        public string Doors { get; set; } = string.Empty; // 2, 3, 4, 5more
        
        [LoadColumn(3)]
        public string Persons { get; set; } = string.Empty; // 2, 4, more
        
        [LoadColumn(4)]
        public string LugBoot { get; set; } = string.Empty; // small, med, big
        
        [LoadColumn(5)]
        public string Safety { get; set; } = string.Empty; // low, med, high
        
        [LoadColumn(6)]
        [ColumnName("Label")]
        public string Class { get; set; } = string.Empty; // unacc, acc, good, vgood
    }

    /// <summary>
    /// Результат передбачення ML моделі
    /// </summary>
    public class CarEvaluationPrediction
    {
        [ColumnName("PredictedLabel")]
        public string PredictedClass { get; set; } = string.Empty;
        
        public float[]? Score { get; set; }
    }

    /// <summary>
    /// ViewModel для форми оцінки автомобіля
    /// </summary>
    public class CarEvaluationViewModel
    {
        public string Buying { get; set; } = "med";
        public string Maint { get; set; } = "med";
        public string Doors { get; set; } = "4";
        public string Persons { get; set; } = "4";
        public string LugBoot { get; set; } = "med";
        public string Safety { get; set; } = "med";
        
        // Результат
        public string? PredictedClass { get; set; }
        public string? PredictedClassUkrainian { get; set; }
        public string? Recommendation { get; set; }
        public float? Confidence { get; set; }
        
        // Опції для випадаючих списків
        public static List<SelectOption> BuyingOptions => new()
        {
            new("vhigh", "Дуже висока ціна"),
            new("high", "Висока ціна"),
            new("med", "Середня ціна"),
            new("low", "Низька ціна")
        };
        
        public static List<SelectOption> MaintOptions => new()
        {
            new("vhigh", "Дуже високе обслуговування"),
            new("high", "Високе обслуговування"),
            new("med", "Середнє обслуговування"),
            new("low", "Низьке обслуговування")
        };
        
        public static List<SelectOption> DoorsOptions => new()
        {
            new("2", "2 двері"),
            new("3", "3 двері"),
            new("4", "4 двері"),
            new("5more", "5 і більше")
        };
        
        public static List<SelectOption> PersonsOptions => new()
        {
            new("2", "2 особи"),
            new("4", "4 особи"),
            new("more", "Більше 4 осіб")
        };
        
        public static List<SelectOption> LugBootOptions => new()
        {
            new("small", "Малий багажник"),
            new("med", "Середній багажник"),
            new("big", "Великий багажник")
        };
        
        public static List<SelectOption> SafetyOptions => new()
        {
            new("low", "Низький рівень безпеки"),
            new("med", "Середній рівень безпеки"),
            new("high", "Високий рівень безпеки")
        };
        
        public static string GetUkrainianClass(string englishClass)
        {
            return englishClass switch
            {
                "unacc" => "Неприйнятно",
                "acc" => "Прийнятно",
                "good" => "Добре",
                "vgood" => "Дуже добре",
                _ => englishClass
            };
        }
        
        public static string GetRecommendation(string predictedClass)
        {
            return predictedClass switch
            {
                "unacc" => "❌ Не рекомендуємо до лізингу. Співвідношення ціна/якість незадовільне.",
                "acc" => "⚠️ Автомобіль може бути прийнятним для лізингу за умови перегляду умов.",
                "good" => "✅ Рекомендуємо до лізингу. Хороше співвідношення ціна/якість.",
                "vgood" => "🌟 Відмінний вибір для лізингу! Найкраще співвідношення ціна/якість.",
                _ => "Результат невизначений"
            };
        }
    }
    
    public class SelectOption
    {
        public string Value { get; set; }
        public string Text { get; set; }
        
        public SelectOption(string value, string text)
        {
            Value = value;
            Text = text;
        }
    }
}
