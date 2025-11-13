using POC.AS4.Protocol.Demo.INFRA.SERVICE.AS4.Configuration;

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
        Description = "POC for AS4 Protocol implementation - Proxy & Native Processing"
    });
});

// ⭐ Fase 1: Servicios Proxy AS4 (Reenvío transparente)
builder.Services.AddAS4Services(builder.Configuration);

// ⭐ Fase 2: Servicios de Procesamiento Nativo AS4 (PEPPOL Profile)
builder.Services.AddAS4NativeProcessing(builder.Configuration);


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
