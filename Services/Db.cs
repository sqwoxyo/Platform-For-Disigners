using System.Security.Cryptography;
using System.Text;
using Atelier.Models;
using Microsoft.Data.Sqlite;

namespace Atelier.Services;

public static class Db
{
    private static string _path = "";

    private static SqliteConnection Open()
    {
        var c = new SqliteConnection($"Data Source={_path}");
        c.Open();
        return c;
    }

    private static void Exec(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static long Scalar(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        return (long)cmd.ExecuteScalar()!;
    }

    public static void Init()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Atelier");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "atelier.db");

        using var c = Open();
        Exec(c, "CREATE TABLE IF NOT EXISTS Users(Id INTEGER PRIMARY KEY AUTOINCREMENT, Login TEXT NOT NULL UNIQUE, Name TEXT NOT NULL, PassHash TEXT NOT NULL, Salt TEXT NOT NULL, AvatarColor TEXT, AvatarBlob BLOB)");
        Exec(c, "CREATE TABLE IF NOT EXISTS Works(Id INTEGER PRIMARY KEY AUTOINCREMENT, OwnerId INTEGER, Title TEXT NOT NULL, Author TEXT NOT NULL, Category TEXT NOT NULL, Description TEXT NOT NULL, Tags TEXT NOT NULL, Price INTEGER NOT NULL, Supporters INTEGER NOT NULL DEFAULT 0, Section TEXT NOT NULL, ImageBlob BLOB, CreatedAt TEXT NOT NULL)");
        Exec(c, "CREATE TABLE IF NOT EXISTS Purchases(Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, WorkId INTEGER NOT NULL, CreatedAt TEXT NOT NULL)");
        Exec(c, "CREATE TABLE IF NOT EXISTS History(Id INTEGER PRIMARY KEY AUTOINCREMENT, UserId INTEGER NOT NULL, WorkId INTEGER NOT NULL, ViewedAt TEXT NOT NULL)");

        if (Scalar(c, "SELECT COUNT(*) FROM Users") == 0) Seed(c);
    }

    private static string Hash(string pass, string salt) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + pass)));

    private static long InsertUser(SqliteConnection c, string login, string name, string pass, string? color)
    {
        var salt = Guid.NewGuid().ToString("N");
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Users(Login,Name,PassHash,Salt,AvatarColor) VALUES(@l,@n,@h,@s,@c)";
        cmd.Parameters.AddWithValue("@l", login);
        cmd.Parameters.AddWithValue("@n", name);
        cmd.Parameters.AddWithValue("@h", Hash(pass, salt));
        cmd.Parameters.AddWithValue("@s", salt);
        cmd.Parameters.AddWithValue("@c", (object?)color ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        return Scalar(c, "SELECT last_insert_rowid()");
    }

    private static long InsertWork(SqliteConnection c, int? owner, string title, string author, string cat,
        string desc, string tags, long price, int supporters, string section, byte[]? img)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO Works(OwnerId,Title,Author,Category,Description,Tags,Price,Supporters,Section,ImageBlob,CreatedAt) VALUES(@o,@t,@a,@c,@d,@g,@p,@s,@sec,@img,@now)";
        cmd.Parameters.AddWithValue("@o", (object?)owner ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@t", title);
        cmd.Parameters.AddWithValue("@a", author);
        cmd.Parameters.AddWithValue("@c", cat);
        cmd.Parameters.AddWithValue("@d", desc);
        cmd.Parameters.AddWithValue("@g", tags);
        cmd.Parameters.AddWithValue("@p", price);
        cmd.Parameters.AddWithValue("@s", supporters);
        cmd.Parameters.AddWithValue("@sec", section);
        cmd.Parameters.AddWithValue("@img", (object?)img ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@now", DateTime.Now.ToString("o"));
        cmd.ExecuteNonQuery();
        return Scalar(c, "SELECT last_insert_rowid()");
    }

    private static void Seed(SqliteConnection c)
    {
        var demo = (int)InsertUser(c, "demo", "Демо-дизайнер", "demo123", "#CC00CC");

        var rows = new (string t, string a, string c, string d, string g, long p, int s, string sec)[]
        {
            ("Неоновый постер","Алина Верес","Графика","Серия постеров в неоновой палитре для музыкального фестиваля. Печать и digital-версии.","постер неон принт афиша",4500,128,"foryou"),
            ("Айдентика кофейни","Марк Гринёв","Брендинг","Логотип, палитра и носители для городской кофейни: стаканы, вывеска, меню.","логотип бренд кофе стиль",12000,94,"foryou"),
            ("UI-кит для банка","Софа Ли","UI/UX","Компонентный кит мобильного банка: 120+ компонентов, тёмная и светлая темы.","ui кит интерфейс figma банк",18000,210,"foryou"),
            ("3D-обложка альбома","Дэн Ковалёв","3D","Объёмная обложка с хромом и стеклом для электронного релиза. Рендер 4K.","3d обложка хром рендер",9000,76,"foryou"),
            ("Шрифт «Гротеск»","Ника Штерн","Типографика","Авторский гротеск с поддержкой кириллицы, 6 начертаний и лигатуры.","шрифт типографика кириллица",7500,152,"foryou"),
            ("Моушен-заставка","Артём Волк","Motion","Пятисекундная заставка для стрима с частицами и звуковым лого.","моушен анимация заставка стрим",15000,63,"foryou"),
            ("Упаковка чая","Лера Мох","Упаковка","Линейка упаковки для травяного чая: иллюстрации и паттерны на три вкуса.","упаковка чай иллюстрация паттерн",8200,88,"foryou"),
            ("Иконки для CRM","Илья Фомин","Иконки","Набор из 240 линейных иконок в двух весах, SVG и иконочный шрифт.","иконки svg набор crm",5600,119,"foryou"),
            ("Кибер-зины","Алина Верес","Графика","Коллекция зинов в кибер-эстетике: развороты, коллажи, типографика.","зин кибер коллаж графика",6400,41,"new"),
            ("Лендинг фестиваля","Софа Ли","UI/UX","Промо-лендинг с анимациями и адаптивом, готовый к передаче в разработку.","лендинг веб фестиваль адаптив",21000,57,"new"),
            ("Стикерпак «Коты»","Лера Мох","Иллюстрация","32 стикера для мессенджеров: коты-программисты и их будни.","стикеры коты иллюстрация telegram",2400,203,"new"),
            ("Визуал для стрима","Дэн Ковалёв","3D","Оверлеи, алерты и панели в едином 3D-стиле для Twitch и YouTube.","стрим оверлей алерт twitch",7800,34,"new"),
            ("Мерч для студии","Марк Гринёв","Брендинг","Футболки, шопперы и значки с фирменной графикой дизайн-студии.","мерч футболка шоппер значки",9900,48,"new"),
            ("AR-маска","Ника Штерн","Motion","AR-маска с неоновыми штрихами и реакцией на мимику, готова к публикации.","ar маска неон фильтры",11500,29,"new"),
            ("Обложки подкаста","Артём Волк","Графика","Система обложек для выпусков подкаста: шаблон и 12 готовых эпизодов.","подкаст обложка шаблон",4800,66,"new"),
            ("Дашборд аналитики","Илья Фомин","UI/UX","Тёмный дашборд с графиками и таблицами, дизайн-токены и спецификация.","дашборд графики аналитика ui",24000,81,"new"),
        };

        var ids = new List<int>();
        foreach (var r in rows)
            ids.Add((int)InsertWork(c, null, r.t, r.a, r.c, r.d, r.g, r.p, r.s, r.sec, null));

        Exec(c, $"UPDATE Works SET OwnerId={demo} WHERE Id IN ({ids[0]},{ids[4]},{ids[8]})");
        foreach (var i in new[] { 1, 2, 3, 5, 6 })
            Exec(c, $"INSERT INTO Purchases(UserId,WorkId,CreatedAt) VALUES({demo},{ids[i]},'{DateTime.Now:o}')");
        foreach (var i in new[] { 7, 9, 10, 11, 12 })
            Exec(c, $"INSERT INTO History(UserId,WorkId,ViewedAt) VALUES({demo},{ids[i]},'{DateTime.Now:o}')");
    }

    private static User ReadUser(SqliteDataReader r) => new()
    {
        Id = (int)(long)r["Id"],
        Login = (string)r["Login"],
        Name = (string)r["Name"],
        AvatarColor = r["AvatarColor"] is string s ? s : null,
        AvatarBlob = r["AvatarBlob"] is byte[] b ? b : null
    };

    private static Work ReadWork(SqliteDataReader r) => new()
    {
        Id = (int)(long)r["Id"],
        OwnerId = r["OwnerId"] is long o ? (int)o : null,
        Title = (string)r["Title"],
        Author = (string)r["Author"],
        Category = (string)r["Category"],
        Description = (string)r["Description"],
        Tags = (string)r["Tags"],
        Price = (long)r["Price"],
        Supporters = (int)(long)r["Supporters"],
        Section = (string)r["Section"],
        ImageBlob = r["ImageBlob"] is byte[] b ? b : null
    };

    public static (bool ok, string error, User? user) Register(string login, string pass)
    {
        using var c = Open();
        try
        {
            var id = (int)InsertUser(c, login, login, pass, null);
            return (true, "", GetUser(id));
        }
        catch (SqliteException)
        {
            return (false, "Этот логин уже занят", null);
        }
    }

    public static User? Login(string login, string pass)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Login=@l";
        cmd.Parameters.AddWithValue("@l", login);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var u = ReadUser(r);
        var salt = (string)r["Salt"];
        var hash = (string)r["PassHash"];
        return Hash(pass, salt) == hash ? u : null;
    }

    public static User? GetUser(int id)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Id=@id";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadUser(r) : null;
    }

    public static void SetAvatarColor(int userId, string color)
    {
        using var c = Open();
        Exec(c, $"UPDATE Users SET AvatarColor='{color}', AvatarBlob=NULL WHERE Id={userId}");
    }

    public static void SetAvatarBlob(int userId, byte[] bytes)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE Users SET AvatarBlob=@b, AvatarColor=NULL WHERE Id=@id";
        cmd.Parameters.AddWithValue("@b", bytes);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.ExecuteNonQuery();
    }

    public static void ClearAvatar(int userId)
    {
        using var c = Open();
        Exec(c, $"UPDATE Users SET AvatarColor=NULL, AvatarBlob=NULL WHERE Id={userId}");
    }

    private static List<Work> QueryWorks(string sql, int? param = null)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        if (param is int p) cmd.Parameters.AddWithValue("@u", p);
        using var r = cmd.ExecuteReader();
        var list = new List<Work>();
        while (r.Read()) list.Add(ReadWork(r));
        return list;
    }

    public static List<Work> GetCatalog(string section) =>
        QueryWorks($"SELECT * FROM Works WHERE Section='{section}' ORDER BY Id");

    public static List<Work> GetCreated(int userId) =>
        QueryWorks("SELECT * FROM Works WHERE OwnerId=@u ORDER BY Id DESC", userId);

    public static List<Work> GetPurchased(int userId) =>
        QueryWorks("SELECT w.* FROM Works w JOIN Purchases p ON p.WorkId=w.Id WHERE p.UserId=@u ORDER BY p.Id DESC", userId);

    public static List<Work> GetHistory(int userId) =>
        QueryWorks("SELECT w.* FROM Works w JOIN History h ON h.WorkId=w.Id WHERE h.UserId=@u GROUP BY w.Id ORDER BY MAX(h.ViewedAt) DESC", userId);

    public static void AddHistory(int userId, int workId)
    {
        using var c = Open();
        Exec(c, $"DELETE FROM History WHERE UserId={userId} AND WorkId={workId}");
        Exec(c, $"INSERT INTO History(UserId,WorkId,ViewedAt) VALUES({userId},{workId},'{DateTime.Now:o}')");
    }

    public static void AddPurchase(int userId, int workId)
    {
        using var c = Open();
        Exec(c, $"INSERT INTO Purchases(UserId,WorkId,CreatedAt) SELECT {userId},{workId},'{DateTime.Now:o}' WHERE NOT EXISTS(SELECT 1 FROM Purchases WHERE UserId={userId} AND WorkId={workId})");
    }

    public static int AddSupport(int workId)
    {
        using var c = Open();
        Exec(c, $"UPDATE Works SET Supporters=Supporters+1 WHERE Id={workId}");
        return (int)Scalar(c, $"SELECT Supporters FROM Works WHERE Id={workId}");
    }

    public static void CreateWork(int ownerId, string author, string title, string caption, long price, byte[] image)
    {
        using var c = Open();
        InsertWork(c, ownerId, title, author, "Авторское", caption, title.ToLowerInvariant(), price, 0, "new", image);
    }

    public static void UpdateWork(int workId, string title, string caption, long price, byte[]? image)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = image is null
            ? "UPDATE Works SET Title=@t, Description=@d, Tags=@g, Price=@p WHERE Id=@id"
            : "UPDATE Works SET Title=@t, Description=@d, Tags=@g, Price=@p, ImageBlob=@img WHERE Id=@id";
        cmd.Parameters.AddWithValue("@t", title);
        cmd.Parameters.AddWithValue("@d", caption);
        cmd.Parameters.AddWithValue("@g", title.ToLowerInvariant());
        cmd.Parameters.AddWithValue("@p", price);
        cmd.Parameters.AddWithValue("@id", workId);
        if (image is not null) cmd.Parameters.AddWithValue("@img", image);
        cmd.ExecuteNonQuery();
    }
}