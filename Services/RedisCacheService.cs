using StackExchange.Redis;
using System.Text.Json;

namespace MsisdnSearchApi.Services
{
    public class RedisCacheService : ICacheService
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _database;
        private readonly ILogger<RedisCacheService> _logger;
        private readonly IServer _server;

        public RedisCacheService(IConfiguration configuration, ILogger<RedisCacheService> logger)
        {
            _logger = logger;
            var connectionString = configuration.GetSection("Redis:Connection").Value
                ?? throw new InvalidOperationException("Redis connection string not configured");

            _redis = ConnectionMultiplexer.Connect(connectionString);
            _database = _redis.GetDatabase();
            _server = _redis.GetServer(_redis.GetEndPoints().First());
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var value = await _database.StringGetAsync(key);

                if (value.IsNullOrEmpty)
                {
                    return default;
                }

                return JsonSerializer.Deserialize<T>(value!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting cache key: {key}");
                return default;
            }
        }

        public async Task<bool> SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            try
            {
                var serializedValue = JsonSerializer.Serialize(value);

                if (expiration.HasValue)
                {
                    return await _database.StringSetAsync(key, serializedValue, expiration.Value);
                }
                else
                {
                    return await _database.StringSetAsync(key, serializedValue);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error setting cache key: {key}");
                return false;
            }
        }

        public async Task<bool> RemoveAsync(string key)
        {
            try
            {
                return await _database.KeyDeleteAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing cache key: {key}");
                return false;
            }
        }

        public async Task<bool> ExistsAsync(string key)
        {
            try
            {
                return await _database.KeyExistsAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error checking cache key: {key}");
                return false;
            }
        }

        public async Task RemoveByPrefixAsync(string prefix)
        {
            try
            {
                var keys = _server.Keys(pattern: $"{prefix}*").ToArray();

                if (keys.Length > 0)
                {
                    await _database.KeyDeleteAsync(keys);
                }

                _logger.LogInformation($"Removed {keys.Length} cache keys with prefix: {prefix}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing cache keys with prefix: {prefix}");
            }
        }
    }
}