using System.Threading.Tasks;

public interface IQuestLLMProvider
{
    Task<string> GenerateQuestJsonAsync(string prompt);
}