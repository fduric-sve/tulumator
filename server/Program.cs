using Microsoft.Extensions.FileProviders;
using Trivia;
using Trivia.Content;
using Trivia.Game;

Console.OutputEncoding = System.Text.Encoding.UTF8; // č, š and ž in the console window
var builder = WebApplication.CreateBuilder(args);

var contentPath = Path.GetFullPath(builder.Configuration["ContentPath"] ?? "../content", builder.Environment.ContentRootPath);
if (!Directory.Exists(contentPath))
{
    // Most often Tulumator.exe was opened inside the zip. Keep the window open to say so.
    Console.Error.WriteLine($"""

          Nema mape s pitanjima ({contentPath}).
          Prvo raspakiraj cijeli Tulumator.zip (desni klik, Izdvoji sve), pa pokreni Tulumator.exe iz raspakirane mape.
          Pritisni Enter za izlaz.
        """);
    Console.ReadLine();
    return 1;
}
var (rounds, errors) = ContentLoader.Load(contentPath, RoundTypes.All);
if (errors.Count > 0)
{
    Console.Error.WriteLine($"Sadržaj u {contentPath} ima grešaka:");
    foreach (var error in errors) Console.Error.WriteLine($"  - {error}");
    return 1;
}
Console.WriteLine($"Učitano igara: {rounds.Count} ({string.Join(", ", rounds.Select(r => $"{r.Def.Title}: {r.Def.Questions.Count} pitanja"))})");

builder.Services.AddSingleton(Microsoft.Extensions.Options.Options.Create(ScoringConfig.From(builder.Configuration.GetSection("Scoring"))));
builder.Services.AddSingleton<IReadOnlyList<Round>>(rounds);
// The English games live in content/en and use the same pictures. A faulty file there is skipped, not fatal.
var englishPath = Path.Combine(contentPath, "en");
var english = Directory.Exists(englishPath) ? ContentLoader.Load(englishPath, RoundTypes.All, Path.Combine(contentPath, "media")) : ([], []);
foreach (var error in english.Errors) Console.Error.WriteLine($"  content/en: {error}");
if (english.Rounds.Count > 0) Console.WriteLine($"Games in English: {english.Rounds.Count}");
builder.Services.AddSingleton(new EnglishContent(english.Rounds));
builder.Services.AddSingleton<GameService>();
// A phone that fell asleep leaves a dead socket behind: short keep-alives so both sides notice within seconds
// (web/src/hub.ts sets the matching client values).
builder.Services.AddSignalR(o =>
{
    o.KeepAliveInterval = TimeSpan.FromSeconds(3);
    o.ClientTimeoutInterval = TimeSpan.FromSeconds(10);
});
builder.Services.AddResponseCompression(); // the map alone is 760 kB of JavaScript

var app = builder.Build();
app.UseResponseCompression();
app.UseDefaultFiles();
app.UseStaticFiles();
var mediaPath = Path.Combine(contentPath, "media");
if (Directory.Exists(mediaPath))
    app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(mediaPath), RequestPath = "/media" });
app.MapHub<GameHub>("/hub");
// A player's uploaded picture. The version in the query string changes with every upload, so it can be cached.
app.MapGet("/avatar/{code}/{id}", (string code, string id, GameService game, HttpContext http) =>
{
    if (game.Find(code) is not { } room) return Results.NotFound();
    byte[]? photo;
    lock (room) photo = room.Players.FirstOrDefault(p => p.Id == id)?.Photo;
    if (photo == null) return Results.NotFound();
    http.Response.Headers.CacheControl = "private, max-age=86400";
    return Results.File(photo, "image/jpeg");
});
// The photo game: a phone posts its picture here (too big for the hub), and screens fetch pictures by their random id.
app.MapPost("/photo/{code}", async (string code, HttpRequest request, GameService game) =>
{
    var jpeg = new byte[Room.MaxPhotoGameBytes + 1];
    var length = 0;
    for (int read; length < jpeg.Length && (read = await request.Body.ReadAsync(jpeg.AsMemory(length))) > 0;) length += read;
    return Results.StatusCode(game.Photo(code, request.Headers["X-Player-Token"], jpeg[..length]));
});
app.MapGet("/photo/{code}/{id}", (string code, string id, GameService game, HttpContext http) =>
{
    if (game.Photo(code, id) is not { } photo) return Results.NotFound();
    http.Response.Headers.CacheControl = "private, max-age=86400";
    return Results.File(photo, "image/jpeg");
});
app.MapFallbackToFile("index.html"); // /host and /play are client-side routes

var games = app.Services.GetRequiredService<GameService>();
games.LoadOwnQuestions(); // the host's own questions join the games they were written for
games.RestoreRooms(); // rooms from before a restart come back in the menu, with their points
if (games.DevMode) Console.WriteLine("Razvojni način: botovi su uključeni.");
// The packaged game (Tulumator.exe, started by a double click) opens the TV screen by itself and says how to stop.
var packaged = app.Configuration.GetValue("OpenBrowser", false);
if (packaged)
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        const string host = "http://localhost:5000/host";
        Console.WriteLine($"""

              Tulumator radi. TV ekran: {host}
              Mobiteli skeniraju QR kod s tog ekrana.
              Za gašenje zatvori ovaj prozor.

            """);
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(host) { UseShellExecute = true }); }
        catch { /* no browser to open: the address is printed above */ }
    });
// Phones join from any network when cloudflared is there to open a way in.
if (app.Configuration["Tunnel"] is { Length: > 0 } tunnel && Path.GetFullPath(tunnel, app.Environment.ContentRootPath) is var program && File.Exists(program))
    app.Lifetime.ApplicationStarted.Register(() => _ = Tunnel.Run(program, "http://127.0.0.1:" + new Uri(app.Urls.First()).Port, app.Lifetime.ApplicationStopping));
// A laptop that falls asleep takes the room and everybody's points with it: keep Windows and the screen awake while we run.
if (OperatingSystem.IsWindows()) SetThreadExecutionState(0x80000000 | 0x1 | 0x2); // ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED
try
{
    app.Run();
    return 0;
}
catch (IOException e) when (packaged)
{
    // Most often the port is taken: the game is already running, or another program uses it. Keep the window open to say so.
    Console.Error.WriteLine($"""

          Tulumator se nije mogao pokrenuti: {e.Message}
          Vjerojatno je već pokrenut ili neki drugi program koristi port 5000.
          Pritisni Enter za izlaz.
        """);
    Console.ReadLine();
    return 1;
}

partial class Program
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint flags);
}
