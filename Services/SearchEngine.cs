using Atelier.Models;

namespace Atelier.Services;

public sealed record SearchOutcome(List<Work> Results, List<string> Suggestions, List<string> Related);

public static class SearchEngine
{
    private static readonly string[][] Groups =
    {
        new[] { "постер", "афиша", "принт", "зин", "коллаж", "неон" },
        new[] { "логотип", "бренд", "айдентика", "стиль", "кофе", "кофейня", "кафе" },
        new[] { "ui", "интерфейс", "кит", "figma", "банк", "финтех", "дашборд", "графики", "аналитика", "таблицы" },
        new[] { "3d", "обложка", "рендер", "хром", "стекло", "альбом" },
        new[] { "шрифт", "типографика", "гротеск", "кириллица", "леттеринг", "буквы" },
        new[] { "моушен", "заставка", "анимация", "стрим", "оверлей", "twitch", "youtube", "визуал" },
        new[] { "упаковка", "чай", "мерч", "футболка", "шоппер", "значки", "иллюстрация", "паттерн" },
        new[] { "иконки", "svg", "набор", "crm", "символы" },
        new[] { "лендинг", "веб", "сайт", "фестиваль", "адаптив", "промо" },
        new[] { "стикеры", "коты", "кот", "telegram", "мессенджер" },
        new[] { "маска", "ar", "фильтры", "дополненная" },
        new[] { "подкаст", "аудио", "обложки", "эпизод" },
    };

    private static readonly (string a, string b)[] Layout =
    {
        ("q","й"),("w","ц"),("e","у"),("r","к"),("t","е"),("y","н"),("u","г"),("i","ш"),("o","щ"),("p","з"),
        ("a","ф"),("s","ы"),("d","в"),("f","а"),("g","п"),("h","р"),("j","о"),("k","л"),("l","д"),
        ("z","я"),("x","ч"),("c","с"),("v","м"),("b","и"),("n","т"),("m","ь"),
        ("й","q"),("ц","w"),("у","e"),("к","r"),("е","t"),("н","y"),("г","u"),("ш","i"),("щ","o"),("з","p"),
        ("ф","a"),("ы","s"),("в","d"),("а","f"),("п","g"),("р","h"),("о","j"),("л","k"),("д","l"),
        ("я","z"),("ч","x"),("с","c"),("м","v"),("и","b"),("т","n"),("ь","m"),
    };

    private static readonly string[] Endings =
    {
        "иями", "ями", "ами", "иях", "ях", "ах", "ов", "ев", "ий", "ый", "ой", "ей",
        "ая", "яя", "ое", "ее", "ые", "ие", "ам", "ям", "ми", "и", "ы", "а", "я", "о", "е", "у", "ю", "ь"
    };

    public static string Stem(string w)
    {
        foreach (var e in Endings)
            if (w.Length - e.Length >= 4 && w.EndsWith(e))
                return w[..^e.Length];
        return w;
    }

    private static List<string> Tokenize(string s) =>
        s.ToLowerInvariant()
            .Split(new[] { ' ', ',', '.', '-', '/', '|', '(', ')', '!', '?', ':', ';', '"', '«', '»' },
                StringSplitOptions.RemoveEmptyEntries)
            .ToList();

    private static string ConvertLayout(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s)
        {
            var c = char.ToLowerInvariant(ch).ToString();
            var hit = Layout.FirstOrDefault(p => p.a == c || p.b == c);
            sb.Append(hit == default ? ch : hit.a == c ? hit.b : hit.a);
        }
        return sb.ToString();
    }

    private static int Lev(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    private static HashSet<string> Expand(string token)
    {
        var set = new HashSet<string> { token };
        var st = Stem(token);
        foreach (var g in Groups)
        {
            if (g.Any(m => m == token || m.StartsWith(token) || token.StartsWith(m) || Stem(m) == st))
                foreach (var m in g) set.Add(m);
        }
        return set;
    }

    public static SearchOutcome Search(List<Work> all, string query)
    {
        var q = query.Trim().ToLowerInvariant();
        if (q.Length == 0)
            return new SearchOutcome(new List<Work>(), new List<string>(), new List<string>());

        var raw = Tokenize(q);
        var tokens = new List<string>(raw);
        var conv = ConvertLayout(q);
        if (conv != q) tokens.AddRange(Tokenize(conv));

        var scored = new List<(Work work, int score)>();
        var suggest = new HashSet<string>();
        var related = new HashSet<string>();

        foreach (var work in all)
        {
            var title = Tokenize(work.Title).Select(Stem).ToList();
            var tags = Tokenize(work.Tags).Select(Stem).ToList();
            var cat = Tokenize(work.Category).Select(Stem).ToList();
            var desc = Tokenize(work.Description).Select(Stem).ToList();

            var score = 0;
            foreach (var t in tokens)
            {
                var st = Stem(t);
                var expandStem = Expand(t).Select(Stem).ToHashSet();

                int Best(List<string> bucket, int weight)
                {
                    var best = 0;
                    foreach (var b in bucket)
                    {
                        int hit = 0;
                        if (b == st || expandStem.Contains(b)) hit = weight;
                        else if (b.StartsWith(st) || (st.StartsWith(b) && st.Length >= 3)) hit = weight * 8 / 10;
                        else if (expandStem.Any(m => m.StartsWith(b) || b.StartsWith(m))) hit = weight * 6 / 10;
                        else if (st.Length >= 4 && Lev(st, b) <= (st.Length >= 7 ? 2 : 1)) hit = weight / 2;
                        if (hit > best) best = hit;
                    }
                    return best;
                }

                score += Best(title, 50) + Best(tags, 30) + Best(cat, 25) + Best(desc, 10);
            }

            if (score > 0)
            {
                scored.Add((work, score));
                suggest.Add(work.Title);
                foreach (var t in tokens)
                    foreach (var m in Expand(t))
                        if (m != t) related.Add(m);
            }
        }

        scored.Sort((x, y) => y.score.CompareTo(x.score));

        var suggestions = suggest
            .Where(s => !s.Equals(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Length)
            .Take(6)
            .ToList();

        var relatedList = related.Except(raw).Take(6).ToList();

        return new SearchOutcome(scored.Select(s => s.work).ToList(), suggestions, relatedList);
    }
}