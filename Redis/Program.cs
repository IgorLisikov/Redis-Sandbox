using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;
using StackExchange.Redis;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

// registration of IDistributedCache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "RedisApp:";
});
//

// registration of IConnectionMultiplexer:
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ??
    throw new InvalidOperationException("Redis connection string is missing.");

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnectionString));
//

// registration of RedLockFactory
var endpoints = new List<RedLockEndPoint>
{
    new RedLockEndPoint
    {
        EndPoint = new DnsEndPoint("localhost", 6379)
    }
};

builder.Services.AddSingleton<RedLockFactory>(
    _ => RedLockFactory.Create(endpoints));
//

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
