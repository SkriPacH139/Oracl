using UnityEngine;
using LLMUnity;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("LLM References")]
    public LLM localLLMServer;
    public LLMAgent localAgent;

    [Header("Game Config")]
    public int ReputationToWin = 10;
    public int MaxFailedQuests = 3;

    public GameState State { get; private set; }
    public QuestGenerator Generator { get; private set; }

    private ISaveService _saveService; // <-- Наш новый сервис сохранений

    private readonly List<QuestTemplate> _templates = new List<QuestTemplate>();
    private int _currentTemplateIndex = 0;

    private readonly Dictionary<int, string> _dayStories = new Dictionary<int, string>
    {
        { 1, "Начальник: «Итак, стажёр. Вот твой стол и древний Оракул. Он часто врет. Твоя задача — исправлять его бред и сдавать нормальные ТЗ. У тебя 10 дней.»" },
        { 2, "Коллега: «Слышал, вчера Оракул придумал квест на добычу единорога в выгребной яме. Будь внимателен с ним.»" },
        { 3, "Клиент: «Мне нужен срочный квест! Иначе я пожалуюсь вашему начальству!» (Сегодня награды снижены на 10%)." },
        { 4, "Начальник: «Половина срока прошла. Если не наберешь репутацию, выгоню. И не забудь про ловушки!»" },
        { 5, "Оракул: «Я обновил свои нейронные связи! Теперь я буду галлюцинировать в два раза быстрее!» (Штрафы за провал увеличены)." },
        { 6, "Инспектор: «Добрый день. Я провожу аудит. Покажите мне ваши успешные квесты.»" },
        { 7, "Коллега: «Слышал, в магазине завезли Древний Словарь? Он помогает найти нужные слова в тексте. Рекомендую.»" },
        { 8, "Клиент: «Ваш квест был просто ужасен! Но я готов дать второй шанс... за дополнительную плату.»" },
        { 9, "Начальник: «Остался один день. Завтра я приму решение. Постарайся.»" },
        { 10, "Начальник: «Итак, финальный отчёт. Давай посмотрим, чего ты добился...»" }
    };

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Инициализируем сервис сохранений
        _saveService = new SaveService();
        State = _saveService.Load();

        if (AudioManager.Instance == null)
        {
            var audioObj = new GameObject("AudioManager");
            audioObj.AddComponent<AudioManager>();
        }

        if (localLLMServer != null && string.IsNullOrEmpty(localLLMServer.model))
        {
            // ВАЖНО: Замените имя файла на ТОЧНОЕ название вашей модели, если планируете менять её!
            localLLMServer.model = "Qwen3.5-0.8B-Q4_K_M.gguf";
        }

        IQuestLLMProvider provider;
#if UNITY_WEBGL
        provider = new CloudLLMProvider();
#else
        provider = new LocalLLMProvider(localLLMServer, localAgent);
#endif

        Generator = new QuestGenerator(provider);
        InitializeTemplates();
    }

    private void InitializeTemplates()
    {
        _templates.Add(new QuestTemplate { QuestType = "Kill", Difficulty = "Easy", MinReward = 50, MaxReward = 150, RequiredKeywords = new List<string> { "волк", "лес" }, LocationTheme = "Forest", StoryHook = "Стая волков терроризирует деревню лесорубов." });
        _templates.Add(new QuestTemplate { QuestType = "Fetch", Difficulty = "Medium", MinReward = 100, MaxReward = 250, RequiredKeywords = new List<string> { "амулет", "пещера" }, LocationTheme = "Cave", StoryHook = "Дворянин потерял семейный амулет в древних катакомбах." });
        _templates.Add(new QuestTemplate { QuestType = "Escort", Difficulty = "Hard", MinReward = 200, MaxReward = 500, RequiredKeywords = new List<string> { "караван", "бандиты" }, LocationTheme = "Road", StoryHook = "Каравану с припасами нужно пробиться через опасный перевал." });
        _templates.Add(new QuestTemplate { QuestType = "Puzzle", Difficulty = "Medium", MinReward = 150, MaxReward = 300, RequiredKeywords = new List<string> { "руны", "дверь" }, LocationTheme = "Castle", StoryHook = "Архимаг заперся в своей башне и оставил загадку на двери." });
    }

    public QuestTemplate GetCurrentTemplate()
    {
        if (_currentTemplateIndex >= _templates.Count) _currentTemplateIndex = 0;
        return _templates[_currentTemplateIndex].Clone();
    }

    public string GetDayStory() => _dayStories.ContainsKey(State.CurrentDay) ? _dayStories[State.CurrentDay] : "Обычный рабочий день.";

    public void AdvanceDay()
    {
        _currentTemplateIndex = (_currentTemplateIndex + 1) % _templates.Count;
        State.CurrentDay++;
        State.Energy = State.MaxEnergy;

        if (State.CurrentDay > State.MaxDays)
        {
            State.IsGameFinished = true;
        }
        _saveService.Save(State);
    }

    public void UseEnergy(int amount = 1)
    {
        State.Energy = Mathf.Max(0, State.Energy - amount);
        _saveService.Save(State);
    }

    public void ApplyValidationResult(bool isValid, int reward, int score)
    {
        if (isValid)
        {
            State.Gold += reward;
            if (score >= 90) State.Reputation++;
        }
        else
        {
            State.FailedQuests++;
            State.Gold = Mathf.Max(0, State.Gold - 20);
            if (State.FailedQuests >= MaxFailedQuests) State.IsGameFinished = true;
        }

        if (State.Reputation >= ReputationToWin) State.IsGameFinished = true;
        _saveService.Save(State);
    }

    // Магазин
    public bool BuyCoffee()
    {
        if (State.Gold >= 30 && State.Energy < State.MaxEnergy)
        {
            State.Gold -= 30;
            State.Energy++;
            _saveService.Save(State);
            return true;
        }
        return false;
    }

    public bool BuyThermos()
    {
        if (State.Gold >= 100 && !State.HasThermos)
        {
            State.Gold -= 100;
            State.HasThermos = true;
            State.MaxEnergy = 4;
            State.Energy = 4;
            _saveService.Save(State);
            return true;
        }
        return false;
    }

    public bool BuyDictionary()
    {
        if (State.Gold >= 150 && !State.HasDictionary)
        {
            State.Gold -= 150;
            State.HasDictionary = true;
            _saveService.Save(State);
            return true;
        }
        return false;
    }

    // Добавляем метод для удаления сохранения (нужен для кнопки "Начать заново")
    public void DeleteSave()
    {
        _saveService.DeleteSave();
    }

    public bool IsGameOver() => State.IsGameFinished;
    public bool IsVictory() => State.Reputation >= ReputationToWin;
}