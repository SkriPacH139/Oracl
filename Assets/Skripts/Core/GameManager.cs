using System;
using System.Threading.Tasks;
using LLMUnity;
using OracleBureau;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private LLM localLLMServer;
    [SerializeField] private LLMAgent localAgent;

    internal BureauMode Mode { get; private set; }
    internal BureauProgress Progress { get; private set; }
    internal bool Finished => Progress != null && Progress.Index >= BureauProgress.CasesPerShift;
    internal BureauCase Current
    {
        get
        {
            if (Progress == null || Finished) return null;
            if (Mode == BureauMode.Archive)
                return BureauCase.Archive[(Progress.ArchiveStart + Progress.Index) % BureauCase.Archive.Length];
            BureauCase generated = Progress.Generated[Progress.Index];
            return generated != null && generated.IsReady ? generated : null;
        }
    }
    internal string Draft => Current == null ? string.Empty : DraftFor(Current, Progress);
    internal bool Busy { get; private set; }
    internal bool CanSeal => !Busy && Current != null && approvedDraft == Draft;
    internal AuditVerdict Verdict { get; private set; }
    internal string AuditMessage { get; private set; }
    internal string GenerationError { get; private set; }
    internal string ProgressKeyPrefix { get; set; } = string.Empty;
    internal event Action Changed;

    private BureauAudit audit;
    private BureauGeneration generation;
    private string approvedDraft;

    internal static string DraftFor(BureauCase file, BureauProgress progress)
    {
        if (progress.HasEditedDraft || !string.IsNullOrEmpty(progress.Draft))
            return progress.Draft ?? string.Empty;
        return file.Draft;
    }

    private void Awake()
    {
        SetOracle(new LocalLLMProvider(localLLMServer, localAgent));
        if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
    }

    internal void SetOracle(IBureauOracle provider)
    {
        audit = new BureauAudit(provider);
        generation = new BureauGeneration(provider);
    }

    internal async Task PlayAsync(BureauMode mode)
    {
        if (Busy || Mode != BureauMode.None || mode == BureauMode.None) return;
        Mode = mode;
        Progress = BureauProgress.Load(mode, ProgressKeyPrefix);
        ClearAudit();
        try
        {
            if (Mode == BureauMode.Oracle && localLLMServer != null)
                localLLMServer.gameObject.SetActive(true);
            await PrepareCaseAsync();
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Oracle start: {error.Message}");
            GenerationError = "Не удалось запустить Оракула.";
            Changed?.Invoke();
        }
    }

    internal void Menu()
    {
        if (Busy || Progress == null) return;
        Save();
        Mode = BureauMode.None;
        Progress = null;
        GenerationError = null;
        ClearAudit();
        Changed?.Invoke();
    }

    internal async Task PrepareCaseAsync()
    {
        if (Busy) return;
        GenerationError = null;
        if (Mode != BureauMode.Oracle || Finished || Current != null)
        {
            Changed?.Invoke();
            return;
        }

        Busy = true;
        Save();
        Changed?.Invoke();
        try
        {
            BureauCase file = await generation.CreateAsync(Progress.Seed, Progress.Index, Progress.Generated, UnityEngine.Random.Range(1, int.MaxValue));
            if (file == null)
            {
                GenerationError = "Оракул не смог оформить поручение. Попробуй ещё раз.";
                return;
            }

            Progress.Generated[Progress.Index] = file;
            Save();
        }
        catch (TimeoutException error)
        {
            GenerationError = error.Message;
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Oracle generation: {error.Message}");
            GenerationError = "Оракул недоступен. Можно повторить или вернуться в архив.";
        }
        finally
        {
            Busy = false;
            Changed?.Invoke();
        }
    }

    internal void Edit(string draft)
    {
        if (Current == null || Busy || draft == Draft) return;
        Progress.Draft = draft;
        Progress.HasEditedDraft = true;
        ClearAudit();
        Changed?.Invoke();
    }

    internal async Task ReviewAsync()
    {
        BureauCase file = Current;
        if (file == null || Busy) return;
        ClearAudit();
        string draft = Draft.Trim();
        if (draft.Length == 0)
        {
            AuditMessage = "Сначала впиши действие в черновик.";
            Changed?.Invoke();
            return;
        }

        Busy = true;
        Save();
        Changed?.Invoke();
        try
        {
            Verdict = Mode == BureauMode.Archive
                ? BureauAudit.ReviewArchive(file, draft)
                : await audit.ReviewAsync(file, draft);
            if (Verdict == AuditVerdict.Pass)
            {
                approvedDraft = Draft;
                AuditMessage = "Подходит под поручение. Ставь печать!";
            }
            else if (Verdict == AuditVerdict.Revise)
            {
                AuditMessage = file.RevisionNote;
            }
            else
            {
                AuditMessage = "Оракул ответил непонятно. Черновик сохранён, можно повторить.";
            }
        }
        catch (TimeoutException error)
        {
            AuditMessage = error.Message + " Черновик сохранён, можно повторить.";
        }
        catch (Exception error)
        {
            Debug.LogWarning($"Oracle review: {error.Message}");
            AuditMessage = "Оракул недоступен. Черновик сохранён, можно повторить.";
        }
        finally
        {
            Busy = false;
            Changed?.Invoke();
        }
    }

    internal async Task SealAsync()
    {
        if (!CanSeal) return;
        BureauCase file = Current;
        Progress.Cleared++;
        Progress.Gold += file.Reward;
        await NextAsync(file.Delivery);
    }

    internal Task SetAsideAsync() => Current != null && !Busy
        ? NextAsync($"«{Current.Title}» вернётся в следующую смену.")
        : Task.CompletedTask;

    internal async Task RestartAsync()
    {
        if (!Finished || Busy) return;
        int start = Mode == BureauMode.Archive
            ? (Progress.ArchiveStart + BureauProgress.CasesPerShift) % BureauCase.Archive.Length
            : 0;
        Progress = BureauProgress.New(Mode, start);
        ClearAudit();
        Save();
        await PrepareCaseAsync();
    }

    private async Task NextAsync(string outcome)
    {
        Progress.Index++;
        Progress.Draft = null;
        Progress.HasEditedDraft = false;
        Progress.LastOutcome = outcome;
        ClearAudit();
        Save();
        await PrepareCaseAsync();
    }

    private void ClearAudit()
    {
        approvedDraft = null;
        Verdict = AuditVerdict.Invalid;
        AuditMessage = null;
    }

    private void Save()
    {
        if (Progress != null && Mode != BureauMode.None) Progress.Save(Mode, ProgressKeyPrefix);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    private void OnApplicationQuit() => Save();
}
