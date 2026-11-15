using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

public class QuestBureauUI : MonoBehaviour
{
    [Header("UI Document")]
    public UIDocument uiDocument;

    private VisualElement _root;
    private Label _headerLabel;
    private Label _statsLabel;
    private Label _templateLabel;
    private Label _storyLabel;
    private Label _validationLabel;

    private Button _generateButton;
    private Button _validateButton;
    private Button _nextDayButton;
    private Button _shopButton;
    private Button _hintButton;

    private VisualElement _dayStoryOverlay;
    private VisualElement _shopOverlay;
    private VisualElement _gameOverPanel;

    private TextField _inputTitle;
    private TextField _inputDescription;
    private TextField _inputQuestType;
    private TextField _inputDifficulty;
    private TextField _inputReward;
    private TextField _inputLocation;
    private TextField _inputObjectives;
    private TextField _inputTrap;

    private QuestTemplate _currentTemplate;
    private GeneratedQuest _currentGenerated;
    private Coroutine _typingCoroutine;

    void Start()
    {
        _root = uiDocument.rootVisualElement;
        if (_root == null) return;

        BuildUI();
        LoadNextTemplate();
        ShowDayStory();
    }

    private void BuildUI()
    {
        _root.Clear();
        _root.style.backgroundColor = new Color(0.05f, 0.05f, 0.05f);
        _root.style.flexGrow = 1;

        var mainContainer = new VisualElement();
        mainContainer.style.flexGrow = 1;
        mainContainer.style.alignItems = Align.Center;
        mainContainer.style.justifyContent = Justify.Center;
        mainContainer.style.paddingTop = 20;
        mainContainer.style.paddingBottom = 20;

        var contentBox = new VisualElement();
        contentBox.style.width = Length.Percent(90);
        contentBox.style.maxWidth = 900;
        contentBox.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f);
        contentBox.style.paddingTop = 25;
        contentBox.style.paddingBottom = 25;
        contentBox.style.paddingLeft = 25;
        contentBox.style.paddingRight = 25;
        contentBox.style.borderTopLeftRadius = 12;
        contentBox.style.borderTopRightRadius = 12;
        contentBox.style.borderBottomLeftRadius = 12;
        contentBox.style.borderBottomRightRadius = 12;

        // Шапка
        _headerLabel = new Label("БЮРО КВЕСТОВ");
        _headerLabel.style.color = new Color(0.9f, 0.9f, 1f);
        _headerLabel.style.fontSize = 38;
        _headerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        _headerLabel.style.marginBottom = 5;
        _headerLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        contentBox.Add(_headerLabel);

        // Статистика
        _statsLabel = new Label();
        _statsLabel.style.color = new Color(0.6f, 0.6f, 0.6f);
        _statsLabel.style.fontSize = 16;
        _statsLabel.style.marginBottom = 20;
        _statsLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        contentBox.Add(_statsLabel);

        // Панель ТЗ
        var templatePanel = CreatePanel("ШАБЛОН КВЕСТА (ТЗ)", out _templateLabel);
        _storyLabel = new Label();
        _storyLabel.style.color = new Color(0.8f, 0.7f, 0.5f);
        _storyLabel.style.marginTop = 5;
        _storyLabel.style.whiteSpace = WhiteSpace.Normal;
        templatePanel.Add(_storyLabel);
        templatePanel.style.marginBottom = 15;
        contentBox.Add(templatePanel);

        // Редактор
        var editPanel = new VisualElement();
        editPanel.style.borderTopWidth = 1;
        editPanel.style.borderBottomWidth = 1;
        editPanel.style.borderLeftWidth = 1;
        editPanel.style.borderRightWidth = 1;
        editPanel.style.borderTopColor = new Color(0.3f, 0.3f, 0.3f);
        editPanel.style.borderBottomColor = new Color(0.3f, 0.3f, 0.3f);
        editPanel.style.borderLeftColor = new Color(0.3f, 0.3f, 0.3f);
        editPanel.style.borderRightColor = new Color(0.3f, 0.3f, 0.3f);
        editPanel.style.paddingTop = 15;
        editPanel.style.paddingBottom = 15;
        editPanel.style.paddingLeft = 15;
        editPanel.style.paddingRight = 15;
        editPanel.style.marginBottom = 15;
        editPanel.style.backgroundColor = new Color(0.08f, 0.08f, 0.08f);

        var editTitle = new Label("РЕДАКТОР КВЕСТА");
        editTitle.style.color = new Color(0.8f, 0.8f, 0.8f);
        editTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
        editTitle.style.marginBottom = 15;
        editPanel.Add(editTitle);

        var grid = new VisualElement();
        grid.style.flexDirection = FlexDirection.Row;
        grid.style.flexWrap = Wrap.Wrap;

        _inputTitle = CreateInputField(grid, "Название:", 100);
        _inputQuestType = CreateInputField(grid, "Тип:", 45);
        _inputDifficulty = CreateInputField(grid, "Сложность:", 45);
        _inputReward = CreateInputField(grid, "Награда:", 45);
        _inputLocation = CreateInputField(grid, "Локация:", 45);
        editPanel.Add(grid);

        _inputDescription = CreateInputField(editPanel, "Описание:", 100);
        _inputObjectives = CreateInputField(editPanel, "Цели (каждая с новой строки):", 100);
        _inputObjectives.multiline = true;
        _inputObjectives.style.height = 50;
        _inputTrap = CreateInputField(editPanel, "Ловушка / Опасность:", 100);
        _inputTrap.multiline = true;
        _inputTrap.style.height = 40;

        contentBox.Add(editPanel);

        // Валидация
        _validationLabel = new Label();
        _validationLabel.style.color = Color.white;
        _validationLabel.style.fontSize = 16;
        _validationLabel.style.marginBottom = 20;
        _validationLabel.style.whiteSpace = WhiteSpace.Normal;
        _validationLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        contentBox.Add(_validationLabel);

        // Кнопки
        var buttonRow = new VisualElement();
        buttonRow.style.flexDirection = FlexDirection.Row;
        buttonRow.style.justifyContent = Justify.Center;

        _generateButton = CreateButton("СГЕНЕРИРОВАТЬ (1 Энергия)", new Color(0.8f, 0.8f, 0.9f), Color.black);
        _generateButton.clicked += OnGenerateClicked;
        buttonRow.Add(_generateButton);

        _validateButton = CreateButton("ПРОВЕРИТЬ (1 Энергия)", new Color(0.2f, 0.8f, 0.4f), Color.black);
        _validateButton.clicked += OnValidateClicked;
        SetButtonState(_validateButton, false, new Color(0.2f, 0.8f, 0.4f));
        buttonRow.Add(_validateButton);

        contentBox.Add(buttonRow);

        var buttonRow2 = new VisualElement();
        buttonRow2.style.flexDirection = FlexDirection.Row;
        buttonRow2.style.justifyContent = Justify.Center;
        buttonRow2.style.marginTop = 10;

        _hintButton = CreateButton("ПОДСКАЗКА", new Color(0.8f, 0.6f, 0.2f), Color.black);
        _hintButton.clicked += OnHintClicked;
        SetButtonState(_hintButton, false, new Color(0.8f, 0.6f, 0.2f));
        buttonRow2.Add(_hintButton);

        _shopButton = CreateButton("МАГАЗИН", new Color(0.6f, 0.4f, 0.8f), Color.white);
        _shopButton.clicked += ToggleShop;
        buttonRow2.Add(_shopButton);

        _nextDayButton = CreateButton("ЗАКОНЧИТЬ ДЕНЬ", new Color(0.4f, 0.4f, 0.4f), Color.white);
        _nextDayButton.clicked += OnNextDayClicked;
        buttonRow2.Add(_nextDayButton);

        contentBox.Add(buttonRow2);
        mainContainer.Add(contentBox);
        _root.Add(mainContainer);

        BuildOverlays(contentBox);
        UpdateUI();
    }

    private void BuildOverlays(VisualElement parent)
    {
        // Game Over
        _gameOverPanel = new VisualElement();
        _gameOverPanel.style.display = DisplayStyle.None;
        _gameOverPanel.style.marginTop = 20;
        _gameOverPanel.style.paddingTop = 20;
        _gameOverPanel.style.borderTopWidth = 2;
        _gameOverPanel.style.borderTopColor = Color.white;
        _gameOverPanel.style.alignItems = Align.Center;

        var gameOverLabel = new Label();
        gameOverLabel.name = "GameOverLabel";
        gameOverLabel.style.color = Color.white;
        gameOverLabel.style.fontSize = 24;
        gameOverLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        gameOverLabel.style.marginBottom = 10;
        _gameOverPanel.Add(gameOverLabel);

        var restartButton = CreateButton("НАЧАТЬ ЗАНОВО", Color.white, Color.black);
        restartButton.clicked += OnRestartClicked;
        _gameOverPanel.Add(restartButton);
        parent.Add(_gameOverPanel);

        // День: Оверлей с сюжетом (Служебная записка)
        _dayStoryOverlay = CreateOverlay("");

        var storySheet = new VisualElement();
        storySheet.style.backgroundColor = new Color(0.12f, 0.12f, 0.12f);
        storySheet.style.borderTopWidth = 2;
        storySheet.style.borderBottomWidth = 2;
        storySheet.style.borderLeftWidth = 2;
        storySheet.style.borderRightWidth = 2;
        storySheet.style.borderTopColor = new Color(0.8f, 0.7f, 0.5f);
        storySheet.style.borderBottomColor = new Color(0.8f, 0.7f, 0.5f);
        storySheet.style.borderLeftColor = new Color(0.8f, 0.7f, 0.5f);
        storySheet.style.borderRightColor = new Color(0.8f, 0.7f, 0.5f);
        storySheet.style.borderTopLeftRadius = 8;
        storySheet.style.borderTopRightRadius = 8;
        storySheet.style.borderBottomLeftRadius = 8;
        storySheet.style.borderBottomRightRadius = 8;
        storySheet.style.paddingTop = 40;
        storySheet.style.paddingBottom = 40;
        storySheet.style.paddingLeft = 50;
        storySheet.style.paddingRight = 50;
        storySheet.style.alignItems = Align.Center;
        storySheet.style.width = Length.Percent(85);
        storySheet.style.maxWidth = 800;

        var storyTitleLabel = new Label("СЛУЖЕБНАЯ ЗАПИСКА");
        storyTitleLabel.style.color = new Color(0.8f, 0.7f, 0.5f);
        storyTitleLabel.style.fontSize = 20;
        storyTitleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        storyTitleLabel.style.marginBottom = 20;
        storyTitleLabel.style.letterSpacing = 2;
        storySheet.Add(storyTitleLabel);

        var storyText = new Label { name = "StoryText" };
        storyText.style.whiteSpace = WhiteSpace.Normal;
        storyText.style.marginBottom = 40;
        storyText.style.fontSize = 22;
        storyText.style.color = Color.white;
        storyText.style.unityTextAlign = TextAnchor.MiddleCenter;        
        storySheet.Add(storyText);

        var startDayBtn = CreateButton("ПРИСТУПИТЬ К РАБОТЕ", new Color(0.2f, 0.8f, 0.4f), Color.black);
        startDayBtn.style.marginLeft = 0;
        startDayBtn.style.marginRight = 0;
        startDayBtn.clicked += () => { _dayStoryOverlay.style.display = DisplayStyle.None; UpdateUI(); };
        storySheet.Add(startDayBtn);

        _dayStoryOverlay.Add(storySheet);
        parent.Add(_dayStoryOverlay);

        // Магазин: Оверлей
        _shopOverlay = CreateOverlay("");

        var shopSheet = new VisualElement();
        shopSheet.style.backgroundColor = new Color(0.1f, 0.1f, 0.1f);
        shopSheet.style.borderTopWidth = 2;
        shopSheet.style.borderBottomWidth = 2;
        shopSheet.style.borderLeftWidth = 2;
        shopSheet.style.borderRightWidth = 2;
        shopSheet.style.borderTopColor = new Color(0.6f, 0.4f, 0.8f);
        shopSheet.style.borderBottomColor = new Color(0.6f, 0.4f, 0.8f);
        shopSheet.style.borderLeftColor = new Color(0.6f, 0.4f, 0.8f);
        shopSheet.style.borderRightColor = new Color(0.6f, 0.4f, 0.8f);
        shopSheet.style.borderTopLeftRadius = 8;
        shopSheet.style.borderTopRightRadius = 8;
        shopSheet.style.borderBottomLeftRadius = 8;
        shopSheet.style.borderBottomRightRadius = 8;
        shopSheet.style.paddingTop = 30;
        shopSheet.style.paddingBottom = 30;
        shopSheet.style.paddingLeft = 40;
        shopSheet.style.paddingRight = 40;
        shopSheet.style.alignItems = Align.Center;
        shopSheet.style.width = Length.Percent(80);
        shopSheet.style.maxWidth = 600;

        var shopTitle = new Label("МАГАЗИН БЮРО");
        shopTitle.style.color = new Color(0.6f, 0.4f, 0.8f);
        shopTitle.style.fontSize = 24;
        shopTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
        shopTitle.style.marginBottom = 20;
        shopSheet.Add(shopTitle);

        var shopContent = new VisualElement();
        shopContent.style.width = Length.Percent(100);

        var coffeeBtn = CreateButton("КУПИТЬ КОФЕ (+1 Энергия) - 30g", new Color(0.8f, 0.6f, 0.2f), Color.black);
        coffeeBtn.style.marginLeft = 0; coffeeBtn.style.marginRight = 0;
        coffeeBtn.clicked += () => {
            if (GameManager.Instance.BuyCoffee()) _validationLabel.text = "Кофе куплен! +1 Энергия.";
            else _validationLabel.text = "Недостаточно золота или энергия полна.";
            UpdateUI();
        };
        shopContent.Add(coffeeBtn);

        var thermosBtn = CreateButton("КУПИТЬ ТЕРМОС (+1 Макс. Энергия) - 100g", new Color(0.4f, 0.6f, 0.8f), Color.black);
        thermosBtn.style.marginLeft = 0; thermosBtn.style.marginRight = 0;
        thermosBtn.clicked += () => {
            if (GameManager.Instance.BuyThermos()) _validationLabel.text = "Термос куплен! Теперь у вас 4 энергии.";
            else _validationLabel.text = "Недостаточно золота или уже куплено.";
            UpdateUI();
        };
        shopContent.Add(thermosBtn);

        var dictBtn = CreateButton("СЛОВАРЬ (Подсказки) - 150g", new Color(0.6f, 0.4f, 0.8f), Color.white);
        dictBtn.style.marginLeft = 0; dictBtn.style.marginRight = 0;
        dictBtn.clicked += () => {
            if (GameManager.Instance.BuyDictionary()) _validationLabel.text = "Словарь куплен! Доступна кнопка 'Подсказка'.";
            else _validationLabel.text = "Недостаточно золота или уже куплено.";
            UpdateUI();
        };
        shopContent.Add(dictBtn);

        var closeShopBtn = CreateButton("ЗАКРЫТЬ", Color.gray, Color.white);
        closeShopBtn.style.marginLeft = 0; closeShopBtn.style.marginRight = 0;
        closeShopBtn.style.marginTop = 20;
        closeShopBtn.clicked += ToggleShop;
        shopContent.Add(closeShopBtn);

        shopSheet.Add(shopContent);
        _shopOverlay.Add(shopSheet);
        parent.Add(_shopOverlay);
    }

    private VisualElement CreateOverlay(string title)
    {
        var overlay = new VisualElement();
        overlay.style.position = Position.Absolute;
        overlay.style.top = 0; overlay.style.bottom = 0; overlay.style.left = 0; overlay.style.right = 0;
        overlay.style.backgroundColor = new Color(0.02f, 0.02f, 0.02f, 1f); // Полностью непрозрачный фон
        overlay.style.justifyContent = Justify.Center;
        overlay.style.alignItems = Align.Center;
        overlay.style.display = DisplayStyle.None;

        if (!string.IsNullOrEmpty(title))
        {
            var titleLabel = new Label(title);
            titleLabel.style.color = Color.white;
            titleLabel.style.fontSize = 24;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.marginBottom = 15;
            overlay.Add(titleLabel);
        }

        return overlay;
    }

    private void ShowDayStory()
    {
        if (GameManager.Instance.IsGameOver()) { CheckGameOver(); return; }

        var storyText = _dayStoryOverlay.Q<Label>("StoryText");
        string bossMessage = GameManager.Instance.GetDayStory();

        // Используем rich text тег <line-height=...> для увеличения межстрочного интервала
        storyText.text = $"<line-height=140%>День {GameManager.Instance.State.CurrentDay}\n\n{bossMessage}</line-height>";
        _dayStoryOverlay.style.display = DisplayStyle.Flex;
    }

    private void ToggleShop()
    {
        _shopOverlay.style.display = _shopOverlay.style.display == DisplayStyle.Flex ? DisplayStyle.None : DisplayStyle.Flex;
    }

    private void OnHintClicked()
    {
        if (!GameManager.Instance.State.HasDictionary) return;
        var keywords = _currentTemplate.RequiredKeywords;
        _validationLabel.text = $"Словарь подсказывает, что в квесте должны быть слова: {string.Join(", ", keywords)}";
        _validationLabel.style.color = new Color(0.8f, 0.6f, 0.2f);
    }

    private void UpdateUI()
    {
        var s = GameManager.Instance.State;
        _statsLabel.text = $"День: {s.CurrentDay} / {s.MaxDays}  |  " +
                           $"Репутация: {s.Reputation} / {GameManager.Instance.ReputationToWin}  |  " +
                           $"Золото: {s.Gold}  |  " +
                           $"Провалы: {s.FailedQuests} / {GameManager.Instance.MaxFailedQuests}  |  " +
                           $"Энергия: {s.Energy} / {s.MaxEnergy}";

        bool hasEnergy = s.Energy > 0;
        SetButtonState(_generateButton, hasEnergy, new Color(0.8f, 0.8f, 0.9f));
        SetButtonState(_hintButton, s.HasDictionary, new Color(0.8f, 0.6f, 0.2f));

        if (GameManager.Instance.IsGameOver()) CheckGameOver();
    }

    private async void OnGenerateClicked()
    {
        // ЗАЩИТА ОТ ВЫЛЕТА: Если шаблон пуст, не даем нажать кнопку
        if (_currentTemplate == null)
        {
            _validationLabel.text = "Ошибка: Шаблон квеста не загружен. Перезапустите игру.";
            _validationLabel.style.color = Color.red;
            return;
        }

        if (GameManager.Instance.State.Energy <= 0) return;

        GameManager.Instance.UseEnergy();
        UpdateUI();

        SetButtonState(_generateButton, false, new Color(0.8f, 0.8f, 0.9f));
        SetButtonState(_validateButton, false, new Color(0.2f, 0.8f, 0.4f));
        _validationLabel.text = "LLM пишет черновик...";
        _validationLabel.style.color = new Color(0.8f, 0.8f, 0.9f);
        ClearInputFields();

        try
        {
            var (quest, raw) = await GameManager.Instance.Generator.GenerateAsync(_currentTemplate);

            if (quest == null)
            {
                _validationLabel.text = "Ошибка парсинга JSON. Попробуйте еще раз.";
                _validationLabel.style.color = Color.red;
                SetButtonState(_generateButton, GameManager.Instance.State.Energy > 0, new Color(0.8f, 0.8f, 0.9f));
            }
            else
            {
                _currentGenerated = quest;
                PopulateInputFields(quest);

                _validationLabel.text = "Черновик готов. Проверьте и исправьте!";
                _validationLabel.style.color = Color.white;
                SetButtonState(_validateButton, GameManager.Instance.State.Energy > 0, new Color(0.2f, 0.8f, 0.4f));
            }
        }
        catch (System.Exception e)
        {
            _validationLabel.text = $"Ошибка: {e.Message}";
            _validationLabel.style.color = Color.red;
        }
        UpdateUI();
    }

    private void OnValidateClicked()
    {
      

        
        if (GameManager.Instance.State.Energy <= 0) return;
        GameManager.Instance.UseEnergy();
        UpdateUI();

        SetButtonState(_validateButton, false, new Color(0.2f, 0.8f, 0.4f));

        var editedQuest = new GeneratedQuest
        {
            Title = _inputTitle.value,
            Description = _inputDescription.value,
            QuestType = _inputQuestType.value,
            Difficulty = _inputDifficulty.value,
            Location = _inputLocation.value,
            TrapDescription = _inputTrap.value,
            Objectives = _inputObjectives.value.Split('\n').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList()
        };

        var result = QuestValidator.Validate(_currentTemplate, editedQuest);

        if (result.IsValid)
        {
            // Награда зависит от качества! (Score 100 = полная награда, Score 70 = 70% награды)
            int finalReward = Mathf.RoundToInt(editedQuest.Reward * (result.Score / 100f));

            _validationLabel.text = $"✅ КВЕСТ ПРИНЯТ! Оценка: {result.Score}/100.\nКлиент заплатил {finalReward} золота.";
            _validationLabel.style.color = new Color(0.2f, 0.9f, 0.4f);

            // Отнимаем энергию, даем золото, повышаем репутацию только если Score > 90
            GameManager.Instance.ApplyValidationResult(true, finalReward, result.Score);
        }
        else
        {
            string errorStr = string.Join("\n", result.Errors.Select(e => "  • " + e));
            string warnStr = result.Warnings.Count > 0 ? "\nПредупреждения:\n" + string.Join("\n", result.Warnings.Select(w => "  ⚠ " + w)) : "";

            _validationLabel.text = $"❌ КВЕСТ НЕ ПРИНЯТ! Оценка: {result.Score}/100.\n{errorStr}{warnStr}";
            _validationLabel.style.color = new Color(0.9f, 0.3f, 0.3f);

            GameManager.Instance.ApplyValidationResult(false, 0, result.Score);
        }

        UpdateUI();
        CheckGameOver();

    }

    private void OnNextDayClicked()
    {
        if (GameManager.Instance.IsGameOver()) return;
        GameManager.Instance.AdvanceDay();
        if (GameManager.Instance.IsGameOver()) CheckGameOver();
        else
        {
            ShowDayStory();
            LoadNextTemplate();
            UpdateUI();
        }
    }

    private void CheckGameOver()
    {
        if (GameManager.Instance.IsGameOver())
        {
            _dayStoryOverlay.style.display = DisplayStyle.None;
            _shopOverlay.style.display = DisplayStyle.None;
            _gameOverPanel.style.display = DisplayStyle.Flex;

            SetButtonState(_generateButton, false, new Color(0.8f, 0.8f, 0.9f));
            SetButtonState(_validateButton, false, new Color(0.2f, 0.8f, 0.4f));
            SetButtonState(_nextDayButton, false, Color.gray);

            var label = _gameOverPanel.Q<Label>("GameOverLabel");

            if (GameManager.Instance.IsVictory())
            {
                label.text = "🏆 ПОБЕДА! Вы прошли испытательный срок, и Бюро процветает.";
                label.style.color = new Color(0.2f, 0.9f, 0.4f);
            }
            else
            {
                label.text = "💀 ИГРА ОКОНЧЕНА. Начальство уволило вас, Бюро разорено.";
                label.style.color = new Color(0.9f, 0.3f, 0.3f);
            }
        }
    }

    private void LoadNextTemplate()
    {
        _currentTemplate = GameManager.Instance.GetCurrentTemplate();

        _templateLabel.text = $"Тип: {_currentTemplate.QuestType} | Сложность: {_currentTemplate.Difficulty} | Награда: {_currentTemplate.MinReward}–{_currentTemplate.MaxReward}\n" +
                              $"Локация: {_currentTemplate.LocationTheme}\n" +
                              $"ОБЯЗАТЕЛЬНО УПОМЯНУТЬ: {string.Join(", ", _currentTemplate.RequiredKeywords)}";

        _storyLabel.text = $"Сюжет: {_currentTemplate.StoryHook}";
        ClearInputFields();
    }

    private void ClearInputFields()
    {
        _inputTitle.SetValueWithoutNotify("");
        _inputDescription.SetValueWithoutNotify("");
        _inputQuestType.SetValueWithoutNotify("");
        _inputDifficulty.SetValueWithoutNotify("");
        _inputReward.SetValueWithoutNotify("0");
        _inputLocation.SetValueWithoutNotify("");
        _inputObjectives.SetValueWithoutNotify("");
        _inputTrap.SetValueWithoutNotify("");
    }

    private void PopulateInputFields(GeneratedQuest quest)
    {
        _inputTitle.SetValueWithoutNotify(quest.Title ?? "");
        _inputQuestType.SetValueWithoutNotify(quest.QuestType ?? "");
        _inputDifficulty.SetValueWithoutNotify(quest.Difficulty ?? "");
        _inputReward.SetValueWithoutNotify(quest.Reward.ToString());
        _inputLocation.SetValueWithoutNotify(quest.Location ?? "");
        _inputObjectives.SetValueWithoutNotify(string.Join("\n", quest.Objectives ?? new List<string>()));
        _inputTrap.SetValueWithoutNotify(quest.TrapDescription ?? "");

        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _typingCoroutine = StartCoroutine(TypewriterEffect(_inputDescription, quest.Description ?? ""));
    }

    private IEnumerator TypewriterEffect(TextField field, string text)
    {
        field.SetValueWithoutNotify("");
        foreach (char c in text)
        {
            field.SetValueWithoutNotify(field.value + c);
            yield return new WaitForSeconds(0.01f);
        }
    }

    private void SetButtonState(Button btn, bool state, Color activeColor)
    {
        btn.SetEnabled(state);
        btn.style.backgroundColor = state ? activeColor : new Color(0.2f, 0.2f, 0.2f);
        btn.style.color = state ? Color.black : new Color(0.4f, 0.4f, 0.4f);
    }

    private TextField CreateInputField(VisualElement parent, string labelText, float widthPercent)
    {
        var container = new VisualElement();
        container.style.width = Length.Percent(widthPercent);
        container.style.marginBottom = 8;
        container.style.paddingRight = 5;

        var label = new Label(labelText);
        label.style.color = new Color(0.6f, 0.6f, 0.6f);
        label.style.fontSize = 12;
        label.style.marginBottom = 2;
        container.Add(label);

        var textField = new TextField();
        textField.style.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
        textField.style.borderTopLeftRadius = 4; textField.style.borderTopRightRadius = 4;
        textField.style.borderBottomLeftRadius = 4; textField.style.borderBottomRightRadius = 4;

        textField.Q("unity-text-input").style.backgroundColor = Color.clear;
        textField.Q("unity-text-input").style.color = Color.white;
        textField.Q("unity-text-input").style.borderTopWidth = 0;
        textField.Q("unity-text-input").style.borderBottomWidth = 0;
        textField.Q("unity-text-input").style.borderLeftWidth = 0;
        textField.Q("unity-text-input").style.borderRightWidth = 0;

        container.Add(textField);
        parent.Add(container);
        return textField;
    }

    private VisualElement CreatePanel(string title, out Label contentLabel)
    {
        var panel = new VisualElement();
        panel.style.borderTopWidth = 1; panel.style.borderBottomWidth = 1;
        panel.style.borderLeftWidth = 1; panel.style.borderRightWidth = 1;
        panel.style.borderTopColor = new Color(0.3f, 0.3f, 0.3f); panel.style.borderBottomColor = new Color(0.3f, 0.3f, 0.3f);
        panel.style.borderLeftColor = new Color(0.3f, 0.3f, 0.3f); panel.style.borderRightColor = new Color(0.3f, 0.3f, 0.3f);
        panel.style.paddingTop = 12; panel.style.paddingBottom = 12; panel.style.paddingLeft = 12; panel.style.paddingRight = 12;
        panel.style.borderTopLeftRadius = 6; panel.style.borderTopRightRadius = 6;
        panel.style.borderBottomLeftRadius = 6; panel.style.borderBottomRightRadius = 6;

        var titleLabel = new Label(title);
        titleLabel.style.color = Color.white;
        titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        titleLabel.style.marginBottom = 5;
        panel.Add(titleLabel);

        contentLabel = new Label("...");
        contentLabel.style.color = new Color(0.9f, 0.9f, 0.9f);
        contentLabel.style.whiteSpace = WhiteSpace.Normal;
        panel.Add(contentLabel);

        return panel;
    }

    private Button CreateButton(string text, Color bgColor, Color textColor)
    {
        var button = new Button();
        button.text = text;
        button.style.backgroundColor = bgColor;
        button.style.color = textColor;
        button.style.fontSize = 14;
        button.style.paddingTop = 10; button.style.paddingBottom = 10; button.style.paddingLeft = 15; button.style.paddingRight = 15;
        button.style.marginRight = 10; button.style.marginLeft = 10; button.style.marginBottom = 10;
        button.style.unityFontStyleAndWeight = FontStyle.Bold;
        button.style.borderTopLeftRadius = 6; button.style.borderTopRightRadius = 6;
        button.style.borderBottomLeftRadius = 6; button.style.borderBottomRightRadius = 6;

        button.RegisterCallback<MouseEnterEvent>(evt => { if (button.enabledSelf) button.style.opacity = 0.8f; });
        button.RegisterCallback<MouseLeaveEvent>(evt => { if (button.enabledSelf) button.style.opacity = 1f; });
        button.clicked += () => AudioManager.Instance?.PlayClickSound();
        button.RegisterCallback<PointerDownEvent>(evt => { if (button.enabledSelf) button.style.scale = new StyleScale(new Scale(new Vector2(0.95f, 0.95f))); });
        button.RegisterCallback<PointerUpEvent>(evt => button.style.scale = new StyleScale(new Scale(Vector2.one)));

        return button;
    }

    private void OnRestartClicked()
    {
        GameManager.Instance.DeleteSave();
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}