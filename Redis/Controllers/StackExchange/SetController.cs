using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class SetController : ControllerBase
    {
        // Set in redis is similar to HashSet<string>
        private readonly IDatabase _database;

        public SetController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpPost("add/{key}")]
        public async Task<IActionResult> Add(string key, string[] colors)
        {
            // SADD colors "red" "green" "blue"
            await _database.SetAddAsync(key, colors.ToRedisValueArray());
            return Ok();

            // Inspect stored data from redis-cli:
            // SMEMBERS colors
            // 1) "red"
            // 2) "green"
            // 3) "blue"
        }

        [HttpGet("members/{key}")]
        public async Task<IActionResult> Members(string key)
        {
            // SMEMBERS colors
            RedisValue[] result = await _database.SetMembersAsync(key);
            string[] colors = result.ToStringArray();
            return Ok(colors);
        }

        [HttpGet("isMember/{key}")]
        public async Task<IActionResult> IsMember(string key, string member)
        {
            // SISMEMBER colors green
            bool result = await _database.SetContainsAsync(key, member);
            return Ok(result);
        }

        [HttpPost("remove-member/{key}")]
        public async Task<IActionResult> RemoveMember(string key, string member)
        {
            // SREM colors red
            bool result = await _database.SetRemoveAsync(key, member);

            return Ok(result);
        }
    }
}
