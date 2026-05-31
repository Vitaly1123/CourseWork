namespace FurnacePro.Models;

/// <summary>
/// Категорія пічного обладнання.
/// Відповідає таблиці categories у БД furnacepro_db.
/// </summary>
public class Category
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
