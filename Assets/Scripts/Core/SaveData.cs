using UnityEngine;

namespace Taken
{
    // Small local save: settings and story progress. A fuller save (level stars, unlocks, cloud sync) arrives with the tower in milestone 5.
    public static class SaveData
    {
        const string KIntro = "taken.introSeen";
        const string KTone = "taken.tonedDown";
        const string KSubs = "taken.subtitles";
        const string KStory = "taken.storyBeats";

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

        // Story beats already shown, as a bit mask (StoryBeat.Id is the bit index).
        public static bool BeatSeen(int id) => (PlayerPrefs.GetInt(KStory, 0) & (1 << id)) != 0;

        public static void MarkBeat(int id)
        {
            PlayerPrefs.SetInt(KStory, PlayerPrefs.GetInt(KStory, 0) | (1 << id));
            PlayerPrefs.Save();
        }
    }
}
