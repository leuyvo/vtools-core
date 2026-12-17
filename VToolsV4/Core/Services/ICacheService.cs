// Project: vtools-core
// Component: Caching
// Purpose: Defines and implements an in-memory cache with entry invalidation.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace VToolsV4.Core.Services
{
    public interface ICacheService
    {
        Task<TData?> GetOrSet<TData>(string key, Func<Task<TData>> func);
        TData? GetOrSet<TData>(string key, Func<TData> func);
        void Set<TData>(string key, TData data);
        TData? Get<TData>(string key);
        void Invalidate(string key);
        void Clear();
    }

    public sealed class CacheService : ICacheService
    {
        private readonly Dictionary<string, object?> Cache = [];

        public void Clear()
        {
            Cache.Clear();
        }

        public TData? GetOrSet<TData>(string key, Func<TData> func)
        {
            if (Cache.TryGetValue(key, out var cachedData))
            {
                return (TData?)cachedData;
            }
            else
            {
                var data = func();
                Cache[key] = data;
                return data;
            }
        }

        public async Task<TData?> GetOrSet<TData>(string key, Func<Task<TData>> func)
        {
            if (Cache.TryGetValue(key, out var cachedData))
            {
                return (TData?)cachedData;
            }
            else
            {
                var data = await func();
                Cache[key] = data;
                return data;
            }
        }

        public void Invalidate(string key)
        {
            Cache.Remove(key);
        }

        public void Set<TData>(string key, TData data)
        {
            Cache[key] = data;
        }

        public TData? Get<TData>(string key)
        {
            if (Cache.TryGetValue(key, out var cachedData))
            {
                return (TData?)cachedData;
            }
            else
            {
                return default;
            }
        }
    }
}
