using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace Redis.Controllers.StackExchange
{
    [ApiController]
    [Route("StackExchange/[controller]")]
    public class StreamsController : ControllerBase
    {
        private readonly IDatabase _database;

        private const string StreamKey = "fruits";
        private const string GroupName = "fruits-group";
        private const string Consumer1 = "consumer-1";

        public StreamsController(IConnectionMultiplexer connectionMultiplexer)
        {
            _database = connectionMultiplexer.GetDatabase();
        }

        [HttpPost("add")]
        public async Task<IActionResult> Add(string name = "Apple", string color = "red")
        {
            await EnsureInitialized();

            // XADD fruits * name Apple color red
            var id = await _database.StreamAddAsync(
                StreamKey,
                new NameValueEntry[]
                {
                    new("name", name),
                    new("color", color)
                });

            return Ok($"Added message: {id}");
        }

        /// <summary>
        /// Read fruit messages directly from stream, without a consumer group.
        /// </summary>
        [HttpGet("read")]
        public async Task<IActionResult> Read()
        {
            await EnsureInitialized();

            // XREAD COUNT 10 STREAMS fruits 0-0
            var entries = await _database.StreamReadAsync(
                StreamKey, "0-0", count: 10);  // "0-0" - read from the beginning of the stream ("TimeStamp_SequenceNumber")

            return Ok(ToFruitEntries(entries));
        }

        /// <summary>
        /// Read fruit messages directly from stream, without a consumer group.
        /// </summary>
        [HttpGet("range")]
        public async Task<IActionResult> Range()
        {
            await EnsureInitialized();

            // XRANGE fruits - +
            var entries = await _database.StreamRangeAsync(
                StreamKey, "-", "+");  // "-", "+" - from minimum existing id - to maximum existing id

            return Ok(ToFruitEntries(entries));
        }

        /// <summary>
        /// Simulate processing messages.
        /// </summary>
        [HttpPost("process")]
        public async Task<IActionResult> Process()
        {
            await EnsureInitialized();

            // XREADGROUP GROUP fruits-group consumer-1 COUNT 10 STREAMS fruits >
            var entries = await _database.StreamReadGroupAsync(
                StreamKey,
                GroupName,
                Consumer1, // Redis automatically creates a consumer when you first use it with XREADGROUP
                ">",   // ">" means "read only messages that where not delivered to any other consumer in this group"
                       // ("do not read delivered messages even if they are not acknowledged")
                count: 10);

            foreach (var entry in entries)
            {
                // XACK fruits fruits-group 1796907415000-0
                await _database.StreamAcknowledgeAsync(
                    StreamKey,
                    GroupName,
                    entry.Id);
            }

            return Ok($"Processed {entries.Length} messages");
        }

        [HttpGet("consumers")]
        public async Task<IActionResult> ConsumersInfo()
        {
            await EnsureInitialized();

            // XINFO CONSUMERS fruits fruits-group
            var consumers = await _database.StreamConsumerInfoAsync(StreamKey, GroupName);
            return Ok(consumers.Select(consumer => new
            {
                Name = consumer.Name.ToString(),
                consumer.PendingMessageCount,
                consumer.IdleTimeInMilliseconds
            }));
        }

        [HttpPost("re-populate")]
        public async Task<IActionResult> RePopulate()
        {
            await EnsureInitialized();
            await Populate(true);
            return Ok("Added more fruits to stream");
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> Clear()
        {
            var deleted = await _database.KeyDeleteAsync(StreamKey);
            return Ok(deleted);
        }


        private async Task EnsureInitialized()
        {
            await Populate();
            await CreateConsumerGroup();
        }

        private async Task CreateConsumerGroup()
        {
            // XINFO GROUPS fruits
            var groups = await _database.StreamGroupInfoAsync(StreamKey);
            var groupNames = groups
                .Select(group => group.Name.ToString())
                .ToHashSet(StringComparer.Ordinal);

            if (!groupNames.Contains(GroupName))
            {
                // XGROUP CREATE fruits fruits-group 0-0 MKSTREAM
                await _database.StreamCreateConsumerGroupAsync(
                    StreamKey,
                    GroupName,
                    "0-0",
                    createStream: true);
            }
        }

        private async Task Populate(bool force = false)
        {
            if (!force && await _database.KeyExistsAsync(StreamKey))
                return;

            NameValueEntry[][] fruits =
            {
                new[] { new NameValueEntry("name", "Apple"), new NameValueEntry("color", "red") },
                new[] { new NameValueEntry("name", "Banana"), new NameValueEntry("color", "yellow") },
                new[] { new NameValueEntry("name", "Orange"), new NameValueEntry("color", "orange") },
                new[] { new NameValueEntry("name", "Grape"), new NameValueEntry("color", "purple") },
                new[] { new NameValueEntry("name", "Watermelon"), new NameValueEntry("color", "green") }
            };

            foreach (var fruit in fruits)
                await _database.StreamAddAsync(StreamKey, fruit);
        }

        private static FruitStreamEntry[] ToFruitEntries(StreamEntry[] entries)
        {
            return entries.Select(entry => new FruitStreamEntry(
                entry.Id.ToString(),
                entry.Values.First(value => value.Name == "name").Value.ToString(),
                entry.Values.First(value => value.Name == "color").Value.ToString()
            )).ToArray();
        }

        private record FruitStreamEntry(string Id, string Name, string Color);
    }
}
