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

// Scalar API Reference (настроен путь к спецификации FastEndpoints: /swagger/{documentName}/swagger.json)
app.MapScalarApiReference(options =>
{
    options.WithTitle("AutoRadar Core API")
           .WithTheme(ScalarTheme.Purple)
           .WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json")
           .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

app.Run();
