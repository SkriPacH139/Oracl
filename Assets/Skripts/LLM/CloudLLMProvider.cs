using System.Threading.Tasks;
using UnAI.Core;

public class CloudLLMProvider : IQuestLLMProvider
{
    public async Task<string> GenerateQuestJsonAsync(string prompt)
    {
        // Используем UnaiManager для отправки запроса в облако
        return await UnaiManager.Instance.QuickChatAsync(prompt);
    }
}