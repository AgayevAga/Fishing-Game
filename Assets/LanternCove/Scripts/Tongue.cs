using System.Collections.Generic;
using System.Text;

namespace LanternCove
{
    /// The island tongue: the language everybody out here speaks. The subtitles are the translation.
    /// Words are made of open syllables (ba, me, lu). Common words are in the dictionary; any other word gets
    /// its own, always the same one, from its sound. The grammar is in Design/Language.md:
    /// many = -mi, past = -do, going on = -la, "not" = nu before the word, a question ends in "ka".
    public static class Tongue
    {
        public struct Word { public string[] syl; public bool stress; public float pause; public char end; }

        static readonly Dictionary<string, string> Book = Read(@"
i=mi you=tu he=lo she=la it=o we=mina they=lomi me=mi my=mina your=tuna his=lona her=lana our=minami their=lomina us=mina them=lomi him=lo
a=- an=- the=- is=- are=- am=- was=- were=- be=wa been=wa do=- does=- did=- has=ha have=ha had=hado will=yo would=yo can=ke could=ke must=pe should=pe
not=nu no=nu yes=ya hello=lumi hi=lu bye=balu goodbye=balu please=sela thanks=suma thank=suma sorry=pona welcome=lumiya good=bona bad=buba well=bo fine=bo nice=bona great=bonabo
and=e or=o but=ma if=si so=da then=de because=dasi with=ko without=nuko in=i on=u at=a to=a from=se of=na for=pa by=bi up=ila down=olu out=eno into=i over=ula under=olu
this=ti that=ta these=timi those=tami here=tila there=tala who=kena what=keta where=kela when=keda why=kepa how=kemo which=keta all=moli every=moli some=lu many=momi more=mo most=mobo much=mo one=u two=du three=ti four=ka five=pe six=se seven=lepo eight=oko nine=nona ten=deka
sea=mawa water=wawa fish=pipo boat=tolu island=isolu isle=isolu village=kobila home=beya house=kobi dock=pagalu lantern=lumina light=lumi lamp=lumi night=noma day=diya sun=solu moon=luna star=sitela wind=wisu storm=garumu rain=pilipi wave=wola ice=kiri snow=kisi sand=saha fire=hiya bubble=bubulu bubbles=bubulumi
mother=mama mom=mama friend=nabu bear=boro child=pini little=pini small=pini big=bomo old=omu new=nowa warm=homa cold=kiriya hot=hoya golden=koluma gold=kolu
come=wena go=ila goes=ila going=ilala gone=ilado came=wenado see=noli look=noli know=sapi knew=sapido think=sopa want=wuli like=lipi love=limu give=doni take=taki bring=boni make=mika made=mikado catch=kapa caught=kapado sail=sowila swim=suwi sleep=nunu dream=numela wake=nuwa eat=nami food=nama supper=namabo hungry=namu ask=kasa tell=tela say=sayi said=sayido hear=yoli listen=yoli help=hepa find=pina found=pinado keep=kopa lost=losuwa wait=wata stay=sita sit=sita hold=hola pull=puli wish=wisela
name=namo word=bawo book=libo thing=tito time=tima way=wayo road=wayo east=esuta west=westo north=noru south=sulu far=pala near=nira long=lolo back=pako away=palowa again=nowu always=molida never=nuda now=na today=nadi tomorrow=yodiya once=uda still=sitilu only=soli just=su very=bo really=bobo too=mo
rod=liga line=lina net=neta wood=wodu rope=lopa coin=dinu coins=dinumi price=dina heart=toto hand=pawa paw=pawa eyes=nolimi eye=nolu ear=yolu nose=nupi tooth=tika hat=kapo tail=liwo
don't=nu can't=nuke won't=nuyo isn't=nu didn't=nu i'm=mi you're=tu it's=o that's=ta there's=tala i'll=miyo we're=mina they're=lomi what's=keta let's=mina");

        static readonly HashSet<string> Names = new HashSet<string>("besbu barnaby tilda fen marlow juniper nettie nib mango bram lulu sol kiki olga sigrid halvar yuki pim pom zahra tarik bruno pearl suds blip fizz parrot snowdrift dune tern dorsa ori coral bosun dot sepia quill rook amber wick sable tama otto finn marina fathom biscuit nell".Split(' '));

        static Dictionary<string, string> Read(string s)
        {
            var d = new Dictionary<string, string>();
            foreach (var w in s.Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)) { int i = w.IndexOf('='); d[w.Substring(0, i)] = w.Substring(i + 1); }
            return d;
        }

        const string Vowels = "aeiou";

        /// Cuts a word of the tongue into its syllables: "bubulu" is bu, bu, lu.
        public static List<string> Cut(string w)
        {
            var l = new List<string>(); int i = 0;
            while (i < w.Length)
            {
                if (Vowels.IndexOf(w[i]) >= 0) { l.Add(w[i].ToString()); i++; }
                else if (i + 1 < w.Length && Vowels.IndexOf(w[i + 1]) >= 0) { l.Add(w.Substring(i, 2)); i += 2; }
                else { if (w[i] != 'h' && w[i] != 'w' && w[i] != 'y') l.Add(w[i] + "u"); i++; }
            }
            return l;
        }

        /// Names keep their own sound, as near as the tongue gets: Tilda is "tiluda".
        static string Named(string w)
        {
            var b = new StringBuilder(); char last = ' ';
            foreach (char c0 in w)
            {
                char c = c0 switch { 'v' => 'w', 'f' => 'h', 'c' => 'k', 'q' => 'k', 'x' => 'k', 'j' => 'y', 'z' => 's', _ => c0 };
                if (c == last || c < 'a' || c > 'z') continue;
                b.Append(c); last = c;
            }
            return b.ToString();
        }

        /// One word of English in the island tongue, or "" for the little words it does without.
        public static string Of(string word)
        {
            string w = word.ToLowerInvariant().Replace('’', '\'').Trim('\'', '"');
            if (w.Length == 0) return "";
            if (Book.TryGetValue(w, out var known)) return known == "-" ? "" : known;
            if (char.IsDigit(w[0])) { var n = new StringBuilder(); foreach (char c in w) if (char.IsDigit(c)) n.Append(Digits[c - '0']); return n.ToString(); }
            int ap = w.IndexOf('\''); if (ap > 0) w = w.Substring(0, ap);
            if (Names.Contains(w)) return Named(w);
            string tail = "";
            if (w.Length > 4 && w.EndsWith("ing")) { w = w.Substring(0, w.Length - 3); tail = "la"; }
            else if (w.Length > 4 && w.EndsWith("ed")) { w = w.Substring(0, w.Length - 2); tail = "do"; }
            else if (w.Length > 3 && w.EndsWith("s") && !w.EndsWith("ss")) { w = w.Substring(0, w.Length - 1); tail = "mi"; }
            if (tail != "") foreach (var t in new[] { w, w + "e", w.Length > 2 ? w.Substring(0, w.Length - 1) : w }) if (Book.TryGetValue(t, out var root) && root != "-") return root + tail;
            uint h = 2166136261; foreach (char c in w) h = (h ^ c) * 16777619;
            int n2 = w.Length <= 3 ? 1 : w.Length <= 6 ? 2 : 3; var b = new StringBuilder(); string vow = (h & 1) == 0 ? "aou" : "iea"; h >>= 1;   // vowels keep to one family inside a word
            for (int i = 0; i < n2; i++) { h = h * 1664525 + 1013904223; b.Append("bmwdnlgyptkhslm"[(int)((h >> 8) % 15)]).Append(vow[(int)((h >> 20) % 3)]); }
            return b + tail;
        }
        static readonly string[] Digits = { "nola", "u", "du", "ti", "ka", "pe", "se", "lepo", "oko", "nona" };

        /// A whole line, word by word, with its pauses.
        public static List<Word> Line(string text)
        {
            var l = new List<Word>(); var b = new StringBuilder();
            void Put(char mark)
            {
                if (b.Length > 0)
                {
                    string w = b.ToString(); b.Clear(); string t = Of(w);
                    if (t != "") l.Add(new Word { syl = Cut(t).ToArray(), stress = w.Length > 3 });
                }
                if (l.Count == 0 || ".,!?:;".IndexOf(mark) < 0) return;
                if (mark == '?' && l[l.Count - 1].end != '?') l.Add(new Word { syl = new[] { "ka" }, stress = true });
                var last = l[l.Count - 1]; last.pause = mark == ',' ? 0.13f : 0.26f; last.end = mark; l[l.Count - 1] = last;
            }
            foreach (char c in text) if (char.IsLetterOrDigit(c) || (c == '\'' || c == '’') && b.Length > 0) b.Append(c); else Put(c);
            Put(' ');
            return l;
        }

        /// "Lumi! Kela tolu ka?" For the notes and the tests.
        public static string Text(string english)
        {
            var b = new StringBuilder(); bool start = true;
            foreach (var w in Line(english)) { if (b.Length > 0) b.Append(' '); var s = string.Concat(w.syl); if (start) s = char.ToUpper(s[0]) + s.Substring(1); b.Append(s); if (w.end != 0) b.Append(w.end); start = w.end is '.' or '!' or '?'; }
            return b.ToString();
        }
    }
}
