using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [Route("StackExchange/[controller]")]
    [ApiController]
    public class SortController : ControllerBase
    {
        private readonly IDatabase _database;

        public SortController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }


        [HttpGet("simple-sort")]
        public async Task<IActionResult> SimpleSort(long skip = 0, long take = 2)
        {
            // SORT books:likes ALPHA LIMIT 0 2
            await Populate();

            var result = await _database.SortAsync(
                "books:likes",
                order: Order.Ascending,
                sortType: SortType.Alphabetic,
                skip: skip,
                take: take
            );

            string[] array = result.ToStringArray();
            return Ok(array);
            // ["bad", "good"]
        }


        [HttpGet("complex-sort")]
        public async Task<IActionResult> ComplexSort()
        {
            // SORT books:likes BY books:*->year LIMIT 0 3
            // step#1: extract all members from sorted set books:likes ("bad", "ok", "good")
            // step#2: take each member that was extracted on step#1 and insert it in place of * ("books:bad", "books:ok", "books:good")
            // step#3: take each name "books:*" produced on step#2 and if the name points to a hash - retreive the "year" field from that hash (1950, 1930, 1940)
            // step#4: combine each member of sorted set from step#1 with "years" from step#3 ("bad" 1930, "ok" 1940, "good" 1950)
            // step#5: sort the result of step#4 by "year" field.
            // step#6: return the result of step#5 but only set members - "year" field is not retuned ("bad", "ok", "good")
            await Populate();

            var result = await _database.SortAsync(
                "books:likes",
                by: "books:*->year",
                order: Order.Ascending,
                sortType: SortType.Numeric,
                skip: 0,
                take: 3
            );

            string[] array = result.ToStringArray();
            return Ok(array);
            // ["bad", "ok", "good"]
        }

        [HttpGet("kind-of-join")]
        public async Task<IActionResult> KindOfJoin()
        {
            // SORT books:likes BY books:*->year GET books:*->title LIMIT 0 3
            // step#1: extract all members from sorted set books:likes ("bad", "ok", "good")
            // step#2: take each member that was extracted on step#1 and insert it in place of * ("books:bad", "books:ok", "books:good")
            // step#3: take each name "books:*" produced on step#2 and if the name points to a hash - retreive the "year" field from that hash (1950, 1930, 1940)
            // step#4: combine each member of sorted set from step#1 with "years" from step#3 ("bad" 1930, "ok" 1940, "good" 1950)
            // step#5: take each name "books:*" produced on step#2 and if the name points to a hash - retreive the "title" field from that hash ("Bad Book", "OK Book", "Good Book")
            // step#6: add to combination of member-year from step#4 the "titles" from step#5 ("bad" 1930 "Bad Book", "ok" 1940 "OK Book", "good" 1950 "Good Book")
            // step#7: sort the result of step#5 by "year" field.
            // step#8: return the result of step#6 but only the "title" field - set member and "year" field are not retuned ("Bad Book", "OK Book", "Good Book")

            await Populate();

            var result = await _database.SortAsync(
                "books:likes",
                by: "books:*->year",
                get: new RedisValue[] { "books:*->title" },
                order: Order.Ascending,
                sortType: SortType.Numeric,
                skip: 0,
                take: 3
            );

            string[] array = result.ToStringArray();
            return Ok(array);
            // ["Bad Book", "OK Book", "Good Book"]
        }


        private async Task Populate()
        {
            const string sortedSetKey = "books:likes";

            if (!await _database.KeyExistsAsync(sortedSetKey))
            {
                // Create sorted set
                await _database.SortedSetAddAsync(sortedSetKey, new[]
                {
                    new SortedSetEntry("bad", 0),
                    new SortedSetEntry("ok", 40),
                    new SortedSetEntry("good", 999)
                });

                // Create hashes
                await _database.HashSetAsync("books:bad", new HashEntry[]
                {
                     new("title", "Bad Book"),
                     new("year", "1930")
                });

                await _database.HashSetAsync("books:ok", new HashEntry[]
                {
                     new("title", "OK Book"),
                     new("year", "1940")
                });

                await _database.HashSetAsync("books:good", new HashEntry[]
                {
                     new("title", "Good Book"),
                     new("year", "1950")
                });
            }
        }
    }
}
