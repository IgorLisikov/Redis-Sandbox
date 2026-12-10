using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class ListController : ControllerBase
    {
        // List in redis is implemented as a doubly-linked list.

        private readonly IDatabase _database;

        public ListController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpPost("lpush/{key}")]
        public async Task<IActionResult> LPush(string key, string value)
        {
            // LPUSH temperature 25
            long count = await _database.ListLeftPushAsync(key, value);
            return Ok(count);
        }

        [HttpPost("rpush/{key}")]
        public async Task<IActionResult> RPush(string key, string value)
        {
            // RPUSH temperature 25
            long count = await _database.ListRightPushAsync(key, value);
            return Ok(count);
        }

        [HttpGet("length/{key}")]
        public async Task<IActionResult> Length(string key)
        {
            // LLEN temperature
            long count = await _database.ListLengthAsync(key);
            return Ok(count);
        }

        [HttpGet("byIndex/{key}")]
        public async Task<IActionResult> GetByIndex(string key, long index)
        {
            // LINDEX temperature 0
            RedisValue redisValue = await _database.ListGetByIndexAsync(key, index);
            string value = redisValue.ToString();
            return Ok(value);
        }

        [HttpGet("range/{key}")]
        public async Task<IActionResult> Range(string key, long start, long end)
        {
            // LRANGE temperature 0 1
            RedisValue[] redisValues = await _database.ListRangeAsync(key, start, end);
            string[] array = redisValues.ToStringArray();
            return Ok(array);
        }
    }
}
