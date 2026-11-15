using System;
using System.Text;
using Newtonsoft.Json;

public class QuestGenerator
{
    private readonly IQuestLLMProvider _llm;

    public QuestGenerator(IQuestLLMProvider llm)
    {
        _llm = llm;
    }

    public string BuildPrompt(QuestTemplate template)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Ты — генератор квестов в фэнтезийном бюро. Сгенерируй ОДИН квест строго в формате JSON.");
        sb.AppendLine("Ответ должен содержать ТОЛЬКО JSON без пояснений и markdown-разметки.");
        sb.AppendLine("Структура JSON:");
        sb.AppendLine("{");
        sb.AppendLine("  \"Title\": \"название квеста\",");
        sb.AppendLine("  \"Description\": \"описание квеста\",");
        sb.AppendLine("  \"QuestType\": \"тип квеста\",");
        sb.AppendLine("  \"Difficulty\": \"сложность\",");
        sb.AppendLine("  \"Reward\": число,");
        sb.AppendLine("  \"Location\": \"локация\",");
        sb.AppendLine("  \"Objectives\": [\"цель 1\", \"цель 2\"],");
        sb.AppendLine("  \"TrapDescription\": \"описание ловушки или опасности на пути\"");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine($"Сюжетная завязка: {template.StoryHook}");
        sb.AppendLine($"Тип квеста: {template.QuestType}");
        sb.AppendLine($"Сложность: {template.Difficulty}");
        sb.AppendLine($"Награда должна быть от {template.MinReward} до {template.MaxReward} золота.");
        sb.AppendLine($"Локация должна быть связана с темой: {template.LocationTheme}");
        sb.AppendLine($"В квесте обязательно должны присутствовать элементы: {string.Join(", ", template.RequiredKeywords)}");
        sb.AppendLine("Впиши обязательные элементы ЕСТЕСТВЕННО в описание, цели или ловушку.");
        sb.AppendLine("Обязательно придумай интересную ловушку (TrapDescription) и опиши её.");
        sb.AppendLine();
        sb.AppendLine("Сгенерируй квест:");
        return sb.ToString();
    }

    public async System.Threading.Tasks.Task<(GeneratedQuest quest, string rawResponse)> GenerateAsync(QuestTemplate template)
    {
        string prompt = BuildPrompt(template);
        string raw = await _llm.GenerateQuestJsonAsync(prompt);

        if (string.IsNullOrEmpty(raw))
            return (null, raw);

        raw = raw.Trim();
        if (raw.StartsWith("```json")) raw = raw.Substring(7);
        if (raw.StartsWith("```")) raw = raw.Substring(3);
        if (raw.EndsWith("```")) raw = raw.Substring(0, raw.Length - 3);

        try
        {
            var quest = JsonConvert.DeserializeObject<GeneratedQuest>(raw.Trim());
            return (quest, raw);
        }
        catch (JsonException)
        {
            return (null, raw);
        }
    }
}