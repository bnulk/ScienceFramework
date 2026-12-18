# ScienceFramework

开发步骤（按里程碑，每步都给出产出与验收）
编号里标注了对应的文档 Phase。


M0 仓库与工程骨架（Phase 0，约 1 天）
1. 建 .gitignore、.editorconfig、Directory.Build.props（net10.0 / nullable / 警告即错误 / 统一版本号）、Directory.Packages.props（集中管理包版本）、global.json。验收：dotnet build 干净无警告。
2. 建 ScienceFramework.slnx 与 9 个项目：Core、Graphics、Input、UI、Resource、Data、Platform.SDL、Samples（内含 HelloWorld / SimpleCanvas / ScienceAtlas.Demo 三个可执行程序）、Tests。验收：所有项目能编译。
3. 定下依赖方向并用 csproj 引用强制：Samples → UI/Data/Graphics → Core，Platform.SDL → Core，Graphics 只依赖 Core 的抽象，Core 不引用任何 SDL。验收：写一条测试/脚本扫描引用关系，违反即失败。
4. 定原生库部署策略：ppy.SDL3-CS 等四个包版本锁死 2025.816.0，native dll 随构建复制到输出目录（含 SDL3_ttf、SDL3_image）。验收：空窗口程序在 bin 目录直接双击可运行。
5. 建 CI 等价脚本 build.ps1（restore/build/test），不依赖云 CI。验收：一条命令完成全量构建。


M1 Core 生命周期 + 窗口（Phase 1 + 2 的一部分，约 3–5 天）
6. ScienceApplication 基类：OnConfigure / OnLoad / OnUpdate(dt) / OnRender / OnShutdown，配 AppConfig（标题、尺寸、可缩放、vsync、固定步长开关）。验收：示例程序继承即可运行。
7. Time：DeltaSeconds（带上限钳制，防断点后巨帧）、TotalSeconds、FrameCount、平滑 FPS。
8. GameLoop：单线程循环 + 固定步长更新累加器 + 变步长渲染；先不做多线程。
9. Logger：分级、控制台 + 文件双 sink、带时间戳与类别；崩溃时写 crash-*.log。决策：直接用 Microsoft.Extensions.Logging.Abstractions，不自己造轮子。
10. IWindow 抽象 + SdlWindow（创建/销毁、尺寸、DPI 缩放比、可缩放、关闭请求、标题更新）。验收：M1 结束时 FPS 显示在窗口标题上（此时还不依赖字体，避免把 Font 提前）。
11. 最薄 IRenderer：BeginFrame / Clear / EndFrame，仅供 M1 出画面。


M2 Graphics（Phase 3，约 1.5–2 周）
12. 数学与色彩基础类型放 Core（Vector2、RectF、Color、Matrix2D），避免 Graphics→Core 循环依赖。统一约定：屏幕坐标 y 向下，世界坐标可选 y 向上，换算只允许发生在 Camera 一处。
13. IRenderer 正式化：把 SDL 的 draw call 收成“顶点批 + 纹理切换”两级；圆/线/多边形走 SDL_RenderGeometry 三角化。理由：地图动辄几万图元，逐图元 SDL_RenderLine 撑不住。
14. Canvas 门面：点、线、矩形、圆、椭圆、折线、多边形（描边/填充）、文字、图片、变换栈（push/pop）、裁剪栈。
15. Camera2D：平移、缩放、Screen↔World 双向换算、FitBounds、视口裁剪辅助。
16. 文字：SDL3_ttf 封装 + TextLayout（度量、换行、对齐）+ 文本纹理缓存（key = 文本+字体+字号+颜色+DPI）+ CJK 字形覆盖检查。
17. Texture：抽象 + SDL 实现、源矩形/目标矩形绘制、混合模式、像素上传通道。
18. 验收：SimpleCanvas 示例画 1 万图元保持 60fps；DPI 125%/150% 下文字不糊；含中文、日文、数学符号的文本渲染正常。


M3 Input（Phase 4，约 4–6 天）
19. InputState：每帧快照（按键 down/pressed/released、鼠标位置/位移/滚轮/按键、修饰键、窗口焦点）。
20. 事件系统：类型化事件总线（订阅/退订、帧末安全移除）+ SDL 事件→框架事件转换（鼠标、键盘、窗口、DPI、拖放文件）。
21. 文本输入通道：StartTextInput、TextInput、TextEditing（预编辑串，中文输入法必需），与按键事件分离。
22. 输入优先级规则：UI 获得焦点时先消费，Canvas 后拿；写成显式规则并测试。
23. （可选，后置）动作映射层：物理键→逻辑动作（ZoomIn/`Pan`），配置文件驱动。
24. 验收：ESC 退出、Alt+Enter 全屏、窗口拉伸后坐标正确、输入法中文能逐字上屏。


M4 Resource（Phase 5，约 5–7 天）
25. 内容根解析：AppContext.BaseDirectory/content，支持命令行覆盖；虚拟路径 assets:// 统一入口并禁止 .. 逃逸。
26. ResourceManager：按类型加载（纹理/字体/JSON/原始字节）、按（路径+修改时间）缓存、Dispose 时统一释放。
27. 加载器：SDL3_image（含旧格式，可复用 kysSharp 的 POT 转换经验）、TTF、System.Text.Json（source-gen，兼容 AOT）。
28. 缺失资源策略：默认抛异常，可配置为返回占位纹理并记警告（发布版更稳）。
29. 开发期热重载：FileSystemWatcher 监听资源变更后失效缓存。
30. 验收：退出时无 SDL 资源泄漏；热重载替换图片立即生效。


M5 UI（Phase 6，约 2–3 周；选立即模式）
31. UiContext：帧内 Begin/End、id 栈、hot/active 状态、z 序、裁剪、DPI 缩放、焦点与键盘导航（Tab 顺序）。
32. 主题与度量：颜色、内边距、字号、行高集中一处，便于以后做深色/浅色。
33. 布局助手：Dock / Stack / Grid / Padding，只实现控件真正需要的测量-排列。
34. 基础控件：Label、Button、Toggle、Slider、TextBox（光标、选区、复制粘贴、IME 预编辑）、ScrollView、Panel（可拖动/可折叠）。
35. 复杂控件：ListView 与 TreeView 必须虚拟化（十万行只画可见行）；PropertyPanel 用“属性描述符”驱动而非反射绑定（与 AOT 目标一致）；Splitter、Tooltip、Popup/Menu。
36. 验收：UiGallery 示例覆盖全部控件；纯键盘可操作；十万行树滚动不掉帧；中文输入框正常。


M6 Data（Phase 7，约 1 周）
37. Entity：稳定 Id（字符串，建议 GUID 或项目自定义命名空间 ID）、Name、Description、Tags、CreatedAt/UpdatedAt、类型化属性袋。
38. 类型注册表：EntityType 描述字段（名称、类型、单位、范围、显示名），供 PropertyPanel 与 JSON 校验共用——这是 Data 与 UI 解耦的关键。
39. JSON：System.Text.Json source-gen、多态判别字段、schemaVersion + 迁移函数；不做反射式序列化。
40. EntityStore：按 Id/Name/Tag/Type 索引、查询、变更通知（供 UI 刷新）、批量导入导出。
41. 验收：序列化往返测试、10 万实体查询性能基准、旧版本 JSON 迁移测试。


M7 科学可视化（Phase 8，约 2–3 周）
42. Plot2D：坐标轴、刻度（nice-number 算法）、线性/对数刻度、折线/散点、图例，全部基于 Canvas。
43. Graph：节点/边模型 + 力导向/树形布局 + 大图 LOD。
44. Map：投影接口（先等距圆柱，再墨卡托）、点/线/多边形图层、命中测试、按缩放级别做 LOD 与视口裁剪。
45. Timeline：时间刻度、区间、刷选（brushing）。
46. 验收：Plot 数值与参考实现一致；50 万多边形地图平移缩放流畅；时间刷选与地图联动。


M8 ScienceAtlas Demo（Phase 9，约 1–1.5 周）
47. 设计科学家/事件/机构数据模式，准备 50–100 条可溯源数据（需你确认来源与授权）。
48. 组合：地图底图 + 节点层 + 时间轴 + 右侧属性面板 + 搜索框。
49. 交互：悬停提示、点击选中、时间过滤、键盘导航、缩放保持节点可点。
50. 验收：逐条对照任务清单的“v0.1 完成标准”勾验；用 dotnet build 从零构建一次。


M9 收口发布（Phase 10，约 1 周）
51. 公共 API 冻结评审 + 安装 Microsoft.CodeAnalysis.PublicApiAnalyzers 建立 API 基线（后续破坏性变更一目了然）。
52. 文档：ARCHITECTURE.md（依赖规则与理由）、TUTORIAL.md（从零到 ScienceAtlas）、CHANGELOG.md、版本策略（语义化 + LTS 升级节奏）。
53. 发布验证：单文件发布、AOT 发布、无头渲染回归、8 小时长跑无内存增长。
54. 归档示例：HelloWorld、SimpleCanvas、ScienceAtlasDemo 三个可独立运行的项目。
总量估算：按单人投入约 9–12 周（每天 3–4 小时）到 v0.1；M5(UI) 与 M7(可视化) 是两个最容易超期的点，建议都先做“能跑的最小版”，再据此调整。