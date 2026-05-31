namespace FurnacePro.Models;

/// <summary>
/// Клієнт (замовник).
/// Відповідає таблиці clients у БД furnacepro_db.
/// </summary>
public class Client
{
    public int ClientId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }

    /// <summary>Відсоток знижки клієнта (0–100).</summary>
    public decimal Discount { get; set; }

    public DateTime RegisteredAt { get; set; }
}
