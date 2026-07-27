using FastEndpoints;
using FastEndpoints.Swagger;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// FastEndpoints & OpenAPI Specification Generation
builder.Services
    .AddFastEndpoints()
    .SwaggerDocument(o =>
    {
        o.DocumentSettings = s =>
        {
            s.Title = "AutoRadar Core API";
            s.Version = "v1";
        };
    });

var app = builder.Build();

app.UseFastEndpoints()
   .UseSwaggerGen();

// Scalar API Reference — ультрасовременная документация и клиенты тестирования вместо Swagger UI
app.MapScalarApiReference(options =>
{
    options.WithTitle("AutoRadar Core API")
           .WithTheme(ScalarTheme.Purple)
           .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

app.Run();
