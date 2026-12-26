namespace DigitalQueue.ConsoleClient.Menus;

public sealed class MainMenu(DigitalQueueApiClient api)
{
    public Task Run() => Menu("Digital Queue", "Exit",
    ("Register customer", () => api.Show("auth/register", "POST", Register())),
    ("Sign in", SignIn));
    private async Task SignIn()
    {
        var role = await api.Login(new Credentials(Read("Email"), Password()));
        try
        {
            await (role switch
            {
                "Customer" => new CustomerMenu(api).Run(),
                "Staff" => new StaffMenu(api).Run(),
                "Admin" => new AdminMenu(api).Run(),
                _ => throw new JsonException()
            });
        }
        finally { api.Logout(); }
    }
}
internal static class Input
{
    public static async Task Menu(string name, string exit, params (string Name, Func<Task> Run)[] options)
    {
        while (true)
        {
            Console.WriteLine($"\n{name}");
            for (int i = 0; i < options.Length; i++)
                Console.WriteLine($"{i + 1}. {options[i].Name}");
            Console.WriteLine($"0. {exit}");
            if (!int.TryParse(Read("Select", optional: true), out var choice) || choice < 0 || choice > options.Length)
            {
                Console.WriteLine("Invalid choice.");
                continue;
            }
            if (choice == 0)
                return;
            try
            {
                await options[choice - 1].Run();
            }
            catch (HttpRequestException e)
            {
                Console.WriteLine(e.StatusCode == null ? "API unavailable. Check the configured URL." : e.Message);
                if (e.StatusCode == System.Net.HttpStatusCode.Unauthorized && exit == "Logout")
                    return;
            }
            catch (TaskCanceledException) { Console.WriteLine("Request interrupted. Check status before retrying."); return; }
            catch (JsonException) { Console.WriteLine("Unexpected API response."); }
            catch (FormatException) { Console.WriteLine("Invalid input. Try again."); }
        }
    }
    public static string Read(string prompt, bool optional = false)
    {
        Console.Write(prompt + ": ");
        var value = (Console.ReadLine() ?? throw new EndOfStreamException()).Trim();
        return optional || value.Length > 0 ? value : throw new FormatException();
    }
    public static long Positive(string s) => long.TryParse(s, out var n) && n > 0 ? n : throw new FormatException();
    public static long Id(string label) => Positive(Read(label + " ID"));
    public static int Number(string label) => int.TryParse(Read(label), out var n) && n > 0 ? n : throw new FormatException();
    public static DateOnly Date() => DateOnly.TryParseExact(Read("Date yyyy-MM-dd"), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date) ? date : throw new FormatException();
    public static bool Yes(string label) => Read(label + " (y/n)").ToLowerInvariant() switch { "y" => true, "n" => false, _ => throw new FormatException() };
    public static Registration Register() => new(Read("Name"), Read("Email"), Password());
    public static string Password()
    {
        Console.Write("Password: ");
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? throw new EndOfStreamException();
        var value = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return value.ToString();
            }
            if (key.Key == ConsoleKey.Backspace && value.Length > 0)
                value.Length--;
            else if (!char.IsControl(key.KeyChar))
                value.Append(key.KeyChar);
        }
    }
    public static string TokenPath(string action) => $"tokens/{Id("Token")}/{action}";
    public static string QueuePath() => $"services/{Id("Service")}/queue?date={Date():yyyy-MM-dd}&page={Number("Page (start at 1)")}";
    public static string ReportPath()
    {
        var path = $"reports/daily?date={Date():yyyy-MM-dd}";
        foreach (var field in new[] { "serviceId", "counterId" })
        {
            var input = Read(field + " (blank for all)", true);
            if (input != "")
                path += $"&{field}={Positive(input)}";
        }
        return path;
    }
}
