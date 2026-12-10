using Microsoft.AspNetCore.Mvc;
using RedLockNet.SERedis;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    // Ways of handling concurrency:
    // 1. Atomic update (HINCRBY) / Set if not exists (HSETNX)
    // 2. Transaction with WATCH
    // 3. Lua scripts
    // 4. RedLock distributed lock

    [Route("StackExchange/[controller]")]
    [ApiController]
    public class ConcurrencyController : ControllerBase
    {
        private readonly IDatabase _database;
        private readonly RedLockFactory _redLockFactory;

        public ConcurrencyController(IConnectionMultiplexer connectionMultiplexer, RedLockFactory redLockFactory)
        {
            _database = connectionMultiplexer.GetDatabase();
            _redLockFactory = redLockFactory;
        }

        /// <summary>
        /// Two updates run in parallel and one of them gets lost because of race condition
        /// </summary>
        /// <returns></returns>
        [HttpPost("increment/raceCondition")]
        public async Task<IActionResult> IncrementRaceCondition()
        {
            await Populate();
            // HGET car1 count
            RedisValue redisValue = await _database.HashGetAsync("car1", "count");
            if (redisValue.IsNull)
                return NotFound();
            int beforeIncrement = (int)redisValue;

            Task<bool> firstIncrement = IncrementRaceAsync();
            Task<bool> secondIncrement = IncrementRaceAsync();

            bool[] incrementResults = await Task.WhenAll(firstIncrement, secondIncrement);
            if (incrementResults.Any(success => !success))
                return NotFound();

            // HGET car1 count
            redisValue = await _database.HashGetAsync("car1", "count");
            if (redisValue.IsNull)
                return NotFound();
            int afterIncrement = (int)redisValue;

            return Ok(new 
            {
                BeforeIncrement = beforeIncrement,
                AfterIncrement = afterIncrement
            });
        }

        /// <summary>
        /// HINCRBY is used for atomic update to avoid race condition
        /// </summary>
        /// <returns></returns>
        [HttpPost("increment/atomic")]
        public async Task<IActionResult> IncrementAtomic()
        {
            await Populate();
            // HGET car1 count
            RedisValue redisValue = await _database.HashGetAsync("car1", "count");
            if (redisValue.IsNull)
                return NotFound();
            int beforeIncrement = (int)redisValue;

            await Task.WhenAll(IncrementAtomicAsync(), IncrementAtomicAsync());

            // HGET car1 count
            redisValue = await _database.HashGetAsync("car1", "count");
            if (redisValue.IsNull)
                return NotFound();
            int afterIncrement = (int)redisValue;

            return Ok(new
            {
                BeforeIncrement = beforeIncrement,
                AfterIncrement = afterIncrement
            });
        }

        /// <summary>
        /// HSETNX is used to set the property only if it is not already exists to avoid unwanted overwrites
        /// </summary>
        /// <returns></returns>
        [HttpPost("set")]
        public async Task<IActionResult> SetIfNotExists()
        {
            await Populate();
            // HGET car1 color
            RedisValue redisValue = await _database.HashGetAsync("car1", "color");
            string before = redisValue.IsNull ? "" : redisValue.ToString();

            await Task.WhenAll(SetIfNotExistsAsync("green"), SetIfNotExistsAsync("red"));

            // HGET car1 color
            redisValue = await _database.HashGetAsync("car1", "color");
            if (redisValue.IsNull)
                return NotFound();
            string after = redisValue.ToString();

            return Ok(new
            {
                Before = before,
                After = after
            });
        }

        /// <summary>
        /// C# way of using redis transaction MULTI EXEC with WATCH command
        /// </summary>
        /// <returns></returns>
        [HttpPost("transaction")]
        public async Task<IActionResult> Transaction()
        {
            await Populate();
            string key = "car1";

            // HGET car1 color
            RedisValue redisValue = await _database.HashGetAsync(key, "count");
            if (redisValue.IsNull)
                return NotFound();
            int before = (int)redisValue;

            // Create transaction
            var transaction = _database.CreateTransaction();

            // WATCH count (kind of)
            transaction.AddCondition(
                Condition.HashEqual(key, "count", before));

            // MULTI
            var task1 = transaction.HashSetAsync(key, "count", before+1);
            var task2 = transaction.HashSetAsync(key, "year", "1940");

            // EXEC
            bool success = await transaction.ExecuteAsync();

            bool? result1 = null;
            bool? result2 = null;
            if (success)
            {
                result1 = await task1;
                result2 = await task2;
            }

            // HGET car1 color
            redisValue = await _database.HashGetAsync(key, "count");
            if (redisValue.IsNull)
                return NotFound();
            int after = (int)redisValue;

            return Ok(new
            {
                Before = before,
                After = after,
                Result1 = result1,
                Result2 = result2
            });
        }

        [HttpPost("luascripts/simple-script")]
        public async Task<IActionResult> Simplescript(int expected, int newValue)
        {
            await Populate();
            string key = "car1";

            // define Lua script to increment count only if it is equal to 1
            string script = @"
                local count = redis.call('HGET', KEYS[1], 'count')

                if count == ARGV[1] then
                    redis.call('HSET', KEYS[1], 'count', ARGV[2])
                    return 1
                end

                return 0
            ";

            var result = await _database.ScriptEvaluateAsync(
                script,
                new RedisKey[] { key },
                new RedisValue[] { expected.ToString(), newValue.ToString() }
            );

            bool success = (int)result == 1;
            return Ok(success);
        }

        [HttpPost("luascripts/cached-script")]
        public async Task<IActionResult> CachedScript(int expected, int newValue)
        {
            await Populate();
            string key = "car1";

            // call cached Lua script
            var result = await _database.ScriptEvaluateAsync(
                UpdateCountScript,
                new
                {
                    key = (RedisKey)key,
                    expected = (RedisValue)expected,
                    newValue = (RedisValue)newValue
                });

            bool success = (int)result == 1;
            return Ok(success);
        }

        private static readonly LuaScript UpdateCountScript = LuaScript.Prepare(@"
            local count = redis.call('HGET', @key, 'count')

            if count == @expected then
                redis.call('HSET', @key, 'count', @newValue)
                return 1
            end

            return 0
        ");

        [HttpPost("distributed/redlock")]
        public async Task<IActionResult> DistributedLock(int expected, int newValue)
        {
            await Populate();
            string key = "car1";

            // 1. Acquire distributed lock
            await using var redLock = await _redLockFactory.CreateLockAsync(
                resource: $"lock:{key}",
                expiryTime: TimeSpan.FromSeconds(30),
                waitTime: TimeSpan.FromSeconds(5),
                retryTime: TimeSpan.FromMilliseconds(200));
           
            if (!redLock.IsAcquired)
                return Conflict("Could not acquire lock");

            // 2. Read current count
            RedisValue currentValue = await _database.HashGetAsync(key, "count");

            // 3. Compare
            if (currentValue.IsNull || (int)currentValue != expected)
                return Ok(false);

            // 4. Update
            await _database.HashSetAsync(key, "count", newValue);

            // 5. Lock automatically released here (await using)

            return Ok(true);
        }

        private async Task Populate()
        {
            const string key = "car1";

            if (!await _database.KeyExistsAsync(key))
            {
                // Create hash
                await _database.HashSetAsync(key, new HashEntry[]
                {
                     new("name", "Car1"),
                     new("year", "1930"),
                     new("count", "1")
                });
            }
        }

        private async Task<bool> IncrementRaceAsync()
        {
            // HGET car1 count
            RedisValue redisValue = await _database.HashGetAsync("car1", "count");
            if (redisValue.IsNull)
                return false;

            int count = (int)redisValue;
            int newCount = count + 1;

            // HSET car1 count newCount
            await _database.HashSetAsync("car1", new HashEntry[]
            {
                new("count", newCount)
            });
            return true;
        }

        /// <summary>
        /// HINCRBY car1 count 1
        /// </summary>
        private Task<long> IncrementAtomicAsync() =>
            _database.HashIncrementAsync("car1", "count", 1);

        /// <summary>
        /// HSETNX car1 color "value"
        /// </summary>
        private Task<bool> SetIfNotExistsAsync(string color) =>
            _database.HashSetAsync("car1", "color", color, When.NotExists);
    }
}
