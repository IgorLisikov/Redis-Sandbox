using Microsoft.AspNetCore.Mvc;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using NRedisStack.Search.Literals.Enums;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    // RediSearch is a Redis module that provides indexing, querying, and search capabilities for Redis.
    // It allows to create indexes on data and perform complex queries.

    [Route("StackExchange/[controller]")]
    [ApiController]
    public class RediSearchController : ControllerBase
    {
        private readonly IDatabase _database;

        public RediSearchController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }

        /// <summary>
        /// Partial search - best results match; kind of like "contains word". "Fast" will match "Fast car".
        /// </summary>
        [HttpGet("text/byname")]
        public async Task<IActionResult> SearchByName(string name = "fast car")
        {
            await Populate();
            await CreateIndex("idx:cars");

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@name:(fast car)"
            var result = await ft.SearchAsync("idx:cars", new Query($"@name:({name})"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }

        /// <summary>
        /// Full Text Search - search by all indexed text fields (not tags!)
        /// </summary>
        [HttpGet("text/full")]
        public async Task<IActionResult> FullTextSearch(string input = "ford")
        {
            await Populate();
            await CreateIndex("idx:cars");

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@name:(ford)"
            var result = await ft.SearchAsync("idx:cars", new Query($"{input}"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }


        /// <summary>
        /// Fuzzy Search allows up to 3 charater mismatches ("Fast" -> "Just" = two mismatches)
        /// </summary>
        [HttpGet("text/fuzzy")]
        public async Task<IActionResult> FuzzySearch(string name = "Fast", int mismatches = 2)
        {
            await Populate();
            await CreateIndex("idx:cars");

            for(int i = 0; i < mismatches; i++)
            {
                name = $"%{name}%";
            }

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@name:(%%Fast%%)"
            var result = await ft.SearchAsync("idx:cars", new Query($"@name:({name})"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }

        /// <summary>
        /// Prefix Search: "fa*" matches "fast", "fact", "fantastic"... (Useful for autocomplete)
        /// </summary>
        [HttpGet("text/prefix")]
        public async Task<IActionResult> PrefixSearch(string name = "fa")
        {
            await Populate();
            await CreateIndex("idx:cars");

            name += "*";

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@name:(fa*)" 
            var result = await ft.SearchAsync("idx:cars", new Query($"@name:({name})"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }

        [HttpGet("numeric/byname")]
        public async Task<IActionResult> NumericSearchByName(int from = 1955, int to = 1980)
        {
            await Populate();
            await CreateIndex("idx:cars");

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@year:[1955 1980]"
            var result = await ft.SearchAsync("idx:cars", new Query($"@year:[{from} {to}]"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }

        /// <summary>
        /// Search by tag expects exact match: "blue" will not match "light blue".
        /// </summary>
        [HttpGet("tag/byname")]
        public async Task<IActionResult> TagSearchByName(string color = "light blue")
        {
            await Populate();
            await CreateIndex("idx:cars");

            var ft = _database.FT();

            // FT.SEARCH idx:cars "@color:{blue}"
            var result = await ft.SearchAsync("idx:cars", new Query($"@color:{{{color}}}"));
            var cars = result.Documents.Select(d => new CarDto(
                d["name"],
                d["make"],
                d["color"],
                int.Parse(d["year"])
            )).ToList();

            return Ok(cars);
        }

        private async Task Populate()
        {
            //await _database.KeyDeleteAsync("cars#a1");
            //await _database.KeyDeleteAsync("cars#a2");
            //await _database.KeyDeleteAsync("cars#a3");
            if (!await _database.KeyExistsAsync("cars#a1"))
            {
                // Create hash
                await _database.HashSetAsync("cars#a1", new HashEntry[]
                {
                     new("name", "Fast car"),
                     new("make", "BMW"),
                     new("color", "green"),
                     new("year", "1930")
                });
                await _database.HashSetAsync("cars#a2", new HashEntry[]
                {
                     new("name", "Just car"),
                     new("make", "Ford"),
                     new("color", "blue"),
                     new("year", "1960")
                });
                await _database.HashSetAsync("cars#a3", new HashEntry[]
                {
                     new("name", "Blue Ford"),
                     new("make", "Ford"),
                     new("color", "light blue"),
                     new("year", "1990")
                });
            }
        }

        private async Task CreateIndex(string indexName)
        {
            var ft = _database.FT();
            //ft.DropIndex(indexName, true);

            var indexes = await ft._ListAsync();
            bool exists = indexes.Any(index => (string)index == indexName);

            if (!exists)
            {
                await ft.CreateAsync(
                    indexName,
                    new FTCreateParams().On(IndexDataType.HASH).Prefix("cars#"),
                    new Schema() // use weights to prioritize certain fields over others in search results. This affects ordering of results. (See TF-IDF-based scoring algorithm)
                        .AddTextField("name", weight: 1.0)
                        .AddTextField("make", weight: 1.0)
                        .AddTagField("color")
                        .AddNumericField("year")
                );
            }
        }

        private record CarDto(string Name, string Make, string Category, int Year);
    }
}
