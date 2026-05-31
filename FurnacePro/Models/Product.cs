namespace FurnacePro.Models;

/// <summary>
/// Виріб (продукція) підприємства.
/// Відповідає таблиці products у БД furnacepro_db.
/// </summary>
public class Product
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Description { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    // Навігаційне поле (заповнюється при JOIN-запитах)
    public string? CategoryName { get; set; }
}
