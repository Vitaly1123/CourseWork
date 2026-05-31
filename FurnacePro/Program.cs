using FurnacePro.Data;
using FurnacePro.Services;


var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("FurnaceProDb")
    ?? throw new InvalidOperationException("Рядок підключення 'FurnaceProDb' не знайдено в appsettings.json");

builder.Services.AddSingleton(new DbConnectionFactory(connectionString));
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<QueryDemoService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!string.IsNullOrEmpty(connectionString))
{
    try 
    {
        FurnacePro.Data.DbInitializer.Initialize(connectionString, builder.Environment.ContentRootPath);
    }
    catch (System.Exception ex)
    {
        System.Console.WriteLine($"Помилка ініціалізації БД: {ex.Message}");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
