namespace FurnacePro.Models;

/// <summary>
/// Позиція (рядок) замовлення.
/// Відповідає таблиці order_items у БД furnacepro_db.
/// </summary>
public class OrderItem
{
    public int ItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal LineTotal { get; set; }

    // Навігаційне поле
    public string? ProductName { get; set; }
}
