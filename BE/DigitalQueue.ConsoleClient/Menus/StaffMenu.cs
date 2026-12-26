namespace DigitalQueue.ConsoleClient.Menus;

public sealed class StaffMenu(DigitalQueueApiClient api)
{
    public Task Run() => Menu("Staff", "Logout",
    ("Assigned counters", () => api.Show("staff/me/counters")),
    ("Daily queue", () => api.Show(QueuePath())),
    ("Call next", () => api.Show($"counters/{Id("Counter")}/call-next", "POST")),
    ("Start", () => api.Show(TokenPath("start"), "POST")),
    ("Complete", () => api.Show(TokenPath("complete"), "POST")),
    ("Skip", () => WithReason("skip")),
    ("Cancel", () => WithReason("cancel")),
    ("History", () => api.Show(TokenPath("history"))),
    ("Daily report", () => api.Show(ReportPath())));
    private Task WithReason(string action) => api.Show(TokenPath(action), "POST", new ReasonRequest(Read("Reason")));
}
