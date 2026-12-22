using System;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 事件参与者。entityId 缺失时使用 label 作为演示身份的来源。
    /// </summary>
    internal sealed class AtlasParticipant
    {
        private readonly string role;
        private readonly string entityId;
        private readonly string label;

        /// <summary>
        /// 创建参与者。
        /// </summary>
        /// <param name="role">数据中的角色代码。</param>
        /// <param name="entityId">关联实体 id；没有关联时为空串。</param>
        /// <param name="label">显示名称；可能为空串。</param>
        internal AtlasParticipant(string role, string entityId, string label)
        {
            if (role == null)
            {
                throw new ArgumentNullException(nameof(role));
            }

            if (entityId == null)
            {
                throw new ArgumentNullException(nameof(entityId));
            }

            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            this.role = role;
            this.entityId = entityId;
            this.label = label;
        }

        /// <summary>角色代码，例如 originator。</summary>
        internal string Role
        {
            get
            {
                return this.role;
            }
        }

        /// <summary>关联实体 id；没有关联时为空串。</summary>
        internal string EntityId
        {
            get
            {
                return this.entityId;
            }
        }

        /// <summary>数据中给出的显示名称。</summary>
        internal string Label
        {
            get
            {
                return this.label;
            }
        }

        /// <summary>
        /// 得到跨事件稳定的参与者键。有关联 id 时优先使用 id，否则退回到显示名称。
        /// </summary>
        internal string IdentityKey
        {
            get
            {
                if (string.IsNullOrWhiteSpace(this.entityId) == false)
                {
                    return "id:" + this.entityId;
                }

                return "label:" + this.label;
            }
        }
    }
}
