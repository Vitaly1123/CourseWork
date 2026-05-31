namespace FurnacePro.Models;

/// <summary>
/// Замовлення.
/// Відповідає таблиці orders у БД furnacepro_db.
/// </summary>
public class Order
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int ClientId { get; set; }
    public int EmployeeId { get; set; }
    public string Status { get; set; } = "Новий";
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }

    // Навігаційні поля
    public string? ClientName { get; set; }
    public string? EmployeeName { get; set; }
}
