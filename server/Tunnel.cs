using System.Diagnostics;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Trivia;

/// <summary>
/// Gives the game an address on the internet, so phones need not be on the same Wi-Fi. Cloudflare's free cloudflared program
/// carries the traffic; it lies beside Tulumator.exe. Without it, or without internet, phones join over the Wi-Fi.
/// </summary>
public static partial class Tunnel
{
    /// <summary>The address phones can use from anywhere, or null while there is none.</summary>
    public static string? Address { get; private set; }

    [GeneratedRegex(@"https://(?!api\.)[a-z0-9-]+\.trycloudflare\.com")]
    private static partial Regex Link();

    /// <summary>The address in a line cloudflared writes, if there is one.</summary>
    public static string? Find(string line) => Link().Match(line) is { Success: true } m ? m.Value : null;

    // Goes to Cloudflare's door by a name that always exists. Asking for the new name too early would make this network
    // remember for minutes that there is no such address.
    static readonly HttpClient Outside = new(new SocketsHttpHandler
    {
        UseProxy = false,
        ConnectCallback = async (_, stop) =>
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try { await socket.ConnectAsync("api.trycloudflare.com", 443, stop); }
            catch { socket.Dispose(); throw; }
            return new NetworkStream(socket, ownsSocket: true);
        },
    }) { Timeout = TimeSpan.FromSeconds(5) };

    /// <summary>Whether the game really opens at the address, seen from the internet. A new one usually takes seconds, but a minute and a half has been measured.</summary>
    static async Task<bool> Opens(string link, Process tunnel, CancellationToken stop)
    {
        for (var until = DateTime.UtcNow.AddMinutes(4); DateTime.UtcNow < until && !tunnel.HasExited; await Task.Delay(2000, stop))
        {
            try
            {
                using var answer = await Outside.GetAsync($"{link}/play", stop);
                if (answer.IsSuccessStatusCode) return true;
            }
            catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !stop.IsCancellationRequested)) { /* not yet */ }
        }
        return false;
    }

    /// <summary>Keeps a tunnel open for as long as the game runs. One that closes is opened again, at a new address.</summary>
    public static async Task Run(string program, string local, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                // It shares our console window, so closing that window ends it too.
                using var process = Process.Start(new ProcessStartInfo(program, ["tunnel", "--no-autoupdate", "--url", local]) { UseShellExecute = false, RedirectStandardError = true })!;
                using var ending = stop.Register(() => { try { process.Kill(entireProcessTree: true); } catch { /* already gone */ } });
                string? link = null;
                while (await process.StandardError.ReadLineAsync(CancellationToken.None) is { } line)
                {
                    link ??= Find(line);
                    // The name is announced before it works. A phone that asks too early remembers for minutes that it does not exist.
                    if (link == null || Address != null || !line.Contains("Registered tunnel connection")) continue;
                    // Cloudflare says that all is well long before the name works, so look for ourselves.
                    if (!await Opens(link, process, stop))
                    {
                        Console.WriteLine("  Cloudflare je dao adresu koja ne radi. Tražim novu.");
                        process.Kill(entireProcessTree: true);
                        break;
                    }
                    await Task.Delay(3000, stop);
                    Address = link;
                    Console.WriteLine($"  Mobiteli se mogu spojiti s bilo koje mreže: {link}");
                }
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException or InvalidOperationException or OperationCanceledException)
            {
                if (!stop.IsCancellationRequested) Console.WriteLine($"  Internetska adresa nije dostupna: {e.Message}");
            }
            if (Address != null && !stop.IsCancellationRequested) Console.WriteLine("  Internetska adresa više ne radi. Mobiteli se spajaju preko Wi-Fi-ja dok ne dobijem novu.");
            Address = null;
            await Task.Delay(15000, stop).ContinueWith(_ => { }, CancellationToken.None);
        }
    }
}
