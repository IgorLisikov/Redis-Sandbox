using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Redis.Model;
using System.Text.Json;

namespace Redis.Controllers.IDistributed
{
    [Route("IDistributed/[controller]")]
    [ApiController]
    public class ComplexTypesController : ControllerBase
    {
        private readonly IDistributedCache _distCache;

        public ComplexTypesController(IDistributedCache distCache)
        {
            _distCache = distCache;
        }

        [HttpPost("setJson/{key}")]
        public async Task<IActionResult> SetJson(string key, Company value)
        {
            string json = JsonSerializer.Serialize(value);
            await _distCache.SetStringAsync(key, json);  // stores data as Hash in redis (Redis stores data as bytes internally)
            return Ok();

            // Inspect stored data from redis-cli:
            // HGETALL RedisApp:company
            // 1) "absexp"
            // 2) "-1"           No absolute expiration timestamp
            // 3) "sldexp"
            // 4) "-1"           No sliding expiration configured
            // 5) "data"
            // 6) "{\"Name\":\"NewCompany\",\"EmployeeCount\":2,\"IsActive\":true,\"FoundedDate\":\"2026-10-24T11:02:52.27Z\"}"
        }

        [HttpGet("getJson/{key}")]
        public async Task<IActionResult> GetJson(string key)
        {
            string json = await _distCache.GetStringAsync(key);   // reads from that hash from the "data" key
            var value = JsonSerializer.Deserialize<Company>(json);
            return Ok(value);

            // same as HGET from redis-cli:
            // HGET RedisApp:company data
            // "{\"Name\":\"NewCompany\",\"EmployeeCount\":3,\"IsActive\":true,\"FoundedDate\":\"2026-10-24T14:09:36.908658+03:00\"}"
        }

        [HttpPost("setBytes/{key}")]
        public async Task<IActionResult> SetBytes(string key, Company value)
        {
            // for complex objects, serialization to JSON is required before converting to byte array:
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
            // same as:
            // string json = JsonSerializer.Serialize(value);
            // byte[] bytes = Encoding.UTF8.GetBytes(json);

            await _distCache.SetAsync(key, bytes);    // stores data as Hash in redis
            return Ok();

            // "company" object converted to bytes still looks like JSON string ("blue") when queried from redis-cli:
            // HGET RedisApp:company data
            // "{\"Name\":\"NewCompany\",\"EmployeeCount\":3,\"IsActive\":true,\"FoundedDate\":\"2026-10-24T14:09:36.908658+03:00\"}"
        }

        [HttpGet("getBytes/{key}")]
        public async Task<IActionResult> GetBytes(string key)
        {
            byte[] bytes = await _distCache.GetAsync(key);
            var company = JsonSerializer.Deserialize<Company>(bytes);
            return Ok(company);
        }

        [HttpDelete("remove/{key}")]
        public async Task<IActionResult> Remove(string key)
        {
            await _distCache.RemoveAsync(key);
            return NoContent();
        }
    }
}
