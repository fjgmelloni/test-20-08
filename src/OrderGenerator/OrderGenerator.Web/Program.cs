using Flowa.Orders.Domain;
using OrderGenerator.Web.Fix;
var contentRoot = Directory.GetCurrentDirectory();
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = contentRoot });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<GeneratorFixClient>();
builder.Services.AddHostedService<FixInitiatorService>();
var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI();
app.MapPost("/api/orders", async (CreateOrderRequest request, GeneratorFixClient fix, CancellationToken token) =>
{
    try
    {
        var side = Enum.Parse<OrderSide>(request.Side, true);
        var order = OrderRequest.Create(Guid.NewGuid().ToString("N"), request.Symbol, side, request.Quantity, request.Price);
        return Results.Ok(await fix.SendAsync(order, token));
    }
    catch (DomainException ex) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["order"] = [ex.Message] }); }
    catch (ArgumentException) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["side"] = ["Lado inválido."] }); }
    catch (Exception ex) { return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable); }
}).WithName("CreateOrder");
app.MapGet("/health", (GeneratorFixClient fix) => Results.Ok(new { status = "healthy", fixConnected = fix.IsConnected }));
app.Run();
public sealed record CreateOrderRequest(string Symbol, string Side, int Quantity, decimal Price);
public partial class Program;
