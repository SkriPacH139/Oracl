using System;
using System.Text;
using System.Text.RegularExpressions;

namespace OracleBureau
{
    internal static class DraftDiff
    {
        private static readonly Regex Tokens = new Regex(@"\s+|[\p{L}\p{M}\p{N}]+|[^\s\p{L}\p{M}\p{N}]", RegexOptions.CultureInvariant);

        public static string Highlight(string before, string after)
        {
            MatchCollection old = Tokens.Matches(before);
            MatchCollection current = Tokens.Matches(after);
            var common = new int[old.Count + 1, current.Count + 1];
            for (int i = old.Count - 1; i >= 0; i--)
            for (int j = current.Count - 1; j >= 0; j--)
                common[i, j] = Same(old[i], current[j])
                    ? common[i + 1, j + 1] + 1
                    : Math.Max(common[i + 1, j], common[i, j + 1]);

            var result = new StringBuilder();
            int source = 0;
            int target = 0;
            char open = '\0';
            while (source < old.Count || target < current.Count)
            {
                if (source < old.Count && target < current.Count && Same(old[source], current[target]))
                {
                    ChangeStyle(result, ref open, '\0');
                    Append(result, current[target++]);
                    source++;
                }
                else if (target == current.Count || (source < old.Count && common[source + 1, target] >= common[source, target + 1]))
                {
                    ChangeStyle(result, ref open, '-');
                    Append(result, old[source++]);
                }
                else
                {
                    ChangeStyle(result, ref open, '+');
                    Append(result, current[target++]);
                }
            }
            ChangeStyle(result, ref open, '\0');
            return result.ToString();
        }

        private static bool Same(Match first, Match second) => first.Value == second.Value;

        private static void Append(StringBuilder result, Match token) => result.Append(token.Value.Replace("<", "‹").Replace(">", "›"));

        private static void ChangeStyle(StringBuilder text, ref char open, char next)
        {
            if (open == next) return;
            if (open == '+') text.Append("</b></color>");
            if (open == '-') text.Append("</s></color>");
            if (open != '\0' && next != '\0') text.Append('\u2009');
            if (next == '+') text.Append("<color=#285226><b>");
            if (next == '-') text.Append("<color=#8c342c><s>");
            open = next;
        }
    }
}
