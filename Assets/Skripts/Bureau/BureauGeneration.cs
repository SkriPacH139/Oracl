using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace OracleBureau
{
    internal sealed class BureauGeneration
    {
        private static readonly string[] Locations =
        {
            "подземный театр", "рынок на крыше", "затонувший архив", "сад на мосту", "станция облачного трамвая",
            "мельница, которая ходит", "городская оранжерея", "деревня вокруг огромного колодца"
        };
        private static readonly string[] Motifs =
        {
            "пропавший звук", "одолженная тень", "сбежавший предмет", "неожиданный обмен", "забытый житель",
            "живой инструмент", "ложный звонок", "загадочная посылка", "капризный механизм", "странная просьба"
        };
        private static readonly string[] Conditions =
        {
            "Письменный отчёт передайте лично заказчику.", "Начните работу только после рассвета.",
            "К месту задания подойдите с востока.", "В пути пользуйтесь только синим сигнальным огнём."
        };
        private static readonly string[] Conflicts =
        {
            "Оставьте письменный отчёт у запертой двери.", "Начните работу до рассвета.",
            "К месту задания подойдите с запада.", "В пути пользуйтесь красным сигнальным огнём."
        };
        private static readonly string[] Notes =
        {
            "Сверь, кому и как передадут отчёт.", "Сверь время начала работ.",
            "Сверь направление подхода.", "Сверь цвет сигнального огня."
        };
        private static readonly string[] Actions = { "Найдите", "Расспросите", "Почините", "Расшифруйте" };
        private static readonly Regex Cyrillic = new Regex(@"[а-яё]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly IBureauOracle provider;

        public BureauGeneration(IBureauOracle provider) => this.provider = provider;

        public async Task<BureauCase> CreateAsync(int seed, int index, BureauCase[] prior, int requestSeed)
        {
            var random = new Random(unchecked(seed ^ requestSeed ^ (index + 1) * 104729));
            string place = Locations[random.Next(Locations.Length)];
            string motif = Motifs[random.Next(Motifs.Length)];
            string action = ActionFor(index, seed);
            string used = string.Join(", ", prior.Where(file => file != null && file.IsReady).Select(file => file.Title));
            for (int attempt = 0; attempt < 2; attempt++)
            {
                string prompt = $"Придумай новое короткое фэнтези-поручение. Место для вдохновения: {place}. Мотив: {motif}. " +
                    $"Не повторяй дела: {(used.Length == 0 ? "нет предыдущих" : used)}. " +
                    "Поля JSON: title — короткое название из простых слов; client — имя, запятая и ремесло заказчика; premise — предложение о необычной ситуации; " +
                    $"objective — конкретное дело с предметом и местом. Начни его со слова «{action}». " +
                    "Пиши по-русски. Каждое поле до 100 знаков. В objective не упоминай время суток, стороны света, отчёты или сигналы. " +
                    "Верни только четыре поля title,client,premise,objective.";
                var result = Parse(await provider.GenerateCaseAsync(prompt, action, random.Next()), index, seed);
                if (result != null && !prior.Any(file => file != null && (string.Equals(file.Title, result.Title, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(file.Draft, result.Draft, StringComparison.OrdinalIgnoreCase)))) return result;

                motif = Motifs[random.Next(Motifs.Length)];
            }
            return null;
        }

        internal static BureauCase Parse(string json, int index, int seed)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            JObject data;
            try { data = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error }); }
            catch (Newtonsoft.Json.JsonException) { return null; }
            if (data.Count != 4) return null;

            string title = Read(data, "title", 60);
            string client = Read(data, "client", 80);
            string premise = Read(data, "premise", 140);
            string objective = Read(data, "objective", 140);
            if (title == null || client == null || premise == null || premise.Length < 12 || objective == null || objective.Length < 12 ||
                !client.Contains(',') || !objective.StartsWith(ActionFor(index, seed) + " ", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(premise, objective, StringComparison.OrdinalIgnoreCase)) return null;

            int kind = (int)(((long)seed + index) % Conditions.Length);
            string goal = Sentence(objective);
            string condition = Conditions[kind];
            string conflict = Conflicts[kind];
            return new BureauCase(title, client, $"{Sentence(premise)}\n\n{goal} {condition}", $"{goal} {condition}",
                $"{goal} {conflict}", conflict, Notes[kind], "Поручение принято. Посыльный забрал бумаги у окна.", 30 + index * 10);
        }

        private static string Read(JObject data, string key, int limit)
        {
            if (data[key]?.Type != JTokenType.String) return null;
            string value = ((string)data[key]).Trim();
            return value.Length <= limit && Cyrillic.Matches(value).Count >= 3 && !value.Any(char.IsControl) ? value : null;
        }

        private static string Sentence(string value) => ".!?".Contains(value[value.Length - 1]) ? value : value + ".";

        private static string ActionFor(int index, int seed) => Actions[(seed / 7 + index) % Actions.Length];
    }
}
