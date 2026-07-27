using FastEndpoints;
using FastEndpoints.Swagger;

var builder = WebApplication.CreateBuilder(args);

// FastEndpoints & OpenAPI Documentation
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

app.Run();
