using Microsoft.AspNetCore.Mvc;
using FurnacePro.Services;

namespace FurnacePro.Controllers;

/// <summary>
/// Головний контролер веб-застосунку FurnacePro.
/// Реалізує всі екрани: дашборд, клієнти, каталог, замовлення, калькулятор, SQL-запити.
/// </summary>
public class HomeController : Controller
{
    private readonly OrderService _orderService;
    private readonly QueryDemoService _queryService;

    public HomeController(OrderService orderService, QueryDemoService queryService)
    {
        _orderService = orderService;
        _queryService = queryService;
    }

    // ── Дашборд ──
    public IActionResult Index()
    {
        try
        {
            var clients = _orderService.GetAllClients().ToList();
            var products = _orderService.GetAllProducts().ToList();
            var orders = _orderService.GetAllOrders().ToList();
            var employees = _orderService.GetEmployees().ToList();

            ViewBag.ClientCount = clients.Count;
            ViewBag.ProductCount = products.Count;
            ViewBag.OrderCount = orders.Count;
            ViewBag.EmployeeCount = employees.Count;

            var validOrders = orders.Where(o => o.Status != "Скасовано").ToList();
            ViewBag.TotalRevenue = validOrders.Sum(o => o.TotalAmount);
            ViewBag.AverageOrderValue = validOrders.Any() ? validOrders.Average(o => o.TotalAmount) : 0m;
            
            ViewBag.NewOrdersCount = orders.Count(o => o.Status == "Новий");
            ViewBag.CompletedOrdersCount = orders.Count(o => o.Status == "Виконано");

            ViewBag.RecentOrders = orders.Take(5).ToList();
            ViewBag.TopClients = clients.OrderByDescending(c => c.Discount).Take(5).ToList();
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            ViewBag.ClientCount = 0;
            ViewBag.ProductCount = 0;
            ViewBag.OrderCount = 0;
            ViewBag.EmployeeCount = 0;
            ViewBag.TotalRevenue = 0m;
            ViewBag.AverageOrderValue = 0m;
            ViewBag.NewOrdersCount = 0;
            ViewBag.CompletedOrdersCount = 0;
            ViewBag.RecentOrders = new List<FurnacePro.Models.Order>();
            ViewBag.TopClients = new List<FurnacePro.Models.Client>();
        }

        return View();
    }

    // ── Клієнти ──
    public IActionResult Clients(string searchName, string sortOrder)
    {
        try
        {
            var clients = _orderService.GetAllClients();
            
            if (!string.IsNullOrEmpty(searchName))
            {
                clients = clients.Where(c => c.CompanyName.Contains(searchName, StringComparison.OrdinalIgnoreCase) 
                                          || (c.ContactName != null && c.ContactName.Contains(searchName, StringComparison.OrdinalIgnoreCase)));
            }

            clients = sortOrder switch
            {
                "discount_desc" => clients.OrderByDescending(c => c.Discount),
                "discount_asc" => clients.OrderBy(c => c.Discount),
                "reg_desc" => clients.OrderByDescending(c => c.RegisteredAt),
                "reg_asc" => clients.OrderBy(c => c.RegisteredAt),
                _ => clients.OrderBy(c => c.CompanyName),
            };

            ViewBag.SearchName = searchName;
            ViewBag.SortOrder = sortOrder;

            return View(clients.ToList());
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<FurnacePro.Models.Client>());
        }
    }

    // ── Додавання клієнта ──
    [HttpGet]
    public IActionResult AddClient()
    {
        return View();
    }

    [HttpPost]
    public IActionResult AddClient(FurnacePro.Models.Client client)
    {
        try
        {
            _orderService.AddClient(client);
            TempData["Success"] = "Клієнта успішно додано!";
            return RedirectToAction("Clients");
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Помилка додавання: " + ex.Message;
            return View(client);
        }
    }

    // ── Деталі клієнта ──
    public IActionResult ClientDetails(int id)
    {
        try
        {
            var client = _orderService.GetClientById(id);
            if (client == null)
                return NotFound();

            var orders = _orderService.GetClientOrders(id).ToList();
            ViewBag.Client = client;
            ViewBag.Orders = orders;
            ViewBag.TotalSpent = orders.Where(o => o.Status != "Скасовано").Sum(o => o.TotalAmount);
            ViewBag.OrderCount = orders.Count;
            return View();
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View();
        }
    }

    [HttpPost]
    public IActionResult UpdateClientDiscount(int clientId, decimal discount)
    {
        try
        {
            _orderService.UpdateClientDiscount(clientId, discount);
            TempData["Success"] = "Знижку успішно оновлено!";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Помилка оновлення знижки: " + ex.Message;
        }
        return RedirectToAction("ClientDetails", new { id = clientId });
    }

    // ── Працівники ──
    public IActionResult Employees()
    {
        try
        {
            var employees = _orderService.GetEmployees();
            return View(employees.ToList());
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<FurnacePro.Models.Employee>());
        }
    }

    // ── Каталог продукції ──
    public IActionResult Products(string searchName, string category, string sortOrder)
    {
        try
        {
            var products = _orderService.GetAllProducts();

            if (!string.IsNullOrEmpty(searchName))
            {
                products = products.Where(p => p.ProductName.Contains(searchName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.CategoryName == category);
            }

            products = sortOrder switch
            {
                "price_desc" => products.OrderByDescending(p => p.UnitPrice),
                "price_asc" => products.OrderBy(p => p.UnitPrice),
                _ => products.OrderBy(p => p.ProductName),
            };

            ViewBag.SearchName = searchName;
            ViewBag.Category = category;
            ViewBag.SortOrder = sortOrder;
            ViewBag.Categories = _orderService.GetAllProducts().Select(p => p.CategoryName).Distinct().ToList();

            return View(products.ToList());
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<FurnacePro.Models.Product>());
        }
    }

    // ── Додавання товару ──
    [HttpGet]
    public IActionResult AddProduct()
    {
        try
        {
            ViewBag.Categories = _orderService.GetCategories().ToList();
            return View();
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Помилка завантаження категорій: " + ex.Message;
            return RedirectToAction("Products");
        }
    }

    [HttpPost]
    public IActionResult AddProduct(FurnacePro.Models.Product product)
    {
        try
        {
            _orderService.AddProduct(product);
            TempData["Success"] = "Товар успішно додано!";
            return RedirectToAction("Products");
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Помилка додавання: " + ex.Message;
            ViewBag.Categories = _orderService.GetCategories().ToList();
            return View(product);
        }
    }

    [HttpPost]
    public IActionResult DeleteProduct(int id)
    {
        try
        {
            _orderService.DeleteProduct(id);
            TempData["Success"] = "Товар успішно видалено (переміщено в архів).";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Помилка видалення: " + ex.Message;
        }
        return RedirectToAction("Products");
    }

    // ── Замовлення ──
    public IActionResult Orders(int? searchId, DateTime? dateFrom, DateTime? dateTo, string statusFilter, string sortOrder)
    {
        try
        {
            var orders = _orderService.GetAllOrders();

            if (searchId.HasValue)
            {
                orders = orders.Where(o => o.OrderId == searchId.Value);
            }

            if (dateFrom.HasValue)
            {
                orders = orders.Where(o => o.OrderDate.Date >= dateFrom.Value.Date);
            }

            if (dateTo.HasValue)
            {
                orders = orders.Where(o => o.OrderDate.Date <= dateTo.Value.Date);
            }

            if (!string.IsNullOrEmpty(statusFilter))
            {
                orders = orders.Where(o => o.Status == statusFilter);
            }

            orders = sortOrder switch
            {
                "amount_desc" => orders.OrderByDescending(o => o.TotalAmount),
                "amount_asc" => orders.OrderBy(o => o.TotalAmount),
                "date_asc" => orders.OrderBy(o => o.OrderDate),
                _ => orders.OrderByDescending(o => o.OrderDate),
            };

            ViewBag.SearchId = searchId;
            ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
            ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
            ViewBag.StatusFilter = statusFilter;
            ViewBag.SortOrder = sortOrder;

            return View(orders.ToList());
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<FurnacePro.Models.Order>());
        }
    }

    [HttpPost]
    public IActionResult UpdateOrderStatus(int orderId, string status)
    {
        try
        {
            _orderService.UpdateOrderStatus(orderId, status);
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction("Orders");
    }

    // ── Створення замовлення ──
    [HttpGet]
    public IActionResult CreateOrder()
    {
        try
        {
            ViewBag.Clients = _orderService.GetAllClients().ToList();
            ViewBag.Employees = _orderService.GetEmployees().ToList();
            ViewBag.Products = _orderService.GetAllProducts().Where(p => p.StockQuantity > 0).ToList();
            return View();
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Помилка завантаження даних: " + ex.Message;
            return RedirectToAction("Orders");
        }
    }

    [HttpPost]
    public IActionResult CreateOrder(int clientId, int employeeId, string itemsJson, string? notes)
    {
        try
        {
            if (string.IsNullOrEmpty(itemsJson))
                throw new Exception("Не вибрано жодного товару.");

            // Парсимо JSON: [{ productId: 1, quantity: 2 }, ...]
            var itemsList = System.Text.Json.JsonSerializer.Deserialize<List<OrderItemRequest>>(itemsJson);
            if (itemsList == null || itemsList.Count == 0)
                throw new Exception("Невірний формат товарів.");

            var items = itemsList.Select(i => (i.ProductId, i.Quantity)).ToList();

            int newOrderId = _orderService.CreateOrder(clientId, employeeId, items, notes);
            TempData["Success"] = $"Замовлення #{newOrderId} успішно створено!";
            return Json(new { success = true, orderId = newOrderId });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    public class OrderItemRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    // ── Деталі замовлення ──
    public IActionResult OrderDetails(int id)
    {
        try
        {
            var orders = _orderService.GetAllOrders().ToList();
            var order = orders.FirstOrDefault(o => o.OrderId == id);
            if (order == null)
                return NotFound();

            var items = _orderService.GetOrderItems(id).ToList();
            ViewBag.Order = order;
            return View(items);
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View(new List<FurnacePro.Models.OrderItem>());
        }
    }

    // ── Калькулятор вартості ──
    public IActionResult Calculator()
    {
        try
        {
            ViewBag.Clients = _orderService.GetAllClients().ToList();
            ViewBag.Products = _orderService.GetAllProducts().ToList();
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            ViewBag.Clients = new List<FurnacePro.Models.Client>();
            ViewBag.Products = new List<FurnacePro.Models.Product>();
        }
        return View();
    }

    [HttpPost]
    public IActionResult CalculateOrder(int clientId, int productId, int quantity)
    {
        try
        {
            var result = _orderService.CalculateOrderLine(clientId, productId, quantity);
            return Json(new
            {
                success = true,
                clientName = result.ClientName,
                productName = result.ProductName,
                unitPrice = result.UnitPrice,
                quantity = result.Quantity,
                discountPercent = result.DiscountPercent,
                lineTotal = result.LineTotal
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }

    // ── Демонстрація SQL-запитів ──
    public IActionResult Queries()
    {
        var queries = _queryService.GetDemoQueries();
        return View(queries);
    }

    [HttpGet]
    public IActionResult RunQuery(int index)
    {
        try
        {
            var queries = _queryService.GetDemoQueries();
            if (index < 0 || index >= queries.Count)
                return Json(new { success = false, error = "Невірний індекс запиту" });

            var rows = _queryService.RunDemoQuery(index);
            var result = new List<Dictionary<string, object?>>();

            foreach (IDictionary<string, object> row in rows)
            {
                var dict = new Dictionary<string, object?>();
                foreach (var kvp in row)
                    dict[kvp.Key] = kvp.Value;
                result.Add(dict);
            }

            return Json(new
            {
                success = true,
                sql = queries[index].Sql,
                title = queries[index].Title,
                columns = result.Count > 0 ? result[0].Keys.ToList() : new List<string>(),
                data = result,
                rowCount = result.Count
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, error = ex.Message });
        }
    }
}
