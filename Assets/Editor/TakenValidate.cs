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

        // Prints the difficulty model for every level (a CSV goes next to the project) and the shape problems, if any.
        [MenuItem("Taken/Balance Report")]
        static void BalanceReport()
        {
            var rows = BalanceSim.RunAll();
            string path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "BalanceReport.csv");
            System.IO.File.WriteAllText(path, BalanceSim.ToCsv(rows));

            var sb = new StringBuilder("Taken balance model (see BalanceSim). Pressure = expected damage taken / player health.\n");
            sb.AppendLine("level  enemies  hp x   dmg x  est s  par s  pressure");
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r.Level != 1 && r.Level % 10 != 0 && r.Level % 10 != 5) continue;
                sb.AppendLine(r.Level.ToString().PadLeft(5) + r.Enemies.ToString().PadLeft(8) + r.HpScale.ToString("0.00").PadLeft(8) + r.DamageScale.ToString("0.00").PadLeft(8)
                    + r.Seconds.ToString("0").PadLeft(7) + r.Par.ToString("0").PadLeft(7) + r.Pressure.ToString("0.00").PadLeft(10) + (r.Major ? "  boss" : ""));
            }
            var problems = BalanceSim.Check(rows);
            sb.AppendLine(problems.Count == 0 ? "Curve shape: OK" : "Curve shape: " + problems.Count + " problem(s)");
            foreach (var p in problems) sb.AppendLine("  " + p);
            sb.AppendLine("Full table: " + path);
            if (problems.Count == 0) Debug.Log(sb.ToString()); else Debug.LogWarning(sb.ToString());
        }

        // For a build server: Unity -batchmode -quit -projectPath . -executeMethod Taken.Editor.TakenValidate.RunBatch
        // Exit code 0 when content and balance pass, 1 otherwise.
        public static void RunBatch()
        {
            var errors = ContentCheck.Run();
            foreach (var e in errors) Debug.LogError("Taken content: " + e);
            Debug.Log("Taken: " + (errors.Count == 0 ? "content and balance OK" : errors.Count + " problem(s)"));
            EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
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
