namespace DigitalQueue.Data.Entities;

public sealed record ServiceBreak(string Name, TimeOnly Start, TimeOnly End);
