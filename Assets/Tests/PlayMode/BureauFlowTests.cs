using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Property = NUnit.Framework.PropertyAttribute;

namespace OracleBureau.Tests
{
    public sealed class BureauFlowTests
    {
        private string prefix;
        private GameManager game;
        private StubOracle oracle;
        private Scene loadedScene;
        private UnityEngine.Random.State randomState;

        [SetUp]
        public void SetUp()
        {
            randomState = UnityEngine.Random.state;
            prefix = Guid.NewGuid() + ".";
            oracle = new StubOracle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (game != null)
            {
                game.Menu();
                if (!loadedScene.IsValid())
                    Object.Destroy(game.gameObject);
            }
            if (loadedScene.IsValid() && loadedScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loadedScene);
            foreach (BureauMode mode in new[] { BureauMode.Archive, BureauMode.Oracle })
                PlayerPrefs.DeleteKey(BureauProgress.StorageKey(mode, prefix));
            PlayerPrefs.Save();
            UnityEngine.Random.state = randomState;
            yield return null;
        }

        [UnityTest]
        [Property("CaseId", "PT-01")]
        public IEnumerator SceneLoadsItsGameComponentsAndMenu()
        {
            const string scenePath = "Assets/Scenes/SampleScene.unity";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            loadedScene = SceneManager.GetSceneByPath(scenePath);
            GameManager controller = null;
            UIDocument document = null;
            foreach (GameObject root in loadedScene.GetRootGameObjects())
            {
                controller ??= root.GetComponentInChildren<GameManager>();
                document ??= root.GetComponentInChildren<UIDocument>();
            }
            yield return null;

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.GetComponent<QuestBureauUI>(), Is.Not.Null);
            Assert.That(document, Is.Not.Null);
            VisualElement menu = document.rootVisualElement.Q("mode-menu");
            Assert.That(menu.Q<Button>("archive-mode").text, Is.EqualTo("Архив Бюро"));
            Assert.That(menu.Q<Button>("oracle-mode").text, Is.EqualTo("Нейросмена"));
        }

        [UnityTest]
        [Property("CaseId", "PT-02")]
        public IEnumerator TwoArchiveShiftsUseEightDifferentCasesWithoutTheModel()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Archive));
            var seen = new HashSet<string>();
            for (int shift = 0; shift < 2; shift++)
            {
                int expectedGold = 0;
                for (int index = 0; index < BureauProgress.CasesPerShift; index++)
                {
                    BureauCase file = game.Current;
                    Assert.That(seen.Add(file.Title), Is.True);
                    expectedGold += file.Reward;
                    game.Edit(file.Edits[0]);
                    yield return Finish(game.ReviewAsync());
                    Assert.That(game.CanSeal, Is.True);
                    yield return Finish(game.SealAsync());
                }
                Assert.That(game.Finished, Is.True);
                Assert.That(game.Progress.Cleared, Is.EqualTo(4));
                Assert.That(game.Progress.Gold, Is.EqualTo(expectedGold));
                if (shift == 0)
                    yield return Finish(game.RestartAsync());
            }

            Assert.That(seen, Has.Count.EqualTo(8));
            Assert.That(oracle.GenerationCalls + oracle.AuditCalls, Is.Zero);
        }

        [UnityTest]
        [Property("CaseId", "PT-03")]
        public IEnumerator EditingAnApprovedDraftCancelsSealAndReward()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Archive));
            string validDraft = game.Current.Edits[0];
            game.Edit(validDraft);
            yield return Finish(game.ReviewAsync());
            Assert.That(game.CanSeal, Is.True);

            game.Edit(validDraft + " Дополнение.");
            Assert.That(game.CanSeal, Is.False);
            yield return Finish(game.SealAsync());
            Assert.That(game.Progress.Index, Is.Zero);
            Assert.That(game.Progress.Gold, Is.Zero);
        }

        [UnityTest]
        [Property("CaseId", "PT-04")]
        public IEnumerator SealAddsRewardOnceAndSkipAddsNothing()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Archive));
            int reward = game.Current.Reward;
            game.Edit(game.Current.Edits[0]);
            yield return Finish(game.ReviewAsync());
            yield return Finish(game.SealAsync());
            yield return Finish(game.SealAsync());

            Assert.That(game.Progress.Index, Is.EqualTo(1));
            Assert.That(game.Progress.Cleared, Is.EqualTo(1));
            Assert.That(game.Progress.Gold, Is.EqualTo(reward));
            for (int i = 1; i < BureauProgress.CasesPerShift; i++)
                yield return Finish(game.SetAsideAsync());

            Assert.That(game.Finished, Is.True);
            Assert.That(game.Progress.Cleared, Is.EqualTo(1));
            Assert.That(game.Progress.Gold, Is.EqualTo(reward));
        }

        [UnityTest]
        [Property("CaseId", "PT-05")]
        public IEnumerator OracleMustGenerateThenAuditAndCannotApproveKnownConflict()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Oracle));
            BureauCase first = game.Current;
            Assert.That(first, Is.Not.Null);
            Assert.That(oracle.GenerationCalls, Is.EqualTo(1));
            Assert.That(oracle.AuditCalls, Is.Zero);

            yield return Finish(game.ReviewAsync());
            Assert.That(game.Verdict, Is.EqualTo(AuditVerdict.Revise));
            Assert.That(game.CanSeal, Is.False);
            game.Edit(first.Rule);
            yield return Finish(game.ReviewAsync());
            Assert.That(oracle.AuditCalls, Is.EqualTo(2));
            Assert.That(oracle.LastAuditPrompt, Does.Contain(first.Rule));
            Assert.That(game.CanSeal, Is.True);
            yield return Finish(game.SealAsync());

            Assert.That(game.Progress.Cleared, Is.EqualTo(1));
            Assert.That(game.Progress.Gold, Is.EqualTo(first.Reward));
            Assert.That(game.Current.Title, Is.Not.EqualTo(first.Title));
            Assert.That(oracle.GenerationCalls, Is.EqualTo(2));
        }

        [UnityTest]
        [Property("CaseId", "PT-06")]
        public IEnumerator FailedGenerationAndInvalidAuditCanBeRetried()
        {
            CreateGame();
            oracle.InvalidGeneration = true;
            yield return Finish(game.PlayAsync(BureauMode.Oracle));
            Assert.That(oracle.GenerationCalls, Is.EqualTo(2));
            Assert.That(game.GenerationError, Is.Not.Empty);
            Assert.That(game.Current, Is.Null);
            Assert.That(game.Busy, Is.False);

            oracle.InvalidGeneration = false;
            yield return Finish(game.PrepareCaseAsync());
            Assert.That(game.GenerationError, Is.Null);
            Assert.That(game.Current, Is.Not.Null);
            string revision = game.Current.Rule;
            game.Edit(revision);
            oracle.AuditResponse = Task.FromResult("broken JSON");
            yield return Finish(game.ReviewAsync());
            Assert.That(game.Verdict, Is.EqualTo(AuditVerdict.Invalid));
            Assert.That(game.CanSeal, Is.False);
            Assert.That(game.Progress.Index, Is.Zero);
            Assert.That(game.Draft, Is.EqualTo(revision));

            oracle.AuditResponse = Task.FromResult(StubOracle.Approval);
            yield return Finish(game.ReviewAsync());
            Assert.That(game.CanSeal, Is.True);
        }

        [UnityTest]
        [Property("CaseId", "PT-07")]
        public IEnumerator PendingAuditBlocksEditingSecondRequestAndSkip()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Oracle));
            string revision = game.Current.Rule;
            game.Edit(revision);
            var deferred = new TaskCompletionSource<string>();
            oracle.AuditResponse = deferred.Task;
            Task pending = game.ReviewAsync();
            try
            {
                Assert.That(game.Busy, Is.True);
                game.Edit("Правка во время запроса");
                yield return Finish(game.ReviewAsync());
                yield return Finish(game.SetAsideAsync());
                yield return Finish(game.SealAsync());
                Assert.That(game.Progress.Index, Is.Zero);
                Assert.That(game.Draft, Is.EqualTo(revision));
                Assert.That(game.CanSeal, Is.False);
                Assert.That(oracle.AuditCalls, Is.EqualTo(1));
            }
            finally
            {
                deferred.TrySetResult(StubOracle.Approval);
            }
            yield return Finish(pending);
            Assert.That(game.Busy, Is.False);
            Assert.That(game.CanSeal, Is.True);
        }

        [UnityTest]
        [Property("CaseId", "PT-08")]
        public IEnumerator ModesRestoreSeparateDraftsInANewController()
        {
            CreateGame();
            yield return Finish(game.PlayAsync(BureauMode.Archive));
            game.Edit("Архивный черновик");
            game.Menu();

            yield return Finish(game.PlayAsync(BureauMode.Oracle));
            string title = game.Current.Title;
            game.Edit("");
            game.Menu();
            Object.Destroy(game.gameObject);
            yield return null;
            CreateGame();

            yield return Finish(game.PlayAsync(BureauMode.Archive));
            Assert.That(game.Draft, Is.EqualTo("Архивный черновик"));
            game.Menu();
            yield return Finish(game.PlayAsync(BureauMode.Oracle));
            Assert.That(game.Current.Title, Is.EqualTo(title));
            Assert.That(game.Draft, Is.Empty);
            Assert.That(game.CanSeal, Is.False);
            Assert.That(oracle.GenerationCalls, Is.EqualTo(1));
        }

        private void CreateGame()
        {
            game = new GameObject("Bureau flow test").AddComponent<GameManager>();
            game.ProgressKeyPrefix = prefix;
            game.SetOracle(oracle);
        }

        private static IEnumerator Finish(Task operation)
        {
            float deadline = Time.realtimeSinceStartup + 5;
            while (!operation.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(operation.IsCompleted, Is.True, "The game action did not complete.");
            operation.GetAwaiter().GetResult();
        }

        private sealed class StubOracle : IBureauOracle
        {
            public const string Approval = "{\"observation\":\"Текст понятен\",\"verdict\":\"pass\"}";

            public int GenerationCalls { get; private set; }
            public int AuditCalls { get; private set; }
            public bool InvalidGeneration { get; set; }
            public string LastAuditPrompt { get; private set; }
            public Task<string> AuditResponse { get; set; } = Task.FromResult(Approval);

            public Task<string> GenerateCaseAsync(string prompt, string action, int seed)
            {
                GenerationCalls++;
                if (InvalidGeneration)
                    return Task.FromResult("broken JSON");
                return Task.FromResult(
                    "{\"title\":\"Дело о маяке " + GenerationCalls +
                    "\",\"client\":\"Мира, смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":\"" +
                    action + " фонарь у маяка\"}");
            }

            public Task<string> AuditAsync(string prompt)
            {
                AuditCalls++;
                LastAuditPrompt = prompt;
                return AuditResponse;
            }
        }
    }
}
