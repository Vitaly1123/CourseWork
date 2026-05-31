using Dapper;
using FurnacePro.Data;
using FurnacePro.Models;

namespace FurnacePro.Services;

/// <summary>
/// Сервіс для роботи з замовленнями.
/// Реалізує бізнес-логіку: отримання знижки клієнта, ціни виробу
/// та динамічне обчислення фінальної вартості замовлення.
/// </summary>
public class OrderService
{
    private readonly DbConnectionFactory _dbFactory;

    public OrderService(DbConnectionFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    // ──────────────────────────────────────────────
    //  Бізнес-логіка: розрахунок вартості замовлення
    // ──────────────────────────────────────────────

    /// <summary>
    /// Отримує відсоток знижки клієнта з БД.
    /// </summary>
    public decimal GetClientDiscount(int clientId)
    {
        using var db = _dbFactory.CreateConnection();
        const string sql = "SELECT discount FROM clients WHERE client_id = @ClientId";
        var discount = db.QueryFirstOrDefault<decimal?>(sql, new { ClientId = clientId });

        if (discount is null)
            throw new ArgumentException($"Клієнта з ID={clientId} не знайдено.");

        return discount.Value;
    }

    /// <summary>
    /// Отримує ціну виробу з каталогу.
    /// </summary>
    public decimal GetProductPrice(int productId)
    {
        using var db = _dbFactory.CreateConnection();
        const string sql = "SELECT unit_price FROM products WHERE product_id = @ProductId";
        var price = db.QueryFirstOrDefault<decimal?>(sql, new { ProductId = productId });

        if (price is null)
            throw new ArgumentException($"Продукт з ID={productId} не знайдено.");

        return price.Value;
    }

    /// <summary>
    /// Динамічно обчислює фінальну вартість позиції замовлення:
    /// FinalPrice = UnitPrice × Quantity × (1 − Discount / 100)
    /// </summary>
    public decimal CalculateLineTotal(decimal unitPrice, int quantity, decimal discountPercent)
    {
        if (quantity <= 0)
            throw new ArgumentException("Кількість має бути більше 0.");

        if (discountPercent < 0 || discountPercent > 100)
            throw new ArgumentException("Знижка має бути в діапазоні 0–100 %.");

        return Math.Round(unitPrice * quantity * (1 - discountPercent / 100m), 2);
    }

    /// <summary>
    /// Повний цикл розрахунку вартості: 
    /// «стукає» в базу → отримує знижку клієнта та ціну виробу → обчислює фінальну вартість.
    /// </summary>
    public OrderCalculationResult CalculateOrderLine(int clientId, int productId, int quantity)
    {
        // 1. Отримуємо дані з БД
        var discount = GetClientDiscount(clientId);
        var unitPrice = GetProductPrice(productId);

        // 2. Обчислюємо фінальну вартість
        var lineTotal = CalculateLineTotal(unitPrice, quantity, discount);

        // 3. Отримуємо назви для відображення
        using var db = _dbFactory.CreateConnection();
        var clientName = db.QueryFirstOrDefault<string>(
            "SELECT company_name FROM clients WHERE client_id = @Id", new { Id = clientId }) ?? "—";
        var productName = db.QueryFirstOrDefault<string>(
            "SELECT product_name FROM products WHERE product_id = @Id", new { Id = productId }) ?? "—";

        return new OrderCalculationResult
        {
            ClientId = clientId,
            ClientName = clientName,
            ProductId = productId,
            ProductName = productName,
            UnitPrice = unitPrice,
            Quantity = quantity,
            DiscountPercent = discount,
            LineTotal = lineTotal
        };
    }

    // ──────────────────────────────────────────────
    //  CRUD-операції для демонстрації
    // ──────────────────────────────────────────────

    /// <summary>Отримати список усіх клієнтів.</summary>
    public IEnumerable<Client> GetAllClients()
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Client>(
            "SELECT client_id AS ClientId, company_name AS CompanyName, " +
            "contact_name AS ContactName, phone AS Phone, email AS Email, " +
            "address AS Address, discount AS Discount, registered_at AS RegisteredAt " +
            "FROM clients ORDER BY company_name");
    }

    /// <summary>Отримати клієнта за ID.</summary>
    public Client? GetClientById(int clientId)
    {
        using var db = _dbFactory.CreateConnection();
        return db.QueryFirstOrDefault<Client>(
            "SELECT client_id AS ClientId, company_name AS CompanyName, " +
            "contact_name AS ContactName, phone AS Phone, email AS Email, " +
            "address AS Address, discount AS Discount, registered_at AS RegisteredAt " +
            "FROM clients WHERE client_id = @Id", new { Id = clientId });
    }

    /// <summary>Додати нового клієнта.</summary>
    public void AddClient(Client client)
    {
        using var db = _dbFactory.CreateConnection();
        const string sql = @"
            INSERT INTO clients (company_name, contact_name, phone, email, address, discount)
            VALUES (@CompanyName, @ContactName, @Phone, @Email, @Address, @Discount)";
        db.Execute(sql, client);
    }

    /// <summary>Оновити знижку клієнта.</summary>
    public void UpdateClientDiscount(int clientId, decimal discount)
    {
        using var db = _dbFactory.CreateConnection();
        db.Execute("UPDATE clients SET discount = @Discount WHERE client_id = @Id",
            new { Discount = discount, Id = clientId });
    }

    /// <summary>Отримати замовлення конкретного клієнта.</summary>
    public IEnumerable<Order> GetClientOrders(int clientId)
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Order>(
            "SELECT o.order_id AS OrderId, o.order_date AS OrderDate, " +
            "o.client_id AS ClientId, o.employee_id AS EmployeeId, " +
            "o.status AS Status, o.total_amount AS TotalAmount, o.notes AS Notes, " +
            "c.company_name AS ClientName, " +
            "e.last_name || ' ' || e.first_name AS EmployeeName " +
            "FROM orders o " +
            "JOIN clients c ON c.client_id = o.client_id " +
            "JOIN employees e ON e.employee_id = o.employee_id " +
            "WHERE o.client_id = @ClientId " +
            "ORDER BY o.order_date DESC",
            new { ClientId = clientId });
    }

    /// <summary>Отримати список усіх продуктів.</summary>
    public IEnumerable<Product> GetAllProducts()
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Product>(
            "SELECT p.product_id AS ProductId, p.product_name AS ProductName, " +
            "p.category_id AS CategoryId, p.unit_price AS UnitPrice, " +
            "p.weight_kg AS WeightKg, p.description AS Description, p.stock_quantity AS StockQuantity, p.is_active AS IsActive, " +
            "c.category_name AS CategoryName " +
            "FROM products p JOIN categories c ON c.category_id = p.category_id " +
            "WHERE p.is_active = TRUE " +
            "ORDER BY p.product_name");
    }

    /// <summary>Отримати список усіх категорій.</summary>
    public IEnumerable<Category> GetCategories()
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Category>("SELECT category_id AS CategoryId, category_name AS CategoryName, description AS Description FROM categories ORDER BY category_name");
    }

    /// <summary>Отримати список усіх працівників з кількістю замовлень.</summary>
    public IEnumerable<Employee> GetEmployees()
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Employee>(
            "SELECT e.employee_id AS EmployeeId, e.last_name AS LastName, " +
            "e.first_name AS FirstName, e.patronymic AS Patronymic, " +
            "e.position AS Position, e.phone AS Phone, e.email AS Email, " +
            "e.hire_date AS HireDate, e.salary AS Salary, " +
            "COUNT(o.order_id) AS OrdersCount " +
            "FROM employees e " +
            "LEFT JOIN orders o ON e.employee_id = o.employee_id " +
            "GROUP BY e.employee_id " +
            "ORDER BY e.last_name");
    }

    /// <summary>Додати новий товар.</summary>
    public void AddProduct(Product product)
    {
        using var db = _dbFactory.CreateConnection();
        const string sql = @"
            INSERT INTO products (product_name, category_id, unit_price, weight_kg, stock_quantity, is_active, description)
            VALUES (@ProductName, @CategoryId, @UnitPrice, @WeightKg, @StockQuantity, @IsActive, @Description)";
        db.Execute(sql, product);
    }

    /// <summary>М'яке видалення товару (приховати з каталогу).</summary>
    public void DeleteProduct(int id)
    {
        using var db = _dbFactory.CreateConnection();
        db.Execute("UPDATE products SET is_active = FALSE WHERE product_id = @Id", new { Id = id });
    }

    /// <summary>Отримати список усіх замовлень.</summary>
    public IEnumerable<Order> GetAllOrders()
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<Order>(
            "SELECT o.order_id AS OrderId, o.order_date AS OrderDate, " +
            "o.client_id AS ClientId, o.employee_id AS EmployeeId, " +
            "o.status AS Status, o.total_amount AS TotalAmount, o.notes AS Notes, " +
            "c.company_name AS ClientName, " +
            "e.last_name || ' ' || e.first_name AS EmployeeName " +
            "FROM orders o " +
            "JOIN clients c ON c.client_id = o.client_id " +
            "JOIN employees e ON e.employee_id = o.employee_id " +
            "ORDER BY o.order_date DESC");
    }

    /// <summary>Отримати позиції конкретного замовлення.</summary>
    public IEnumerable<OrderItem> GetOrderItems(int orderId)
    {
        using var db = _dbFactory.CreateConnection();
        return db.Query<OrderItem>(
            "SELECT oi.item_id AS ItemId, oi.order_id AS OrderId, " +
            "oi.product_id AS ProductId, oi.quantity AS Quantity, " +
            "oi.unit_price AS UnitPrice, oi.discount AS Discount, " +
            "oi.line_total AS LineTotal, p.product_name AS ProductName " +
            "FROM order_items oi " +
            "JOIN products p ON p.product_id = oi.product_id " +
            "WHERE oi.order_id = @OrderId " +
            "ORDER BY oi.item_id",
            new { OrderId = orderId });
    }

    /// <summary>Оформити нове замовлення з автоматичним розрахунком вартості.</summary>
    public int CreateOrder(int clientId, int employeeId, List<(int ProductId, int Quantity)> items, string? notes = null)
    {
        using var db = _dbFactory.CreateConnection();
        using var transaction = db.BeginTransaction();

        try
        {
            // Отримуємо знижку клієнта
            var discount = GetClientDiscount(clientId);

            // Створюємо замовлення
            var orderId = db.QuerySingle<int>(
                "INSERT INTO orders (client_id, employee_id, status, total_amount, notes) " +
                "VALUES (@ClientId, @EmployeeId, 'Новий', 0, @Notes) RETURNING order_id",
                new { ClientId = clientId, EmployeeId = employeeId, Notes = notes },
                transaction);

            decimal totalAmount = 0;

            // Додаємо позиції та перевіряємо залишок
            foreach (var (productId, quantity) in items)
            {
                var stock = db.QueryFirstOrDefault<int?>(
                    "SELECT stock_quantity FROM products WHERE product_id = @Id", 
                    new { Id = productId }, 
                    transaction);

                if (stock == null)
                    throw new Exception($"Товар з ID {productId} не знайдено.");
                
                if (stock < quantity)
                    throw new Exception($"Недостатньо товару (ID: {productId}) на складі. Залишок: {stock}, замовлено: {quantity}.");

                var unitPrice = GetProductPrice(productId);
                var lineTotal = CalculateLineTotal(unitPrice, quantity, discount);

                db.Execute(
                    "INSERT INTO order_items (order_id, product_id, quantity, unit_price, discount) " +
                    "VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice, @Discount)",
                    new
                    {
                        OrderId = orderId,
                        ProductId = productId,
                        Quantity = quantity,
                        UnitPrice = unitPrice,
                        Discount = discount
                    },
                    transaction);

                db.Execute(
                    "UPDATE products SET stock_quantity = stock_quantity - @Quantity WHERE product_id = @ProductId",
                    new { Quantity = quantity, ProductId = productId },
                    transaction);

                totalAmount += lineTotal;
            }

            // Оновлюємо загальну суму
            db.Execute(
                "UPDATE orders SET total_amount = @Total WHERE order_id = @OrderId",
                new { Total = totalAmount, OrderId = orderId },
                transaction);

            transaction.Commit();
            return orderId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>Оновити статус замовлення.</summary>
    public void UpdateOrderStatus(int orderId, string newStatus)
    {
        using var db = _dbFactory.CreateConnection();
        db.Execute(
            "UPDATE orders SET status = @Status WHERE order_id = @OrderId",
            new { Status = newStatus, OrderId = orderId });
    }
}

/// <summary>
/// Результат розрахунку вартості позиції замовлення.
/// </summary>
public class OrderCalculationResult
{
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal LineTotal { get; set; }

    public override string ToString()
    {
        return $"""
        ┌─────────────────────────────────────────────────┐
        │  РОЗРАХУНОК ВАРТОСТІ ПОЗИЦІЇ ЗАМОВЛЕННЯ         │
        ├─────────────────────────────────────────────────┤
        │  Клієнт:    {ClientName,-36}│
        │  Продукт:   {ProductName,-36}│
        │  Ціна:      {UnitPrice,12:N2} грн                   │
        │  Кількість: {Quantity,12}                        │
        │  Знижка:    {DiscountPercent,11:N2} %                    │
        │  ─────────────────────────────────────────────  │
        │  РАЗОМ:     {LineTotal,12:N2} грн                   │
        └─────────────────────────────────────────────────┘
        """;
    }
}
