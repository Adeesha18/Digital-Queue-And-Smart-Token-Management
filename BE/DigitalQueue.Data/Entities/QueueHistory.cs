using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class QueueHistory
{
    public long HistoryId
    {
        get; set;
    }
    public long TokenId
    {
        get; set;
    }
    public TokenStatus? OldStatus
    {
        get; set;
    }
    public TokenStatus NewStatus
    {
        get; set;
    }
    public long? ChangedByUserId
    {
        get; set;
    }
    public string ActorType { get; set; } = null!;
    public long? CounterId
    {
        get; set;
    }
    public DateTime ChangedAtUtc
    {
        get; set;
    }
    public string? Reason
    {
        get; set;
    }
    public Token Token { get; set; } = null!;
    public User? ChangedBy
    {
        get; set;
    }
    public Counter? Counter
    {
        get; set;
    }
}
