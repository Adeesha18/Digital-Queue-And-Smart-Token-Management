using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class TokenSequence
{
    public long ServiceId
    {
        get; set;
    }
    public DateOnly BookingDate
    {
        get; set;
    }
    public int LastTokenNumber
    {
        get; set;
    }
    public Service Service { get; set; } = null!;
}
