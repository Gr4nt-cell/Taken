using UnityEngine;

namespace Taken
{
    // Story beats, shown as comic panels. Ids are unique numbers, one save key each (SaveData.BeatSeen).
    //   0          after level 1 (the Doorman)
    //   1 to 3     tiers 1 to 3 cleared            4 to 6     before the level 10, 20 and 30 bosses
    //   14 to 40   tiers 4 to 30 cleared (id = 10 + tier; tier 30 is the ending, id 40)
    //   54 to 60   before the bosses of levels 150, 160, 200, 250, 290, 300 (see BeforeBoss)
    //   90         the ending, 91 the hidden Nightmare ending
    public static class StoryBeats
    {
        public static StoryBeat AfterLevel(int level)
        {
            if (level == 1) return Doorman;
            if (level == Levels.Max) return Ending;
            if (level % 10 == 0) return ForTier(level / 10);
            return null;
        }

        // The beat shown when a tier is cleared (the ending for tier 30).
        public static StoryBeat ForTier(int tier)
        {
            switch (tier)
            {
                case 1: return Tier1Cleared;
                case 2: return Tier2Cleared;
                case 3: return Tier3Cleared;
                case 30: return Ending;
                default: return tier >= 4 && tier <= 29 ? TierBeats[tier - 4] : null;
            }
        }

        public static StoryBeat BeforeBoss(int level)
        {
            switch (level)
            {
                case 10: return LandlordIntro;
                case 20: return CrossfireIntro;
                case 30: return ForemanIntro;
                case 150: return TreasurerIntro;
                case 160: return HandlerIntro;
                case 200: return SilenceIntro;
                case 250: return CoreIntro;
                case 290: return EnvoyIntro;
                case 300: return LeaderIntro;
                default: return null;
            }
        }

        static StoryPanel P(string caption, Motif m, Color tint, float secs, string who = null, string line = null, string voice = null)
            => new StoryPanel { Caption = caption, Motif = m, Tint = tint, Seconds = secs, Who = who, Line = line, VoiceId = voice };

        static readonly Color Warm = new Color(0.28f, 0.2f, 0.14f);
        static readonly Color Cold = new Color(0.1f, 0.14f, 0.2f);
        static readonly Color Dim = new Color(0.1f, 0.1f, 0.14f);
        static readonly Color Green = new Color(0.08f, 0.16f, 0.12f);
        static readonly Color Teal = new Color(0.06f, 0.15f, 0.17f);
        static readonly Color Violet = new Color(0.15f, 0.09f, 0.18f);
        static readonly Color Rust = new Color(0.2f, 0.12f, 0.09f);
        static readonly Color Rose = new Color(0.2f, 0.1f, 0.12f);
        static readonly Color Gilt = new Color(0.2f, 0.17f, 0.09f);

        static StoryBeat B(int id, string title, params StoryPanel[] panels)
        {
            var b = new StoryBeat { Id = id, Title = title };
            b.Panels.AddRange(panels);
            return b;
        }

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

        // ---- tiers 4 to 29 cleared: what he finds, a memory, and the radio ----

        static readonly StoryBeat[] TierBeats =
        {
            B(14, "TIER 4 CLEARED",
                P("Madame Castile's collection book. Page after page of names, and beside each a date. One entry has been underlined twice.", Motif.Tower, Rust, 6.5f),
                P("MIA. Moved up. Alive on the date of the last line.", Motif.Drawing, Warm, 6f),
                P("A memory he has not let himself hear in a long time.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Promise me you'll listen to her. Even when it sounds like nothing.")),
            B(15, "TIER 5 CLEARED",
                P("The signalman's board. Every line on the map runs up, and every line ends in the same place: a ring of seven dots at the top.", Motif.Tower, Teal, 6.5f),
                P("In the tunnel dust, a small handprint, and a smear of blue wax.", Motif.Drawing, Cold, 6f),
                P("Her voicemail again. He holds the phone against his ear.", Motif.Voicemail, Cold, 7f, Cast.Daughter + " (voicemail)", "Daddy, the man with the keys is nice. He lets me count the stairs.")),
            B(16, "TIER 6 CLEARED",
                P("Down here the walls are covered in blue crayon: arrows, always pointing up.", Motif.Drawing, Green, 6.5f),
                P("She is leaving him a trail. She has been leaving it all the way.", Motif.Drawing, Warm, 6f),
                P("The radio, close and annoyed.", Motif.Tower, Dim, 5.5f, "RADIO", "He has not stopped. Why has he not stopped?")),
            B(17, "TIER 7 CLEARED",
                P("The Night Market sells everything. A fruit seller will not take his money, and presses a note into his hand.", Motif.Tower, Rose, 6.5f),
                P("'The tall ones pay in light. Ask what the light is for.' The paper is warm.", Motif.Tower, Dim, 6f),
                P("A memory, soft and tired.", Motif.Voice, Warm, 6.5f, Cast.Mother, "You always fix the thing in front of you. Look at what it is attached to.")),
            B(18, "TIER 8 CLEARED",
                P("The gardener's greenhouses grow orchids and seed trays. Every tray is stamped with the ring of seven dots.", Motif.Tower, Green, 6.5f),
                P("Pinned above the sink, a drawing of a tall figure with a long head, holding a small hand. Her hand.", Motif.Drawing, Warm, 7f),
                P("He does not understand it yet. He takes it with him.", Motif.Drawing, Dim, 5f)),
            B(19, "TIER 9 CLEARED",
                P("The docks. Containers stacked ten high, each one labelled in black stencil: UPPER FLOORS. NOT FOR INSPECTION.", Motif.Tower, Cold, 6.5f),
                P("The dockmaster's logbook has one column in a script he cannot read. The totals are enormous.", Motif.Tower, Dim, 6.5f),
                P("The radio, flatter now.", Motif.Tower, Dim, 5.5f, "RADIO", "The Fourth Floor is ready. Do not let him see the Vault.")),
            B(20, "TIER 10 CLEARED",
                P("The Host's club is empty, the tables still set. A glass of water on the bar is humming faintly.", Motif.Tower, Violet, 6.5f),
                P("A voicemail he did not know was there. Time-stamped three days before the night at the door.", Motif.Voicemail, Cold, 8f, Cast.Mother + " (voicemail)",
                    "Marcus, if something happens, the school has Mia's file. Don't give it to anyone. Not even people who seem kind."),
                P("Three days. She knew.", Motif.Voice, Dim, 5.5f)),
            B(21, "TIER 11 CLEARED",
                P("The freight baron's last cargo is still on the track: sealed crates, each with a handwritten tag. HANDLE WITH QUIET.", Motif.Tower, Rust, 6.5f),
                P("A crate lid is open a hand's width. Inside, nothing but warmth, and a sound like a held breath.", Motif.Tower, Dim, 6.5f),
                P("He closes it very gently. He does not know why.", Motif.Drawing, Dim, 5f)),
            B(22, "TIER 12 CLEARED",
                P("The chemist's lab. Charts on every wall: heights, ages, one column marked RESPONSE TO HUM.", Motif.Tower, Teal, 6.5f),
                P("A growth chart on a door frame. Marks in pencil, a child's age beside each. The last mark is dated this year.", Motif.Drawing, Warm, 7f),
                P("A memory, steady and sad.", Motif.Voice, Warm, 6.5f, Cast.Mother, "They told me she was just sensitive. They were wrong, Marcus. They were so wrong.")),
            B(23, "TIER 13 CLEARED",
                P("The drowned quarter. Whole streets underwater, lit from below by something green and slow.", Motif.Tower, Green, 6.5f),
                P("On a dry ledge, a drawing in blue crayon: three figures holding hands. Dad. Mum. Me. A fourth, taller, stands behind them, smiling.", Motif.Drawing, Warm, 7.5f),
                P("The radio, nervous now.", Motif.Tower, Dim, 5.5f, "RADIO", "Casino floor. Whatever he finds there, let him think it is the end of it.")),
            B(24, "TIER 14 CLEARED",
                P("The House is closed. Behind the cage, a table with seven chairs, one of them far too tall.", Motif.Tower, Gilt, 6.5f),
                P("A guest book. Names, and next to each, a shape in place of a signature. Seven recurring shapes, like a ring of seven dots.", Motif.Tower, Gilt, 6.5f),
                P("Staff talk, overheard through a wall. 'The buyers pay well. They never blink.'", Motif.Voice, Dim, 6f, "STAFF", "The buyers upstairs... whatever they are, they pay well. Don't ask.")),
            B(25, "TIER 15 CLEARED: THE REVEAL",
                P("The Treasurer's vault. Inside, not gold. A grey metal he has no word for, cool and humming, stacked like bricks.", Motif.Tower, Teal, 7f),
                P("The ledger has a final column, and for the first time it is in plain English: PAID IN KIND. RECEIVED FROM: THE BUYERS.", Motif.Tower, Dim, 7f),
                P("Through a slit in the roof, lights hang in the clouds that are not stars, not planes, not anything.", Motif.Tower, Dim, 7f),
                P("The syndicate is not a syndicate. It is a harbour.", Motif.Tower, Dim, 6f, Cast.Father, "They've been selling us. To them.")),
            B(26, "TIER 16 CLEARED",
                P("First contact is not a face. It is a long arm folding out of the dark, patient and exact.", Motif.Tower, Teal, 6.5f),
                P("The handler's console: a map of the tower, and seven lights at the top that blink in sequence.", Motif.Tower, Dim, 6.5f),
                P("A memory, whispered.", Motif.Voice, Warm, 6.5f, Cast.Mother, "She hears something I never could. I think she always has.")),
            B(27, "TIER 17 CLEARED",
                P("The greenhouse grows more than plants. Rows of pale pods, each tagged with a human name.", Motif.Tower, Green, 6.5f),
                P("A recording left on a bench. A child's voice, calm and clear.", Motif.Voicemail, Cold, 8f, Cast.Daughter + " (recording)",
                    "The tall ones hum when they are happy. The nice one gave me paper. He says they won't hurt me if I listen. Daddy, I'm listening."),
                P("She is not afraid. That is the worst thing he has heard.", Motif.Drawing, Dim, 5.5f)),
            B(28, "TIER 18 CLEARED",
                P("The honour guard bows when he passes, a slow fold of long bodies. The first blade is lowered, then the rest.", Motif.Tower, Violet, 6.5f),
                P("Whatever they are, they have rules. Whatever they were promised, it was not this.", Motif.Tower, Dim, 6f),
                P("The radio, panicking.", Motif.Tower, Dim, 5.5f, "RADIO", "The guests are stirring. Hold the Wall. HOLD THE WALL.")),
            B(29, "TIER 19 CLEARED",
                P("The wall of shields falls. Behind it, a long dim corridor and a door with a child-sized handle.", Motif.Tower, Cold, 6.5f),
                P("On the door, a drawing in blue: a small figure and a tall one, side by side, under seven dots.", Motif.Drawing, Warm, 7f),
                P("He has to put his hand on the wall to stand.", Motif.Voice, Dim, 5.5f)),
            B(30, "TIER 20 CLEARED",
                P("The Quiet One did not speak once. It left a folded page where it fell.", Motif.Tower, Violet, 6.5f),
                P("A child's drawing, copied in a long, careful hand beneath her own. Someone has been learning to draw back.", Motif.Drawing, Warm, 7f),
                P("A memory, gentle.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Whatever you find, Marcus, be kind first.")),
            B(31, "TIER 21 CLEARED",
                P("The research wing. Behind glass: a room with a small bed, a stack of paper, a cup of crayons. The blue one is worn to a stub.", Motif.Drawing, Teal, 7f),
                P("A file on the desk. SUBJECT: LISTENER. AGE: 8. The photograph is Mia's.", Motif.Tower, Dim, 6.5f),
                P("The researcher's notes, margin to margin.", Motif.Tower, Dim, 6.5f, "CHIEF RESEARCHER", "She understands them. No instrument has ever done that. Whoever holds her holds the treaty.")),
            B(32, "TIER 22 CLEARED",
                P("The hatchery hums like a room full of sleeping children.", Motif.Tower, Rose, 6.5f),
                P("A memory he understands at last.", Motif.Voice, Warm, 7f, Cast.Mother, "The hospital called, Marcus. They want more tests. I won't let them. I won't."),
                P("That was why. That was all of it. Claire had run, and the tower had found them.", Motif.Voice, Dim, 6.5f)),
            B(33, "TIER 23 CLEARED",
                P("The line warden's board lists every drop: names, counts, and a date for the last one. Tomorrow at dawn, the top floor.", Motif.Tower, Violet, 6.5f),
                P("Eight hours. The ring of seven dots is the number of buyers who will be in the room.", Motif.Tower, Dim, 6.5f),
                P("The radio, almost kind.", Motif.Tower, Dim, 5.5f, "RADIO", "You cannot reach her in time. Turn back. Nobody will blame you.")),
            B(34, "TIER 24 CLEARED",
                P("The nest keeper's chamber is warm and dark and full of small breathing things. Nothing touches him.", Motif.Tower, Teal, 6.5f),
                P("A strange calm. The buyers are not all of one mind, he thinks. Some of them do not want this either.", Motif.Tower, Dim, 6.5f),
                P("A memory, bright for once.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Look how she holds the crayon, Marcus. Like she's holding a whole world.")),
            B(35, "TIER 25 CLEARED",
                P("The core. A huge, slow pulse in the walls. Machines and living things woven into one thing.", Motif.Tower, Rose, 6.5f),
                P("The sentry has fallen. Behind it, a lift with a human-sized door and a single button.", Motif.Tower, Dim, 6f),
                P("Marcus steps in. The lights pass the floors, one by one, going up.", Motif.Tower, Dim, 6f)),
            B(36, "TIER 26 CLEARED",
                P("The executive lounge, still lit for a meeting that never started. A small gold tray with seven glasses, one of them very large.", Motif.Tower, Gilt, 6.5f),
                P("The executive's phone, buzzing on the carpet. A text, again and again: HE IS STILL COMING.", Motif.Tower, Dim, 6f),
                P("He turns it face down and walks on.", Motif.Drawing, Dim, 4.5f)),
            B(37, "TIER 27 CLEARED",
                P("The skybridge sways in the wind. Far below, the whole city, small and ordinary and unaware.", Motif.Tower, Cold, 6.5f),
                P("The voicemail, one more time. He no longer needs to press play.", Motif.Voicemail, Cold, 7f, Cast.Daughter + " (voicemail)", "Daddy, I'm at the very top now. They said you won't come. I said you will."),
                P("The bridge keeper's toll box. Empty, and there never was a lock.", Motif.Tower, Dim, 5.5f)),
            B(38, "TIER 28 CLEARED",
                P("The boardroom. A long table. A chair for each buyer, and a small chair at the end, with a pad of paper.", Motif.Tower, Violet, 6.5f),
                P("The chairman's minutes, still warm. DEAL TO BE CONCLUDED AT DAWN. LISTENER TO BE PRESENTED AT THE HANDSHAKE.", Motif.Tower, Dim, 7f),
                P("A memory, trembling.", Motif.Voice, Warm, 6.5f, Cast.Mother, "Don't let them make her small. Don't ever let her be small.")),
            B(39, "TIER 29 CLEARED",
                P("The envoy lowers his long arm. He does not speak, but a symbol appears in the air between them, in soft light: a ring of seven dots, one dot dimmed.", Motif.Tower, Teal, 7f),
                P("Whatever the arrangement was, the Envoy will not be keeping it. The path to the penthouse is open.", Motif.Tower, Dim, 6.5f),
                P("The last radio call, quiet.", Motif.Tower, Dim, 5.5f, "RADIO", "One floor left. I am so sorry. I should have said no.")),
        };

        // ---- before the later bosses ----

        static readonly StoryBeat TreasurerIntro = B(54, "",
            P("The vault door opens before he reaches it. The Treasurer waits among the grey bricks, hands folded.", Motif.Tower, Gilt, 5.5f, "THE TREASURER", "Your daughter was the price. The buyer pays well."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Where is she?"),
            P("", Motif.None, Gilt, 4f, "THE TREASURER", "Higher. Everything valuable is higher."));

        static readonly StoryBeat HandlerIntro = B(55, "",
            P("Something long and pale unfolds from the shadows of the ceiling and tilts as if listening.", Motif.Tower, Teal, 5.5f, "THE HANDLER", "You were never meant to see us."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Then you should have hidden better."));

        static readonly StoryBeat SilenceIntro = B(56, "",
            P("The room is silent in a way that presses on the ears. Something stands at the far end that has no mouth.", Motif.Tower, Violet, 5.5f, "THE QUIET ONE", "..."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Move."));

        static readonly StoryBeat CoreIntro = B(57, "",
            P("The sentry unit turns from the core's pulse, red light sweeping the walls.", Motif.Tower, Rose, 5.5f, "UNIT 250", "Core integrity is not negotiable."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Neither am I."));

        static readonly StoryBeat EnvoyIntro = B(58, "",
            P("The Envoy stands in a ring of shifting light. Words arrive in his head like cold water.", Motif.Tower, Teal, 5.5f, "VOR-SHEK", "Our arrangement ends tonight. Prove you are worth ending it for."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Say that again and I'll prove it."));

        static readonly StoryBeat LeaderIntro = B(59, "",
            P("A glass room at the top of the world. A man in a plain grey coat, a tall shape behind him, and in the corner, very small, a girl drawing.", Motif.Tower, Gilt, 6.5f, "THE LEADER", "You climbed for a child. I climbed for a world."),
            P("", Motif.None, Dim, 4f, Cast.Father, "Mia. Look at me."),
            P("", Motif.None, Gilt, 4.5f, "THE LEADER", "She chose to be here, Marcus. Ask her what she hears."),
            P("", Motif.None, Dim, 4f, Cast.Father, "I'm asking you."));

        // ---- ending ----

        static readonly StoryBeat Ending = B(90, "THE TOP",
            P("The Leader is down. The glass room is silent. Mia has not moved from her chair.", Motif.Tower, Gilt, 6.5f),
            P("A small hand holds up a page. A drawing in blue crayon: three figures, and a tall one behind them.", Motif.Drawing, Warm, 7f, Cast.Daughter, "I knew you'd bring the blue one."),
            P("He kneels. She hugs him. He does not say anything for a long time.", Motif.Drawing, Warm, 6.5f, Cast.Father, "I'm here, sweetheart. I'm here."),
            P("Outside, the lights in the clouds draw back. The Envoy lowers his arm, a slow salute.", Motif.Tower, Teal, 6.5f, Cast.Daughter, "He says it's not over. He says they're waiting for us to decide."),
            P("They go down together, one floor at a time. Mia counts the stairs aloud.", Motif.Tower, Dim, 6.5f),
            P("Claire is not at the bottom. She never will be. But the drawing is on the fridge, and the house is warm, and for the first time in a long time, someone is humming.", Motif.Voice, Warm, 9f, Cast.Mother, "Come back to us the same man."));

        public static readonly StoryBeat EndingAlternate = B(91, "THE EIGHTH DOT",
            P("Mia tugs his sleeve at the door of the lift. 'There's one more room.' It is behind the Leader's desk, and it was never on any plan.", Motif.Tower, Dim, 6.5f),
            P("A small recorder on a shelf, wrapped in a child's scarf. It has been waiting for years.", Motif.Voicemail, Cold, 7f, Cast.Mother + " (recording)",
                "Marcus. If you're hearing this, you got her out. I'm so proud of you. I'm so sorry I could not be there. Tell her the tall ones are not our enemies. They only don't know how to ask."),
            P("Mia takes the blue crayon and draws an eighth dot on the ring. The Envoy, in the doorway, hums once, low and warm.", Motif.Drawing, Warm, 7.5f),
            P("The tower was a harbour. Maybe it can become a door.", Motif.Tower, Teal, 7f, Cast.Father, "Let's go home, Mia."));
    }
}
