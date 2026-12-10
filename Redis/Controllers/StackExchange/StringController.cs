using Microsoft.AspNetCore.Mvc;
using Redis.Model;
using StackExchange.Redis;
using System.Text.Json;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class StringController : ControllerBase
    {
        private readonly IDatabase _database;

        public StringController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpPost("set/{key}")]
        public async Task<IActionResult> StringSet(string key, string value)
        {
            // SET color "green"
            await _database.StringSetAsync(key, value);
            return Ok();

            // Inspect stored data from redis-cli:
            // GET color
            // "green"
        }

        [HttpGet("get/{key}")]
        public async Task<IActionResult> StringGet(string key)
        {
            // GET color
            RedisValue redisValue = await _database.StringGetAsync(key);
            if (redisValue.IsNull)
                return NotFound();

            string value = redisValue.ToString();
            return Ok(value);
        }

        [HttpPost("set-json/{key}")]
        public async Task<IActionResult> StringSetJson(string key, Company value)
        {
            string json = JsonSerializer.Serialize(value);
            await _database.StringSetAsync(key, json);
            return Ok();

            // Inspect stored data from redis-cli:
            // GET company
            // "{\"Name\":\"newCompany\",\"EmployeeCount\":2,\"IsActive\":true,\"FoundedDate\":\"2026-10-25T17:30:48.771Z\"}"
        }

        [HttpGet("get-json/{key}")]
        public async Task<IActionResult> StringGetJson(string key)
        {
            RedisValue redisValue = await _database.StringGetAsync(key);
            if (redisValue.IsNull)
                return NotFound();

            string json = redisValue.ToString();
            var value = JsonSerializer.Deserialize<Company>(json);
            return Ok(value);
        }

        [HttpPost("set-bytes/{key}")]
        public async Task<IActionResult> StringSetBytes(string key, Company value)
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
            await _database.StringSetAsync(key, bytes);
            return Ok();

            // Inspect stored data from redis-cli:
            // GET company
            // "{\"Name\":\"newCompany\",\"EmployeeCount\":2,\"IsActive\":true,\"FoundedDate\":\"2026-10-25T17:30:48.771Z\"}"
        }

        [HttpGet("get-bytes/{key}")]
        public async Task<IActionResult> StringGetBytes(string key)
        {
            RedisValue redisValue = await _database.StringGetAsync(key);
            if (redisValue.IsNull)
                return NotFound();

            var bytes = (byte[])redisValue;
            var company = JsonSerializer.Deserialize<Company>(bytes);
            return Ok(company);
        }

        [HttpDelete("remove/{key}")]
        public async Task<IActionResult> Remove(string key)
        {
            // DEL company
            //await _database.StringGetDeleteAsync(key);
            bool result = await _database.KeyDeleteAsync(key);
            return Ok(result);
        }
    }
}
