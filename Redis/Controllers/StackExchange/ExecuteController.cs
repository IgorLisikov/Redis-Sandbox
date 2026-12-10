using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class ExecuteController : ControllerBase
    {
        private readonly IDatabase _database;

        public ExecuteController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }

        /// <summary>
        /// Execute raw redis command
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Execute()
        {
            // Add members to a sorted set
            await _database.ExecuteAsync("ZADD", "books:likes",
                "0", "bad",
                "40", "ok",
                "999", "good");

            // Retrieve members ordered by score (descending)
            RedisResult result = await _database.ExecuteAsync(
                "ZRANGE", "books:likes", "0", "1", "REV"
            );

            RedisValue[] books = (RedisValue[])result;
            string[] array = books.ToStringArray();
            return Ok(array);
            // ["good", "ok"]
        }
    }
}
