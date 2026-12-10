using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;
using System.Diagnostics;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class HyperLogLogController : ControllerBase
    {
        // HyperLogLog in redis is similar to redis Set, but HyperLogLog does not store the values.
        // It can be used to track uniqueness of items.
        // HyperLogLog always takes 12 kb of memory, so it is more efficient than a Set to track uniqueness.

        private readonly IDatabase _database;

        public HyperLogLogController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpGet("add/{key}")]
        public async Task<IActionResult> Add(string key, string value)
        {
            // PFADD views:5 username1
            bool isUnique = await _database.HyperLogLogAddAsync(key, value);
            return Ok(isUnique);
        }

        /// <summary>
        /// Returns approximate number of unique elements (standard error is 0.81%)
        /// </summary>
        [HttpGet("count/{key}")]
        public async Task<IActionResult> Count(string key)
        {
            // PFCOUNT views:5
            long uniqueCount = await _database.HyperLogLogLengthAsync(key);
            return Ok(uniqueCount);
        }
    }
}
