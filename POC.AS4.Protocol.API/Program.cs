using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "AS4 Protocol Demo API",
        Version = "v1",
        Description = "POC for AS4 Protocol implementation - Proxy & Native Processing (Vertical Slices Architecture)"
    });
});

// ⭐ Registrar toda la infraestructura AS4 (NativeProcessing + ProxyMode)
// Usa AddAS4Infrastructure para ambos bounded contexts
builder.Services.AddAS4Infrastructure(builder.Configuration);

// Alternativas específicas si solo necesitas un bounded context:
// builder.Services.AddAS4NativeProcessing(builder.Configuration);
// builder.Services.AddAS4ProxyMode(builder.Configuration);


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "AS4 Protocol Demo v1");
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
