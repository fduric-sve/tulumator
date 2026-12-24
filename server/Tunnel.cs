using System.Diagnostics;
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
