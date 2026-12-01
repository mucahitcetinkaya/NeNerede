namespace NeNerede.Domain.Shops;

/// <summary>
/// Dükkanın yayın durumu. Veritabanında yazı olarak (Draft, Published...) saklanır.
/// </summary>
public enum ShopStatus
{
    /// <summary>Being set up by the owner. Not visible to customers.</summary>
    Draft = 0,

    /// <summary>Visible in the directory and on the public shop page.</summary>
    Published = 1,

    /// <summary>Hidden by an admin.</summary>
    Suspended = 2
}
