using System.Text;
using UnityEditor;
using UnityEngine;

namespace Taken.Editor
{
    // Level and boss inspector (Taken > Level And Boss Inspector). Type a level number to see exactly what the generator
    // built for it: waves, enemies, elites, hazards, and the boss recipe with its attacks. In Play mode the buttons start that
    // level, unlock the whole tower, or hand out coins and parts for testing the armory.
    public class TakenLevelWindow : EditorWindow
    {
        int level = 1;
        Vector2 scroll;
        string text = "";

        [MenuItem("Taken/Level And Boss Inspector")]
        static void Open() { GetWindow<TakenLevelWindow>("Taken levels").Show(); }

        void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            level = Mathf.Clamp(EditorGUILayout.IntField("Level (1 to " + Levels.Max + ")", level), 1, Levels.Max);
            if (GUILayout.Button("<", GUILayout.Width(28))) { level = Mathf.Max(1, level - 1); text = ""; }
            if (GUILayout.Button(">", GUILayout.Width(28))) { level = Mathf.Min(Levels.Max, level + 1); text = ""; }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Describe") || text.Length == 0) text = Describe(level);

            using (new EditorGUI.DisabledScope(!Application.isPlaying || GameDirector.I == null))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Play this level")) GameDirector.I.StartLevel(Levels.Get(level));
                if (GUILayout.Button("Unlock all levels")) SaveData.Unlock(Levels.Max);
                if (GUILayout.Button("+5000 coins, +50 parts")) Progress.Grant(5000, 50, 0);
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Reset all saved progress")
                && EditorUtility.DisplayDialog("Reset", "Delete all saved progress (stars, unlocks, rewards, settings)?", "Reset", "Cancel"))
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.SelectableLabel(text, EditorStyles.textArea, GUILayout.ExpandHeight(true), GUILayout.MinHeight(position.height - 140f));
            EditorGUILayout.EndScrollView();
        }

        static string Describe(int index)
        {
            var lv = Levels.Get(index);
            var sb = new StringBuilder();
            sb.AppendLine(ContentCheck.Summary(index));
            sb.AppendLine(lv.Tier + (lv.Note != null ? "  |  " + lv.Note : ""));
            sb.AppendLine("Difficulty basis: level " + lv.Level + "   HP x" + Balance.HpCurve(lv.Level).ToString("0.00") + "   damage x" + Balance.DamageCurve(lv.Level).ToString("0.00")
                + "   attackers " + Balance.Attackers(lv.Level) + "   band " + Balance.Band(lv.Level));
            sb.AppendLine("Hazard: " + (lv.HazardEvery > 0f ? lv.Hazard + " every " + lv.HazardEvery.ToString("0.0") + "s, up to " + lv.HazardCap : "none") + "   Par " + lv.ParSeconds + "s   Damage budget " + lv.DamageBudget + "   Combo goal " + lv.ComboGoal);
            sb.AppendLine();
            for (int w = 0; w < lv.Waves.Length; w++)
            {
                var wave = lv.Waves[w];
                sb.AppendLine("Wave " + (w + 1) + (wave.Stream ? " (stream)" : "") + "  lock x=" + wave.LockX);
                foreach (var s in wave.Spawns)
                    sb.AppendLine("   t+" + s.Delay.ToString("0.0").PadLeft(5) + "  " + (s.Side > 0 ? "right" : "left ").PadRight(6) + s.Def.Name + (s.Elite != EliteMod.None ? "  [" + s.Elite + "]" : ""));
            }
            var b = lv.Boss;
            if (b != null)
            {
                sb.AppendLine();
                sb.AppendLine("BOSS " + b.Name + ", " + b.Title + "   \"" + b.Intro + "\"");
                sb.AppendLine("   " + b.Archetype + " / " + b.Set + " / " + b.Look + "   mechanics " + b.Mechs + (b.Unique != BossUnique.None ? "   unique " + b.Unique : "") + "   phases " + b.Phases
                    + "   HP " + Mathf.RoundToInt(b.Body.Hp));
                foreach (var a in b.Body.Attacks)
                    sb.AppendLine("   " + (a.Data != null ? a.Data.Name : "?") + "  telegraph " + a.Telegraph.ToString("0.00") + "  range " + a.MinRange + " to " + a.MaxRange + "  weight " + a.Weight + "  from phase " + (a.MinPhase + 1) + (a.Special != EnemySpecial.None ? "  [" + a.Special + "]" : ""));
            }
            return sb.ToString();
        }
    }
}
