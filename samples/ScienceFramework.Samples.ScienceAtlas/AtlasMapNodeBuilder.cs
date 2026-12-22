using System;
using System.Collections.Generic;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// 从事件参与者构建地图节点。
    /// </summary>
    internal static class AtlasMapNodeBuilder
    {
        /// <summary>
        /// 遍历全部事件参与者，合并同一参与者的多个事件。
        /// </summary>
        internal static List<AtlasMapNode> Build(AtlasCatalog catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            List<AtlasMapNode> nodes = new List<AtlasMapNode>(24);
            Dictionary<string, AtlasMapNode> byIdentity = new Dictionary<string, AtlasMapNode>(StringComparer.Ordinal);
            for (int eventIndex = 0; eventIndex < catalog.Events.Count; eventIndex++)
            {
                AtlasEvent atlasEvent = catalog.Events[eventIndex];
                for (int participantIndex = 0; participantIndex < atlasEvent.Participants.Count; participantIndex++)
                {
                    AtlasParticipant participant = atlasEvent.Participants[participantIndex];
                    AtlasMapNode? node;
                    if (byIdentity.TryGetValue(participant.IdentityKey, out node) == false)
                    {
                        AtlasPerson? person = null;
                        if (string.IsNullOrWhiteSpace(participant.EntityId) == false)
                        {
                            person = catalog.FindPerson(participant.EntityId);
                        }

                        string name = participant.Label;
                        string archiveNumber = "—";
                        string personId = string.Empty;
                        if (person != null)
                        {
                            name = person.Name;
                            archiveNumber = person.ArchiveNumber;
                            personId = person.Id;
                        }

                        if (string.IsNullOrWhiteSpace(name))
                        {
                            throw new InvalidOperationException("事件参与者既没有 entityId 也没有 label：" + atlasEvent.Id);
                        }

                        AtlasDemoPlacement placement = AtlasDemoPlacementCatalog.Find(participant.IdentityKey, name);
                        node = new AtlasMapNode(
                            participant.IdentityKey,
                            personId,
                            name,
                            archiveNumber,
                            placement.Longitude,
                            placement.Latitude);
                        byIdentity.Add(participant.IdentityKey, node);
                        nodes.Add(node);
                    }

                    node.AddEventId(atlasEvent.Id);
                }
            }

            return nodes;
        }
    }
}
