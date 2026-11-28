using System;
using OracleBureau;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(GameManager))]
public sealed class QuestBureauUI : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    private GameManager game;
    private VisualElement desk;
    private VisualElement safe;
    private VisualElement note;
    private VisualElement workspace;
    private VisualElement final;
    private VisualElement modeMenu;
    private VisualElement generation;
    private VisualElement archiveEdits;
    private ScrollView scroll;
    private TextField input;
    private Button review;
    private Button seal;
    private Button aside;
    private Button menu;
    private Button generateRetry;
    private Button[] editChoices;
    private Button[] tabs;
    private VisualElement[] cards;
    private bool compact;
    private int tab;
    private BureauCase displayed;
    private Rect lastSafeArea;
    private Vector2 lastLayout;
    private Sprite badgeSprite;
    private Sprite officeSprite;

    private void Start()
    {
        game = GetComponent<GameManager>();
        VisualElement root = uiDocument.rootVisualElement;
        var layout = Resources.Load<VisualTreeAsset>("Bureau/Desk");
        if (layout == null)
        {
            Debug.LogError("Не найден интерфейс Бюро.");
            return;
        }
        layout.CloneTree(root);
        // Fill the UIDocument panel with the cloned desk.
        root.ElementAt(0).style.flexGrow = 1;
        root.ElementAt(0).style.minHeight = 0;
        desk = root.Q("desk");
        safe = desk.Q("safe");
        note = desk.Q("note");
        workspace = desk.Q("workspace");
        final = desk.Q("final");
        modeMenu = desk.Q("mode-menu");
        generation = desk.Q("generation");
        archiveEdits = desk.Q("archive-edits");
        scroll = desk.Q<ScrollView>("board-scroll");
        scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
        input = desk.Q<TextField>("draft");
        input.maxLength = BureauAudit.MaxDraftLength;

        tabs = new[] { desk.Q<Button>("brief-tab"), desk.Q<Button>("draft-tab"), desk.Q<Button>("diff-tab") };
        cards = new[] { desk.Q("brief-card"), desk.Q("draft-card"), desk.Q("diff-card") };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].clicked += () =>
            {
                SetTab(index);
                Click();
            };
        }

        input.RegisterValueChangedCallback(change => game.Edit(change.newValue));
        review = Bind("review", async () =>
        {
            input.Blur();
            await game.ReviewAsync();
            if (compact && game.Verdict != AuditVerdict.Invalid)
                scroll.schedule.Execute(() => scroll.ScrollTo(note));
        });
        seal = Bind("seal", async () => await game.SealAsync());
        aside = Bind("aside", async () => await game.SetAsideAsync());
        Bind("restart", async () => await game.RestartAsync());
        menu = Bind("menu-button", game.Menu);
        Bind("archive-mode", async () => await game.PlayAsync(BureauMode.Archive));
        Bind("oracle-mode", async () => await game.PlayAsync(BureauMode.Oracle));
        generateRetry = Bind("generate-retry", async () => await game.PrepareCaseAsync());
        editChoices = new[] { desk.Q<Button>("edit-one"), desk.Q<Button>("edit-two"), desk.Q<Button>("edit-three") };
        foreach (Button choice in editChoices)
        {
            choice.clicked += () =>
            {
                Click();
                game.Edit(choice.text);
                input.SetValueWithoutNotify(game.Draft);
            };
        }
        desk.RegisterCallback<GeometryChangedEvent>(_ => Resize());
        ApplyArt();
        game.Changed += Refresh;
        Refresh();
    }

    private void Update()
    {
        if (desk != null && Screen.safeArea != lastSafeArea) Resize();
    }

    private void OnDestroy()
    {
        if (game != null) game.Changed -= Refresh;
        if (badgeSprite != null) Destroy(badgeSprite);
        if (officeSprite != null) Destroy(officeSprite);
    }

    private Button Bind(string name, Action action)
    {
        Button button = desk.Q<Button>(name);
        button.clicked += () =>
        {
            Click();
            action();
        };
        return button;
    }

    private static void Click() => AudioManager.Instance?.PlayClickSound();

    private void ApplyArt()
    {
        Texture2D props = Resources.Load<Texture2D>("Bureau/Props");
        if (props != null)
        {
            props.filterMode = FilterMode.Point;
            badgeSprite = Sprite.Create(props, new Rect(props.width * 0.76f, 0f, props.width * 0.23f, props.height * 0.335f),
                new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            desk.Q("badge").style.backgroundImage = new StyleBackground(badgeSprite);
        }
        Texture2D art = Resources.Load<Texture2D>("Bureau/DeskArt");
        if (art != null)
        {
            art.filterMode = FilterMode.Point;
            final.style.backgroundImage = new StyleBackground(art);
            modeMenu.style.backgroundImage = new StyleBackground(art);
            generation.style.backgroundImage = new StyleBackground(art);
            officeSprite = Sprite.Create(art, new Rect(art.width * 0.28f, art.height * 0.77f,
                art.width * 0.72f, art.height * 0.23f), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            desk.Q("office-art").style.backgroundImage = new StyleBackground(officeSprite);
        }
    }

    private void Resize()
    {
        float width = desk.resolvedStyle.width;
        float height = desk.resolvedStyle.height;
        if (width <= 0 || height <= 0 || float.IsNaN(width) || float.IsNaN(height)) return;
        bool useTabs = Application.isMobilePlatform || Screen.width < 1050 || width < 1020 || height < 440;
        if (compact != useTabs)
        {
            compact = useTabs;
            desk.EnableInClassList("compact", compact);
            SetTab(tab);
        }

        Rect area = Screen.safeArea;
        if (area != lastSafeArea || lastLayout.x != width || lastLayout.y != height)
        {
            float scaleX = width / Mathf.Max(1, Screen.width);
            float scaleY = height / Mathf.Max(1, Screen.height);
            safe.style.paddingLeft = Mathf.Max(0, area.xMin) * scaleX;
            safe.style.paddingRight = Mathf.Max(0, Screen.width - area.xMax) * scaleX;
            safe.style.paddingTop = Mathf.Max(0, Screen.height - area.yMax) * scaleY;
            safe.style.paddingBottom = Mathf.Max(0, area.yMin) * scaleY;
            lastSafeArea = area;
            lastLayout = new Vector2(width, height);
        }
    }

    private void SetTab(int next)
    {
        tab = next;
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].EnableInClassList("is-hidden", compact && i != tab);
            tabs[i].EnableInClassList("current", i == tab);
        }
        scroll.scrollOffset = Vector2.zero;
    }

    private void Refresh()
    {
        bool inMenu = game.Mode == BureauMode.None;
        bool archive = game.Mode == BureauMode.Archive;
        BureauCase file = game.Current;
        var progress = game.Progress;
        int total = BureauProgress.CasesPerShift;
        modeMenu.EnableInClassList("is-visible", inMenu);
        menu.EnableInClassList("is-hidden", inMenu);
        menu.SetEnabled(!game.Busy);
        desk.Q("stats").EnableInClassList("is-hidden", inMenu);
        workspace.EnableInClassList("is-hidden", file == null);
        final.EnableInClassList("is-visible", game.Finished);
        generation.EnableInClassList("is-visible", !inMenu && file == null && !game.Finished);
        desk.EnableInClassList("archive-mode", archive);

        if (inMenu)
        {
            Text("shift", "Выбор режима");
            displayed = null;
            return;
        }

        string mode = archive ? "Архив" : "Нейросмена";
        Text("shift", game.Finished ? $"{mode} · смена закрыта" : $"{mode} · дело {progress.Index + 1} из {total}");
        Text("stats", $"Принято {progress.Cleared}/{total}   ·   {progress.Gold} зол.");

        if (game.Finished)
        {
            Text("final-title", progress.Cleared >= 3 ? "Бюро откроется завтра!" : "Начальник просит реванш");
            Text("final-copy", $"Принято {progress.Cleared} из {total} дел. Заработано {progress.Gold} золота.\n\n{progress.LastOutcome}");
            displayed = null;
            return;
        }

        if (file == null)
        {
            Text("generation-title", game.Busy ? "Оракул пишет поручение" : "Поручение не готово");
            Text("generation-copy", game.Busy ? "Дело создаётся на устройстве. При первом запуске загружается модель." : game.GenerationError);
            generateRetry.EnableInClassList("is-hidden", game.Busy);
            displayed = null;
            return;
        }

        if (displayed != file)
        {
            displayed = file;
            Text("case-title", file.Title);
            Text("client", file.Client);
            Text("brief", file.Brief);
            Text("reward", $"Награда за сдачу · {file.Reward} зол.");
            input.SetValueWithoutNotify(game.Draft);
            SetTab(0);
        }

        Text("counter", archive ? string.Empty : $"{game.Draft.Length} / {BureauAudit.MaxDraftLength}");
        Text("diff", DraftDiff.Highlight(file.Draft, game.Draft));
        desk.Q<Label>("diff-legend").text = "<color=#285226><b>Добавлено</b></color> · <color=#8c342c><s>Удалено</s></color>";
        archiveEdits.EnableInClassList("is-hidden", !archive);
        if (archive)
        {
            for (int i = 0; i < editChoices.Length; i++)
            {
                Button choice = editChoices[i];
                choice.text = file.Edits[(i + progress.Index + progress.ArchiveStart + 1) % file.Edits.Length];
                choice.EnableInClassList("current", game.Draft == choice.text);
            }
        }
        input.isReadOnly = game.Busy || archive;
        review.SetEnabled(!game.Busy);
        review.text = archive ? "Сверить с ТЗ" : game.Busy ? "Оракул сверяет…" : "Спросить Оракула";
        seal.SetEnabled(game.CanSeal);
        aside.SetEnabled(!game.Busy);
        UpdateNote(progress.LastOutcome);
    }

    private void UpdateNote(string lastOutcome)
    {
        if (string.IsNullOrWhiteSpace(lastOutcome)) lastOutcome = null;
        note.EnableInClassList("good", game.Verdict == AuditVerdict.Pass);
        note.EnableInClassList("revise", game.Verdict == AuditVerdict.Revise);
        switch (game.Verdict)
        {
            case AuditVerdict.Pass:
                Text("note-title", game.Mode == BureauMode.Archive ? "ПРАВКА ПОДХОДИТ" : "ОРАКУЛ ОДОБРИЛ");
                break;
            case AuditVerdict.Revise:
                Text("note-title", "НА ПРАВКУ · ПАМЯТКА БЮРО");
                break;
            default:
                Text("note-title", game.Busy ? "ПРОВЕРКА" : game.AuditMessage == null && lastOutcome != null ? "ИЗ ПРОШЛОГО ДЕЛА" : "ЗАПИСКА БЮРО");
                break;
        }
        Text("note-copy", game.Busy
            ? "Сверяем смысл черновика с поручением. Первое обращение может занять дольше."
            : game.AuditMessage ?? lastOutcome ?? (game.Mode == BureauMode.Archive
                ? "Выбери вариант правки и сверь его с ТЗ. Три печати закроют смену успешно."
                : "Поправь черновик и спроси Оракула. Три печати закроют смену успешно."));
    }

    private void Text(string name, string value) => desk.Q<Label>(name).text = value;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (uiDocument == null) Debug.LogWarning("Укажи UIDocument для Бюро.", this);
    }
#endif
}
