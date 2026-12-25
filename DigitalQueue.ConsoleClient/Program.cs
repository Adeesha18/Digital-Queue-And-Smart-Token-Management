global using DigitalQueue.ConsoleClient.Models;
global using DigitalQueue.ConsoleClient;
global using DigitalQueue.ConsoleClient.Menus;
global using System.Text.Json;
global using static DigitalQueue.ConsoleClient.Menus.Input;

using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
var url = new Uri(Environment.GetEnvironmentVariable("DIGITALQUEUE_API") ?? config.RootElement.GetProperty("ApiBaseUrl").GetString()!);
if (url.Scheme != "https" && !(url.IsLoopback && url.Scheme == "http")) throw new InvalidOperationException("Use HTTPS outside localhost.");
using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = url, Timeout = TimeSpan.FromSeconds(30) };
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
try
{
    await new MainMenu(new DigitalQueueApiClient(http, stop.Token)).Run();
}
catch (EndOfStreamException) { }
catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
