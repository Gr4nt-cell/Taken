using UnityEngine;

namespace Taken
{
    // Small local save: settings and story progress. Level unlocks and best stars arrived in milestone 4; cloud sync and the full 300-level save come with milestone 5.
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

        // Story beats already shown, as a bit mask (StoryBeat.Id is the bit index).
        public static bool BeatSeen(int id) => (PlayerPrefs.GetInt(KStory, 0) & (1 << id)) != 0;

        public static void MarkBeat(int id)
        {
            PlayerPrefs.SetInt(KStory, PlayerPrefs.GetInt(KStory, 0) | (1 << id));
            PlayerPrefs.Save();
        }
    }
}
