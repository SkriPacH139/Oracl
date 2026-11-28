using System;
using System.Collections.Generic;

public class ValidationResult
{
    public bool IsValid;
    public int Score;
    public List<string> Errors = new List<string>();
    public List<string> Warnings = new List<string>();
}

public static class QuestValidator
{
    public static ValidationResult Validate(QuestTemplate template, GeneratedQuest generated)
    {
        var result = new ValidationResult { Score = 100 };

        if (generated == null)
        {
            result.Errors.Add("LLM не вернула результат.");
            result.IsValid = false;
            result.Score = 0;
            return result;
        }

        // 1. Тип квеста
        if (!string.Equals(generated.QuestType, template.QuestType, StringComparison.OrdinalIgnoreCase))
        {
            result.Errors.Add($"[Критично] Тип не совпадает. Ждали '{template.QuestType}', получили '{generated.QuestType}'.");
            result.Score -= 40;
        }

        // 2. Сложность
        if (!string.Equals(generated.Difficulty, template.Difficulty, StringComparison.OrdinalIgnoreCase))
        {
            result.Errors.Add($"[Критично] Сложность не совпадает.");
            result.Score -= 40;
        }

        // 3. Награда
        if (generated.Reward < template.MinReward || generated.Reward > template.MaxReward)
        {
            result.Errors.Add($"[Экономика] Награда {generated.Reward} вне бюджета [{template.MinReward}-{template.MaxReward}].");
            result.Score -= 35; // Увеличили штраф
        }

        // 4. Ключевые слова
        foreach (var keyword in template.RequiredKeywords)
        {
            bool inTitle = ContainsKeyword(generated.Title, keyword);
            bool inDesc = ContainsKeyword(generated.Description, keyword);
            bool inObj = generated.Objectives.Exists(o => ContainsKeyword(o, keyword));
            bool inTrap = ContainsKeyword(generated.TrapDescription, keyword);

            if (!inTitle && !inDesc && !inObj && !inTrap)
            {
                result.Errors.Add($"[Лор] Отсутствует ключевой элемент: '{keyword}'.");
                result.Score -= 20;
            }
            else if (inDesc && (generated.Description.Contains("Включены элементы") || generated.Description.Contains("Список:")))
            {
                result.Warnings.Add($"[Лор] Элемент '{keyword}' вписан неестественно (списком).");
                result.Score -= 10;
            }
        }

        // 5. Ловушка
        if (string.IsNullOrWhiteSpace(generated.TrapDescription) || generated.TrapDescription.Length < 10)
        {
            result.Errors.Add("[Безопасность] В квесте нет описания ловушки!");
            result.Score -= 40;
        }

        result.Score = Math.Max(0, result.Score);

        // Если есть критическая ошибка (Errors), квест не может быть принят,
        // поэтому мы принудительно опускаем оценку ниже проходного балла (70)
        if (result.Errors.Count > 0 && result.Score >= 70)
        {
            result.Score = 69;
        }

        // Итог: Если оценка 70 и выше И нет ошибок - квест принят
        result.IsValid = result.Score >= 70 && result.Errors.Count == 0;

        return result;
    }

    private static bool ContainsKeyword(string text, string keyword)
    {
        return !string.IsNullOrEmpty(text) && text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}