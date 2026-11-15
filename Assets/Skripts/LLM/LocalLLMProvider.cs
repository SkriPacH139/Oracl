using System.Threading.Tasks;
using LLMUnity;

public class LocalLLMProvider : IQuestLLMProvider
{
    private readonly LLM _llmServer;
    private readonly LLMAgent _agent;

    public LocalLLMProvider(LLM llmServer, LLMAgent agent)
    {
        _llmServer = llmServer;
        _agent = agent;
    }

    public async Task<string> GenerateQuestJsonAsync(string prompt)
    {
        
        if (_llmServer != null)
        {
            await _llmServer.WaitUntilReady();
        }
        
        if (_agent == null)
        {
            throw new System.Exception("LLMAgent не назначен в инспекторе!");
        }

       
        return await _agent.Chat(prompt);
    }
}