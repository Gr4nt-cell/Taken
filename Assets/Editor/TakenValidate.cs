using System.Text;
using UnityEditor;
using UnityEngine;

namespace Taken.Editor
{
    // Checks the authored levels and bosses as a set (see ContentCheck).
    static class TakenValidate
    {
        [MenuItem("Taken/Validate Content")]
        static void Validate()
        {
            var errors = ContentCheck.Run();
            if (errors.Count == 0)
            {
                Debug.Log("Taken: content OK. " + Levels.Max + " levels, " + Tiers.Count + " tiers.");
                return;
            }
            foreach (var e in errors) Debug.LogError("Taken content: " + e);
            Debug.LogError("Taken: " + errors.Count + " content problem(s). See above.");
        }

        [MenuItem("Taken/Print Level And Boss List")]
        static void PrintList()
        {
            var sb = new StringBuilder();
            for (int i = 1; i <= Levels.Max; i++) sb.AppendLine(ContentCheck.Summary(i));
            Debug.Log(sb.ToString());
        }
    }
}
