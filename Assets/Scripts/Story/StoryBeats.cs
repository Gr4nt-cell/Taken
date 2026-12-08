using UnityEngine;

namespace Taken
{
    // Story beats, shown as comic panels. Ids are bit indices in SaveData's seen-mask (max 31).
    //   0  after level 1 (the Doorman)       4  before the level 10 boss
    //   1  after level 10 (tier 1 cleared)   5  before the level 20 boss
    //   2  after level 20 (tier 2 cleared)   6  before the level 30 boss
    //   3  after level 30 (tier 3 cleared)
    // The beats for the rest of the tower are content for milestone 5.
    public static class StoryBeats
    {
        public static StoryBeat AfterLevel(int level)
        {
            switch (level)
            {
                case 1: return Doorman;
                case 10: return Tier1Cleared;
                case 20: return Tier2Cleared;
                case 30: return Tier3Cleared;
                default: return null;
            }
        }

        public static StoryBeat BeforeBoss(int level)
        {
            switch (level)
            {
                case 10: return LandlordIntro;
                case 20: return CrossfireIntro;
                case 30: return ForemanIntro;
                default: return null;
            }
        }

        static StoryPanel P(string caption, Motif m, Color tint, float secs, string who = null, string line = null, string voice = null)
            => new StoryPanel { Caption = caption, Motif = m, Tint = tint, Seconds = secs, Who = who, Line = line, VoiceId = voice };

        static readonly Color Warm = new Color(0.28f, 0.2f, 0.14f);
        static readonly Color Cold = new Color(0.1f, 0.14f, 0.2f);
        static readonly Color Dim = new Color(0.1f, 0.1f, 0.14f);

        static readonly StoryBeat Doorman = new StoryBeat
        {
            Id = 0,
            Title = "THE FIRST DOOR",
            Panels =
            {
                P("The Doorman is down. In his coat, a gold coin stamped with a tower inside a broken ring.", Motif.Tower, new Color(0.16f, 0.12f, 0.1f), 6f),
                P("A memory, loud as the street.", Motif.Voice, Warm, 6.5f, Cast.Mother, "You say you're done fighting, Marcus. Then be done. Be here.", "story1_claire"),
                P("Saved on his phone. He has played it every night since.", Motif.Voicemail, Cold, 7f, Cast.Daughter + " (voicemail)",
                    "Hi Daddy, it's me. Can you bring the blue crayon home? Okay. Bye. Love you.", "story1_mia"),
                P("Far above, a radio crackles.", Motif.Tower, Dim, 6f, "RADIO", "He's coming up. Tell the Second Floor to be ready."),
            }
        };

        static readonly StoryBeat Tier1Cleared = new StoryBeat
        {
            Id = 1,
            Title = "TIER 1 CLEARED",
            Panels =
            {
                P("The Landlord's ledger: every street in the district, and what each one owes the tower.", Motif.Tower, new Color(0.16f, 0.12f, 0.1f), 6f),
                P("Folded inside the cover, a child's drawing. The one she held out at the door that night. The corner is torn.", Motif.Drawing, Warm, 7f),
                P("He hears her, even here.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Whatever you find up there, come back to us the same man.", "story2_claire"),
                P("The radio again, closer now.", Motif.Tower, Dim, 6f, "RADIO", "Tier two is the roofs. She has eyes on every ledge. Make it hurt."),
            }
        };

        static readonly StoryBeat Tier2Cleared = new StoryBeat
        {
            Id = 2,
            Title = "TIER 2 CLEARED",
            Panels =
            {
                P("Elsa Voss's rifle case. In the lining, stamped in ink: a ring of seven dots. It matches no shipping mark he knows.", Motif.Tower, Dim, 7f),
                P("A phone in her bag. One saved message. The number is his own.", Motif.Voicemail, Cold, 8f, Cast.Daughter + " (voicemail)",
                    "Daddy, they said I can call one time. They have a lot of lights here. I'm not scared. I drew you a picture.", "story2_mia"),
                P("Below the roofs, the warehouses. Whatever the syndicate ships, it ships by night.", Motif.Tower, new Color(0.12f, 0.12f, 0.12f), 6f),
                P("The radio, flat and bored.", Motif.Tower, Dim, 6f, "RADIO", "The Foreman has the floor. Tell him the man is alone, and that he is not slowing down."),
            }
        };

        static readonly StoryBeat Tier3Cleared = new StoryBeat
        {
            Id = 3,
            Title = "TIER 3 CLEARED",
            Panels =
            {
                P("The Foreman's last manifest. Under CONSIGNEE, no name. Only a ring of seven dots.", Motif.Tower, new Color(0.12f, 0.12f, 0.12f), 7f),
                P("A memory, tired and steady.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Marcus. Whatever it costs, don't let it make you into them.", "story3_claire"),
                P("Thirty floors done. Two hundred and seventy to go.", Motif.Tower, Dim, 6f),
                P("Higher up, someone has stopped sounding bored.", Motif.Tower, Dim, 6f, "RADIO", "Open the Fourth Floor. Let it see what he is."),
            }
        };

        static readonly StoryBeat LandlordIntro = new StoryBeat
        {
            Id = 4,
            Title = "",
            Panels =
            {
                P("An office above a laundromat. Sal Marrow does not look up from his ledger.", Motif.Tower, new Color(0.2f, 0.14f, 0.1f), 5.5f, "SAL MARROW",
                    "You got past Dutch. Sit. We'll talk about what you owe."),
                P("", Motif.None, Dim, 4f, Cast.Father, "Where is my daughter?"),
                P("", Motif.None, new Color(0.2f, 0.14f, 0.1f), 4f, "SAL MARROW", "Ask the tower. Boys, the door."),
            }
        };

        static readonly StoryBeat CrossfireIntro = new StoryBeat
        {
            Id = 5,
            Title = "",
            Panels =
            {
                P("The last roof is a firing range. A woman sits on the ledge with her legs over the drop.", Motif.Tower, Cold, 5.5f, "ELSA VOSS",
                    "I've marked every lane up here. Stay out of the ones I mark."),
                P("", Motif.None, Cold, 4f, Cast.Father, "I'm not here for you."),
                P("", Motif.None, Cold, 4f, "ELSA VOSS", "Nobody ever is."),
            }
        };

        static readonly StoryBeat ForemanIntro = new StoryBeat
        {
            Id = 6,
            Title = "",
            Panels =
            {
                P("The machines stop, one by one. A huge shape in a welder's mask steps off the line.", Motif.Tower, new Color(0.14f, 0.12f, 0.1f), 5.5f, "THE FOREMAN",
                    "Shift's not over. It never is."),
                P("A siren winds up, long and low, somewhere above the ceiling.", Motif.Tower, Dim, 4.5f),
            }
        };
    }
}
