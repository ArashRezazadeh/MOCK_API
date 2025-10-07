

using Bogus;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();


// In-Memory Database : 
// * Exists only in RAM - no physical file is created
// * Extremely fast for read/write operations
// * Data is lost when the connection is closed or the application ends
// * Private to this connection - other connections can't access it

var connectionString = "DataSource=myshareddb;mode=memory;cache=shared";
var connection = new SqliteConnection(connectionString);
connection.Open();


// Adding DcContext registration: ( with the dependency injection (DI) container )
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));

var app = builder.Build();


// The using statement ensures proper disposal of resources when done (because we 're 
// outside the normal HTTP request pipeline)

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    // Retrieves an instance of your AppDbContext from the DI container
    var context = services.GetRequiredService<AppDbContext>();

    context.Database.EnsureCreated();

    //Expand the scoped service to seed in-memory database with fake data
    if (!context.Products.Any())
    {
        var productFaker = new Faker<Product>()
            .RuleFor(p => p.Name, f => f.Commerce.ProductName())
            .RuleFor(p => p.Price, f => f.Finance.Amount(50, 2000))
            .RuleFor(p => p.CategoryId, f => f.Random.Int(1, 5));


        var batchSize = 1000;
        for (int i = 0; i < 10; i++) // 10 batches of 1000 = 10000 total
        {
            var products = productFaker.Generate(batchSize);
            context.Products.AddRange(products);
            context.SaveChanges();
            
            // Clear change tracker to prevent memory issues
            context.ChangeTracker.Clear();
        }
    }
}



// Add a minimal API endpoint 
app.MapGet("/Products", async (AppDbContext db) =>
    await db.Products.OrderBy(p => p.Id).Take(10).ToListAsync());



// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
 {
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
 }


app.Run();


