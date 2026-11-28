var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Load Reverse Proxy routes & clusters from appsettings.json
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseCors();

// Gateway health check endpoint
app.MapGet("/gateway/health", () => Results.Ok(new
{
    service = "SmartClaims.Gateway (YARP)",
    status = "Healthy"
}));

app.MapGet("/", () => Results.Redirect("/gateway/health"));
// Forward matching requests to downstream microservices
app.MapReverseProxy();


app.Run();
