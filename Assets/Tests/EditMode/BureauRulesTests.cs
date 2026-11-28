using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Property = NUnit.Framework.PropertyAttribute;

namespace OracleBureau.Tests
{
    public sealed class BureauRulesTests
    {
        [TestCase(0, "Найдите", "лично заказчику", "у запертой двери")]
        [TestCase(1, "Расспросите", "только после рассвета", "до рассвета")]
        [TestCase(2, "Почините", "с востока", "с запада")]
        [TestCase(3, "Расшифруйте", "синим сигнальным огнём", "красным сигнальным огнём")]
        [Property("CaseId", "UT-01")]
        public void GeneratedCasePairsRuleAndCorrection(int index, string action, string condition, string conflict)
        {
            BureauCase file = BureauGeneration.Parse(QuestJson(action), index, 4);

            Assert.That(file, Is.Not.Null);
            Assert.That(file.Title, Is.EqualTo("Дело о маяке"));
            Assert.That(file.Client, Is.EqualTo("Мира, смотрительница"));
            Assert.That(file.Brief, Does.Contain("Фонарь мигает в тумане.").And.Contain(condition));
            Assert.That(file.Rule, Does.StartWith(action).And.Contain(condition).And.Not.Contain(conflict));
            Assert.That(file.Draft, Does.StartWith(action).And.Contain(conflict).And.Not.Contain(condition));
            Assert.That(BureauAudit.RetainsKnownConflict(file, file.Draft), Is.True);
            Assert.That(file.Reward, Is.EqualTo(30 + 10 * index));
        }

        [TestCase("broken JSON")]
        [TestCase("{\"title\":\"Маяк\"}")]
        [TestCase("{\"title\":\"Маяк\",\"client\":\"Мира, смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":null}")]
        [TestCase("{\"title\":\"Маяк\",\"title\":\"Фонарь\",\"client\":\"Мира, смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":\"Найдите фонарь у маяка\"}")]
        [TestCase("{\"title\":\"Маяк\",\"client\":\"Мира смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":\"Найдите фонарь у маяка\"}")]
        [TestCase("{\"title\":\"Маяк\",\"client\":\"Мира, смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":\"Почините фонарь у маяка\"}")]
        [Property("CaseId", "UT-02")]
        public void GenerationRejectsMalformedOrUnsuitableResponses(string response)
        {
            Assert.That(BureauGeneration.Parse(response, 0, 4), Is.Null);
        }

        [TestCase("{\"observation\":\"Выполнено\",\"verdict\":\"pass\"}", "Pass")]
        [TestCase("{\"observation\":\"Другое условие\",\"verdict\":\"revise\"}", "Revise")]
        [TestCase(null, "Invalid")]
        [TestCase("{\"verdict\":\"pass\"}", "Invalid")]
        [TestCase("{\"observation\":\" \",\"verdict\":\"pass\"}", "Invalid")]
        [TestCase("{\"observation\":\"Выполнено\",\"verdict\":\"approved\"}", "Invalid")]
        [TestCase("{\"observation\":\"Первое\",\"verdict\":\"revise\",\"verdict\":\"pass\"}", "Invalid")]
        [Property("CaseId", "UT-03")]
        public void AuditRequiresKnownVerdictAndObservation(string response, string expected)
        {
            Assert.That(BureauAudit.Parse(response).ToString(), Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [Property("CaseId", "UT-04")]
        public void ArchiveAcceptsOnlyTheAuthoredCorrection(int index)
        {
            BureauCase file = BureauCase.Archive[index];

            Assert.That(file.Edits, Has.Length.EqualTo(3));
            Assert.That(BureauAudit.ReviewArchive(file, file.Edits[0].ToUpperInvariant() + " !"), Is.EqualTo(AuditVerdict.Pass));
            foreach (string wrong in file.Edits.Skip(1).Append(file.Draft))
                Assert.That(BureauAudit.ReviewArchive(file, wrong), Is.EqualTo(AuditVerdict.Revise));
        }

        [Test]
        [Property("CaseId", "UT-05")]
        public void KnownConflictSurvivesPunctuationAndCaseChanges()
        {
            BureauCase file = BureauCase.Archive[0];
            string reformatted = file.KnownConflict.ToUpperInvariant().Replace(" ", " — ");

            Assert.That(BureauAudit.RetainsKnownConflict(file, reformatted), Is.True);
            Assert.That(BureauAudit.RetainsKnownConflict(file, file.Edits[0]), Is.False);
        }

        [Test]
        [Property("CaseId", "UT-06")]
        public void DiffMarksTheRemovedAndAddedWords()
        {
            string diff = DraftDiff.Highlight("Идите с запада.", "Идите с востока.");

            Assert.That(diff, Does.StartWith("Идите с ").And.EndWith("."));
            Assert.That(diff, Does.Contain("<s>запада</s>").And.Contain("<b>востока</b>"));
            Assert.That(DraftDiff.Highlight("Идите с востока.", "Идите с востока."), Is.EqualTo("Идите с востока."));
        }

        [Test]
        [Property("CaseId", "UT-07")]
        public void DiffDoesNotTreatUserInputAsMarkup()
        {
            string diff = DraftDiff.Highlight("", "<b>");

            Assert.That(diff, Does.Contain("‹b›"));
            Assert.That(diff, Is.EqualTo("<color=#285226><b>‹b›</b></color>"));
        }

        [Test]
        [Property("CaseId", "UT-08")]
        public void ExplicitlyClearedDraftIsRestoredAsEmpty()
        {
            BureauCase file = BureauCase.Archive[0];
            var progress = new BureauProgress { Draft = "", HasEditedDraft = false };
            Assert.That(GameManager.DraftFor(file, progress), Is.EqualTo(file.Draft));

            progress.HasEditedDraft = true;
            Assert.That(GameManager.DraftFor(file, progress), Is.Empty);
        }

        [TestCase("{broken")]
        [TestCase("{\"Index\":5}")]
        [TestCase("{\"Index\":1,\"Cleared\":2}")]
        [Property("CaseId", "UT-09")]
        public void InvalidPlayerPrefsStateStartsNewShift(string json)
        {
            string prefix = Guid.NewGuid() + ".";
            string key = BureauProgress.StorageKey(BureauMode.Archive, prefix);
            try
            {
                PlayerPrefs.SetString(key, json);
                BureauProgress progress = BureauProgress.Load(BureauMode.Archive, prefix);

                Assert.That(progress.Index, Is.Zero);
                Assert.That(progress.Cleared, Is.Zero);
                Assert.That(progress.Draft, Is.Null);
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static string QuestJson(string action) =>
            "{\"title\":\"Дело о маяке\",\"client\":\"Мира, смотрительница\",\"premise\":\"Фонарь мигает в тумане\",\"objective\":\"" +
            action + " фонарь у маяка\"}";
    }
}
