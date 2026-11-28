using System;
using System.Linq;
using System.Threading.Tasks;
using LLMUnity;
using OracleBureau;

public class LocalLLMProvider : IQuestLLMProvider, IBureauOracle
{
    private readonly LLM server;
    private readonly LLMAgent agent;
    private Task<string> pending;

    private const string AuditGrammar = "root ::= \"{\\\"observation\\\":\\\"\" [^\"\\\\\\x00-\\x1F]+ \"\\\",\\\"verdict\\\":\\\"\" (\"pass\" | \"revise\") \"\\\"}\"";
    private const string CaseGrammar = "root ::= \"{\\\"title\\\":\\\"\" phrase \"\\\",\\\"client\\\":\\\"\" name \", \" phrase \"\\\",\\\"premise\\\":\\\"\" phrase \"\\\",\\\"objective\\\":\\\"\" \"@ACTION@ \" phrase \"\\\"}\"\nphrase ::= [\\u0400-\\u04ff] [\\u0400-\\u04ff0-9 .,!?;:()]{1,109}\nname ::= [\\u0410-\\u042f\\u0401] [\\u0400-\\u04ff ]{1,28}";

    public LocalLLMProvider(LLM llmServer, LLMAgent llmAgent)
    {
        server = llmServer;
        agent = llmAgent;
    }

    public async Task<string> GenerateQuestJsonAsync(string prompt)
    {
        if (server != null) await server.WaitUntilReady();
        if (agent == null) throw new InvalidOperationException("Агент LLM не назначен.");
        return await agent.Chat(prompt);
    }

    public Task<string> AuditAsync(string prompt) => RequestAsync(prompt,
        "Audit quest drafts written in Russian. State a concrete observation in Russian before deciding whether the draft meets the requirement.",
        AuditGrammar, 0f, 130, 0);

    public Task<string> GenerateCaseAsync(string prompt, string action, int seed) => RequestAsync(prompt,
        "Ты сценарист фэнтези. Пиши по-русски. Придумывай короткие конкретные приключения для городского Бюро.",
        CaseGrammar.Replace("@ACTION@", string.Concat(action.Select(letter => $"\\u{(int)letter:X4}"))), 0.75f, 285, seed);

    private async Task<string> RequestAsync(string prompt, string systemPrompt, string grammar, float temperature, int tokens, int seed)
    {
        if (server == null || agent == null || server.failed)
            throw new InvalidOperationException("Модель недоступна.");

        Task ready = server.WaitUntilReady();
        if (await Task.WhenAny(ready, Task.Delay(TimeSpan.FromSeconds(75))) != ready)
            throw new TimeoutException("Модель ещё загружается.");
        await ready;
        if (!server.started) throw new InvalidOperationException("Модель не запустилась.");
        if (pending != null && !pending.IsCompleted)
            throw new InvalidOperationException("Предыдущий запрос ещё завершается.");

        agent.systemPrompt = systemPrompt;
        agent.temperature = temperature;
        agent.numPredict = tokens;
        agent.seed = seed;
        agent.grammar = grammar;
        pending = agent.Chat(prompt, addToHistory: false);
        if (await Task.WhenAny(pending, Task.Delay(TimeSpan.FromSeconds(75))) != pending)
        {
            agent.CancelRequests();
            throw new TimeoutException("Оракул не ответил вовремя.");
        }
        return await pending;
    }
}
