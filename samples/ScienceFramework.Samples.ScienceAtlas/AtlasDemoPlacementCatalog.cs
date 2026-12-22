using System;
using System.Collections.Generic;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 步骤 48 使用的显式演示坐标表。
    /// <para>
    /// 静态科学家数据的 places 当前为空，因此不能从数据推导历史位置。这里的位置只用于
    /// 展示地图、节点、时间轴与属性面板如何联动，不写回 JSON，也不冒充历史事实。
    /// 重叠城市做了轻微视觉偏移，避免节点完全遮住。
    /// </para>
    /// </summary>
    internal static class AtlasDemoPlacementCatalog
    {
        private static readonly Dictionary<string, AtlasDemoPlacement> ByIdentity;
        private static readonly Dictionary<string, AtlasDemoPlacement> ByName;

        /// <summary>初始化演示锚点表。</summary>
        static AtlasDemoPlacementCatalog()
        {
            ByIdentity = new Dictionary<string, AtlasDemoPlacement>(StringComparer.Ordinal);
            ByName = new Dictionary<string, AtlasDemoPlacement>(StringComparer.Ordinal);
            Add("label:牛顿", "牛顿", -0.4, 51.7);
            Add("id:sf:person:x094", "夫琅和费", 11.6, 48.1);
            Add("id:sf:person:x095", "基尔霍夫", 8.7, 49.4);
            Add("id:sf:person:x098", "巴耳末", 7.6, 47.6);
            Add("id:sf:person:x011", "普朗克", 13.0, 52.8);
            Add("id:sf:person:x003", "爱因斯坦", 13.8, 52.2);
            Add("id:sf:person:x001", "玻尔", 12.6, 55.7);
            Add("id:sf:person:x005", "薛定谔", 16.4, 48.2);
            Add("label:德谟克利特", "德谟克利特", 25.0, 40.9);
            Add("label:道尔顿", "道尔顿", -2.6, 53.8);
            Add("id:sf:person:x002", "卢瑟福", -1.8, 53.2);
            Add("label:路易斯", "路易斯", -122.3, 37.9);
            Add("id:sf:person:heitler-walter", "海特勒", 8.1, 47.6);
            Add("id:sf:person:london-fritz", "伦敦", 9.0, 47.1);
            Add("id:sf:person:x016", "洪特", 9.9, 51.5);
            Add("id:sf:person:pauling-linus", "鲍林", -118.1, 34.1);
            Add("id:sf:person:x018", "慕利肯", -87.6, 41.9);
        }

        /// <summary>
        /// 按稳定键查找，失败时尝试显示名称。
        /// </summary>
        internal static AtlasDemoPlacement Find(string identityKey, string displayName)
        {
            AtlasDemoPlacement? placement;
            if (ByIdentity.TryGetValue(identityKey, out placement))
            {
                return placement;
            }

            if (ByName.TryGetValue(displayName, out placement))
            {
                return placement;
            }

            throw new InvalidOperationException(
                "步骤 48 缺少演示锚点：" + identityKey + " / " + displayName);
        }

        /// <summary>添加一条锚点。</summary>
        private static void Add(string identityKey, string name, double longitude, double latitude)
        {
            AtlasDemoPlacement placement = new AtlasDemoPlacement(identityKey, name, longitude, latitude);
            ByIdentity.Add(identityKey, placement);
            ByName.Add(name, placement);
        }
    }
}
