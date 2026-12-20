// Учебный веб-API «Интернет-магазин» для лабораторной работы №15 (JMeter).
// Сценарий 1: просмотр каталога товаров и карточки товара (GET-запросы).
//
// Чтобы результаты нагрузочного теста были похожи на реальное приложение,
// обращение к «базе данных» имитируется:
//   • пул соединений с БД ограничен DbPoolSize соединениями (SemaphoreSlim);
//   • каждый запрос к БД занимает около DbQueryMs миллисекунд;
//   • если свободного соединения нет дольше DbWaitTimeoutMs, API отвечает 503.
// Именно пул соединений и станет узким местом при стрессовом тесте.

using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
var app = builder.Build();

const int DbPoolSize = 10;
const int DbQueryMs = 15;
const int DbWaitTimeoutMs = 1000;

var dbPool = new SemaphoreSlim(DbPoolSize, DbPoolSize);

string[] categories = { "Электроника", "Книги", "Одежда", "Дом", "Спорт" };
var products = Enumerable.Range(1, 200).Select(i => new Product(
    Id: i,
    Name: $"Товар №{i}",
    Category: categories[i % categories.Length],
    Price: Math.Round(500 + i * 37.5m, 2),
    InStock: i % 7 != 0,
    Description: $"Подробное описание товара №{i}.")).ToList();

// Имитация запроса к БД через ограниченный пул соединений
async Task<T?> QueryDb<T>(Func<T> query)
{
    if (!await dbPool.WaitAsync(DbWaitTimeoutMs))
        return default;                 // соединение не получено — перегрузка
    try
    {
        await Task.Delay(DbQueryMs);
        return query();
    }
    finally { dbPool.Release(); }
}

app.MapGet("/", () => Results.Text("ShopApi работает. Каталог: /api/products"));

// Каталог: GET /api/products?category=Книги&page=1&size=20
app.MapGet("/api/products", async (string? category, int? page, int? size) =>
{
    int p = Math.Max(page ?? 1, 1), s = Math.Clamp(size ?? 20, 1, 100);
    var result = await QueryDb(() =>
    {
        var q = products.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        var list = q.ToList();
        return new { total = list.Count, page = p, size = s, items = list.Skip((p - 1) * s).Take(s) };
    });
    return result is null
        ? Results.Problem("База данных перегружена", statusCode: 503)
        : Results.Ok(result);
});

// Карточка товара: GET /api/products/{id}
app.MapGet("/api/products/{id:int}", async (int id) =>
{
    var found = await QueryDb(() => new Box(products.FirstOrDefault(x => x.Id == id)));
    if (found is null) return Results.Problem("База данных перегружена", statusCode: 503);
    return found.Value is null ? Results.NotFound() : Results.Ok(found.Value);
});

app.Run();

record Product(int Id, string Name, string Category, decimal Price, bool InStock, string Description);
record Box(Product? Value);
