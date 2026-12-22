# ScienceAtlas 数据格式 v1

本目录保存 v1 结构定义和首批可溯源数据。数据以事件为第一实体，科学家与机构作为事件参与者；同时保留科学家档案视图。

## 文件

| 文件 | 内容 |
| --- | --- |
| `schemas/common.schema.json` | 共用值类型：Id、LocalizedText、TimeInterval、ArchiveRecord、AffiliationRecord、EventParticipant、引用列表 |
| `schemas/scientist.schema.json` | 科学家 |
| `schemas/org.schema.json` | 机构（大学、研究所、学会、学院、公司） |
| `schemas/place.schema.json` | 地点（含坐标与历史名称时段） |
| `schemas/event.schema.json` | 事件事实与参与者 |
| `schemas/event_edge.schema.json` | 事件之间的先后、影响、启用和依赖边 |
| `schemas/narrative.schema.json` | 叙事主题和展示线程 |
| `schemas/relation.schema.json` | 人物/机构之间的关系边 |
| `schemas/source.schema.json` | 引用来源 |
| `schemas/dataset.schema.json` | 可选的合并文件格式（便于整包校验） |
| `scientists.json` | 全部 108 位科学家（23 位已完成外部初步核对，85 位保留档案信息并留白历史字段） |
| `organisations.json` | 首批 16 个大学、学会和科学院 |
| `events.json` | 光谱之谜和化学键之谜两组路线的 16 个事件 |
| `event_edges.json` | 12 条 `requires + progression` 事件关系边 |
| `narratives.json` | 2 个叙事主题、4 条展示线程 |
| `sources.json` | 41 个来源记录（39 个 Wikidata QID + 2 个项目内部来源） |
| `SOURCES.md` | 来源、授权判断和后续确认清单 |

数据文件一律采用统一信封：

```json
{ "schemaVersion": 1, "items": [] }
```

## 不可协商的约定

### 1. 标识符

`sf:<kind>:<slug>`，例如 `sf:person:newton-isaac`。

- 只使用小写字母、数字、连字符；
- 一经发布永不修改（改名用 `names` 字段，不改 id）；
- 禁止使用数组下标、缩写歧义（如 `newton` 可能是人物也可能是地点）。

### 2. 时间

统一使用 `TimeInterval`：

```json
{ "start": "1687-07-05", "end": null, "certainty": "exact" }
```

- 精度可以是年、月、日；
- 公元前用负年份；
- **不确定就标 `circa`，不要伪造精确日期**——科学史数据最常见的错误就是把"约 1665 年"写成 `1665-01-01`；
- 争议日期标 `disputed`，并在 `note` 中说明。

### 3. 来源

每条记录必须有至少一个 `sources` 引用，指向 `source.schema.json` 中的条目。
没有来源的条目一律不收录，这是"公开史实"的底线。

### 4. 坐标系

`place.coordinates` 为 WGS84 经纬度，`lat ∈ [-90, 90]`，`lon ∈ [-180, 180]`。
按 2020 年代坐标记录历史地点存在偏移风险，必要时填写 `uncertaintyKm`。

### 5. 关系方向

`relation.from` 指向 `relation.to`，语义由 `kind` 决定：

| kind | 读法 |
| --- | --- |
| `supervised-by` | from 的导师是 to |
| `collaborated-with` | 合作关系，无方向，但只记录一次 |
| `corresponded-with` | 通信关系，只记录一次 |
| `influenced` | from 影响了 to |
| `adversarial` | 学术争论/对立 |
| `member-of` | from 是 to 的成员 |
| `employed-by` | from 受雇于 to |

### 6. 档案状态

科学家记录包含 `archive` 对象，保存 108 神星档案的编号、类别、牌面、副别、排名和状态。该对象是项目内部元数据，不是历史事实。

`verificationStatus` 用于区分 `partial`（有 Wikidata 来源和档案信息）与 `archive-only`（只有内部档案信息，历史字段留白）。

## 7. 字段词表（`scientist.fields`）

先保持开放字符串，常用值：

`physics` `chemistry` `mathematics` `astronomy` `biology` `medicine`
`geology` `philosophy` `engineering` `computer-science` `economics` `psychology`
`quantum-chemistry` `computational-chemistry` `density-functional-theory`

规模扩大后再收敛为枚举并写入 schema（届时升到 v2）。

## 数据编辑与校验

- 游戏外维护使用 `tools/ScienceFramework.ScienceAtlas.Editor`，启动方式和字段边界见该目录的 README。
- 编辑器保存前会检查信封、必填字段、枚举和主要交叉引用，并先生成 `.editor-backups/` 时间戳备份。
- 该检查不是完整的 JSON Schema 引擎；`place` 等尚无独立数据文件的对象目前只检查 id 前缀。

## 未来要做

- 继续补充事件级一手来源、地点和关系数据
- 为编辑器补充完整 JSON Schema 校验器 + CI 检查
- 继续扩展 `affiliations` / `places` / `sources` 等嵌套字段的结构化编辑能力