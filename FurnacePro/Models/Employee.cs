namespace FurnacePro.Models;

/// <summary>
/// Працівник підприємства.
/// Відповідає таблиці employees у БД furnacepro_db.
/// </summary>
public class Employee
{
    public int EmployeeId { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? Patronymic { get; set; }
    public string Position { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateTime HireDate { get; set; }
    public decimal? Salary { get; set; }

    /// <summary>Повне ім'я: Прізвище І.П.</summary>
    public string FullName =>
        string.IsNullOrEmpty(Patronymic)
            ? $"{LastName} {FirstName}"
            : $"{LastName} {FirstName} {Patronymic}";
            
    public int OrdersCount { get; set; }
}
