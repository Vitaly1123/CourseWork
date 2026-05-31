using Dapper;
using FurnacePro.Data;

namespace FurnacePro.Services;

public class QueryDemoService
{
    private readonly DbConnectionFactory _dbFactory;

    public QueryDemoService(DbConnectionFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    private IEnumerable<dynamic> Execute(string sql)
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query(sql);
    }

    public record QueryDemo(string Title, string Sql);

    public IReadOnlyList<QueryDemo> GetDemoQueries() => new List<QueryDemo>
    {
        new("1. Простий запит на вибірку",
            @"SELECT client_id, company_name, phone, email FROM clients"),

        new("2. Запит на вибірку з використанням «between....and»",
            @"SELECT product_name, unit_price FROM products WHERE unit_price BETWEEN 5000 AND 15000"),

        new("3. Запит на вибірку з використанням «in»",
            @"SELECT order_id, order_date, status FROM orders WHERE status IN ('Новий', 'В обробці')"),

        new("4. Запит на вибірку з використанням «like»",
            @"SELECT last_name, first_name, position FROM employees WHERE last_name LIKE 'Шев%'"),

        new("5. Запит на вибірку з двома умовами через «and»",
            @"SELECT product_name, stock_quantity, is_active FROM products WHERE is_active = TRUE AND stock_quantity < 10"),

        new("6. Запит на вибірку з двома умовами через «or»",
            @"SELECT company_name, discount FROM clients WHERE discount = 0 OR discount > 10"),

        new("7. Запит на вибірку з використанням «DISTINCT»",
            @"SELECT DISTINCT position AS unique_positions FROM employees"),

        new("8. Запит з функцією «min» або «max»",
            @"SELECT MIN(unit_price) AS min_price, MAX(unit_price) AS max_price FROM products"),

        new("9. Запит з функцією «sum» або «avg»",
            @"SELECT SUM(total_amount) AS total_revenue, ROUND(AVG(total_amount), 2) AS avg_order_amount FROM orders"),

        new("10. Запит з функцією «count»",
            @"SELECT COUNT(*) AS total_clients FROM clients"),

        new("11. Запит на вибірку з використанням агрегатної функції і виведенням ще декількох полів",
            @"SELECT client_id, COUNT(order_id) AS orders_count FROM orders GROUP BY client_id"),

        new("12. Запит на вибірку з використанням агрегатної функції і умовою на вибірку поля",
            @"SELECT employee_id, COUNT(order_id) AS completed_orders FROM orders WHERE status = 'Виконано' GROUP BY employee_id"),

        new("13. Запит на вибірку з використанням агрегатної функції і умовою на агрегатну функцію",
            @"SELECT client_id, SUM(total_amount) AS total_spent FROM orders GROUP BY client_id HAVING SUM(total_amount) > 50000"),

        new("14. Запит на вибірку з використанням агрегатної функції, умовою на агрегатну функцію, умовою на вибірку поля з сортуванням даних",
            @"SELECT employee_id, SUM(total_amount) AS total_sales FROM orders WHERE status = 'Виконано' GROUP BY employee_id HAVING SUM(total_amount) > 10000 ORDER BY total_sales DESC"),

        new("15. Запит з використанням INNER JOIN",
            @"SELECT o.order_id, c.company_name, o.total_amount FROM orders o INNER JOIN clients c ON o.client_id = c.client_id"),

        new("16. Запит з використанням LEFT JOIN",
            @"SELECT c.company_name, o.order_id FROM clients c LEFT JOIN orders o ON c.client_id = o.client_id"),

        new("17. Запит з використанням RIGHT JOIN",
            @"SELECT o.order_id, e.last_name, e.position FROM orders o RIGHT JOIN employees e ON o.employee_id = e.employee_id"),

        new("18. Запит з використанням INNER JOIN і умовою",
            @"SELECT o.order_id, p.product_name, oi.quantity FROM order_items oi INNER JOIN orders o ON oi.order_id = o.order_id INNER JOIN products p ON oi.product_id = p.product_id WHERE o.status = 'Новий'"),

        new("19. Запит з використанням INNER JOIN і умовою LIKE",
            @"SELECT o.order_id, c.company_name FROM orders o INNER JOIN clients c ON o.client_id = c.client_id WHERE c.company_name LIKE 'ТОВ%'"),

        new("20. Запит з використанням INNER JOIN і використанням агрегатної функції",
            @"SELECT c.company_name, COUNT(o.order_id) AS order_count FROM clients c INNER JOIN orders o ON c.client_id = o.client_id GROUP BY c.company_name"),

        new("21. Запит з використанням INNER JOIN і використанням агрегатної функції і умови HAVING",
            @"SELECT c.company_name, SUM(o.total_amount) AS total_spent FROM clients c INNER JOIN orders o ON c.client_id = o.client_id GROUP BY c.company_name HAVING SUM(o.total_amount) > 20000"),

        new("22. Запит з використанням підзапита з використанням (=, <, >)",
            @"SELECT product_name, unit_price FROM products WHERE unit_price > (SELECT AVG(unit_price) FROM products)"),

        new("23. Запит з використанням підзапита з використанням агрегатної функції",
            @"SELECT order_id, order_date, total_amount FROM orders WHERE total_amount = (SELECT MAX(total_amount) FROM orders)"),

        new("24. Запит з використанням підзапита з використанням оператора EXIST",
            @"SELECT company_name FROM clients c WHERE EXISTS (SELECT 1 FROM orders o WHERE o.client_id = c.client_id AND o.status = 'Скасовано')"),

        new("25. Запит з використанням підзапита з використанням ANY або SOME",
            @"SELECT product_name, unit_price FROM products WHERE unit_price > ANY (SELECT unit_price FROM products WHERE category_id = 1)"),

        new("26. Запит з використанням підзапита з використанням IN",
            @"SELECT company_name FROM clients WHERE client_id IN (SELECT client_id FROM orders WHERE status = 'Новий')"),

        new("27. Запит з використанням підзапита і зв'язку INNER JOIN",
            @"SELECT o.order_id, sub.company_name, o.total_amount FROM orders o INNER JOIN (SELECT client_id, company_name FROM clients WHERE discount > 5) sub ON o.client_id = sub.client_id")
    };

    public IEnumerable<dynamic> RunDemoQuery(int index)
    {
        var queries = GetDemoQueries();
        if (index < 0 || index >= queries.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        return Execute(queries[index].Sql);
    }
}
