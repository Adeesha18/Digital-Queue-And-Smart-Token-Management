namespace DigitalQueue.ConsoleClient.Menus;

public sealed class CustomerMenu(DigitalQueueApiClient api)
{
    public Task Run() => Menu("Customer", "Logout",
    ("Services", () => api.Show("services")),
    ("Availability", () => Availability(false)),
    ("Book", () => Availability(true)),
    ("My tokens", () => api.Show($"tokens/me?page={Number("Page (start at 1)")}")),
    ("Status / position / estimate", async () =>
    {
        await api.Show(TokenPath("position"));
        Console.WriteLine("Approximate only, not guaranteed. Null means unavailable.");
    }
    ),
    ("Cancel", () => api.Show(TokenPath("cancel"), "POST", new ReasonRequest(null))),
    ("History", () => api.Show(TokenPath("history"))));
    private async Task Availability(bool book)
    {
        var service = Id("Service");
        var date = Date();
        var info = await api.Check(service, date);
        Console.WriteLine(info.IsOpen ? $"Remaining: {info.Remaining}" : "Closed");
        if (book && info.Remaining > 0 && Yes("Confirm booking"))
            await api.Show("tokens", "POST", new Booking(service, date));
    }
}
