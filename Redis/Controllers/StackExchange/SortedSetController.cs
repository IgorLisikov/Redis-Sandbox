using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class SortedSetController : ControllerBase
    {
        // Sorted set in redis is similar to Dictionary<double, string>. It is like Set in redis but every member has a Score.
        private readonly IDatabase _database;

        public SortedSetController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpPost("add/{key}")]
        public async Task<IActionResult> Add(string key, string value, double score)
        {
            // ZADD products 45 monitor
            await _database.SortedSetAddAsync(key, value, score);
            return Ok();

            // Inspect stored data from redis-cli:
            // ZRANGE products 0 5 WITHSCORES
            // 1) "monitor"
            // 2) "45"
        }

        /// <summary>
        /// Returns range of products by position.
        /// Examples:
        /// "top 3" - start=0, stop=2.
        /// "all"   - start=0, stop=-1.
        /// </summary>
        [HttpGet("range/byPosition/{key}")]
        public async Task<IActionResult> RangeByPosition(string key, long start, long stop)
        {
            // ZRANGE products 0 5 WITHSCORES
            SortedSetEntry[] result = await _database.SortedSetRangeByRankWithScoresAsync(key, start, stop);

            var response = result.Select(x => new
            {
                Member = x.Element.ToString(),
                Score = x.Score
            });

            return Ok(response);
        }

        [HttpGet("range/byScore/{key}")]
        public async Task<IActionResult> RangeByScore(string key, double start, double stop)
        {
            // ZRANGE products 0 5 BYSCORE WITHSCORES
            SortedSetEntry[] result = await _database.SortedSetRangeByScoreWithScoresAsync(key, start, stop);

            var response = result.Select(x => new
            {
                Member = x.Element.ToString(),
                Score = x.Score
            });

            return Ok(response);
        }

        [HttpPost("score/{key}")]
        public async Task<IActionResult> Score(string key, string member)
        {
            // ZSCORE products monitor
            double? score = await _database.SortedSetScoreAsync(key, member);
            return Ok(score);
        }

        [HttpPost("remove-member/{key}")]
        public async Task<IActionResult> RemoveMember(string key, string member)
        {
            // ZREM products monitor
            bool result = await _database.SortedSetRemoveAsync(key, member);

            return Ok(result);
        }
    }
}
