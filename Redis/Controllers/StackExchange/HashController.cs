using Microsoft.AspNetCore.Mvc;
using Redis.Model;
using StackExchange.Redis;
using System.Globalization;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class HashController : ControllerBase
    {
        // Hash in redis is similar to Json object
        private readonly IDatabase _database;

        public HashController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpPost("hash-set/{key}")]
        public async Task<IActionResult> HashSet(string key, Company company)
        {
            // HSET company#125 Name "Company" EmployeeCount "12" IsActive "true" FoundedDate "2026-10-25T18:07:51"
            await _database.HashSetAsync($"{key}#{company.Id}", new HashEntry[]
            {
                new HashEntry(nameof(company.Name), company.Name),
                new HashEntry(nameof(company.EmployeeCount), company.EmployeeCount),
                new HashEntry(nameof(company.IsActive), company.IsActive),
                new HashEntry(nameof(company.FoundedDate), company.FoundedDate?.ToString("O", CultureInfo.InvariantCulture)),
                new HashEntry("FoundedDateUnix", new DateTimeOffset(company.FoundedDate.Value).ToUnixTimeMilliseconds())
             });

            return Ok();

            // Inspect stored data from redis-cli:
            // HGETALL company#125
            // 1) "Name"
            // 2) "SomeCompany"
            // 3) "EmployeeCount"
            // 4) "3"
            // 5) "IsActive"
            // 6) "1"
            // 7) "FoundedDate"
            // 8) "2026-10-27T08:08:51.2140000Z"
            // 9) "FoundedDateUnix"
            //10) "1793088531214"
        }

        [HttpGet("hash-getall/{key}")]
        public async Task<IActionResult> HashGetAll(string key, int id)
        {
            // HGETALL company#125
            HashEntry[] entries = await _database.HashGetAllAsync($"{key}#{id}");
            if (entries.Length == 0)
                return NotFound();

            var values = entries.ToDictionary(
                e => (string)e.Name,
                e => (string)e.Value,
                StringComparer.OrdinalIgnoreCase);

            var company = new Company
            {
                Id = id,
                Name = values.GetValueOrDefault(nameof(Company.Name)) ?? "",
                EmployeeCount = int.TryParse(values.GetValueOrDefault(nameof(Company.EmployeeCount)), out var count) ? count : 0,
                IsActive = bool.TryParse(values.GetValueOrDefault(nameof(Company.IsActive)), out var isActive) ? isActive : false,
                FoundedDate = DateTime.TryParse(
                    values.GetValueOrDefault(nameof(Company.FoundedDate)),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var foundedDate) ? foundedDate : default
            };

            // Unix date:
            RedisValue unixDateValue = entries.FirstOrDefault(x => x.Name == "FoundedDateUnix").Value;
            DateTime dateFromUnix = DateTimeOffset.FromUnixTimeMilliseconds((long)unixDateValue).UtcDateTime;

            return Ok(company);
        }

        [HttpGet("hash-get/{key}")]
        public async Task<IActionResult> HashGet(string key, int id, string prop)
        {
            // HGET company#125 Name
            RedisValue redisValue = await _database.HashGetAsync($"{key}#{id}", prop);
            if (redisValue.IsNull)
                return NotFound();

            string value = redisValue.ToString();
            return Ok(value);
        }


        [HttpPost("remove-field/{key}")]
        public async Task<IActionResult> RemoveField(string key, string field)
        {
            // HDEL company#125 Name
            bool result = await _database.HashDeleteAsync(key, field);

            return Ok(result);
        }
    }
}
