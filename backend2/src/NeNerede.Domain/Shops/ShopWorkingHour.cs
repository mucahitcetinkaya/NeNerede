using NeNerede.Domain.Common;

namespace NeNerede.Domain.Shops;

/// <summary>
/// Bir dükkanın bir günkü çalışma saati. Dükkanın başına en çok 7 satır düşer (hafta günü başına bir).
/// Kapalı günde IsClosed true olur ve saatler boştur.
/// </summary>
public class ShopWorkingHour : BaseEntity
{
    public int ShopId { get; set; }
    public Shop? Shop { get; set; }

    public DayOfWeek Day { get; set; }

    public bool IsClosed { get; set; }

    /// <summary>Opening time. Empty when the shop is closed that day.</summary>
    public TimeOnly? OpensAt { get; set; }

    /// <summary>Closing time. Empty when the shop is closed that day.</summary>
    public TimeOnly? ClosesAt { get; set; }
}
