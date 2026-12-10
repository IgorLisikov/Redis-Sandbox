# Redis Sanbox

## About this app

Redis learning project based on the concepts covered in Stephen Grider's course "Redis: The Complete Developer's Guide". Examples include usage of .NET's `IDistributedCache`, StackExchange.Redis and Redis Stack.

Topics covered:

1. **Redis Data Types** — String, Hash, Set, Sorted Set, List, HyperLogLog.
2. **Concurrency Control** — fix race condition by using atomic updates, Transactions with WATCH, Lua Scripts, and RedLock distributed locks.
3. **RediSearch** — redis module that provides full-text search, fuzzy-search, prefix-search.
4. **Redis Streams** — creating and reading from Streams using Consumer Groups.

## Setting up redis container

Run Redis Stack Server in a terminal:

```shell
docker run -d --name redis-stack-server -p 6379:6379 redis/redis-stack-server:latest
```

The Redis Stack Server image provides the Redis server and modules used by this project, including RediSearch. The app connects to Redis at `localhost:6379` by default.

To connect to your local Redis server and execute commands through the Redis CLI, run:

```shell
docker exec -it redis-stack-server redis-cli
```
