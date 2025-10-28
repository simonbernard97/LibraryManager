using Microsoft.EntityFrameworkCore;
using LibraryManager.Data;
using LibraryManager.Services;
using Serilog;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting; // AddFixedWindowLimiter
using LibraryManager.Components;
using LibraryManager.Health;
using Microsoft.EntityFrameworkCore.Infrastructure; // GetService<T>()
using Microsoft.EntityFrameworkCore.Migrations;    // IMigrationsAssembly

var builder = WebApplication.CreateBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Controllers (API) + System.Text.Json tuning
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

// Razor Components (Server render)
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// DB (SQLite pøes EF Core)
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Services
builder.Services.AddScoped<IBookService, BookService>();

// API docs
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS (API)
builder.Services.AddCors(options =>
{
    options.AddPolicy("api", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Rate limiting
builder.Services.AddRateLimiter(opt =>
{
    opt.AddFixedWindowLimiter("api", o =>
    {
        o.PermitLimit = 60; // 60 req/min/IP
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        o.QueueLimit = 20;
    });
});

// Health checks – vlastní SQLite check
builder.Services.AddHealthChecks().AddCheck<SqliteHealthCheck>("sqlite");

var app = builder.Build();

// DB init: pokud existují migrace -> Migrate; jinak -> EnsureCreated; pak Seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var migrationsAssembly = db.GetService<IMigrationsAssembly>();
    var hasMigrations = migrationsAssembly.Migrations.Any();

    if (hasMigrations)
        await db.Database.MigrateAsync();
    else
        await db.Database.EnsureCreatedAsync();

    await AppDbContext.SeedAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCors("api");
app.UseRateLimiter();
app.UseAuthorization();

// Antiforgery middleware – MUSÍ být po auth a pøed mapováním endpointù
app.UseAntiforgery();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.MapHealthChecks("/health");
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();
