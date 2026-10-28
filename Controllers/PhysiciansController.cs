using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Distributed;
using PhysicianAPI.Models;
using PhysicianAPI.Repositories;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace PhysicianAPI.Controllers
{
    [EnableRateLimiting("PhysicianPolicy")]
    [Route("api/[controller]")]
    [ApiController]
    public class PhysiciansController : ControllerBase
    {
        private readonly PhysicianRepository _repository;
        private readonly IDistributedCache _cache;
        private readonly ILogger<PhysiciansController> _logger;

        public PhysiciansController(PhysicianRepository repository, IDistributedCache cache, ILogger<PhysiciansController> logger)
        {
            _repository = repository;
            _cache = cache;
            _logger = logger;
        }

        [HttpGet("getallphysicians")]
        public async Task<ActionResult<IEnumerable<Physician>>> GetAll()
        {
            try
            {
                const string cacheKey = "Physicians:all";

                //1. check Redis cahceh first 
                var cachedData = await _cache.GetStringAsync(cacheKey);
                if (cachedData != null) 
                {
                    _logger.LogInformation(
                      "REDIS CACHE HIT: Data retrieved from Redis for key {CacheKey}",
                      cacheKey);
                    var cachedPhysicians = 
                        JsonSerializer.Deserialize<List<Physician>>(cachedData);

                    if (cachedPhysicians is not null)
                    {
                        _logger.LogInformation(
                            "Returning {Count} physicians from Redis",
                            cachedPhysicians.Count);

                        return Ok(cachedPhysicians);
                    }
                }

                //2. Cache miss: fetch data from SQL Server using Dapper 
                _logger.LogInformation(
                 "REDIS CACHE MISS: Fetching physicians from SQL Server using Dapper");

                var physicians = (await _repository.GetAllAsync()).ToList();

                _logger.LogInformation(
                "SQL SERVER: Retrieved {Count} physicians",
                physicians.Count);

                // 3.store the resul in for 5 min
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                };

                await _cache.SetStringAsync(
                        cacheKey,
                        JsonSerializer.Serialize(physicians),
                        cacheOptions
                    );

                _logger.LogInformation(
    "REDIS CACHE SET: Stored {Count} physicians under key {CacheKey}, expiration 5 minutes",
    physicians.Count,
    cacheKey);
                return Ok(physicians);
            }
            catch (Exception ex)
            {

                return Problem(
                    statusCode: 500,
                    title: "An error occurred while retrieving physicians.");
            }
        }

        [HttpPost("createphysicians")]
        public async Task<ActionResult<Physician>> CreatePhysicians(Physician physician)
        {
            try
            {
                var create = await _repository.CreateAsync(physician);

                await _cache.RemoveAsync("Physicians:all");
                _logger.LogInformation(
    "REDIS CACHE INVALIDATED: Physician list cache removed after create");
                return CreatedAtAction(
            nameof(GetById),
            new { id = create.Id },
            create);

            
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
       when (ex.Number == 2601 || ex.Number == 2627)
            {
                return Conflict(new
                {
                    message = "A physician with this email already exists."
                });
            }
            catch (Exception)
            {
                return Problem(
                    statusCode: 500,
                    title: "An error occurred while creating the physician.");
            }

       

        }


        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            string cacheKey = $"physician:{id}";

            _logger.LogInformation(
                "GET BY ID: Checking Redis for key {CacheKey}", cacheKey);

            // 1. Check Redis
            var cachedData = await _cache.GetStringAsync(cacheKey);

            if (cachedData is not null)
            {
                var cachedPhysician =
                    JsonSerializer.Deserialize<Physician>(cachedData);

                if (cachedPhysician is not null)
                {
                    _logger.LogInformation(
                        "REDIS CACHE HIT: Physician {Id} returned from Redis", id);

                    return Ok(cachedPhysician);
                }
            }

            // 2. Cache miss: query SQL Server using Dapper
            _logger.LogInformation(
                "REDIS CACHE MISS: Fetching physician {Id} from SQL Server", id);

            var physician = await _repository.GetByIdAsync(id);

            if (physician is null)
            {
                _logger.LogInformation("Physician {Id} not found", id);
                return NotFound();
            }

            // 3. Store the physician in Redis for five minutes
            var cacheOptions = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            };

            await _cache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(physician),
                cacheOptions);

            _logger.LogInformation(
                "REDIS CACHE SET: Physician {Id} cached for 5 minutes", id);

            return Ok(physician);
        }



        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
    int id, [FromBody] Physician physician)
        {
            if (id != physician.Id)
                return BadRequest(new { message = "Route ID and body ID must match." });

            try
            {
                var updated = await _repository.UpdateAsync(physician);

                if (!updated)
                    return NotFound(new { message = "Physician not found." });
                await _cache.RemoveAsync("Physicians:all");
                await _cache.RemoveAsync($"physician:{id}");

                _logger.LogInformation(
                    "REDIS CACHE INVALIDATED: Physician {Id} updated", id);
                return NoContent();
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
                when (ex.Number == 2601 || ex.Number == 2627)
            {
                return Conflict(new { message = "Email already exists." });
            }
            catch (Exception)
            {
                return Problem(statusCode: 500, title: "Error updating physician.");
            }
        }


        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await _repository.DeleteAsync(id);

                if (!deleted)
                    return NotFound(new { message = "Physician not found." });
                await _cache.RemoveAsync("Physicians:all");
                await _cache.RemoveAsync($"physician:{id}");

                _logger.LogInformation(
                    "REDIS CACHE INVALIDATED: Physician {Id} deleted", id);
                return NoContent();
            }
            catch (Exception)
            {
                return Problem(statusCode: 500, title: "Error deleting physician.");
            }
        }
    }
}
