using UnityEngine;

namespace LanternCove
{
    public enum NoteKind { World, Bottle }
    public enum PropKind { Board, Page, Marker, Stone, Lantern }

    public class StoryNote
    {
        public string id, title, from, body;
        public int level;               // angler level at which it can be found
        public NoteKind kind;
        public WaterZone zone;          // bottles: where they drift
        public Vector2 anchor;          // world notes: rough spot (a dry, free spot nearby is used)
        public PropKind prop;
    }

    /// The user's story (Assets/LanternCove/Design/Story.md). Keep this file and that one in step.
    /// Island one, Lantern Cove: a poor fishing village. The hero remembers only one word from home,
    /// BESBU. The notes are small things lying around the village; the story itself moves through
    /// Chapter.cs (the dream, the golden fish, the boat).
    public static class StoryData
    {
        public static readonly StoryNote[] Notes =
        {
            new StoryNote
            {
                id = "notice", level = 1, kind = NoteKind.World, prop = PropKind.Board, anchor = Island.Village + new Vector2(9f, 5f),
                title = "Village notice", from = "Nailed to a post by the stall",
                body = "TO EVERYONE IN LANTERN COVE\n\nThe nets came up empty again this week.\nShare what you have. Nobody goes to bed hungry.\n\nJuniper has bread for anyone who needs it.\nTilda will mend your roof for a fish, or for nothing.\n\n- Barnaby",
            },
            new StoryNote
            {
                id = "drawing", level = 1, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Windmill + new Vector2(7f, -5f),
                title = "A child's drawing", from = Island.VillageOnly ? "Pinned under a stone on the lookout hill" : "Pinned under a stone by the windmill",
                body = "<i>Crayon. A big golden fish with a crown and a huge smile. Next to it, a speech bubble:</i>\n\n\"ONE WISH!\"\n\n<i>Under it, two lists in two hands.</i>\n\nNETTIE: a pony. a castle. a pony.\nNIB: supper.",
            },
            new StoryNote
            {
                id = "ledger", level = 1, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Bridge + new Vector2(-7f, -8f),
                title = "Barnaby's ledger", from = Island.VillageOnly ? "Blown into the reeds by the lagoon" : "Blown into the reeds under the bridge",
                body = "FISH BOUGHT THIS MONTH: 11\nFISH SOLD AT MARKET: 11\nPROFIT: 2 copper\n\nOWED TO THE MAILBOAT: 40\nOWED TO JUNIPER (FLOUR): 12, but she says forget it\n\n<i>At the bottom, smaller:</i> Something will turn up. It always does.",
            },
            new StoryNote
            {
                id = "chart", level = 2, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Village + new Vector2(-8f, 7f),
                title = "A torn sea chart", from = "Tucked behind the fish stall",
                body = "<i>Half a chart, very old. Islands drawn as little bumps, going east.</i>\n\nPARROT ISLE: rain, birds, odd fish.\n\n<i>Everything past it is torn away. On the edge of the tear, one letter: B.</i>",
            },
        };

        /// What Barnaby says the first time you visit after reaching each level (index = level).
        public static readonly string[][] BarnabyTalk =
        {
            null,
            new[] { "Ahoy again, friend!", "I'll buy your fish, friend. I can't pay much. Nobody here has much.", "I had a second chair, once. It made a lovely fire." },
            new[] { "A boat of your own! The whole village talks of nothing else.", "Don't go out where the water turns black. I mean it." },
            null,
            null,
            new[] { "You smell of bananas. You've been to Parrot Isle! Go on, what's it like? No, don't tell me. Yes, do.", "So? Did he finish the sentence? ...No? Give him a day. Somebody always knows somebody." },
            null, null, null, null, null,
        };

        /// 0 before the golden fish's wish, 1 after (the village is better off).
        public static int Mood(int level) => Chapter.I != null && Chapter.I.Now >= Chapter.Stage.Wished ? 1 : 0;

        public static readonly string[][] Greetings =
        {
            new[] { "Ahoy! Got fish for old Barnaby?", "Fresh catch? I'll pay what I can.", "The sea's been stingy lately, eh?" },
            new[] { "Ahoy! Our wish-maker! Got fish for me?", "Fresh catch? I'll pay fair coin now!", "The sea's been kind since that golden fish." },
        };

        public static readonly string[][] Thanks =
        {
            new[] { "Thank you, friend. It's not much coin, I know.", "These'll feed somebody tonight.", "Fine fish! Come back soon!" },
            new[] { "Splendid! Pleasure doing business!", "Ho ho! These'll sell in a flash!", "Fine fish! Come back soon!" },
        };

        public static readonly string[][] Empty =
        {
            new[] { "Your bag's empty! Off you go, the fish are waiting.", "Bring me something shiny and scaly!" },
            new[] { "Nothing today? Rest, then. You've earned it.", "Empty bag? The dock's that way, friend." },
        };

        public static string Pick(string[][] set, int level) { var s = set[Mathf.Min(set.Length - 1, Mood(level))]; return s[Random.Range(0, s.Length)]; }
    }
}
