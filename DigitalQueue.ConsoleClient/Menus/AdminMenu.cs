namespace DigitalQueue.ConsoleClient.Menus;

public sealed class AdminMenu(DigitalQueueApiClient api)
{
    public Task Run() => Menu("Admin", "Logout",
    ("List staff", () => api.Show("staff")),
    ("Create staff", () => api.Show("staff", "POST", Register())),
    ("Staff status", () => SetStatus("staff")),
    ("Replace staff assignments", () => api.Show($"staff/{Id("Staff")}/counters", "PUT", new Assignments(Read("Counter IDs separated by commas (blank clears)", true).Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Positive).ToArray()))),
    ("Services", () => api.Show("services")),
    ("Create service", () => api.Show("services", "POST", Service())),
    ("Update service / schedule", () => api.Show($"services/{Id("Service")}", "PUT", Service())),
    ("Service status", () => SetStatus("services")),
    ("List counters", () => api.Show($"services/{Id("Service")}/counters")),
    ("Create counter", () => api.Show("counters", "POST", Counter())),
    ("Update counter / service", () => api.Show($"counters/{Id("Counter")}", "PUT", Counter())),
    ("Counter status", () => SetStatus("counters")),
    ("Daily queue", () => api.Show(QueuePath())),
    ("Daily report", () => api.Show(ReportPath())),
    ("History", () => api.Show(TokenPath("history"))));
    private Task SetStatus(string resource) => api.Show($"{resource}/{Id(resource)}/status", "PATCH", new Status(Yes("Active")));
    private static ServiceSettings Service() => new(Read("Name"), Number("Daily capacity"), Read("Open days (0 Sunday to 6 Saturday, comma-separated)").Split(',').Select(s => int.TryParse(s, out var day) && day is >= 0 and <= 6 ? day : throw new FormatException()).ToArray());
    private static CounterSettings Counter() => new(Read("Name"), Id("Service"));
}
