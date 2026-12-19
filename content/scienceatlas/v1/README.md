# ScienceAtlas 数据格式 v1

本目录**只定义结构，不包含数据**。数据文件（`scientists.json` 等）在后续里程碑中逐步填充。

## 文件

| 文件 | 内容 |
| --- | --- |
| `schemas/common.schema.json` | 共用值类型：Id、LocalizedText、TimeInterval、引用列表 |
| `schemas/scientist.schema.json` | 科学家 |
| `schemas/org.schema.json` | 机构（大学、研究所、学会、学院、公司） |
| `schemas/place.schema.json` | 地点（含坐标与历史名称时段） |
| `schemas/event.schema.json` | 事件（出生、逝世、发现、发表、任职、获奖、建校……） |
| `schemas/relation.schema.json` | 人物/机构之间的关系边 |
| `schemas/source.schema.json` | 引用来源 |
| `schemas/dataset.schema.json` | 可选的合并文件格式（便于整包校验） |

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

### 6. 字段词表（`scientist.fields`）

先保持开放字符串，常用值：

`physics` `chemistry` `mathematics` `astronomy` `biology` `medicine`
`geology` `philosophy` `engineering` `computer-science` `economics` `psychology`

规模扩大后再收敛为枚举并写入 schema（届时升到 v2）。

## 未来要做

- `content/scienceatlas/v1/*.json` 首批数据（每类 3–5 条真实可查条目）
- 数据校验工具：`ScienceFramework.Data` 中的 schema 校验器 + CI 检查
- 交叉引用完整性检查（`affiliations` / `places` / `sources` 引用的 id 必须存在）