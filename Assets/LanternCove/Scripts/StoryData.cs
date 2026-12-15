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

    /// Island one: Lantern Cove. The full story bible, including what later islands will reveal,
    /// lives in Assets/LanternCove/Design/Story.md. Keep this file and that one in step.
    ///
    /// Shape of the island-one arc: a cosy job offer → small wrongnesses → the pact → the
    /// realisation that being good at fishing is what gets you chosen. Notes appear as the player
    /// levels, so the story paces itself with play and never blocks it.
    public static class StoryData
    {
        public static readonly StoryNote[] Notes =
        {
            new StoryNote
            {
                id = "poster", level = 1, kind = NoteKind.World, prop = PropKind.Board, anchor = Island.Village + new Vector2(9f, 5f),
                title = "FISHER WANTED", from = "A notice nailed to a post by the stall",
                body = "FISHER WANTED at sunny Lantern Cove!\n\nWarm bed. Hot meals. Fair coin for every fish.\nThe kindest sea you ever did see: it never runs empty!\n\nNo experience needed.  No family preferred.\nAsk for Barnaby at the fish stall.\n\n<i>Under it, older notices show through, pasted one over another. You count twelve. Every one of them says FISHER WANTED.</i>",
            },
            new StoryNote
            {
                id = "wren1", level = 2, kind = NoteKind.Bottle, zone = WaterZone.Harbor,
                title = "Wren's letter, week one", from = "A message in a bottle, caught in the harbor",
                body = "Mum! I got the job!\n\nBarnaby is a big soft walrus who calls me \"lad\" and feeds me twice a day. He gave me a lantern for my window and made me promise never to let it go out. Island custom, he says.\n\nThe houses are all shut up. Barnaby says the folk here are shy. I haven't seen one face yet, but every door has a lantern over it, and they're always lit.\n\nThe fishing is unreal. Forty fish today! Barnaby says I'm a natural.\n\n(The supply boat only takes letters in spring, so I'm trying a bottle. Ha!)\n— Wren",
            },
            new StoryNote
            {
                id = "drawing", level = 2, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Windmill + new Vector2(7f, -5f),
                title = "A child's drawing", from = "Pinned under a stone by the windmill",
                body = "<i>Crayon, sun-faded. A walrus in a blue cap holds a little walrus by the flipper. Behind them is the mountain, with a smiling lake on top. In the lake stands a lady, drawn very, very big, with too many arms. Every arm is holding a lantern.</i>\n\nAlong the bottom, in careful letters:\n\nME AND PAPA AND THE LADY.\nSHE IS NICE SHE GIVES US FISH.\nPAPA CRIED WHEN HE SAW THIS ONE.\nI THINK I DREW HER WRONG.\n— PIP, 7",
            },
            new StoryNote
            {
                id = "tomas", level = 3, kind = NoteKind.World, prop = PropKind.Marker, anchor = Island.Pond + new Vector2(Island.PondRadius + 4f, 6f),
                title = "A little wooden marker", from = "Among the reeds at Willow Pond",
                body = "TOMAS BELL\nAGED 9\nHE WENT SWIMMING\n\n<i>Underneath, carved much later, the letters deep and angry:</i>\n\nNO HE DIDN'T.\nWE WALKED HIM UP.\nWE ALL WALKED HIM UP.\n\n<i>There are fresh flowers on it. There are always fresh flowers. You have never seen anyone bring them.</i>",
            },
            new StoryNote
            {
                id = "wren2", level = 3, kind = NoteKind.Bottle, zone = WaterZone.River,
                title = "Wren's letter, week six", from = "A message in a bottle, caught in the river",
                body = "Mum.\n\nI counted the lanterns over the doors. Forty-one. I counted again at night and there were forty-two. The new one is over MY door. It has my name painted on it, really neat, like somebody practised.\n\nBarnaby says it's for luck. He wouldn't look at me when he said it.\n\nI asked him where everyone is. He said \"up the mountain, lad.\" I asked when they're coming back. He went inside and I heard him crying through the wall.\n\nThe fish are biting better than ever.",
            },
            new StoryNote
            {
                id = "ledger", level = 4, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Bridge + new Vector2(-7f, -8f),
                title = "A soggy ledger page", from = "Caught in the reeds under the bridge",
                body = "RETURNED BY THE TIDE. KEPT IN TRUST.\n\nLong Night 29: 2 copper, a blue hair ribbon, one baby tooth on a string.  (PIP'S. NOT FOR SPENDING.)\nLong Night 39: 9 silver, 3 copper, a tin soldier.\nLong Night 40: 22 silver, reading glasses.\nLong Night 41: 31 silver, a bottle of ink, letters (never sent).\n\nPAID OUT TO THE NEW FISHER, A COIN AT A TIME.\nTHE SEA'S MONEY GOES BACK TO THE SEA.\n\n<i>You think about the coins in your pocket.</i>",
            },
            new StoryNote
            {
                id = "pact", level = 5, kind = NoteKind.World, prop = PropKind.Stone, anchor = Island.Mountain + new Vector2(-(Island.LakeRadius + 5f), 6f),
                title = "The stone by the Well", from = "Carved deep, worn smooth by many hands",
                body = "WE WHO WERE HUNGRY ASKED.\nSHE WHO IS ALWAYS HUNGRY ANSWERED.\n\nTHE SEA SHALL NEVER BE EMPTY.\n\nEACH LONG NIGHT, ONE OF US WALKS INTO THE WELL\nCARRYING A LIGHT, THAT SHE MAY FIND THEM.\n\nLET NO LANTERN GO OUT.\nSHE COMES HERSELF FOR THE ONES THAT GO OUT.\n\n<i>Below, scratched with something sharp: forty-one tally marks. The last twelve are smaller and neater, in a different hand.</i>",
            },
            new StoryNote
            {
                id = "wren3", level = 5, kind = NoteKind.Bottle, zone = WaterZone.Lake,
                title = "Wren's letter, week eleven", from = "A message in a bottle, caught in Misty Lake",
                body = "I tried to leave.\n\nI took Barnaby's rowboat at midnight and rowed out past the lagoon with my lantern blown out, which he told me never, ever to do.\n\nThe fog came down. I rowed for hours, Mum. Hours. And the lighthouse was always in front of me. Always. Whichever way I turned.\n\nWhen the fog lifted I was at the dock. Barnaby was sitting there in his cap with a blanket and a cup of cocoa. He wasn't angry. He just said, \"Everybody tries once, lad,\" and walked me home.\n\nMy lantern was lit again. I didn't light it.",
            },
            new StoryNote
            {
                id = "odile", level = 6, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.Lighthouse + new Vector2(6f, -8f),
                title = "Keeper's log", from = "O. Marrow, keeper of the Lantern Cove light",
                body = "Winter, year 0. Nine days without a catch. The Bell baby died tonight. I went up to the Well on the mountain and asked the water for help. Something asked me back. I have agreed to its terms. God forgive me, I am relieved.\n\nYear 1. The sea is so full it boils. The Bells drew the first lot. Tomas. He was very brave. I carried his lantern.\n\nYear 28. Too few of us left to draw lots. Barnaby says we should \"invite help\". He writes the notice himself. He is so good at kindness. That is why this will ruin him.\n\nYear 29. I will not write what happened this year.\n\nYear 30. I am too old for the stairs. Tomorrow I carry my own light up. Barnaby has promised to keep the count.",
            },
            new StoryNote
            {
                id = "wren4", level = 7, kind = NoteKind.Bottle, zone = WaterZone.Deeps,
                title = "Wren's last letter", from = "A message in a bottle, caught in the Deeps",
                body = "It's the Long Night.\n\nThey're singing up the mountain, Mum, the whole lake is singing, and Barnaby is holding my lantern and he won't look at me.\n\nI worked it out. She doesn't pick at random. She takes whoever took the most from her. The best fisher on the island. That's why they hire us. That's why he cheered every single fish.\n\nIf anyone finds this. If you came here for the job.\n\nSTOP BEING SO GOOD AT IT.",
            },
            new StoryNote
            {
                id = "letter", level = 8, kind = NoteKind.World, prop = PropKind.Page, anchor = Island.FallsPool + new Vector2(-2f, 12f),
                title = "An unsent letter", from = "Folded small, weighted with a stone by the falls",
                body = "My Pip,\n\nTwelve years. I polish your lantern every morning. I still set your plate. I still eat your crusts.\n\nIt was my name they drew. You know that. I hid in the net shed like a coward, and in the morning my lantern was gone from its hook, and so were you. Seven years old. You walked all the way up by yourself.\n\nI found another fisher. A good one. Kind. You'd have liked them. I am making them so very good at it.\n\nI'm sorry. I'm so sorry.\nPapa kept the light.",
            },
            new StoryNote
            {
                id = "lantern", level = 9, kind = NoteKind.World, prop = PropKind.Lantern, anchor = Island.Village + new Vector2(-8f, 7f),
                title = "A new lantern", from = "Hidden behind the fish stall",
                body = "<i>Tucked behind the stall, where you were never meant to see it: a brand-new lantern, its brass polished to a shine.</i>\n\nYour name is painted on the glass in Barnaby's careful hand.\n\nThe paint is weeks old. It was painted before you ever arrived.\n\nThe wick has never been lit.\n\nA paper tag hangs from the handle:\nLONG NIGHT 42.",
            },
            new StoryNote
            {
                id = "below", level = 10, kind = NoteKind.Bottle, zone = WaterZone.Lake,
                title = "From below", from = "A warm bottle. The paper inside is dry.",
                body = "<i>The handwriting is Wren's, but very slow.</i>\n\nit's warm down here.\nit isn't dark at all. there are so many lanterns.\n\npip says hello.\npip says papa should stop polishing. it hurts him.\n\nthe lady is very big. bigger than the island. bigger than the sea, maybe.\n\npip says this isn't the only island she is under.\npip says she can see all of your lanterns from here.\n\nsee you soon",
            },
        };

        /// What Barnaby says the first time you visit after reaching each level (index = level).
        public static readonly string[][] BarnabyTalk =
        {
            null,
            new[] { "Ahoy! You must be the new fisher. Welcome to Lantern Cove!", "Bring me every fish you catch and I'll pay fair coin.", "Eat well, sleep well. The sea loves a healthy fisher!" },
            new[] { "Level two already! The lagoon, the open sea, the willow pond: all yours.", "Oh, and keep that lantern in your window lit, eh? Island custom. Never let it go out." },
            new[] { "The river's yours now. Lovely water.", "Don't mind the little markers by the pond. Kids' games. Long ago. Long, long ago." },
            new[] { "Best fisher I've had in years! ...Had working the stall, I mean. Ho ho.", "Spend your coin, lad. Coin's no good to anyone at the bottom of... of a sock drawer!" },
            new[] { "The Lake, then. Well. You've earned it, I suppose.", "Don't swim in it. Don't drink from it. Don't let your light go out up there.", "And bring the fish straight down to me." },
            new[] { "You've been reading things. I can see it on you.", "Some things are better left in the bottle, friend. Here, have a sardine. On the house." },
            new[] { "The Deeps. Nobody's fished the Deeps since Wren.", "Lovely fisher, Wren. Went home last winter. Yes. Home." },
            new[] { "Do you hear singing, some nights? Up the mountain?", "No? Good. That's... good. You sleep. Sleep is good." },
            new[] { "Please. Just... catch a few less, would you? For old Barnaby?", "I can't stop buying them. That's the rule. But you could stop bringing them." },
            new[] { "The Long Night is tonight. When the sun goes down, the fog comes in.", "There's a little boat in the north cove. Pip's boat. Take it when the fog comes in.", "Don't light your lantern. Don't look back at the mountain.", "And if you see her down there... tell her Papa kept the light." },
        };

        /// Barnaby's mood darkens as you get better: 0 cheerful, 1 tired, 2 haunted, 3 guilty.
        public static int Mood(int level) => level <= 3 ? 0 : level <= 6 ? 1 : level <= 8 ? 2 : 3;

        public static readonly string[][] Greetings =
        {
            new[] { "Ahoy! Got fish for old Barnaby?", "Fresh catch? I'll pay fair coin!", "The sea's been kind today, eh?" },
            new[] { "Ah, there you are. Good haul?", "Back again! Course you are.", "You've got the knack, haven't you." },
            new[] { "...Oh. It's you. Hello.", "Fish, is it. Always fish.", "Your lantern's still lit? Good. Good." },
            new[] { "You shouldn't still be here.", "Have you eaten? You should eat. ...She likes them healthy.", "Every fish you bring me, I write it down. I have to." },
        };

        public static readonly string[][] Thanks =
        {
            new[] { "Splendid! Pleasure doing business!", "Ho ho! These'll sell in a flash!", "Fine fish! Come back soon!" },
            new[] { "Lovely. Lovely work.", "More than last time. You're getting good.", "There's your coin. Don't ask where it's from, ho ho." },
            new[] { "...That's a lot of fish.", "She'll be pleased. The sea, I mean. The sea'll be pleased.", "Here. Take it. Take all of it." },
            new[] { "Why do you keep bringing them?", "I'm sorry. Here's your coin. I'm sorry.", "Every one goes in the book. Every one." },
        };

        public static readonly string[][] Empty =
        {
            new[] { "Your bag's empty! Off you go, the fish are waiting.", "Bring me something shiny and scaly!" },
            new[] { "Nothing today? Rest, then. You've earned it.", "Empty bag. Good. Sit a while." },
            new[] { "Empty. Good. Stay empty.", "Nothing? ...Thank you." },
            new[] { "Keep it empty. Please.", "Go sit somewhere and do nothing. For me." },
        };

        public static string Pick(string[][] set, int level) { var s = set[Mood(level)]; return s[Random.Range(0, s.Length)]; }
    }
}
