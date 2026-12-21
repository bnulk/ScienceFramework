using System;
using System.Diagnostics;
using System.Globalization;
using ScienceFramework.Data.Entities;
using ScienceFramework.Data.Store;

namespace ScienceFramework.Benchmarks.Data
{
    /// <summary>EntityStore 十万实体索引查询基准。</summary>
    internal static class Program
    {
        /// <summary>实体数量。</summary>
        private const int EntityCount = 100000;

        /// <summary>运行全部基准。</summary>
        /// <param name="args">当前不使用参数。</param>
        /// <returns>成功时为 0。</returns>
        private static int Main(string[] args)
        {
            Stopwatch buildWatch = Stopwatch.StartNew();
            EntityStore store = BuildStore();
            buildWatch.Stop();
            Console.WriteLine("EntityStore 100k build: " + FormatMilliseconds(buildWatch) + " ms");

            MeasureIdLookups(store, 100000);
            MeasureNameQueries(store, 10000);
            MeasureTagQueries(store, 1000);
            MeasureTypeQueries(store, 10);
            MeasureCombinedQueries(store, 100);
            return 0;
        }

        /// <summary>创建十万实体，两个类型、一百个标签组和一万个重复名称。</summary>
        private static EntityStore BuildStore()
        {
            EntityStore store = new EntityStore();
            for (int index = 0; index < EntityCount; index++)
            {
                string id = "entity-" + index.ToString("D6", CultureInfo.InvariantCulture);
                string name = "Entity-" + (index % 10000).ToString("D5", CultureInfo.InvariantCulture);
                string tag = "group-" + (index % 100).ToString("D3", CultureInfo.InvariantCulture);
                string typeId = index % 2 == 0 ? "material" : "experiment";
                Entity entity = new Entity(id, name);
                entity.AddTag(tag);
                store.Add(entity, typeId);
            }

            return store;
        }

        /// <summary>测量 Id 查询。</summary>
        private static void MeasureIdLookups(EntityStore store, int operationCount)
        {
            store.Get("entity-000000");
            Stopwatch watch = Stopwatch.StartNew();
            for (int index = 0; index < operationCount; index++)
            {
                int entityIndex = (index * 7919) % EntityCount;
                string id = "entity-" + entityIndex.ToString("D6", CultureInfo.InvariantCulture);
                EntityStoreItem item = store.Get(id);
                if (string.Equals(item.Entity.Id, id, StringComparison.Ordinal) == false)
                {
                    throw new InvalidOperationException("Id 查询结果错误。");
                }
            }

            watch.Stop();
            WriteResult("Id lookup", operationCount, watch);
        }

        /// <summary>测量名称索引查询。</summary>
        private static void MeasureNameQueries(EntityStore store, int operationCount)
        {
            store.FindByName("Entity-00042");
            Stopwatch watch = Stopwatch.StartNew();
            for (int index = 0; index < operationCount; index++)
            {
                int nameIndex = index % 10000;
                string name = "Entity-" + nameIndex.ToString("D5", CultureInfo.InvariantCulture);
                if (store.FindByName(name).Count != 10)
                {
                    throw new InvalidOperationException("名称查询结果错误。");
                }
            }

            watch.Stop();
            WriteResult("Name query (10 rows)", operationCount, watch);
        }

        /// <summary>测量标签索引查询。</summary>
        private static void MeasureTagQueries(EntityStore store, int operationCount)
        {
            store.FindByTag("group-042");
            Stopwatch watch = Stopwatch.StartNew();
            for (int index = 0; index < operationCount; index++)
            {
                if (store.FindByTag("group-042").Count != 1000)
                {
                    throw new InvalidOperationException("标签查询结果错误。");
                }
            }

            watch.Stop();
            WriteResult("Tag query (1,000 rows)", operationCount, watch);
        }

        /// <summary>测量类型索引查询。</summary>
        private static void MeasureTypeQueries(EntityStore store, int operationCount)
        {
            store.FindByType("material");
            Stopwatch watch = Stopwatch.StartNew();
            for (int index = 0; index < operationCount; index++)
            {
                if (store.FindByType("material").Count != 50000)
                {
                    throw new InvalidOperationException("类型查询结果错误。");
                }
            }

            watch.Stop();
            WriteResult("Type query (50,000 rows)", operationCount, watch);
        }

        /// <summary>测量类型与标签组合查询。</summary>
        private static void MeasureCombinedQueries(EntityStore store, int operationCount)
        {
            string[] tags = new string[] { "group-042" };
            EntityStoreQuery query = new EntityStoreQuery("material", null, tags);
            store.Query(query);
            Stopwatch watch = Stopwatch.StartNew();
            for (int index = 0; index < operationCount; index++)
            {
                if (store.Query(query).Count != 1000)
                {
                    throw new InvalidOperationException("组合查询结果错误。");
                }
            }

            watch.Stop();
            WriteResult("Type + Tag query (1,000 rows)", operationCount, watch);
        }

        /// <summary>输出单组结果。</summary>
        private static void WriteResult(string name, int operationCount, Stopwatch watch)
        {
            double microsecondsPerOperation = watch.Elapsed.TotalMilliseconds * 1000.0 / operationCount;
            Console.WriteLine(
                name + ": " + FormatMilliseconds(watch) + " ms total, " +
                microsecondsPerOperation.ToString("F3", CultureInfo.InvariantCulture) + " us/op");
        }

        /// <summary>格式化毫秒。</summary>
        private static string FormatMilliseconds(Stopwatch watch)
        {
            return watch.Elapsed.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture);
        }
    }
}
