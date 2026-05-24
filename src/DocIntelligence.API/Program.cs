using DocIntelligence.Application.Commands;
using DocIntelligence.Infrastructure;
using DocIntelligence.Infrastructure.Persistence;
using DocIntelligence.Infrastructure.VectorStore;
using DocIntelligence.API.Middleware;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Serilog — structured logging
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        // Serialize enums as strings ("Indexed") not integers (2)
        // so TypeScript comparisons like status === 'Indexed' work correctly
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "DocIntelligence API",
        Version = "v1",
        Description = "RAG-based document intelligence API — upload documents, search semantically, chat with your documents."
    });
    c.EnableAnnotations();
});

// MediatR — scans Application layer for handlers
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(UploadDocumentCommand).Assembly));

// Infrastructure (EF Core + Semantic Kernel + Qdrant + parsing)
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Ensure DB is created and Qdrant collection exists on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync(); // runs pending EF Core migrations

    var vectorStore = scope.ServiceProvider.GetRequiredService<DocIntelligence.Application.Interfaces.IVectorStoreService>();
    await vectorStore.EnsureCollectionExistsAsync();
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseStaticFiles(); // serve wwwroot (Vite build output: JS, CSS, assets)

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "DocIntelligence v1"));
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapFallbackToFile("index.html"); // SPA fallback — must be after MapControllers so API routes win

Log.Information("DocIntelligence API started. Swagger at /swagger");
app.Run();
