namespace DigitalQueue.Services;

public record Lane(long Id, Window[] Windows, int Ready);

public static class WaitingTimeEstimator
{
    // Simulate FIFO without persisting predicted assignments. Reserved entries only consume their own lane.
    public static int? Start(Lane[] counters, IEnumerable<long?> earlier, long? provider, int duration)
    {
        var lanes = counters.ToArray();

        foreach (var reservation in earlier)
            Allocate(reservation);
        return Allocate(provider);

        int? Allocate(long? reservation)
        {
            int? earliest = null;
            int selected = -1;
            for (int i = 0; i < lanes.Length; i++)
            {
                var lane = lanes[i];
                if (reservation != null && lane.Id != reservation) continue;
                foreach (var window in lane.Windows)
                {
                    int candidate = Math.Max(lane.Ready, window.Start);
                    if (candidate + duration > window.End) continue;
                    if (earliest == null || candidate < earliest)
                    {
                        earliest = candidate;
                        selected = i;
                    }
                    break;
                }
            }
            if (earliest.HasValue)
                lanes[selected] = lanes[selected] with { Ready = earliest.Value + duration };
            return earliest;
        }

    }
}
