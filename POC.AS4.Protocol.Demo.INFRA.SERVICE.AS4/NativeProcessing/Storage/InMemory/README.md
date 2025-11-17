# AS4 Storage - InMemory Implementation

## 🔴 ADVERTENCIA: Implementación Mock

Esta es una **implementación en memoria (mock)** diseñada exclusivamente para:
- ✅ Desarrollo local
- ✅ Pruebas unitarias/integración
- ✅ Demostración de conceptos (POC)

**⚠️ NO USAR EN PRODUCCIÓN** - Los datos se pierden al reiniciar la aplicación.

## Componentes

### AS4MessageRepository
Repositorio en memoria para almacenar y consultar mensajes AS4.

**Limitaciones:**
- Almacenamiento en `ConcurrentDictionary` (memoria volátil)
- Sin persistencia entre reinicios
- Límite de 1000 mensajes (configurable en AS4Settings)
- Sin transacciones ACID
- No escalable horizontalmente

**Ciclo de vida:** `Singleton` - Una única instancia compartida en toda la aplicación.

### AS4StateManager
Gestor de máquina de estados para mensajes AS4 con transiciones permitidas.

**Estados soportados:**
- `Draft` → `Received`, `Sending`
- `Received` → `Processing`
- `Sending` → `Sent`, `Retrying`, `Failed`
- `Sent` → `Acknowledged`, `Error`
- `Processing` → `Processed`, `Error`
- `Retrying` → `Sent`, `Failed`
- `Error` → `Retrying`
- `Failed` → (estado final)
- `Processed` → (estado final)
- `Acknowledged` → (estado final)

**Limitaciones:**
- Sin auditoría de transiciones
- Historial de estados limitado en memoria
- No thread-safe para alta concurrencia

**Ciclo de vida:** `Scoped` - Una instancia por request HTTP.

## Migración a Producción

### Opción 1: Entity Framework Core + SQL Server/PostgreSQL

```csharp
// NuGet: Microsoft.EntityFrameworkCore.SqlServer
public class AS4DbContext : DbContext
{
    public DbSet<AS4StoredMessage> Messages { get; set; }
    public DbSet<MessageState> MessageStates { get; set; }
}

public class AS4MessageRepository : IAS4MessageRepository
{
    private readonly AS4DbContext _context;
    
    public async Task SaveAsync(AS4StoredMessage message)
    {
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();
    }
    // ... implementar resto de métodos
}
```

### Opción 2: MongoDB (NoSQL)

```csharp
// NuGet: MongoDB.Driver
public class AS4MessageRepository : IAS4MessageRepository
{
    private readonly IMongoCollection<AS4StoredMessage> _messages;
    
    public AS4MessageRepository(IMongoClient mongoClient, IOptions<AS4Settings> settings)
    {
        var database = mongoClient.GetDatabase(settings.Value.DatabaseName);
        _messages = database.GetCollection<AS4StoredMessage>("as4_messages");
    }
    // ... implementar métodos
}
```

### Opción 3: Azure Cosmos DB

```csharp
// NuGet: Microsoft.Azure.Cosmos
public class AS4MessageRepository : IAS4MessageRepository
{
    private readonly Container _container;
    
    public AS4MessageRepository(CosmosClient cosmosClient, IOptions<AS4Settings> settings)
    {
        var database = cosmosClient.GetDatabase(settings.Value.DatabaseName);
        _container = database.GetContainer("as4-messages");
    }
    // ... implementar métodos
}
```

## Registro en DI

**Actual (Mock):**
```csharp
services.AddSingleton<IAS4MessageRepository, AS4MessageRepository>();
services.AddScoped<IAS4StateManager, AS4StateManager>();
```

**Producción (EF Core):**
```csharp
services.AddDbContext<AS4DbContext>(options => 
    options.UseSqlServer(configuration.GetConnectionString("AS4Database")));
services.AddScoped<IAS4MessageRepository, AS4EfMessageRepository>();
services.AddScoped<IAS4StateManager, AS4EfStateManager>();
```

## Consideraciones de Producción

### 1. Índices Requeridos
- `MessageId` (unique)
- `ConversationId`
- `Status`
- `CreatedAt`, `UpdatedAt`
- Índice compuesto: `(Status, CreatedAt)` para consultas de mensajes pendientes

### 2. Retención de Datos
Implementar política de limpieza automática:
```sql
-- Eliminar mensajes procesados > 90 días
DELETE FROM AS4Messages 
WHERE Status IN ('Processed', 'Acknowledged', 'Failed') 
  AND UpdatedAt < DATEADD(day, -90, GETDATE())
```

### 3. Auditoría
Agregar tabla de auditoría para transiciones de estado:
```csharp
public class AS4MessageAudit
{
    public Guid Id { get; set; }
    public string MessageId { get; set; }
    public MessageStatus FromStatus { get; set; }
    public MessageStatus ToStatus { get; set; }
    public DateTime Timestamp { get; set; }
    public string? UserId { get; set; }
    public string? Reason { get; set; }
}
```

### 4. Monitoreo
- Métricas de latencia de queries
- Contadores de mensajes por estado
- Alertas para mensajes en `Error` > 24h
- Dashboard con estadísticas de procesamiento

## Testing

Para tests unitarios, usar esta implementación mock o crear un `FakeRepository`:

```csharp
public class FakeAS4MessageRepository : IAS4MessageRepository
{
    private readonly Dictionary<string, AS4StoredMessage> _storage = new();
    
    public Task SaveAsync(AS4StoredMessage message)
    {
        _storage[message.MessageId] = message;
        return Task.CompletedTask;
    }
    // ... métodos de test
}
```

## Referencias
- [Patrón Repository](https://docs.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design)
- [EF Core Best Practices](https://docs.microsoft.com/en-us/ef/core/miscellaneous/configuring-dbcontext)
- [DDD Aggregates](https://martinfowler.com/bliki/DDD_Aggregate.html)
