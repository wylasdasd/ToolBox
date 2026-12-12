namespace WebBlazor.Shared.Services
{
    public interface IStorage
    {
        public Task SaveDataAsync<T>(string key, T data);

        public Task SaveDataAsync<T>(string key, T data, TimeSpan expiry);

        public Task<T> LoadDataAsync<T>(string key);

        public ValueTask RemoveItemAsync(string key);

        public ValueTask ClearAsync();

        public Task<bool> ContainKeyAsync(string key);
    }

    public interface IStorageNew : IStorage
    {
        public bool HasType<M>();
    }

    /// <summary>
    /// 在addSingle 里面用，范围仅限制在这个app 应用里面（f5 和 new tab 就不存在了） 也就是注入
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class SharedDataService<T, M> : IStorageNew where T : StorageItem<M>
    {
        private TimeSpan exp;
        public IDictionary<string, T> storage { get; set; } = new Dictionary<string, T>();

        public SharedDataService(IDictionary<string, T> st = null, int expirySeconds = 60 * 60)
        {
            if (st != null)
                storage = st;
            exp = TimeSpan.FromSeconds(expirySeconds);
        }

        public async ValueTask ClearAsync()
        {
            storage.Clear();
        }

        public async Task<bool> ContainKeyAsync(string key)
        {
            return storage.Any(it => it.Key == key);
        }

        public bool HasType<M>()
        {
            if (storage == null)
            {
                return false;
            }
            foreach (var item in storage)
                if (item is T)
                {
                    return true;
                }
            return false;
        }

        public async Task<M?> LoadDataAsync<M>(string key)
        {
            StorageItem<M>? storedItem;

            if (storage.ContainsKey(key))
            {
                storedItem = storage[key] as StorageItem<M>;
            }
            else
                return default;

            if (storedItem.ExpiryTime <= DateTimeOffset.UtcNow)
            {
                await this.RemoveItemAsync(key);
                return default;
            }

            return storedItem.Value; // 返回未过期的数据
        }

        public async ValueTask RemoveItemAsync(string key)
        {
            storage.Remove(key);
        }

        public async Task SaveDataAsync<M>(string key, M data)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(exp);
            StorageItem<M> itemToStore = new StorageItem<M>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            if (!storage.ContainsKey(key))
                storage.Add(key, itemToStore as T);
            else
                storage[key] = itemToStore as T;
        }

        public async Task SaveDataAsync<M>(string key, M data, TimeSpan expiry)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(expiry); // 计算过期时间
            StorageItem<M> itemToStore = new StorageItem<M>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            if (!storage.ContainsKey(key))
                storage.Add(key, itemToStore as T);
            else
                storage[key] = itemToStore as T;
        }

        public bool ContainKeyAndNoExpiry<T>(string key, ref T value)
        {
            if (storage.Any(it => it.Key == key))
            {
                var storedItem = storage[key] as StorageItem<T>;
                if (storedItem.ExpiryTime <= DateTimeOffset.UtcNow)
                {
                    storage.Remove(key);
                    return false;
                }
                else
                {
                    value = storedItem.Value;
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// 标签在内容就在（标签关闭就不在了，f5 还在）
    /// </summary>
    public class StorageSession : IStorage
    {
        private Blazored.SessionStorage.ISessionStorageService storage;
        private TimeSpan exp;

        public StorageSession(Blazored.SessionStorage.ISessionStorageService st, int expirySeconds = 60 * 60)
        {
            storage = st;
            exp = TimeSpan.FromSeconds(expirySeconds);
        }

        public async Task SaveDataAsync<T>(string key, T data)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(exp); // 计算过期时间
            StorageItem<T> itemToStore = new StorageItem<T>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            await storage.SetItemAsync<StorageItem<T>>(key, itemToStore);
        }

        public async Task SaveDataAsync<T>(string key, T data, TimeSpan expiry)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(expiry); // 计算过期时间
            StorageItem<T> itemToStore = new StorageItem<T>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            await storage.SetItemAsync<StorageItem<T>>(key, itemToStore);
        }

        public async Task<T?> LoadDataAsync<T>(string key)
        {
            var storedItem = await storage.GetItemAsync<StorageItem<T>>(key);

            if (storedItem == null)
            {
                return default; // 没有找到数据
            }

            if (storedItem.ExpiryTime <= DateTimeOffset.UtcNow)
            {
                // 数据已过期，移除它并返回默认值
                await storage.RemoveItemAsync(key);

                return default;
            }

            return storedItem.Value; // 返回未过期的数据
        }

        public async Task<bool> ContainKeyAsync(string key)
        {
            return await storage.ContainKeyAsync(key);
        }

        public async ValueTask RemoveItemAsync(string key)
        {
            await storage.RemoveItemAsync(key);
        }

        public async ValueTask ClearAsync()
        {
            await storage.ClearAsync();
        }
    }

    /// <summary>
    /// 本地存储，所有标签都可以拿
    /// </summary>
    public class StorageLocal : IStorage
    {
        private Blazored.LocalStorage.ILocalStorageService storage;
        private TimeSpan exp;

        public StorageLocal(Blazored.LocalStorage.ILocalStorageService st, int expirySeconds = 60 * 60)
        {
            storage = st;
            exp = TimeSpan.FromSeconds(expirySeconds);
        }

        public async Task SaveDataAsync<T>(string key, T data)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(exp); // 计算过期时间
            StorageItem<T> itemToStore = new StorageItem<T>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            await storage.SetItemAsync<StorageItem<T>>(key, itemToStore);
        }

        public async Task SaveDataAsync<T>(string key, T data, TimeSpan expiry)
        {
            var expiryTime = DateTimeOffset.UtcNow.Add(expiry); // 计算过期时间
            StorageItem<T> itemToStore = new StorageItem<T>
            {
                Value = data,
                ExpiryTime = expiryTime
            };
            await storage.SetItemAsync<StorageItem<T>>(key, itemToStore);
        }

        public async Task<T?> LoadDataAsync<T>(string key)
        {
            var storedItem = await storage.GetItemAsync<StorageItem<T>>(key);
            if (storedItem == null)
            {
                return default; // 没有找到数据
            }

            if (storedItem.ExpiryTime <= DateTimeOffset.UtcNow)
            {
                // 数据已过期，移除它并返回默认值
                await storage.RemoveItemAsync(key);

                return default;
            }

            return storedItem.Value; // 返回未过期的数据
        }

        public async ValueTask RemoveItemAsync(string key)
        {
            await storage.RemoveItemAsync(key);
        }

        public async ValueTask ClearAsync()
        {
            await storage.ClearAsync();
        }

        public async Task<bool> ContainKeyAsync(string key)
        {
            return await storage.ContainKeyAsync(key);
        }
    }

    public class StorageItem<T> : SvaeValue<T>
    {
        public DateTimeOffset ExpiryTime { get; set; } // 过期时间
    }

    public abstract class SvaeValue<T>
    {
        public T Value { get; set; } // 存储的实际数据
    }

    //public class NewStorage<T> where T : IStorage
    //{
    //    public IStorage GetInstance()
    //    {
    //        return default(T);
    //    }

    //}
}