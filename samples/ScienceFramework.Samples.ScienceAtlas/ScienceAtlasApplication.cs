using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.Platform.SDL;
using ScienceFramework.Plotting;
using ScienceFramework.Resource;
using ScienceFramework.UI;

namespace ScienceFramework.Samples.ScienceAtlas
{
    /// <summary>
    /// ScienceAtlas 组合示例：经纬网底图、参与者节点、时间轴、右侧属性面板与搜索框。
    /// <para>
    /// 静态数据在装载阶段一次读取，运行期只改变选择、地图视图、搜索和刷选等界面状态。
    /// 地图位置来自显式演示锚点表，不是历史地点数据；界面会明确标注这一点。
    /// </para>
    /// </summary>
    internal sealed class ScienceAtlasApplication : ScienceApplication
    {
        /// <summary>字体资源虚拟路径。</summary>
        private const string FontAssetPath = "assets://fonts/NotoSansSC-Variable.ttf";

        /// <summary>界面外边距。</summary>
        private const float OuterMargin = 12.0f;

        /// <summary>顶部工具区高度。</summary>
        private const float HeaderHeight = 56.0f;

        /// <summary>右侧属性面板宽度。</summary>
        private const float InspectorWidth = 360.0f;

        /// <summary>底部时间轴区域高度。</summary>
        private const float TimelineHeight = 226.0f;

        /// <summary>时间轴左侧泳道标签宽度。</summary>
        private const float TimelineGutterWidth = 154.0f;

        /// <summary>面板块间距。</summary>
        private const float PanelSpacing = 10.0f;

        /// <summary>属性面板普通行高。</summary>
        private const float InspectorLineHeight = 21.0f;

        /// <summary>属性面板标题行高。</summary>
        private const float InspectorHeadingHeight = 27.0f;

        private readonly SdlHost? platformHost;
        private readonly ContentRoot contentRoot;
        private readonly int frameLimit;
        private readonly EquirectangularProjection projection;
        private readonly TextBoxState searchState;
        private readonly ScrollViewState inspectorScrollState;
        private readonly HashSet<string> searchNodeIds;
        private readonly HashSet<string> visibleNodeIds;
        private readonly HashSet<string> brushEventIds;
        private readonly HashSet<string> selectedNodeIds;
        private readonly Dictionary<string, AtlasMapNode> nodeByIdentity;

        private Canvas? canvas;
        private IFont? font;
        private ResourceManager? resourceManager;
        private UiContext? uiContext;
        private AtlasCatalog? catalog;
        private AtlasTimelineModel? timelineModel;
        private List<AtlasMapNode> nodes;
        private List<MapLayer> baseLayers;
        private Map2DViewState? mapViewState;
        private TimelineViewState? timelineViewState;
        private float viewportWidth;
        private float viewportHeight;
        private float viewportDpiScale;
        private int renderCount;
        private AtlasSelectionKind selectionKind;
        private string hoveredNodeIdentity;
        private string keyboardNodeIdentity;
        private string keyboardEventId;
        private string pendingTooltipKey;
        private string pendingTooltipText;
        private string activeTooltipKey;
        private RectF? pendingTooltipAnchor;
        private bool pendingTooltipTarget;
        private TooltipState tooltipState;
        private string selectedNodeIdentity;
        private string selectedEventId;

        /// <summary>
        /// 创建 ScienceAtlas 应用。
        /// </summary>
        /// <param name="platformHost">SDL 宿主；无窗口模式为 null。</param>
        /// <param name="contentRoot">内容根。</param>
        /// <param name="frameLimit">帧数上限；0 表示由用户关闭窗口。</param>
        internal ScienceAtlasApplication(SdlHost? platformHost, ContentRoot contentRoot, int frameLimit)
        {
            if (contentRoot == null)
            {
                throw new ArgumentNullException(nameof(contentRoot));
            }

            this.platformHost = platformHost;
            this.contentRoot = contentRoot;
            this.frameLimit = frameLimit;
            this.projection = new EquirectangularProjection();
            this.searchState = new TextBoxState();
            this.inspectorScrollState = new ScrollViewState();
            this.searchNodeIds = new HashSet<string>(StringComparer.Ordinal);
            this.visibleNodeIds = new HashSet<string>(StringComparer.Ordinal);
            this.brushEventIds = new HashSet<string>(StringComparer.Ordinal);
            this.selectedNodeIds = new HashSet<string>(StringComparer.Ordinal);
            this.nodeByIdentity = new Dictionary<string, AtlasMapNode>(StringComparer.Ordinal);
            this.nodes = new List<AtlasMapNode>();
            this.baseLayers = new List<MapLayer>();
            this.selectedNodeIdentity = string.Empty;
            this.selectedEventId = string.Empty;
            this.hoveredNodeIdentity = string.Empty;
            this.keyboardNodeIdentity = string.Empty;
            this.keyboardEventId = string.Empty;
            this.pendingTooltipKey = string.Empty;
            this.pendingTooltipText = string.Empty;
            this.activeTooltipKey = string.Empty;
            this.pendingTooltipAnchor = null;
            this.pendingTooltipTarget = false;
            this.tooltipState = new TooltipState();
            this.selectionKind = AtlasSelectionKind.None;
            this.viewportWidth = 0.0f;
            this.viewportHeight = 0.0f;
            this.viewportDpiScale = 0.0f;
        }

        /// <summary>
        /// 填写窗口配置。
        /// </summary>
        /// <param name="config">应用配置。</param>
        protected override void OnConfigure(AppConfig config)
        {
            config.Title = "ScienceAtlas · ScienceFramework M8";
            config.Width = 1440;
            config.Height = 900;
            config.Resizable = true;
            config.VSync = true;
            config.UseFixedTimestep = false;
            if (this.frameLimit > 0)
            {
                config.MaxFrames = this.frameLimit;
            }
        }

        /// <summary>
        /// 装载字体、静态数据和全部派生索引。
        /// </summary>
        protected override void OnLoad()
        {
            Canvas currentCanvas = new Canvas(this.Renderer);
            this.canvas = currentCanvas;
            if (this.platformHost != null)
            {
                IWindow? window = this.platformHost.Window;
                if (window != null)
                {
                    ResourceManager manager = new ResourceManager(this.contentRoot, this.Logger);
                    this.resourceManager = manager;
                    manager.Register<IFont>(new SdlFontResourceLoader(this.Renderer, 16.0f, window.DpiScale));
                    this.font = manager.Load<IFont>(FontAssetPath);
                }
            }

            if (this.font == null)
            {
                this.font = new ScienceAtlasFallbackFont();
            }

            AtlasCatalog loadedCatalog = AtlasCatalogLoader.Load(this.contentRoot);
            this.catalog = loadedCatalog;
            this.nodes = AtlasMapNodeBuilder.Build(loadedCatalog);
            this.nodeByIdentity.Clear();
            for (int index = 0; index < this.nodes.Count; index++)
            {
                AtlasMapNode node = this.nodes[index];
                this.nodeByIdentity.Add(node.IdentityKey, node);
            }

            this.timelineModel = new AtlasTimelineModel(loadedCatalog);
            this.baseLayers = AtlasMapLayerFactory.CreateBaseLayers();
            this.ApplySearchFilter();
            this.SelectInitialEvent(loadedCatalog);
            Console.WriteLine(
                "ScienceAtlas 已装载：" +
                loadedCatalog.Persons.Count.ToString(CultureInfo.InvariantCulture) + " 位科学家， " +
                loadedCatalog.Events.Count.ToString(CultureInfo.InvariantCulture) + " 个事件， " +
                this.nodes.Count.ToString(CultureInfo.InvariantCulture) + " 个地图节点， " +
                loadedCatalog.Narratives.Count.ToString(CultureInfo.InvariantCulture) + " 个叙事。");
        }

        /// <summary>
        /// 释放资源管理器与缓存字体。
        /// </summary>
        protected override void OnShutdown()
        {
            ResourceManager? manager = this.resourceManager;
            if (manager != null)
            {
                manager.Dispose();
                this.resourceManager = null;
            }

            this.font = null;
            this.uiContext = null;
            Console.WriteLine(
                "ScienceAtlas 结束：绘制 " +
                this.renderCount.ToString(CultureInfo.InvariantCulture) + " 帧。");
        }

        /// <summary>
        /// 绘制一帧组合视图。
        /// </summary>
        /// <param name="time">当前帧时间。</param>
        protected override void OnRender(FrameTime time)
        {
            this.renderCount = this.renderCount + 1;
            UiTheme theme = UiTheme.Dark;
            this.Renderer.BeginFrame();
            this.Renderer.Clear(theme.Palette.WindowBackground);

            Canvas? currentCanvas = this.canvas;
            IFont? currentFont = this.font;
            if (currentCanvas == null || currentFont == null)
            {
                throw new InvalidOperationException("ScienceAtlas 尚未完成画布或字体装载。");
            }

            currentCanvas.Reset();
            this.EnsureUiContext();
            UiContext? currentUi = this.uiContext;
            if (currentUi == null)
            {
                throw new InvalidOperationException("ScienceAtlas 尚未创建 UI 上下文。");
            }

            currentUi.Theme = theme;
            currentUi.BeginFrame();
            try
            {
                this.DrawWorkspace(currentUi, currentCanvas, currentFont, time);
            }
            finally
            {
                currentUi.EndFrame();
            }

            if (this.renderCount % 120 == 0)
            {
                Console.WriteLine(
                    "ScienceAtlas 帧 " + this.renderCount.ToString(CultureInfo.InvariantCulture) +
                    "，FPS " + time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture) +
                    "，可见节点 " + this.visibleNodeIds.Count.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// 根据窗口逻辑尺寸建立或更新立即模式 UI 上下文。
        /// </summary>
        private void EnsureUiContext()
        {
            Canvas? currentCanvas = this.canvas;
            if (currentCanvas == null)
            {
                throw new InvalidOperationException("画布尚未创建。");
            }

            float width = this.Config.Width;
            float height = this.Config.Height;
            float dpiScale = 1.0f;
            if (this.platformHost != null)
            {
                IWindow? window = this.platformHost.Window;
                if (window != null)
                {
                    width = window.Width;
                    height = window.Height;
                    dpiScale = window.DpiScale;
                }
            }

            bool changed = this.uiContext == null
                || MathF.Abs(this.viewportWidth - width) > 0.01f
                || MathF.Abs(this.viewportHeight - height) > 0.01f
                || MathF.Abs(this.viewportDpiScale - dpiScale) > 0.0001f;
            if (changed)
            {
                this.uiContext = new UiContext(
                    currentCanvas,
                    this.Input,
                    new Vector2(width, height),
                    dpiScale,
                    UiTheme.Dark,
                    this.TextInput);
                if (this.platformHost != null)
                {
                    this.uiContext.Clipboard = new SdlClipboard();
                }

                this.viewportWidth = width;
                this.viewportHeight = height;
                this.viewportDpiScale = dpiScale;
            }
        }

        /// <summary>
        /// 按顶部、右侧、底部、剩余地图的顺序切分工作区。
        /// </summary>
        private void DrawWorkspace(UiContext ui, Canvas canvas, IFont activeFont, FrameTime time)
        {
            Vector2 viewport = ui.ViewportSize;
            float workingWidth = MathF.Max(0.0f, viewport.X - OuterMargin * 2.0f);
            float workingHeight = MathF.Max(0.0f, viewport.Y - OuterMargin * 2.0f);
            RectF full = new RectF(OuterMargin, OuterMargin, workingWidth, workingHeight);
            UiDockLayout dock = new UiDockLayout(full);
            RectF headerBounds = dock.Dock(DockSide.Top, HeaderHeight, PanelSpacing);
            RectF inspectorBounds = dock.Dock(DockSide.Right, InspectorWidth, PanelSpacing);
            RectF timelineBounds = dock.Dock(DockSide.Bottom, TimelineHeight, PanelSpacing);
            RectF mapBounds = dock.Remaining;

            ui.PushId("science-atlas-workspace");
            try
            {
                this.ResetPendingTooltip();
                this.DrawHeader(ui, canvas, headerBounds, activeFont, time);
                this.DrawTimeline(ui, canvas, timelineBounds, activeFont);
                this.DrawMap(ui, canvas, mapBounds, activeFont);
                this.DrawInspector(ui, canvas, inspectorBounds, activeFont);
                this.DrawPendingTooltip(ui, canvas, activeFont, time);
            }
            finally
            {
                ui.PopId();
            }
        }


        /// <summary>清空本帧待绘制提示。</summary>
        private void ResetPendingTooltip()
        {
            this.pendingTooltipKey = string.Empty;
            this.pendingTooltipText = string.Empty;
            this.pendingTooltipAnchor = null;
            this.pendingTooltipTarget = false;
        }

        /// <summary>登记本帧唯一的悬停或键盘提示。</summary>
        private void SetPendingTooltip(string key, string text, RectF anchor)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("提示键不能为空。", nameof(key));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("提示文字不能为空。", nameof(text));
            }

            this.pendingTooltipKey = key;
            this.pendingTooltipText = text;
            this.pendingTooltipAnchor = anchor;
            this.pendingTooltipTarget = true;
        }

        /// <summary>在所有面板之后绘制提示，避免被后续内容覆盖。</summary>
        private void DrawPendingTooltip(UiContext ui, Canvas canvas, IFont activeFont, FrameTime time)
        {
            float deltaSeconds = (float)time.DeltaSeconds;
            if (this.pendingTooltipTarget == false
                || this.pendingTooltipText.Length == 0
                || this.pendingTooltipAnchor.HasValue == false)
            {
                this.tooltipState.Update(false, deltaSeconds, 0.25f);
                return;
            }

            if (string.Equals(this.activeTooltipKey, this.pendingTooltipKey, StringComparison.Ordinal) == false)
            {
                this.activeTooltipKey = this.pendingTooltipKey;
                this.tooltipState = new TooltipState();
            }

            RectF anchor = this.pendingTooltipAnchor.GetValueOrDefault();
            UiTooltip.Draw(
                ui,
                canvas,
                anchor,
                true,
                this.tooltipState,
                this.pendingTooltipText,
                activeFont,
                deltaSeconds,
                0.25f);
        }

        /// <summary>
        /// 绘制标题、搜索框和状态。
        /// </summary>
        private void DrawHeader(UiContext ui, Canvas canvas, RectF bounds, IFont activeFont, FrameTime time)
        {
            if (bounds.Width <= 1.0f || bounds.Height <= 1.0f)
            {
                return;
            }

            UiDockLayout dock = new UiDockLayout(bounds);
            RectF titleBounds = dock.Dock(DockSide.Left, MathF.Min(310.0f, bounds.Width * 0.35f), 12.0f);
            RectF searchBounds = dock.Dock(DockSide.Right, MathF.Min(540.0f, bounds.Width * 0.48f), 12.0f);
            RectF statusBounds = dock.Remaining;

            UiLabel.Draw(ui, canvas, titleBounds, "ScienceAtlas · 事件地图", activeFont);

            string status = "节点 " + this.visibleNodeIds.Count.ToString(CultureInfo.InvariantCulture) +
                " / " + this.nodes.Count.ToString(CultureInfo.InvariantCulture) +
                " · 事件 " + GetCatalogEventCount() +
                " · 刷选 " + this.brushEventIds.Count.ToString(CultureInfo.InvariantCulture) +
                " · FPS " + time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture);
            UiLabel.Draw(ui, canvas, statusBounds, status, activeFont);

            UiDockLayout searchDock = new UiDockLayout(searchBounds);
            RectF clearBounds = searchDock.Dock(DockSide.Right, 64.0f, 6.0f);
            RectF textBounds = searchDock.Remaining;
            ui.PushId("atlas-search");
            bool changed = UiTextBox.Draw(
                ui,
                canvas,
                textBounds,
                this.searchState,
                activeFont,
                "搜索人物、档案号或事件");
            ui.PopId();
            if (changed)
            {
                this.ApplySearchFilter();
            }

            ui.PushId("atlas-search-clear");
            bool clearClicked = UiButton.Draw(ui, canvas, clearBounds, "清除", activeFont);
            ui.PopId();
            if (clearClicked)
            {
                this.searchState.SetText(string.Empty);
                this.ApplySearchFilter();
            }
        }

        /// <summary>
        /// 绘制经纬网底图、参与者节点与节点标签，并处理悬停与键盘焦点。
        /// </summary>
        private void DrawMap(UiContext ui, Canvas canvas, RectF bounds, IFont activeFont)
        {
            if (bounds.Width <= 1.0f || bounds.Height <= 1.0f)
            {
                return;
            }

            if (this.mapViewState == null)
            {
                MapViewport fitted = MapViewport.Fit(this.projection, bounds, 28.0f);
                this.mapViewState = new Map2DViewState(fitted, new Map2DOptions());
            }
            else if (this.mapViewState.Viewport.ScreenBounds.Equals(bounds) == false)
            {
                MapViewport previous = this.mapViewState.Viewport;
                MapViewport resized = new MapViewport(
                    previous.Projection,
                    bounds,
                    previous.CenterProjected,
                    previous.Zoom);
                this.mapViewState = new Map2DViewState(resized, this.mapViewState.Options);
            }

            MapPointLayer nodeLayer = AtlasMapLayerFactory.CreateNodeLayer(this.nodes, this.visibleNodeIds);
            List<MapLayer> layers = new List<MapLayer>(this.baseLayers.Count + 1);
            for (int index = 0; index < this.baseLayers.Count; index++)
            {
                layers.Add(this.baseLayers[index]);
            }

            layers.Add(nodeLayer);

            ui.PushId("atlas-map-keyboard");
            UiInteraction mapInteraction = ui.Interact(bounds, true);
            ui.PopId();

            Map2DViewState viewState = this.mapViewState;
            this.HandleMapInput(bounds, viewState, layers);
            this.HandleMapKeyboard(mapInteraction);
            Map2DViewState activeState = this.mapViewState;
            Map2D.Draw(canvas, activeState.Viewport, layers, activeState.Options);

            AtlasMapNode? hoveredNode = null;
            Vector2 mouse = this.Input.MousePosition;
            if (bounds.Contains(mouse) && this.Input.HasMouseFocus)
            {
                hoveredNode = this.HitTestNode(activeState.Viewport, layers, mouse);
            }

            if (hoveredNode == null)
            {
                this.hoveredNodeIdentity = string.Empty;
            }
            else
            {
                this.hoveredNodeIdentity = hoveredNode.IdentityKey;
            }

            bool mapFocused = mapInteraction.IsFocused;
            this.DrawMapOverlay(canvas, bounds, activeState.Viewport, activeFont, mapFocused);
            this.DrawNodeLabels(canvas, bounds, activeState.Viewport, activeFont, mapFocused);
            if (mapFocused)
            {
                canvas.DrawRectangle(bounds, 2.0f, ui.Theme.Palette.Focus);
            }

            AtlasMapNode? tooltipNode = hoveredNode;
            if (tooltipNode == null && mapFocused && this.keyboardNodeIdentity.Length > 0)
            {
                tooltipNode = this.FindNode(this.keyboardNodeIdentity);
            }

            if (tooltipNode != null)
            {
                Vector2 projected = activeState.Viewport.Projection.Project(
                    new GeoCoordinate(tooltipNode.Longitude, tooltipNode.Latitude));
                Vector2 screen = activeState.Viewport.ProjectedToScreen(projected);
                RectF anchor = new RectF(screen.X - 7.0f, screen.Y - 7.0f, 14.0f, 14.0f);
                string tooltip = tooltipNode.Name + " · " + tooltipNode.ArchiveNumber +
                    " · " + tooltipNode.EventIds.Count.ToString(CultureInfo.InvariantCulture) + " 个关联事件";
                this.SetPendingTooltip("node:" + tooltipNode.IdentityKey, tooltip, anchor);
            }
        }

        /// <summary>
        /// 处理地图选择、拖动与滚轮缩放。
        /// </summary>
        private void HandleMapInput(RectF bounds, Map2DViewState viewState, IReadOnlyList<MapLayer> layers)
        {
            Vector2 mouse = this.Input.MousePosition;
            bool inside = bounds.Contains(mouse) && this.Input.HasMouseFocus;
            if (this.Input.WasMouseButtonPressed(MouseButton.Left) && inside)
            {
                AtlasMapNode? hitNode = this.HitTestNode(viewState.Viewport, layers, mouse);
                bool selected = false;
                if (hitNode != null)
                {
                    this.SelectNode(hitNode);
                    selected = true;
                }

                if (selected == false)
                {
                    this.mapViewState = new Map2DViewState(viewState.Viewport, viewState.Options);
                    this.mapViewState.IsDragging = true;
                }
            }

            Map2DViewState? currentState = this.mapViewState;
            if (currentState == null)
            {
                return;
            }

            if (this.Input.WasMouseButtonReleased(MouseButton.Left) || this.Input.HasMouseFocus == false)
            {
                currentState.IsDragging = false;
            }

            bool pointerMoved = this.Input.MouseDelta.X != 0.0f || this.Input.MouseDelta.Y != 0.0f;
            if (currentState.IsDragging && this.Input.IsMouseButtonDown(MouseButton.Left) && pointerMoved)
            {
                MapViewport panned = currentState.Viewport.PanByPixels(this.Input.MouseDelta);
                this.mapViewState = new Map2DViewState(panned, currentState.Options);
                this.mapViewState.IsDragging = true;
            }

            if (inside && this.Input.WheelDelta != 0.0f)
            {
                Map2DViewState? zoomState = this.mapViewState;
                if (zoomState != null)
                {
                    double factor = Math.Exp((double)this.Input.WheelDelta * 0.14);
                    double newZoom = zoomState.Viewport.Zoom * factor;
                    if (newZoom < MapViewport.MinimumZoom)
                    {
                        newZoom = MapViewport.MinimumZoom;
                    }
                    else if (newZoom > MapViewport.MaximumZoom)
                    {
                        newZoom = MapViewport.MaximumZoom;
                    }

                    MapViewport zoomed = zoomState.Viewport.ZoomAt(mouse, newZoom);
                    this.mapViewState = new Map2DViewState(zoomed, zoomState.Options);
                }
            }
        }


        /// <summary>按当前视口命中一个可见地图节点。</summary>
        private AtlasMapNode? HitTestNode(
            MapViewport viewport,
            IReadOnlyList<MapLayer> layers,
            Vector2 screenPoint)
        {
            MapHitResult? hit = Map2D.HitTest(viewport, layers, screenPoint, 8.0f);
            if (hit == null)
            {
                return null;
            }

            AtlasMapNode? node;
            if (this.nodeByIdentity.TryGetValue(hit.FeatureId, out node))
            {
                return node;
            }

            return null;
        }

        /// <summary>
        /// 地图获得焦点后，用方向键浏览可见节点，Enter 或 Space 选中。
        /// </summary>
        private void HandleMapKeyboard(UiInteraction interaction)
        {
            if (interaction.IsFocused == false)
            {
                return;
            }

            List<AtlasMapNode> navigationNodes = this.BuildNavigationNodes();
            if (navigationNodes.Count == 0)
            {
                this.keyboardNodeIdentity = string.Empty;
                return;
            }

            int currentIndex = FindNavigationNodeIndex(navigationNodes, this.keyboardNodeIdentity);
            if (currentIndex < 0)
            {
                currentIndex = FindNavigationNodeIndex(navigationNodes, this.selectedNodeIdentity);
                if (currentIndex < 0)
                {
                    currentIndex = 0;
                }

                this.keyboardNodeIdentity = navigationNodes[currentIndex].IdentityKey;
                this.RevealMapNode(navigationNodes[currentIndex]);
            }

            int nextIndex = currentIndex;
            if (this.Input.WasKeyPressed(KeyCode.Left) || this.Input.WasKeyPressed(KeyCode.Up))
            {
                nextIndex = currentIndex - 1;
                if (nextIndex < 0)
                {
                    nextIndex = navigationNodes.Count - 1;
                }
            }
            else if (this.Input.WasKeyPressed(KeyCode.Right) || this.Input.WasKeyPressed(KeyCode.Down))
            {
                nextIndex = currentIndex + 1;
                if (nextIndex >= navigationNodes.Count)
                {
                    nextIndex = 0;
                }
            }
            else if (this.Input.WasKeyPressed(KeyCode.Home))
            {
                nextIndex = 0;
            }
            else if (this.Input.WasKeyPressed(KeyCode.End))
            {
                nextIndex = navigationNodes.Count - 1;
            }

            if (nextIndex != currentIndex)
            {
                AtlasMapNode nextNode = navigationNodes[nextIndex];
                this.keyboardNodeIdentity = nextNode.IdentityKey;
                this.RevealMapNode(nextNode);
            }

            AtlasMapNode currentNode = navigationNodes[nextIndex];
            if (this.Input.WasKeyPressed(KeyCode.Enter) || this.Input.WasKeyPressed(KeyCode.Space))
            {
                this.SelectNode(currentNode);
            }
        }

        /// <summary>构建按经度、纬度稳定排序的可见节点列表。</summary>
        private List<AtlasMapNode> BuildNavigationNodes()
        {
            List<AtlasMapNode> result = new List<AtlasMapNode>(this.visibleNodeIds.Count);
            for (int index = 0; index < this.nodes.Count; index++)
            {
                AtlasMapNode node = this.nodes[index];
                if (this.visibleNodeIds.Contains(node.IdentityKey))
                {
                    result.Add(node);
                }
            }

            result.Sort(CompareNavigationNodes);
            return result;
        }

        /// <summary>比较两个节点的稳定键盘顺序。</summary>
        private static int CompareNavigationNodes(AtlasMapNode first, AtlasMapNode second)
        {
            int longitudeComparison = first.Longitude.CompareTo(second.Longitude);
            if (longitudeComparison != 0)
            {
                return longitudeComparison;
            }

            int latitudeComparison = first.Latitude.CompareTo(second.Latitude);
            if (latitudeComparison != 0)
            {
                return latitudeComparison;
            }

            return string.CompareOrdinal(first.IdentityKey, second.IdentityKey);
        }

        /// <summary>查找键盘节点在导航列表中的下标。</summary>
        private static int FindNavigationNodeIndex(IReadOnlyList<AtlasMapNode> navigationNodes, string identityKey)
        {
            if (identityKey.Length == 0)
            {
                return -1;
            }

            for (int index = 0; index < navigationNodes.Count; index++)
            {
                if (string.Equals(navigationNodes[index].IdentityKey, identityKey, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>键盘移动到视口外节点时，将该节点重新移入可见区域。</summary>
        private void RevealMapNode(AtlasMapNode node)
        {
            Map2DViewState? state = this.mapViewState;
            if (state == null)
            {
                return;
            }

            GeoCoordinate coordinate = new GeoCoordinate(node.Longitude, node.Latitude);
            Vector2 screen = state.Viewport.GeoToScreen(coordinate);
            RectF bounds = state.Viewport.ScreenBounds;
            const float margin = 24.0f;
            bool visible = screen.X >= bounds.X + margin
                && screen.X <= bounds.Right - margin
                && screen.Y >= bounds.Y + margin
                && screen.Y <= bounds.Bottom - margin;
            if (visible)
            {
                return;
            }

            Vector2 projected = state.Viewport.Projection.Project(coordinate);
            MapViewport revealed = new MapViewport(
                state.Viewport.Projection,
                bounds,
                projected,
                state.Viewport.Zoom);
            this.mapViewState = new Map2DViewState(revealed, state.Options);
        }

        /// <summary>
        /// 在地图上绘制标题、数据边界与键盘操作提示。
        /// </summary>
        private void DrawMapOverlay(
            Canvas canvas,
            RectF bounds,
            MapViewport viewport,
            IFont activeFont,
            bool mapFocused)
        {
            Color overlay = new Color(18, 24, 32, 215);
            float titleWidth = MathF.Max(0.0f, MathF.Min(520.0f, bounds.Width - 24.0f));
            RectF titleBox = new RectF(bounds.X + 12.0f, bounds.Y + 12.0f, titleWidth, 32.0f);
            canvas.FillRectangle(titleBox, overlay);
            canvas.DrawText(
                "经纬网演示底图 · 无海岸线/国界数据 · 节点位置为演示锚点",
                new Vector2(titleBox.X + 10.0f, titleBox.Y + 7.0f),
                activeFont,
                Color.FromRgb(205, 220, 232));

            Vector2 centerProjected = viewport.CenterProjected;
            string center;
            if (MathF.Abs(centerProjected.X) <= 1.0f && MathF.Abs(centerProjected.Y) <= 1.0f)
            {
                center = "视口中心：" + viewport.CenterCoordinate.ToString();
            }
            else
            {
                center = "视口中心（投影坐标）：" +
                    centerProjected.X.ToString("F2", CultureInfo.InvariantCulture) + " / " +
                    centerProjected.Y.ToString("F2", CultureInfo.InvariantCulture);
            }

            Vector2 size = activeFont.MeasureText(center);
            float labelY = bounds.Bottom - size.Y - 10.0f;
            RectF centerBox = new RectF(bounds.X + 12.0f, labelY - 4.0f, size.X + 16.0f, size.Y + 8.0f);
            canvas.FillRectangle(centerBox, overlay);
            canvas.DrawText(center, new Vector2(centerBox.X + 8.0f, labelY), activeFont, Color.FromRgb(166, 185, 199));

            string controls = mapFocused
                ? "方向键浏览 · Enter/Space 选中 · Tab 离开地图"
                : "拖动平移 · 滚轮缩放 · Tab 聚焦地图";
            Vector2 controlsSize = activeFont.MeasureText(controls);
            float controlsX = bounds.Right - controlsSize.X - 20.0f;
            float controlsY = bounds.Bottom - controlsSize.Y - 10.0f;
            if (controlsX > centerBox.Right + 8.0f)
            {
                RectF controlsBox = new RectF(
                    controlsX - 6.0f,
                    controlsY - 4.0f,
                    controlsSize.X + 12.0f,
                    controlsSize.Y + 8.0f);
                Color controlsBackground = mapFocused ? new Color(35, 67, 91, 225) : overlay;
                canvas.FillRectangle(controlsBox, controlsBackground);
                canvas.DrawText(
                    controls,
                    new Vector2(controlsX, controlsY),
                    activeFont,
                    mapFocused ? Color.FromRgb(199, 229, 255) : Color.FromRgb(166, 185, 199));
            }
        }

        /// <summary>
        /// 绘制可见节点名称、档案号、悬停状态和键盘导航高亮。
        /// </summary>
        private void DrawNodeLabels(
            Canvas canvas,
            RectF bounds,
            MapViewport viewport,
            IFont activeFont,
            bool mapFocused)
        {
            canvas.PushClip(bounds);
            try
            {
                for (int index = 0; index < this.nodes.Count; index++)
                {
                    AtlasMapNode node = this.nodes[index];
                    if (this.visibleNodeIds.Contains(node.IdentityKey) == false)
                    {
                        continue;
                    }

                    Vector2 projected = viewport.Projection.Project(new GeoCoordinate(node.Longitude, node.Latitude));
                    Vector2 screen = viewport.ProjectedToScreen(projected);
                    if (screen.X < bounds.X || screen.X > bounds.Right || screen.Y < bounds.Y || screen.Y > bounds.Bottom)
                    {
                        continue;
                    }

                    bool emphasized = this.selectedNodeIds.Contains(node.IdentityKey);
                    bool hovered = string.Equals(this.hoveredNodeIdentity, node.IdentityKey, StringComparison.Ordinal);
                    bool keyboardCurrent = mapFocused
                        && string.Equals(this.keyboardNodeIdentity, node.IdentityKey, StringComparison.Ordinal);
                    Color ringColor = Color.FromRgb(235, 248, 255);
                    if (keyboardCurrent)
                    {
                        ringColor = Color.FromRgb(117, 220, 255);
                    }
                    else if (emphasized)
                    {
                        ringColor = Color.FromRgb(255, 224, 138);
                    }
                    else if (hovered)
                    {
                        ringColor = Color.White;
                    }

                    if (hovered)
                    {
                        canvas.DrawCircle(screen, 9.0f, 1.5f, Color.White);
                    }

                    if (emphasized)
                    {
                        canvas.DrawCircle(screen, 10.0f, 2.0f, Color.FromRgb(255, 224, 138));
                    }

                    if (keyboardCurrent)
                    {
                        canvas.DrawCircle(screen, 13.0f, 2.0f, Color.FromRgb(117, 220, 255));
                    }

                    canvas.DrawCircle(screen, 7.0f, 1.0f, ringColor);

                    string label = node.Name + " · " + node.ArchiveNumber;
                    Vector2 labelSize = activeFont.MeasureText(label);
                    float labelX = screen.X + 9.0f;
                    float labelY = screen.Y - labelSize.Y - 5.0f;
                    if (labelX + labelSize.X + 10.0f > bounds.Right)
                    {
                        labelX = screen.X - labelSize.X - 12.0f;
                    }

                    if (labelY < bounds.Y + 46.0f)
                    {
                        labelY = screen.Y + 7.0f;
                    }

                    RectF labelBox = new RectF(labelX - 4.0f, labelY - 2.0f, labelSize.X + 8.0f, labelSize.Y + 4.0f);
                    Color background = new Color(18, 24, 32, 200);
                    if (keyboardCurrent)
                    {
                        background = new Color(24, 59, 78, 235);
                    }
                    else if (emphasized)
                    {
                        background = new Color(89, 69, 24, 225);
                    }
                    else if (hovered)
                    {
                        background = new Color(40, 48, 58, 235);
                    }

                    canvas.FillRectangle(labelBox, background);
                    canvas.DrawText(label, new Vector2(labelX, labelY), activeFont, ringColor);
                }
            }
            finally
            {
                canvas.PopClip();
            }

            if (this.visibleNodeIds.Count == 0)
            {
                Color emptyBackground = new Color(18, 24, 32, 225);
                float emptyWidth = MathF.Max(0.0f, MathF.Min(360.0f, bounds.Width - 40.0f));
                RectF emptyBox = new RectF(bounds.X + 20.0f, bounds.Y + bounds.Height * 0.5f - 18.0f, emptyWidth, 36.0f);
                canvas.FillRectangle(emptyBox, emptyBackground);
                canvas.DrawText(
                    "没有可显示节点；请清除搜索或刷选。",
                    new Vector2(emptyBox.X + 10.0f, emptyBox.Y + 9.0f),
                    activeFont,
                    Color.FromRgb(235, 170, 90));
            }
        }

        /// <summary>
        /// 绘制四个叙事线程、事件时间区间、键盘焦点和悬停状态。
        /// </summary>
        private void DrawTimeline(UiContext ui, Canvas canvas, RectF bounds, IFont activeFont)
        {
            if (bounds.Width <= 1.0f || bounds.Height <= 1.0f)
            {
                return;
            }

            AtlasTimelineModel? model = this.timelineModel;
            if (model == null)
            {
                return;
            }

            canvas.FillRectangle(bounds, ui.Theme.Palette.PanelBackground);
            canvas.DrawRectangle(bounds, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);

            RectF header = new RectF(bounds.X, bounds.Y, bounds.Width, 32.0f);
            RectF headerContent = UiPadding.Symmetric(10.0f, 4.0f).Apply(header);
            RectF resetButton = new RectF(headerContent.Right - 96.0f, headerContent.Y + 1.0f, 96.0f, headerContent.Height - 2.0f);
            RectF titleBounds = new RectF(headerContent.X, headerContent.Y, MathF.Max(0.0f, resetButton.X - headerContent.X - 8.0f), headerContent.Height);
            UiLabel.Draw(
                ui,
                canvas,
                titleBounds,
                "时间轴 · 点击选择，空白拖动刷选；空格按当前事件过滤",
                activeFont);
            ui.PushId("atlas-reset-brush");
            bool reset = UiButton.Draw(ui, canvas, resetButton, "清除刷选", activeFont);
            ui.PopId();
            if (reset)
            {
                this.SetBrush(null);
            }

            RectF body = new RectF(bounds.X, header.Bottom, bounds.Width, MathF.Max(0.0f, bounds.Height - header.Height));
            if (body.Width <= TimelineGutterWidth + 10.0f || body.Height <= 40.0f)
            {
                return;
            }

            RectF scaleBounds = new RectF(
                body.X + TimelineGutterWidth,
                body.Y,
                MathF.Max(0.0f, body.Width - TimelineGutterWidth),
                body.Height);
            TimelineScale scale = new TimelineScale(model.Minimum, model.Maximum, scaleBounds);
            Timeline2DOptions options = new Timeline2DOptions();
            options.HeaderHeight = 36.0f;
            options.LaneHeight = MathF.Max(24.0f, (scaleBounds.Height - options.HeaderHeight) / (float)model.Lanes.Count);
            options.LaneGap = 4.0f;
            options.TickCount = 9;
            options.ShowGrid = true;
            options.ShowLabels = true;
            options.BackgroundColor = ui.Theme.Palette.ControlBackground;
            options.HeaderBackgroundColor = ui.Theme.Palette.ControlBackground;
            options.PlotBackgroundColor = ui.Theme.Palette.PanelBackground;
            options.AxisColor = ui.Theme.Palette.Border;
            options.GridColor = new Color(70, 82, 98, 120);
            options.TextColor = ui.Theme.Palette.Text;
            options.IntervalBorderColor = ui.Theme.Palette.PanelBackground;
            options.BrushFillColor = new Color(80, 145, 235, 65);
            options.BrushBorderColor = ui.Theme.Palette.Focus;

            TimelineViewState? previousViewState = this.timelineViewState;
            TimelineBrush? brush = null;
            if (previousViewState != null)
            {
                brush = previousViewState.Brush;
            }

            TimelineRenderResult renderResult = Timeline2D.Draw(
                canvas,
                scale,
                model.Intervals,
                options,
                activeFont,
                brush);

            ui.PushId("atlas-timeline-keyboard");
            UiInteraction timelineInteraction = ui.Interact(renderResult.PlotArea, true);
            ui.PopId();

            TimelineViewState nextViewState = new TimelineViewState();
            nextViewState.Brush = brush;
            if (previousViewState != null)
            {
                nextViewState.IsDragging = previousViewState.IsDragging;
                nextViewState.DragStartX = previousViewState.DragStartX;
            }

            this.timelineViewState = nextViewState;
            this.HandleTimelineKeyboard(timelineInteraction, renderResult, options, model);
            this.HandleTimelineInput(renderResult, options);
            this.DrawTimelineGutter(ui, canvas, body, renderResult, options, model, activeFont);
            this.DrawTimelineSelection(canvas, renderResult, options, model, activeFont, timelineInteraction.IsFocused);
            if (timelineInteraction.IsFocused)
            {
                canvas.DrawRectangle(renderResult.PlotArea, 2.0f, ui.Theme.Palette.Focus);
            }

            Vector2 mouse = this.Input.MousePosition;
            string hoveredEventId = string.Empty;
            bool inside = renderResult.PlotArea.Contains(mouse) && this.Input.HasMouseFocus;
            if (inside && this.timelineViewState != null && this.timelineViewState.IsDragging == false)
            {
                hoveredEventId = this.HitTimelineEvent(renderResult, options, mouse);
            }

            if (hoveredEventId.Length > 0)
            {
                this.SetTimelineTooltip(hoveredEventId, renderResult, options, model);
            }
            else if (timelineInteraction.IsFocused && this.keyboardEventId.Length > 0)
            {
                this.SetTimelineTooltip(this.keyboardEventId, renderResult, options, model);
            }
        }


        /// <summary>
        /// 时间轴获得焦点后，用左右键浏览本泳道事件、上下键切换泳道。
        /// Enter 选中当前事件，Space 切换单事件时间过滤，Delete 清除过滤。
        /// </summary>
        private void HandleTimelineKeyboard(
            UiInteraction interaction,
            TimelineRenderResult renderResult,
            Timeline2DOptions options,
            AtlasTimelineModel model)
        {
            if (interaction.IsFocused == false)
            {
                return;
            }

            this.EnsureKeyboardEvent(model);
            if (this.keyboardEventId.Length == 0)
            {
                return;
            }

            if (this.Input.WasKeyPressed(KeyCode.Left))
            {
                this.MoveKeyboardEventInLane(model, -1);
            }
            else if (this.Input.WasKeyPressed(KeyCode.Right))
            {
                this.MoveKeyboardEventInLane(model, 1);
            }
            else if (this.Input.WasKeyPressed(KeyCode.Up))
            {
                this.MoveKeyboardEventAcrossLane(model, -1);
            }
            else if (this.Input.WasKeyPressed(KeyCode.Down))
            {
                this.MoveKeyboardEventAcrossLane(model, 1);
            }
            else if (this.Input.WasKeyPressed(KeyCode.Home))
            {
                List<AtlasTimelineEntry> entries = this.GetAllTimelineEntries(model);
                if (entries.Count > 0)
                {
                    this.keyboardEventId = entries[0].EventId;
                }
            }
            else if (this.Input.WasKeyPressed(KeyCode.End))
            {
                List<AtlasTimelineEntry> entries = this.GetAllTimelineEntries(model);
                if (entries.Count > 0)
                {
                    this.keyboardEventId = entries[entries.Count - 1].EventId;
                }
            }

            AtlasTimelineEntry? currentEntry = model.FindEntry(this.keyboardEventId);
            if (currentEntry == null)
            {
                return;
            }

            if (this.Input.WasKeyPressed(KeyCode.Enter))
            {
                AtlasEvent? atlasEvent = this.FindEvent(this.keyboardEventId);
                if (atlasEvent != null)
                {
                    this.SelectEvent(atlasEvent);
                }
            }

            if (this.Input.WasKeyPressed(KeyCode.Space))
            {
                this.ToggleKeyboardEventFilter(currentEntry);
            }

            if (this.Input.WasKeyPressed(KeyCode.Delete))
            {
                this.SetBrush(null);
            }

            this.SetTimelineTooltip(this.keyboardEventId, renderResult, options, model);
        }

        /// <summary>确保时间轴键盘游标指向一个现存事件。</summary>
        private void EnsureKeyboardEvent(AtlasTimelineModel model)
        {
            if (this.keyboardEventId.Length > 0 && model.FindEntry(this.keyboardEventId) != null)
            {
                return;
            }

            if (this.selectionKind == AtlasSelectionKind.Event
                && this.selectedEventId.Length > 0
                && model.FindEntry(this.selectedEventId) != null)
            {
                this.keyboardEventId = this.selectedEventId;
                return;
            }

            List<AtlasTimelineEntry> entries = this.GetAllTimelineEntries(model);
            if (entries.Count > 0)
            {
                this.keyboardEventId = entries[0].EventId;
            }
        }

        /// <summary>在同一泳道内移动到前一个或后一个事件。</summary>
        private void MoveKeyboardEventInLane(AtlasTimelineModel model, int direction)
        {
            AtlasTimelineEntry? current = model.FindEntry(this.keyboardEventId);
            if (current == null)
            {
                return;
            }

            List<AtlasTimelineEntry> laneEntries = this.GetLaneEntries(model, current.Lane);
            if (laneEntries.Count == 0)
            {
                return;
            }

            int currentIndex = FindTimelineEntryIndex(laneEntries, this.keyboardEventId);
            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            int nextIndex = currentIndex + direction;
            if (nextIndex < 0)
            {
                nextIndex = laneEntries.Count - 1;
            }
            else if (nextIndex >= laneEntries.Count)
            {
                nextIndex = 0;
            }

            this.keyboardEventId = laneEntries[nextIndex].EventId;
        }

        /// <summary>切换到相邻泳道，并选择时间上最接近的事件。</summary>
        private void MoveKeyboardEventAcrossLane(AtlasTimelineModel model, int direction)
        {
            AtlasTimelineEntry? current = model.FindEntry(this.keyboardEventId);
            if (current == null || model.Lanes.Count == 0)
            {
                return;
            }

            int lane = current.Lane + direction;
            if (lane < 0)
            {
                lane = model.Lanes.Count - 1;
            }
            else if (lane >= model.Lanes.Count)
            {
                lane = 0;
            }

            AtlasTimelineEntry? nearest = this.FindNearestLaneEntry(model, lane, current.Interval.Start);
            if (nearest != null)
            {
                this.keyboardEventId = nearest.EventId;
            }
        }

        /// <summary>返回某一泳道内按时间排序的事件。</summary>
        private List<AtlasTimelineEntry> GetLaneEntries(AtlasTimelineModel model, int lane)
        {
            List<AtlasTimelineEntry> result = new List<AtlasTimelineEntry>(model.Entries.Count);
            for (int index = 0; index < model.Entries.Count; index++)
            {
                if (model.Entries[index].Lane == lane)
                {
                    result.Add(model.Entries[index]);
                }
            }

            result.Sort(CompareTimelineEntries);
            return result;
        }

        /// <summary>返回全部按时间排序的事件。</summary>
        private List<AtlasTimelineEntry> GetAllTimelineEntries(AtlasTimelineModel model)
        {
            List<AtlasTimelineEntry> result = new List<AtlasTimelineEntry>(model.Entries.Count);
            for (int index = 0; index < model.Entries.Count; index++)
            {
                result.Add(model.Entries[index]);
            }

            result.Sort(CompareTimelineEntries);
            return result;
        }

        /// <summary>在指定泳道内寻找最接近目标时间的事件。</summary>
        private AtlasTimelineEntry? FindNearestLaneEntry(
            AtlasTimelineModel model,
            int lane,
            double targetTime)
        {
            List<AtlasTimelineEntry> entries = this.GetLaneEntries(model, lane);
            AtlasTimelineEntry? result = null;
            double bestDistance = double.MaxValue;
            for (int index = 0; index < entries.Count; index++)
            {
                double distance = Math.Abs(entries[index].Interval.Start - targetTime);
                if (result == null || distance < bestDistance)
                {
                    result = entries[index];
                    bestDistance = distance;
                }
            }

            return result;
        }

        /// <summary>比较两个时间轴事件的时间顺序。</summary>
        private static int CompareTimelineEntries(AtlasTimelineEntry first, AtlasTimelineEntry second)
        {
            int timeComparison = first.Interval.Start.CompareTo(second.Interval.Start);
            if (timeComparison != 0)
            {
                return timeComparison;
            }

            return string.CompareOrdinal(first.EventId, second.EventId);
        }

        /// <summary>查找事件在有序列表中的下标。</summary>
        private static int FindTimelineEntryIndex(IReadOnlyList<AtlasTimelineEntry> entries, string eventId)
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (string.Equals(entries[index].EventId, eventId, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>Space 对当前事件执行可逆的单事件时间过滤。</summary>
        private void ToggleKeyboardEventFilter(AtlasTimelineEntry entry)
        {
            bool alreadyFiltered = this.brushEventIds.Count == 1
                && this.brushEventIds.Contains(entry.EventId);
            if (alreadyFiltered)
            {
                this.SetBrush(null);
                return;
            }

            TimelineBrush brush = new TimelineBrush(entry.Interval.Start, entry.Interval.End);
            this.SetBrush(brush);
        }

        /// <summary>为事件点登记时间与标题提示。</summary>
        private void SetTimelineTooltip(
            string eventId,
            TimelineRenderResult renderResult,
            Timeline2DOptions options,
            AtlasTimelineModel model)
        {
            AtlasTimelineEntry? entry = model.FindEntry(eventId);
            AtlasEvent? atlasEvent = this.FindEvent(eventId);
            if (entry == null || atlasEvent == null)
            {
                return;
            }

            float x = renderResult.Scale.TimeToX(entry.Interval.Start);
            float y = renderResult.PlotArea.Y
                + entry.Lane * options.LaneHeight
                + options.LaneHeight * 0.5f;
            RectF anchor = new RectF(x - 7.0f, y - 7.0f, 14.0f, 14.0f);
            string text = atlasEvent.Title + " · " + atlasEvent.FormatTime();
            this.SetPendingTooltip("event:" + eventId, text, anchor);
        }

        /// <summary>
        /// 绘制左侧泳道名称。
        /// </summary>
        private void DrawTimelineGutter(
            UiContext ui,
            Canvas canvas,
            RectF body,
            TimelineRenderResult renderResult,
            Timeline2DOptions options,
            AtlasTimelineModel model,
            IFont activeFont)
        {
            RectF gutter = new RectF(body.X, body.Y, TimelineGutterWidth, body.Height);
            canvas.FillRectangle(gutter, ui.Theme.Palette.ControlBackground);
            canvas.DrawLine(
                new Vector2(gutter.Right - 1.0f, gutter.Y),
                new Vector2(gutter.Right - 1.0f, gutter.Bottom),
                1.0f,
                ui.Theme.Palette.Border);
            for (int index = 0; index < model.Lanes.Count; index++)
            {
                AtlasTimelineLane lane = model.Lanes[index];
                float laneY = renderResult.PlotArea.Y + lane.Lane * options.LaneHeight;
                RectF stripe = new RectF(gutter.X + 8.0f, laneY + 7.0f, 4.0f, MathF.Max(8.0f, options.LaneHeight - 14.0f));
                canvas.FillRectangle(stripe, lane.Color);
                string text = lane.NarrativeTitle + " / " + lane.ThreadTitle;
                Vector2 size = activeFont.MeasureText(text);
                float textY = laneY + (options.LaneHeight - size.Y) * 0.5f;
                RectF clip = new RectF(gutter.X + 16.0f, laneY, gutter.Width - 20.0f, options.LaneHeight);
                canvas.PushClip(clip);
                try
                {
                    canvas.DrawText(text, new Vector2(clip.X, textY), activeFont, ui.Theme.Palette.Text);
                }
                finally
                {
                    canvas.PopClip();
                }
            }
        }

        /// <summary>
        /// 绘制选中事件与时间轴键盘游标。
        /// </summary>
        private void DrawTimelineSelection(
            Canvas canvas,
            TimelineRenderResult renderResult,
            Timeline2DOptions options,
            AtlasTimelineModel model,
            IFont activeFont,
            bool timelineFocused)
        {
            AtlasTimelineEntry? selectedEntry = null;
            if (this.selectionKind == AtlasSelectionKind.Event && this.selectedEventId.Length > 0)
            {
                selectedEntry = model.FindEntry(this.selectedEventId);
            }

            if (selectedEntry != null)
            {
                float selectedX = renderResult.Scale.TimeToX(selectedEntry.Interval.Start);
                float selectedY = renderResult.PlotArea.Y
                    + selectedEntry.Lane * options.LaneHeight
                    + options.LaneHeight * 0.5f;
                Color highlight = Color.FromRgb(255, 224, 138);
                canvas.DrawLine(
                    new Vector2(selectedX, renderResult.PlotArea.Y),
                    new Vector2(selectedX, renderResult.PlotArea.Bottom),
                    1.5f,
                    highlight);
                canvas.DrawCircle(new Vector2(selectedX, selectedY), 7.0f, 2.0f, highlight);
                AtlasEvent? selectedEvent = this.FindEvent(selectedEntry.EventId);
                if (selectedEvent != null)
                {
                    string label = selectedEvent.Title;
                    Vector2 size = activeFont.MeasureText(label);
                    float labelX = selectedX + 8.0f;
                    if (labelX + size.X + 8.0f > renderResult.PlotArea.Right)
                    {
                        labelX = selectedX - size.X - 8.0f;
                    }

                    float labelY = selectedY - size.Y - 7.0f;
                    RectF box = new RectF(labelX - 4.0f, labelY - 2.0f, size.X + 8.0f, size.Y + 4.0f);
                    canvas.FillRectangle(box, new Color(82, 65, 23, 225));
                    canvas.DrawText(label, new Vector2(labelX, labelY), activeFont, highlight);
                }
            }

            if (timelineFocused == false || this.keyboardEventId.Length == 0)
            {
                return;
            }

            AtlasTimelineEntry? keyboardEntry = model.FindEntry(this.keyboardEventId);
            if (keyboardEntry == null)
            {
                return;
            }

            float keyboardX = renderResult.Scale.TimeToX(keyboardEntry.Interval.Start);
            float keyboardY = renderResult.PlotArea.Y
                + keyboardEntry.Lane * options.LaneHeight
                + options.LaneHeight * 0.5f;
            Color keyboardColor = Color.FromRgb(117, 220, 255);
            canvas.DrawCircle(new Vector2(keyboardX, keyboardY), 11.0f, 2.0f, keyboardColor);
            canvas.DrawCircle(new Vector2(keyboardX, keyboardY), 5.0f, 1.5f, keyboardColor);
        }

        /// <summary>
        /// 处理事件选择与时间刷选。
        /// </summary>
        private void HandleTimelineInput(TimelineRenderResult renderResult, Timeline2DOptions options)
        {
            Vector2 mouse = this.Input.MousePosition;
            RectF plot = renderResult.PlotArea;
            bool inside = plot.Contains(mouse) && this.Input.HasMouseFocus;
            if (this.Input.WasMouseButtonPressed(MouseButton.Left) && inside)
            {
                string hitEventId = this.HitTimelineEvent(renderResult, options, mouse);
                if (hitEventId.Length > 0)
                {
                    AtlasEvent? atlasEvent = this.FindEvent(hitEventId);
                    if (atlasEvent != null)
                    {
                        this.SelectEvent(atlasEvent);
                    }
                }
                else
                {
                    this.timelineViewState = new TimelineViewState();
                    this.timelineViewState.IsDragging = true;
                    this.timelineViewState.DragStartX = renderResult.Scale.ClampX(mouse.X);
                    TimelineBrush initial = TimelineInteraction.CreateBrush(
                        renderResult.Scale,
                        mouse.X,
                        mouse.X);
                    this.SetBrush(initial);
                }
            }

            TimelineViewState? state = this.timelineViewState;
            if (state == null)
            {
                return;
            }

            if (state.IsDragging && this.Input.IsMouseButtonDown(MouseButton.Left))
            {
                TimelineBrush updated = TimelineInteraction.CreateBrush(
                    renderResult.Scale,
                    state.DragStartX,
                    mouse.X);
                this.SetBrush(updated);
            }

            if (this.Input.WasMouseButtonReleased(MouseButton.Left) || this.Input.HasMouseFocus == false)
            {
                state.IsDragging = false;
            }
        }

        /// <summary>
        /// 命中一条时间轴事件区间。
        /// </summary>
        private string HitTimelineEvent(TimelineRenderResult renderResult, Timeline2DOptions options, Vector2 mouse)
        {
            float relative = mouse.Y - renderResult.PlotArea.Y;
            if (relative < 0.0f)
            {
                return string.Empty;
            }

            int lane = (int)MathF.Floor(relative / options.LaneHeight);
            AtlasTimelineModel? model = this.timelineModel;
            if (model == null)
            {
                return string.Empty;
            }

            string result = string.Empty;
            float bestDistance = 9.0f;
            for (int index = 0; index < model.Entries.Count; index++)
            {
                AtlasTimelineEntry entry = model.Entries[index];
                if (entry.Lane != lane)
                {
                    continue;
                }

                float x = renderResult.Scale.TimeToX(entry.Interval.Start);
                float distance = MathF.Abs(mouse.X - x);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    result = entry.EventId;
                }
            }

            return result;
        }

        /// <summary>
        /// 绘制右侧只读属性面板。
        /// </summary>
        private void DrawInspector(UiContext ui, Canvas canvas, RectF bounds, IFont activeFont)
        {
            if (bounds.Width <= 1.0f || bounds.Height <= 1.0f)
            {
                return;
            }

            canvas.FillRectangle(bounds, ui.Theme.Palette.PanelBackground);
            canvas.DrawRectangle(bounds, ui.Theme.Metrics.BorderThickness, ui.Theme.Palette.Border);
            RectF header = new RectF(bounds.X, bounds.Y, bounds.Width, 48.0f);
            canvas.FillRectangle(header, ui.Theme.Palette.ControlBackground);
            canvas.DrawLine(
                new Vector2(header.X, header.Bottom),
                new Vector2(header.Right, header.Bottom),
                1.0f,
                ui.Theme.Palette.Border);
            string headerText = this.GetInspectorHeader();
            UiLabel.Draw(ui, canvas, header, headerText, activeFont);

            RectF content = new RectF(
                bounds.X + 1.0f,
                header.Bottom + 1.0f,
                MathF.Max(0.0f, bounds.Width - 2.0f),
                MathF.Max(0.0f, bounds.Height - header.Height - 2.0f));
            float textWidth = MathF.Max(40.0f, content.Width - 28.0f);
            List<AtlasInspectorLine> lines = this.BuildInspectorLines(ui, textWidth, activeFont);
            float contentHeight = 8.0f;
            for (int index = 0; index < lines.Count; index++)
            {
                contentHeight = contentHeight + lines[index].Height;
            }

            ui.PushId("atlas-inspector-scroll");
            UiScrollViewScope scope = UiScrollView.Begin(
                ui,
                canvas,
                content,
                this.inspectorScrollState,
                contentHeight);
            float y = scope.ContentOrigin.Y + 6.0f;
            for (int index = 0; index < lines.Count; index++)
            {
                AtlasInspectorLine line = lines[index];
                if (line.Text.Length > 0)
                {
                    canvas.DrawText(
                        line.Text,
                        new Vector2(scope.ContentOrigin.X + 12.0f + line.Indent, y + 2.0f),
                        activeFont,
                        line.Color);
                }

                y = y + line.Height;
            }

            scope.End();
            ui.PopId();
        }

        /// <summary>
        /// 构建当前选择的只读属性行。
        /// </summary>
        private List<AtlasInspectorLine> BuildInspectorLines(UiContext ui, float maxWidth, IFont activeFont)
        {
            List<AtlasInspectorLine> lines = new List<AtlasInspectorLine>(40);
            if (this.selectionKind == AtlasSelectionKind.Event)
            {
                this.BuildEventInspector(lines, ui, maxWidth, activeFont);
                return lines;
            }

            if (this.selectionKind == AtlasSelectionKind.Person)
            {
                this.BuildPersonInspector(lines, ui, maxWidth, activeFont);
                return lines;
            }

            AtlasTextLayout.AppendWrapped(
                lines,
                "尚未选择实体。点击地图节点，或点击时间轴上的事件。",
                ui.Theme.Palette.MutedText,
                0.0f,
                maxWidth,
                InspectorLineHeight,
                activeFont);
            return lines;
        }

        /// <summary>构建事件属性。</summary>
        private void BuildEventInspector(
            List<AtlasInspectorLine> lines,
            UiContext ui,
            float maxWidth,
            IFont activeFont)
        {
            AtlasEvent? atlasEvent = this.FindEvent(this.selectedEventId);
            if (atlasEvent == null)
            {
                lines.Add(new AtlasInspectorLine("事件不存在。", ui.Theme.Palette.Danger, 0.0f, InspectorLineHeight));
                return;
            }

            AddHeading(lines, "事件 · " + atlasEvent.Title, ui.Theme.Palette.Warning, activeFont, maxWidth);
            AddKeyValue(lines, "时间", atlasEvent.FormatTime(), ui, activeFont, maxWidth);
            AddKeyValue(lines, "类型", AtlasDisplayText.FormatKind(atlasEvent.Kind), ui, activeFont, maxWidth);
            AddKeyValue(
                lines,
                "核验",
                AtlasDisplayText.FormatVerification(atlasEvent.VerificationStatus),
                ui,
                activeFont,
                maxWidth);
            AddParagraph(lines, atlasEvent.Summary, ui.Theme.Palette.Text, ui, activeFont, maxWidth);

            AddSectionTitle(lines, "参与者", ui.Theme.Palette.Info, activeFont, maxWidth);
            for (int index = 0; index < atlasEvent.Participants.Count; index++)
            {
                AtlasParticipant participant = atlasEvent.Participants[index];
                AtlasMapNode? node = this.FindNode(participant.IdentityKey);
                string name = participant.Label;
                if (node != null)
                {
                    name = node.Name;
                }

                string text = AtlasDisplayText.FormatRole(participant.Role) + "：" + name;
                AtlasTextLayout.AppendWrapped(
                    lines,
                    text,
                    ui.Theme.Palette.Text,
                    8.0f,
                    maxWidth,
                    InspectorLineHeight,
                    activeFont);
            }

            AddSectionTitle(lines, "叙事位置", ui.Theme.Palette.Info, activeFont, maxWidth);
            AtlasTimelineModel? model = this.timelineModel;
            if (model != null)
            {
                AtlasTimelineEntry? entry = model.FindEntry(atlasEvent.Id);
                if (entry != null)
                {
                    AtlasTextLayout.AppendWrapped(
                        lines,
                        entry.NarrativeTitle + " / " + entry.ThreadTitle,
                        ui.Theme.Palette.Text,
                        8.0f,
                        maxWidth,
                        InspectorLineHeight,
                        activeFont);
                }
            }

            AddSectionTitle(lines, "标签", ui.Theme.Palette.Info, activeFont, maxWidth);
            AddParagraph(lines, FormatStrings(atlasEvent.Tags), ui.Theme.Palette.Text, ui, activeFont, maxWidth, 8.0f);
            AddSectionTitle(lines, "来源", ui.Theme.Palette.Info, activeFont, maxWidth);
            if (this.catalog != null)
            {
                AddParagraph(
                    lines,
                    this.catalog.FormatSources(atlasEvent.Sources),
                    ui.Theme.Palette.MutedText,
                    ui,
                    activeFont,
                    maxWidth,
                    8.0f);
            }

            AddHint(lines, "地图已高亮此事件的参与者；点击节点可切换到人物属性。", ui, activeFont, maxWidth);
        }

        /// <summary>构建人物或参与者属性。</summary>
        private void BuildPersonInspector(
            List<AtlasInspectorLine> lines,
            UiContext ui,
            float maxWidth,
            IFont activeFont)
        {
            AtlasMapNode? node = this.FindNode(this.selectedNodeIdentity);
            if (node == null)
            {
                lines.Add(new AtlasInspectorLine("节点不存在。", ui.Theme.Palette.Danger, 0.0f, InspectorLineHeight));
                return;
            }

            AtlasPerson? person = null;
            if (string.IsNullOrWhiteSpace(node.PersonId) == false && this.catalog != null)
            {
                person = this.catalog.FindPerson(node.PersonId);
            }

            AddHeading(lines, "科学家 · " + node.Name, ui.Theme.Palette.Focus, activeFont, maxWidth);
            if (person != null && person.EnglishName.Length > 0)
            {
                AddParagraph(
                    lines,
                    person.EnglishName,
                    ui.Theme.Palette.MutedText,
                    ui,
                    activeFont,
                    maxWidth,
                    0.0f);
            }

            AddKeyValue(lines, "档案", node.ArchiveNumber, ui, activeFont, maxWidth);
            if (person == null)
            {
                AddParagraph(
                    lines,
                    "此参与者来自事件 label，未关联 108 人物档案。",
                    ui.Theme.Palette.Warning,
                    ui,
                    activeFont,
                    maxWidth);
            }
            else
            {
                AddKeyValue(lines, "生卒", person.FormatLifeSpan(), ui, activeFont, maxWidth);
                AddKeyValue(
                    lines,
                    "核验",
                    AtlasDisplayText.FormatVerification(person.VerificationStatus),
                    ui,
                    activeFont,
                    maxWidth);
                AddKeyValue(
                    lines,
                    "领域",
                    AtlasDisplayText.FormatFields(person.Fields),
                    ui,
                    activeFont,
                    maxWidth);
                AddParagraph(lines, person.Summary, ui.Theme.Palette.Text, ui, activeFont, maxWidth);
            }

            AddKeyValue(
                lines,
                "位置",
                AtlasDisplayText.FormatCoordinate(node.Longitude, node.Latitude),
                ui,
                activeFont,
                maxWidth);

            AddSectionTitle(lines, "关联事件", ui.Theme.Palette.Info, activeFont, maxWidth);
            for (int index = 0; index < node.EventIds.Count; index++)
            {
                AtlasEvent? atlasEvent = this.FindEvent(node.EventIds[index]);
                if (atlasEvent == null)
                {
                    continue;
                }

                string text = atlasEvent.Title + "（" + atlasEvent.FormatTime() + "）";
                AtlasTextLayout.AppendWrapped(
                    lines,
                    text,
                    ui.Theme.Palette.Text,
                    8.0f,
                    maxWidth,
                    InspectorLineHeight,
                    activeFont);
            }

            if (person != null)
            {
                AddSectionTitle(lines, "档案状态", ui.Theme.Palette.Info, activeFont, maxWidth);
                AddParagraph(
                    lines,
                    person.ArchiveStatus,
                    ui.Theme.Palette.MutedText,
                    ui,
                    activeFont,
                    maxWidth,
                    8.0f);
                AddSectionTitle(lines, "来源", ui.Theme.Palette.Info, activeFont, maxWidth);
                if (this.catalog != null)
                {
                    AddParagraph(
                        lines,
                        this.catalog.FormatSources(person.Sources),
                        ui.Theme.Palette.MutedText,
                        ui,
                        activeFont,
                        maxWidth,
                        8.0f);
                }
            }

            AddHint(lines, "点击时间轴事件可切换到事件属性，并在地图上高亮事件参与者。", ui, activeFont, maxWidth);
        }

        /// <summary>添加标题行。</summary>
        private static void AddHeading(
            List<AtlasInspectorLine> lines,
            string text,
            Color color,
            IFont activeFont,
            float maxWidth)
        {
            AtlasTextLayout.AppendWrapped(lines, text, color, 0.0f, maxWidth, InspectorHeadingHeight, activeFont);
        }

        /// <summary>添加小节标题。</summary>
        private static void AddSectionTitle(
            List<AtlasInspectorLine> lines,
            string title,
            Color color,
            IFont activeFont,
            float maxWidth)
        {
            AtlasInspectorLine spacer = new AtlasInspectorLine(string.Empty, color, 0.0f, 7.0f);
            lines.Add(spacer);
            AtlasTextLayout.AppendWrapped(lines, title, color, 0.0f, maxWidth, InspectorLineHeight, activeFont);
        }

        /// <summary>添加标签和值。</summary>
        private static void AddKeyValue(
            List<AtlasInspectorLine> lines,
            string label,
            string value,
            UiContext ui,
            IFont activeFont,
            float maxWidth)
        {
            AtlasTextLayout.AppendWrapped(
                lines,
                label + "：" + value,
                ui.Theme.Palette.Text,
                0.0f,
                maxWidth,
                InspectorLineHeight,
                activeFont);
        }

        /// <summary>添加普通段落。</summary>
        private static void AddParagraph(
            List<AtlasInspectorLine> lines,
            string text,
            Color color,
            UiContext ui,
            IFont activeFont,
            float maxWidth)
        {
            AddParagraph(lines, text, color, ui, activeFont, maxWidth, 0.0f);
        }

        /// <summary>添加带缩进的普通段落。</summary>
        private static void AddParagraph(
            List<AtlasInspectorLine> lines,
            string text,
            Color color,
            UiContext ui,
            IFont activeFont,
            float maxWidth,
            float indent)
        {
            string value = text;
            if (string.IsNullOrWhiteSpace(value))
            {
                value = "未录入";
            }

            AtlasTextLayout.AppendWrapped(
                lines,
                value,
                color,
                8.0f + indent,
                MathF.Max(20.0f, maxWidth - indent),
                InspectorLineHeight,
                activeFont);
        }

        /// <summary>添加底部提示。</summary>
        private static void AddHint(
            List<AtlasInspectorLine> lines,
            string text,
            UiContext ui,
            IFont activeFont,
            float maxWidth)
        {
            lines.Add(new AtlasInspectorLine(string.Empty, ui.Theme.Palette.MutedText, 0.0f, 8.0f));
            AtlasTextLayout.AppendWrapped(
                lines,
                text,
                ui.Theme.Palette.MutedText,
                0.0f,
                maxWidth,
                InspectorLineHeight,
                activeFont);
        }

        /// <summary>把字符串数组拼接为可读文本。</summary>
        private static string FormatStrings(IReadOnlyList<string> values)
        {
            if (values.Count == 0)
            {
                return "未录入";
            }

            StringBuilder builder = new StringBuilder();
            for (int index = 0; index < values.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(" / ");
                }

                builder.Append(values[index]);
            }

            return builder.ToString();
        }

        /// <summary>选择初始事件。</summary>
        private void SelectInitialEvent(AtlasCatalog loadedCatalog)
        {
            if (loadedCatalog.Narratives.Count == 0)
            {
                return;
            }

            AtlasNarrative narrative = loadedCatalog.Narratives[0];
            if (narrative.Threads.Count == 0)
            {
                return;
            }

            AtlasThread thread = narrative.Threads[0];
            if (thread.EventIds.Count == 0)
            {
                return;
            }

            AtlasEvent? atlasEvent = loadedCatalog.FindEvent(thread.EventIds[0]);
            if (atlasEvent != null)
            {
                this.SelectEvent(atlasEvent);
            }
        }

        /// <summary>选择事件并更新地图高亮。</summary>
        private void SelectEvent(AtlasEvent atlasEvent)
        {
            if (atlasEvent == null)
            {
                throw new ArgumentNullException(nameof(atlasEvent));
            }

            this.selectionKind = AtlasSelectionKind.Event;
            this.selectedEventId = atlasEvent.Id;
            this.keyboardEventId = atlasEvent.Id;
            this.selectedNodeIdentity = string.Empty;
            this.selectedNodeIds.Clear();
            for (int index = 0; index < atlasEvent.Participants.Count; index++)
            {
                AtlasParticipant participant = atlasEvent.Participants[index];
                if (this.nodeByIdentity.ContainsKey(participant.IdentityKey))
                {
                    this.selectedNodeIds.Add(participant.IdentityKey);
                }
            }

            this.inspectorScrollState.OffsetY = 0.0f;
        }

        /// <summary>选择地图节点并更新属性面板。</summary>
        private void SelectNode(AtlasMapNode node)
        {
            if (node == null)
            {
                throw new ArgumentNullException(nameof(node));
            }

            this.selectionKind = AtlasSelectionKind.Person;
            this.selectedNodeIdentity = node.IdentityKey;
            this.keyboardNodeIdentity = node.IdentityKey;
            this.selectedEventId = string.Empty;
            this.selectedNodeIds.Clear();
            this.selectedNodeIds.Add(node.IdentityKey);
            this.inspectorScrollState.OffsetY = 0.0f;
        }

        /// <summary>按参与者键查找地图节点。</summary>
        private AtlasMapNode? FindNode(string identityKey)
        {
            AtlasMapNode? node;
            if (this.nodeByIdentity.TryGetValue(identityKey, out node))
            {
                return node;
            }

            return null;
        }

        /// <summary>按 id 查找事件。</summary>
        private AtlasEvent? FindEvent(string eventId)
        {
            AtlasCatalog? currentCatalog = this.catalog;
            if (currentCatalog == null)
            {
                return null;
            }

            return currentCatalog.FindEvent(eventId);
        }

        /// <summary>取得事件总数；目录未装载时返回 0。</summary>
        private string GetCatalogEventCount()
        {
            AtlasCatalog? currentCatalog = this.catalog;
            if (currentCatalog == null)
            {
                return "0";
            }

            return currentCatalog.Events.Count.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>取得属性面板标题。</summary>
        private string GetInspectorHeader()
        {
            if (this.selectionKind == AtlasSelectionKind.Event)
            {
                return "属性面板 · 事件";
            }

            if (this.selectionKind == AtlasSelectionKind.Person)
            {
                return "属性面板 · 科学家";
            }

            return "属性面板";
        }

        /// <summary>把关键词应用到科学家、档案号和事件参与者。</summary>
        private void ApplySearchFilter()
        {
            this.searchNodeIds.Clear();
            string query = this.searchState.Text.Trim();
            if (query.Length == 0)
            {
                for (int index = 0; index < this.nodes.Count; index++)
                {
                    this.searchNodeIds.Add(this.nodes[index].IdentityKey);
                }

                this.RebuildVisibleNodeIds();
                return;
            }

            for (int index = 0; index < this.nodes.Count; index++)
            {
                AtlasMapNode node = this.nodes[index];
                if (MatchesNode(node, query))
                {
                    this.searchNodeIds.Add(node.IdentityKey);
                }
            }

            AtlasCatalog? currentCatalog = this.catalog;
            if (currentCatalog != null)
            {
                for (int index = 0; index < currentCatalog.Events.Count; index++)
                {
                    AtlasEvent atlasEvent = currentCatalog.Events[index];
                    if (MatchesEvent(atlasEvent, query) == false)
                    {
                        continue;
                    }

                    for (int participantIndex = 0; participantIndex < atlasEvent.Participants.Count; participantIndex++)
                    {
                        string identityKey = atlasEvent.Participants[participantIndex].IdentityKey;
                        if (this.nodeByIdentity.ContainsKey(identityKey))
                        {
                            this.searchNodeIds.Add(identityKey);
                        }
                    }
                }
            }

            this.RebuildVisibleNodeIds();
        }

        /// <summary>判断节点是否匹配关键词。</summary>
        private bool MatchesNode(AtlasMapNode node, string query)
        {
            if (ContainsIgnoreCase(node.Name, query)
                || ContainsIgnoreCase(node.ArchiveNumber, query)
                || ContainsIgnoreCase(node.IdentityKey, query))
            {
                return true;
            }

            AtlasPerson? person = null;
            AtlasCatalog? currentCatalog = this.catalog;
            if (currentCatalog != null && string.IsNullOrWhiteSpace(node.PersonId) == false)
            {
                person = currentCatalog.FindPerson(node.PersonId);
            }

            if (person == null)
            {
                return false;
            }

            if (ContainsIgnoreCase(person.EnglishName, query)
                || ContainsIgnoreCase(person.Summary, query)
                || ContainsIgnoreCase(AtlasDisplayText.FormatFields(person.Fields), query))
            {
                return true;
            }

            return false;
        }

        /// <summary>判断事件是否匹配关键词。</summary>
        private static bool MatchesEvent(AtlasEvent atlasEvent, string query)
        {
            if (ContainsIgnoreCase(atlasEvent.Title, query)
                || ContainsIgnoreCase(atlasEvent.Id, query)
                || ContainsIgnoreCase(atlasEvent.Summary, query))
            {
                return true;
            }

            for (int index = 0; index < atlasEvent.Tags.Count; index++)
            {
                if (ContainsIgnoreCase(atlasEvent.Tags[index], query))
                {
                    return true;
                }
            }

            for (int index = 0; index < atlasEvent.Participants.Count; index++)
            {
                if (ContainsIgnoreCase(atlasEvent.Participants[index].Label, query))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>大小写不敏感包含判断。</summary>
        private static bool ContainsIgnoreCase(string text, string query)
        {
            if (text == null)
            {
                return false;
            }

            return text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// 合并关键词过滤与时间刷选，刷新可见节点集合。
        /// </summary>
        private void RebuildVisibleNodeIds()
        {
            this.visibleNodeIds.Clear();
            for (int index = 0; index < this.nodes.Count; index++)
            {
                AtlasMapNode node = this.nodes[index];
                if (this.searchNodeIds.Contains(node.IdentityKey) == false)
                {
                    continue;
                }

                if (this.brushEventIds.Count > 0)
                {
                    bool matched = false;
                    for (int eventIndex = 0; eventIndex < node.EventIds.Count; eventIndex++)
                    {
                        if (this.brushEventIds.Contains(node.EventIds[eventIndex]))
                        {
                            matched = true;
                            break;
                        }
                    }

                    if (matched == false)
                    {
                        continue;
                    }
                }

                this.visibleNodeIds.Add(node.IdentityKey);
            }
        }

        /// <summary>
        /// 设置或清除时间刷选，并同步刷选事件与地图节点。
        /// </summary>
        private void SetBrush(TimelineBrush? brush)
        {
            this.brushEventIds.Clear();
            if (brush == null)
            {
                if (this.timelineViewState != null)
                {
                    this.timelineViewState.Brush = null;
                }

                this.RebuildVisibleNodeIds();
                return;
            }

            AtlasTimelineModel? model = this.timelineModel;
            if (model != null)
            {
                for (int index = 0; index < model.Intervals.Count; index++)
                {
                    TimelineInterval interval = model.Intervals[index];
                    if (brush.Intersects(interval.Start, interval.End))
                    {
                        this.brushEventIds.Add(interval.Id);
                    }
                }
            }

            if (this.timelineViewState != null)
            {
                this.timelineViewState.Brush = brush;
            }

            this.RebuildVisibleNodeIds();
        }


        /// <summary>保存地图视口与绘制选项。</summary>
        private sealed class Map2DViewState
        {
            private readonly MapViewport viewport;
            private readonly Map2DOptions options;

            /// <summary>创建地图视图状态。</summary>
            internal Map2DViewState(MapViewport viewport, Map2DOptions options)
            {
                if (viewport == null)
                {
                    throw new ArgumentNullException(nameof(viewport));
                }

                if (options == null)
                {
                    throw new ArgumentNullException(nameof(options));
                }

                this.viewport = viewport;
                this.options = options;
                this.IsDragging = false;
            }

            /// <summary>地图视口。</summary>
            internal MapViewport Viewport
            {
                get
                {
                    return this.viewport;
                }
            }

            /// <summary>地图绘制选项。</summary>
            internal Map2DOptions Options
            {
                get
                {
                    return this.options;
                }
            }

            /// <summary>是否正在拖动地图。</summary>
            internal bool IsDragging;
        }

        /// <summary>保存时间轴拖动与刷选状态。</summary>
        private sealed class TimelineViewState
        {
            /// <summary>创建空时间轴状态。</summary>
            internal TimelineViewState()
            {
                this.IsDragging = false;
                this.DragStartX = 0.0f;
            }

            /// <summary>是否正在拖动刷选。</summary>
            internal bool IsDragging;

            /// <summary>刷选起始屏幕 x。</summary>
            internal float DragStartX;

            /// <summary>当前刷选。</summary>
            internal TimelineBrush? Brush;
        }
    }
}