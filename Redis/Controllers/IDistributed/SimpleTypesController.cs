using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using System.Text;

namespace Redis.Controllers.IDistributed
{
    [Route("IDistributed/[controller]")]
    [ApiController]
    public class SimpleTypesController : ControllerBase
    {
        private readonly IDistributedCache _distCache;

        public SimpleTypesController(IDistributedCache distCache)
        {
            _distCache = distCache;
        }


        [HttpPost("setString/{key}")]
        public async Task<IActionResult> SetString(string key, string value)
        {
            await _distCache.SetStringAsync(key, value);  // stores data as Hash in redis (Redis stores data as bytes internally)
            return Ok();

            // Inspect stored data from redis-cli:
            // HGETALL RedisApp:color
            // 1) "absexp"
            // 2) "-1"           No absolute expiration timestamp
            // 3) "sldexp"
            // 4) "-1"           No sliding expiration configured
            // 5) "data"
            // 6) "blue"         Your actual cached value stored under key "data"
        }

        [HttpGet("getString/{key}")]
        public async Task<IActionResult> GetString(string key)
        {
            string value = await _distCache.GetStringAsync(key);   // reads from that hash from the "data" key
            return Ok(value);

            // same as HGET from redis-cli:
            // HGET RedisApp:color data
            // "blue"
        }

        [HttpPost("setBytes/{key}")]
        public async Task<IActionResult> SetBytes(string key, string value)
        {
            // for strings serialization to JSON is not needed - Encoding.UTF8.GetBytes() is sufficient:
            byte[] bytes = Encoding.UTF8.GetBytes(value);   
            await _distCache.SetAsync(key, bytes);    // stores data as Hash in redis
            return Ok();

            // value "blue" converted to bytes still looks like string ("blue") when queried from redis-cli:
            // HGET RedisApp:color data
            // "blue"
        }

        [HttpGet("getSerialized/{key}")]
        public async Task<IActionResult> GetBytes(string key)
        {
            byte[] bytes = await _distCache.GetAsync(key);
            string result = Encoding.UTF8.GetString(bytes);
            return Ok(result);
        }

        [HttpDelete("remove/{key}")]
        public async Task<IActionResult> Remove(string key)
        {
            await _distCache.RemoveAsync(key);
            return NoContent();
        }
    }
}
