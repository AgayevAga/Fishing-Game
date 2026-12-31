using System.Collections.Generic;

namespace LanternCove
{
    /// Everyday talk of the people of Fathom and Thunder Isle, and of the three guests from Under. It changes with the story:
    /// [0] when you arrive, [1] while you learn to ride, [2] once the city knows what is coming, [3] afterwards.
    public static class UnderFolk
    {
        static readonly Dictionary<string, string[][]> City = new Dictionary<string, string[][]>
        {
            ["Dorsa"] = new[]
            {
                new[] { "Small or large.", "The broth's older than you are. That's a good thing in a broth.", "If you're not eating, you're furniture." },
                new[] { "Knees in. Not at me. In general.", "Biscuit's had two breakfasts. He told me he'd had none.", "Eat before you ride. Then you've something to lose." },
                new[] { "I can hear him through the pot. Listen. The soup's got rings in it.", "Thirty years I've cooked with my back to that window.", "Small or large. The world isn't over, is it?" },
                new[] { "Large. On the house. Don't tell anybody.", "I moved the stall round. It faces the window now.", "Biscuit's taking the children round the Ring. Slowly. He thinks it's fast." },
            },
            ["Ori"] = new[]
            {
                new[] { "Nine thousand and four! That's how many I've done! Nine thousand and FIVE after lunch!", "Rubber gloves. Always rubber gloves. Ask me why. Actually don't.", "If your whiskers stand up, take one step back. That's me, not you." },
                new[] { "Nine thousand and six! I'm on a roll!", "Dorsa never says she likes my lamps. She says they're ON.", "I did sleep. Tuesday." },
                new[] { "I keep hearing it now. I used to think it was a nice noise.", "I've unplugged my kettle. It's not even one of mine.", "I'll make quiet ones. I've already got an idea. It's a bad idea, but it's quiet." },
                new[] { "Listen! No, listen! Nothing! It's the new one! It doesn't make ANY noise!", "Eight thousand nine hundred to go.", "I'm sending four to Under. With a letter this time. A long one." },
            },
            ["Coral"] = new[]
            {
                new[] { "Browse, darling. Browsing's free. Breathing on the silk isn't." }, new[] { "You've got weed on your hat. It suits you." }, new[] { "Whatever happens, I'm not closing. I'm just not opening." }, new[] { "Hats are up. Everybody wants to look brave." },
            },
            ["Bosun"] = new[]
            {
                new[] { "In or out? I've only got the two buttons.", "I've logged every soul through this lock. Eleven thousand and six. And a crab, twice.", "That claw's for the big wheel. This one's for tea." },
                new[] { "Dorsa signed the book today. First time in thirty years. I had to blow the dust off her page.", "In or out?", "That ray went by at quite a lick. I wrote \"weather\"." },
                new[] { "I've checked the doors. I've checked them again. I'm going to check them.", "Nothing gets in here without a signature. He hasn't got a pen.", "In or... no. In. Just in." },
                new[] { "I've written \"shark, cancelled\". I've underlined it.", "Under's still in the book. I found my pencil, and I still haven't crossed it out.", "In or out? Take your time. I mean it." },
            },
            ["Pip"] = new[]
            {
                new[] { "I'm going to be a racer! I've already got the elbows!", "Dot can stick to a WINDOW.", "Did you know a shark's got five rows of teeth? Dot says six!" },
                new[] { "Vrrrm! I'm you! And Dot's Biscuit!", "Dorsa let me hold the bucket!", "You scream really high. It was good, though." },
                new[] { "I'm not scared. I'm just standing next to Tank.", "Did it hurt the glass?", "Dot's holding my tail. I'm letting her." },
                new[] { "He held ON! All the way UP!", "I'm going to do that. When I'm nine.", "I've got a scab shaped like him!" },
            },
            ["Dot"] = new[]
            {
                new[] { "I'm not little. I'm far away.", "Pip talks when he's asleep. He does BOTH people.", "This coat's my sister's. I've got eight sleeves and it's got two." },
                new[] { "I'm Biscuit. I'm being quiet, because Biscuit is quiet.", "You leaned too late. I'm only saying.", "Did he let you scratch his nose?" },
                new[] { "The crack looks like a tree. I'm trying to think of it as a tree.", "Tank says it's pipes. It isn't pipes.", "When it's dark, how do you know who you're holding hands with?" },
                new[] { "It was Tank's hand. The whole time.", "It's still a tree. They're going to leave it in.", "I wasn't scared. I counted the lamps in my head." },
            },
            ["Sepia"] = new[]
            {
                new[] { "One doesn't sit HERE, dear. One sits there, and is seen from here.", "I was blue this morning. I had a letter.", "The café has never closed. I'm told there's a door somewhere." },
                new[] { "You smell of ray. No, no, it's this season's smell. I've just decided.", "Somebody screamed past my terrace. Twice. The second time was better.", "I'm green today. It's not envy. It's soup." },
                new[] { "I'm not pale. This is ivory.", "The cups are rattling. We're calling it music.", "Do sit down, dear. If we all sit down, it's only an afternoon." },
                new[] { "We're dark every Tuesday now. By candle. One can't get a table.", "I'm told it was my idea. I've decided to remember it that way.", "Black, dear. I did say." },
            },
            ["Tank"] = new[]
            {
                new[] { "Don't sneak up on me. That was sneaking. You were walking, but it was sneaking.", "I can lift that whole tram. I don't like to. It's got a bell.", "If I go round, just wait. I go down again." },
                new[] { "You went OUTSIDE? On PURPOSE?", "I watched you from under a table.", "I do the strongman show at six. I do it with my eyes shut." },
                new[] { "It's pipes. Say it's pipes.", "I'm holding this wall up. It doesn't need it. I do.", "I've been round since the bang." },
                new[] { "I switched mine off first. Did they tell you? I was FIRST.", "I still sleep with a lamp on. But a small one.", "I held somebody's hand. It was very small. I felt very big." },
            },
            ["Quill"] = new[]
            {
                new[] { "Late edition! Very late edition!", "\"Tram delayed.\" Yes. That was me. I was selling papers on it.", "The news is only news once. After that it's fish wrap. I sell both." },
                new[] { "\"Mystery screaming at the Great Ring!\" That's you! That's TOMORROW'S!", "I don't make the news. I just carry it slowly.", "\"Lobster oils lock.\" That's the front page. That's how quiet it is here." },
                new[] { "\"All is well.\" ...That's yesterday's.", "I've never wanted to be a day late so badly.", "I'd print it bigger, but it wouldn't fit on my head." },
                new[] { "\"LIGHTS OUT!\" I sold every one! They couldn't read it! It was DARK!", "On time once in my life. I've had it framed.", "\"He held on.\" That's all it says. It's the whole page." },
            },
            ["Marina"] = new[]
            {
                new[] { "They serve the tea in glasses here. With a little paper umbrella. It doesn't even rain.", "I keep putting the kettle on for a shop that isn't there.", "The blue cup's on the windowsill. She likes the view." },
                new[] { "Madam Sepia asked for my recipe. It's hot water. I didn't tell her that.", "Finn's been on the tram eleven times. He says it's a ship.", "You're out there with that ray till all hours. Eat something." },
                new[] { "I heard the knock. I know that knock.", "He'll not have a second one off me. You hear?", "I found some glue. The handle's back on. It's a bit to the left." },
                new[] { "We're going home in the spring. Otto's drawn it. It's got more roof.", "I made the tea. It took twenty minutes. You'd have laughed.", "The cup's fine." },
            },
            ["Otto"] = new[]
            {
                new[] { "Six hundred lamp posts in this street. I've counted. I couldn't sleep.", "The sky's glass here. You can't even patch it. It's just clean or it isn't.", "Bosun lets me hold the small wheel. On Sundays." },
                new[] { "The bell needs a new rope, and I need something to do. So that's good.", "I've found my keys. They're for a door that isn't there now.", "Four of us and a cup, all that way down, and she never creaked once. I was very proud." },
                new[] { "I heard it go through all eight feet.", "I said they hummed. I'd give a lot to have been wrong.", "I've made the bell ready. Just in case. I'm not saying in case of what." },
                new[] { "I'm drawing the new Under. Same as the old one, but I know where I put the keys.", "The drip was back this morning. In the bell. I said good morning to it.", "Lamps with a wick, this time. And matches." },
            },
            ["Finn"] = new[]
            {
                new[] { "The tram's a ship that's got lost. I told the driver. He said yes.", "A captain can be a captain without a ship. I asked Bosun. He looked it up.", "Do you think First Mate's scared of the dark? He IS a lamp." },
                new[] { "Can Biscuit pull a ship?", "Pip says I can be in his crew. I said he can be in MINE.", "Dorsa gave me noodles and I didn't even have to say anything." },
                new[] { "Is he coming because I pulled the switch?", "Ori says it's his fault. I said it was mine. We're sharing it.", "I'm not switching anything on again. Ever. Except a tram." },
                new[] { "I knew it was you. I knew from the FIRST knock.", "When we get home I'm going to be captain of the whole village.", "First Mate went all the way UP. He's seen a bird, I bet." },
            },
        };

        // Thunder Isle: [0] at first, [1] once you have done them a favour
        static readonly Dictionary<string, string[][]> Storm = new Dictionary<string, string[][]>
        {
            ["Rook"] = new[]
            {
                new[] { "Mind the third step.", "I count the planks. Forty this week. And you.", "Stand on one leg in a storm. Half the feet, half the trouble." },
                new[] { "Forty-one planks. I've kept you a good one. For sitting on.", "Mind the third step. You know. I still have to say it." },
            },
            ["Amber"] = new[] { new[] { "Everything here is a little bit charged, sweetheart. So are my prices." }, new[] { "For you, nearly nothing. Nearly." } },
            ["Wick"] = new[]
            {
                new[] { "Three hundred and twelve lamps, and not one switch. You just have to ask them nicely.", "I light them at dusk. Then I'm the only thing left that isn't lit. So I light me.", "The lightning does the big ones itself. Show-off.", "One of them stumbles. Third on the bridge. I've never fixed it. I'd miss it." },
                new[] { "The dark corner by the bridge isn't dark any more. It's a bit wet, but it isn't dark.", "I went down to the harbour and looked at the cable. All those lamps down there. I waved.", "Three hundred and twelve. Three hundred and thirteen, with yours." },
            },
            ["Sable"] = new[]
            {
                new[] { "Sh. ...Four. ...Five. ...There. Five seconds. It's a mile off.", "People say lightning's quick. It isn't. It's only early.", "If you ever count to nothing, lie down.", "Last night one came down out at sea. I counted three. And then it was the quietest night I've ever written down." },
                new[] { "It's running to the second again. I've nobody to blame now.", "...Two. ...Three. Come under the roof, dear.", "I looked it up. The quiet one. I've put your name next to it, with a question mark." },
            },
            ["Tama"] = new[]
            {
                new[] { "Hold this fork. Now stand up there. No? Nobody ever does.", "Rook's been struck TWICE and he doesn't even TALK about it.", "The kettle's for the lightning. The fork's so it knows where the kettle is.", "You were asleep for ages. I poked you eleven times. I'm good at it." },
                new[] { "It made my whiskers go WHOOM! It's nearly the same!", "I'm saving up for a second fork.", "What's it like, nearly?" },
            },
        };

        /// Thunder Isle, once Nell is home.
        static readonly Dictionary<string, string[]> Home = new Dictionary<string, string[]>
        {
            ["Rook"] = new[] { "No planks today. I'm not worried.", "She still knocks. Two quick, and one. On the table now, when the soup's ready.", "There was one quiet night. I ran for my oars. By the time I had them, the storm was back.", "Mind the third step. She didn't." },
            ["Nell"] = new[] { "Smell that? Sweet. It comes from out there, past my rock. Go and look, and tell me what it is.", "I talked to that lamp for three years. It listens better than Rook. Don't tell him.", "Bread. Soup. A carrot. I'd forgotten about carrots.", "I saw him row out. Twice. I shouted at him to go home. He never listens." },
            ["Wick"] = new[] { "It burns all night now. Not one blink. It's very good. It's very, very good.", "I saw it every night, and I never asked. I ask about everything now.", "I say goodnight to all my lamps now. You never know." },
            ["Sable"] = new[] { "I lay all the plates now, and I leave them there.", "The thunder's gone a long way off. I have to count to twenty.", "It's still on, that light. All night. I've stopped counting, dear." },
            ["Tama"] = new[] { "I saw her FIRST! It was ME! Did you tell everybody?", "It smells like PUDDING out there! Bring me some!", "Nell says I can row to the rock when I'm big. I'm NEARLY big.", "That light out there is PINK! And then it's BLUE! Go and look!" },
            ["Amber"] = new[] { "I gave something away for nothing, sweetheart. I'm still not over it.", "Nell came in and asked for anything that isn't fish. I sell fish, sweetheart." },
        };
        public static string[] After(string who) => Chapter.Done("home") && Home.TryGetValue(who, out var l) ? l : null;

        /// What they say today, or null: somebody from another island, or from Under before the sea came in.
        public static string[] Lines(string who)
        {
            if (who == "Madam Sepia") who = "Sepia";
            if (After(who) is string[] now) return now;
            if (Storm.TryGetValue(who, out var s)) return s[Villager.Helped.Contains(who) ? 1 : 0];
            if (!City.TryGetValue(who, out var c) || (who == "Marina" || who == "Otto" || who == "Finn") && !Chapter.Done("fathom")) return null;
            return c[Chapter.Done("surface") ? 3 : Chapter.Done("truth") ? 2 : Chapter.Done("dorsa") ? 1 : 0];
        }
    }
}
