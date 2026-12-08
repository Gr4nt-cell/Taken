using UnityEngine;

namespace Taken
{
    // Small local save: settings, level unlocks, stars, story beats, difficulty, endless and daily records. Everything is local (PlayerPrefs).
    public static class SaveData
    {
        const string KIntro = "taken.introSeen";
        const string KTone = "taken.tonedDown";
        const string KSubs = "taken.subtitles";
        const string KStory = "taken.storyBeats";
        const string KUnlocked = "taken.unlocked";
        const string KStars = "taken.stars.";

        public static bool IntroSeen
        {
            get => PlayerPrefs.GetInt(KIntro, 0) == 1;
            set { PlayerPrefs.SetInt(KIntro, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Softer intro and story scenes: no loud gunshot or scream, no flashes, gentler camera shake and score.
        public static bool TonedDown
        {
            get => PlayerPrefs.GetInt(KTone, 0) == 1;
            set { PlayerPrefs.SetInt(KTone, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt(KSubs, 1) == 1;
            set { PlayerPrefs.SetInt(KSubs, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Highest level the player may start (1-based). Clearing a level unlocks the next.
        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(KUnlocked, 1), 1, Levels.Max);

        public static void Unlock(int level)
        {
            level = Mathf.Clamp(level, 1, Levels.Max);
            if (level <= Unlocked) return;
            PlayerPrefs.SetInt(KUnlocked, level);
            PlayerPrefs.Save();
        }

        // Best star rating (0-3) per level.
        public static int Stars(int level) => PlayerPrefs.GetInt(KStars + level, 0);

        public static void SetStars(int level, int stars)
        {
            if (stars <= Stars(level)) return;
            PlayerPrefs.SetInt(KStars + level, stars);
            PlayerPrefs.Save();
        }

        // Story beats already shown: one key per beat id, so the tower can have more than 32 of them.
        public static bool BeatSeen(int id)
        {
            if (id < 31 && (PlayerPrefs.GetInt(KStory, 0) & (1 << id)) != 0) return true;   // saves from milestone 4
            return PlayerPrefs.GetInt("taken.beat." + id, 0) == 1;
        }

        public static void MarkBeat(int id)
        {
            PlayerPrefs.SetInt("taken.beat." + id, 1);
            PlayerPrefs.Save();
        }

        // ---- clears, tiers and bonus levels ----

        public static bool Cleared(int level) => Stars(level) > 0 || PlayerPrefs.GetInt("taken.clear." + level, 0) == 1;

        public static void MarkCleared(int level)
        {
            if (PlayerPrefs.GetInt("taken.clear." + level, 0) == 1) return;
            PlayerPrefs.SetInt("taken.clear." + level, 1);
            PlayerPrefs.Save();
        }

        public static int TierStars(int tierNo)   // 1-based tier, 0 to 30
        {
            int sum = 0;
            for (int l = (tierNo - 1) * Tiers.PerTier + 1; l <= tierNo * Tiers.PerTier; l++) sum += Stars(l);
            return sum;
        }

        public const int BonusStars = 20;   // stars needed in a tier to open its bonus gauntlet
        public static bool BonusOpen(int tierNo) => TierStars(tierNo) >= BonusStars;

        public static int TotalStars()
        {
            int sum = 0;
            for (int t = 1; t <= Tiers.Count; t++) sum += TierStars(t);
            return sum;
        }

        // ---- difficulty and adaptive assist ----

        public static Difficulty Mode
        {
            get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("taken.mode", 1), 0, 3);
            set { PlayerPrefs.SetInt("taken.mode", (int)value); PlayerPrefs.Save(); }
        }

        public static bool AssistOn
        {
            get => PlayerPrefs.GetInt("taken.assist", 1) == 1;
            set { PlayerPrefs.SetInt("taken.assist", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Deaths in a row on one level. After 3 the next attempt is softer, after 6 softer again; a clear resets it.
        public static int Fails(int level) => PlayerPrefs.GetInt("taken.fails." + level, 0);
        public static void AddFail(int level) { PlayerPrefs.SetInt("taken.fails." + level, Fails(level) + 1); PlayerPrefs.Save(); }
        public static void ResetFails(int level) { if (Fails(level) != 0) { PlayerPrefs.SetInt("taken.fails." + level, 0); PlayerPrefs.Save(); } }
        public static int AssistFor(int level) => !AssistOn ? 0 : Fails(level) >= 6 ? 2 : Fails(level) >= 3 ? 1 : 0;

        // ---- endless and daily ----

        public static int EndlessBest
        {
            get => PlayerPrefs.GetInt("taken.endless", 0);
            set { if (value > EndlessBest) { PlayerPrefs.SetInt("taken.endless", value); PlayerPrefs.Save(); } }
        }

        public static bool DailyDone => PlayerPrefs.GetInt("taken.daily", -1) == Levels.TodaySeed;
        public static void MarkDailyDone() { PlayerPrefs.SetInt("taken.daily", Levels.TodaySeed); PlayerPrefs.Save(); }
        public static int DailyStreak => PlayerPrefs.GetInt("taken.dailyLast", -9) >= Levels.TodaySeed - 1 ? PlayerPrefs.GetInt("taken.dailyStreak", 0) : 0;
        public static void BumpDailyStreak()
        {
            int last = PlayerPrefs.GetInt("taken.dailyLast", -9);
            int v = last == Levels.TodaySeed - 1 ? PlayerPrefs.GetInt("taken.dailyStreak", 0) + 1 : (last == Levels.TodaySeed ? PlayerPrefs.GetInt("taken.dailyStreak", 1) : 1);
            PlayerPrefs.SetInt("taken.dailyStreak", v);
            PlayerPrefs.SetInt("taken.dailyLast", Levels.TodaySeed);
            PlayerPrefs.Save();
        }

        // ---- ending ----

        public static bool EndingSeen(bool alternate) => PlayerPrefs.GetInt(alternate ? "taken.endingB" : "taken.endingA", 0) == 1;
        public static void MarkEnding(bool alternate) { PlayerPrefs.SetInt(alternate ? "taken.endingB" : "taken.endingA", 1); PlayerPrefs.Save(); }

        // Set when level 300 is cleared on Nightmare without the assist: unlocks the hidden alternate ending.
        public static bool NightmareClear
        {
            get => PlayerPrefs.GetInt("taken.nightmare", 0) == 1;
            set { PlayerPrefs.SetInt("taken.nightmare", value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
