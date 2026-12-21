using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ScienceFramework.Core;
using ScienceFramework.Graphics;
using ScienceFramework.Platform.SDL;
using ScienceFramework.Resource;
using ScienceFramework.UI;

namespace ScienceFramework.Samples.UiGallery
{
    /// <summary>
    /// UiGallery：集中展示 ScienceFramework 当前全部 UI 控件、纯键盘操作与十万行树虚拟化。
    /// <para>
    /// 有窗口时加载真实中文字体；无窗口时使用固定字宽占位字体，仅执行布局与交互逻辑，
    /// 便于 CI 在没有图形设备的环境中验证示例不会崩溃。
    /// </para>
    /// </summary>
    internal sealed class UiGalleryApplication : ScienceApplication
    {
        /// <summary>字体资源虚拟路径。</summary>
        private const string FontAssetPath = "assets://fonts/NotoSansSC-Variable.ttf";

        /// <summary>树的分组数量。</summary>
        private const int TreeGroupCount = 100;

        /// <summary>每个分组的叶节点数量。</summary>
        private const int TreeLeavesPerGroup = 999;

        /// <summary>树行高。</summary>
        private const float TreeRowHeight = 20.0f;

        private readonly SdlHost? platformHost;
        private readonly ContentRoot contentRoot;
        private readonly int frameLimit;
        private Canvas? canvas;
        private ResourceManager? resourceManager;
        private readonly GalleryListRenderer listRenderer;
        private readonly GalleryTreeRenderer treeRenderer;
        private readonly List<string> listItems;
        private readonly List<TreeViewRow<string>> treeRows;
        private readonly List<PropertyDescriptor> properties;
        private readonly List<PopupMenuItem> menuItems;
        private readonly string[] helpLines;
        private readonly ListViewState listState;
        private readonly TreeViewState treeState;
        private readonly ScrollViewState helpScrollState;
        private readonly TextBoxState inputState;
        private readonly SplitterState splitterState;
        private readonly PopupMenuState menuState;
        private readonly TooltipState themeTooltipState;
        private readonly PanelState helpPanelState;
        private readonly string[] modeOptions;

        private IFont? font;
        private UiContext? uiContext;
        private float viewportWidth;
        private float viewportHeight;
        private float viewportDpiScale;
        private bool darkTheme;
        private bool autoScrollTree;
        private int renderCount;
        private int lastTreeExpansionVersion;
        private RectF themeButtonBounds;
        private string propertyTitle;
        private string propertyShowGrid;
        private string propertyDensity;
        private string propertyMode;
        private float demoSliderValue;

        /// <summary>创建 UiGallery 应用。</summary>
        /// <param name="platformHost">SDL 宿主；无窗口模式为 null。</param>
        /// <param name="contentRoot">内容根。</param>
        /// <param name="frameLimit">帧数上限；0 表示由用户关闭。</param>
        public UiGalleryApplication(SdlHost? platformHost, ContentRoot contentRoot, int frameLimit)
        {
            this.platformHost = platformHost;
            this.contentRoot = contentRoot;
            this.frameLimit = frameLimit;
            this.listRenderer = new GalleryListRenderer();
            this.treeRenderer = new GalleryTreeRenderer();
            this.listItems = new List<string>(32);
            this.treeRows = new List<TreeViewRow<string>>(TreeGroupCount * (TreeLeavesPerGroup + 1) + 1);
            this.properties = new List<PropertyDescriptor>(4);
            this.menuItems = new List<PopupMenuItem>(3);
            this.helpLines = new string[18];
            this.listState = new ListViewState();
            this.treeState = new TreeViewState();
            this.helpScrollState = new ScrollViewState();
            this.inputState = new TextBoxState("在这里测试中文输入法");
            this.splitterState = new SplitterState(0.34f, 0.18f, 0.62f);
            this.menuState = new PopupMenuState("gallery-menu");
            this.themeTooltipState = new TooltipState();
            this.helpPanelState = new PanelState(760.0f, 96.0f, 460.0f, 260.0f);
            this.modeOptions = new string[3];
            this.modeOptions[0] = "实时";
            this.modeOptions[1] = "平衡";
            this.modeOptions[2] = "省电";
            this.propertyTitle = "UiGallery 属性";
            this.propertyShowGrid = "true";
            this.propertyDensity = "1.25";
            this.propertyMode = "实时";
            this.darkTheme = false;
            this.autoScrollTree = true;
            this.viewportWidth = 0.0f;
            this.viewportHeight = 0.0f;
            this.viewportDpiScale = 0.0f;
            this.lastTreeExpansionVersion = 0;
            this.themeButtonBounds = new RectF(0.0f, 0.0f, 0.0f, 0.0f);
            this.demoSliderValue = 55.0f;
        }

        /// <summary>填写窗口配置。</summary>
        /// <param name="config">待填写配置。</param>
        protected override void OnConfigure(AppConfig config)
        {
            config.Title = "ScienceFramework · UiGallery";
            config.Width = 1280;
            config.Height = 800;
            config.Resizable = true;
            config.VSync = true;
            config.UseFixedTimestep = false;
            if (this.frameLimit > 0)
            {
                config.MaxFrames = this.frameLimit;
            }
        }

        /// <summary>装载字体、列表数据、十万行树与属性描述符。</summary>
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
                    manager.Register<IFont>(new SdlFontResourceLoader(this.Renderer, 17.0f, window.DpiScale));
                    this.font = manager.Load<IFont>(FontAssetPath);
                }
            }

            if (this.font == null)
            {
                this.font = new GalleryFallbackFont();
            }

            this.BuildData();
            this.BuildProperties();
            this.BuildMenu();
            this.BuildHelpLines();
        }

        /// <summary>释放资源管理器与字体缓存。</summary>
        protected override void OnShutdown()
        {
            ResourceManager? manager = this.resourceManager;
            if (manager != null)
            {
                manager.Dispose();
            }

            this.font = null;
            this.uiContext = null;
        }
        /// <summary>绘制一帧 UiGallery。</summary>
        /// <param name="time">当前帧时间。</param>
        protected override void OnRender(FrameTime time)
        {
            this.renderCount = this.renderCount + 1;
            UiTheme activeTheme = this.darkTheme ? UiTheme.Dark : UiTheme.Light;
            this.Renderer.BeginFrame();
            this.Renderer.Clear(activeTheme.Palette.WindowBackground);

            Canvas? currentCanvas = this.canvas;
            IFont? currentFont = this.font;
            if (currentCanvas == null || currentFont == null)
            {
                throw new InvalidOperationException("UiGallery 尚未完成画布或字体装载。");
            }

            currentCanvas.Reset();
            this.EnsureUiContext();
            UiContext? currentUi = this.uiContext;
            if (currentUi == null)
            {
                throw new InvalidOperationException("UiGallery 尚未创建 UI 上下文。");
            }

            currentUi.Theme = activeTheme;
            if (this.treeState.ExpansionVersion != this.lastTreeExpansionVersion)
            {
                this.BuildTreeRows();
                this.lastTreeExpansionVersion = this.treeState.ExpansionVersion;
            }

            currentUi.BeginFrame();
            this.DrawGallery(currentUi, currentCanvas, currentFont, time);
            currentUi.EndFrame();

            if (this.renderCount % 60 == 0)
            {
                Console.WriteLine(
                    "[UiGallery] 帧 " + this.renderCount.ToString(CultureInfo.InvariantCulture) +
                    "，FPS " + time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture) +
                    "，树行 " + this.treeRows.Count.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>确保 UI 上下文与当前逻辑视口和 DPI 一致。</summary>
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
                UiTheme theme = this.darkTheme ? UiTheme.Dark : UiTheme.Light;
                this.uiContext = new UiContext(
                    currentCanvas,
                    this.Input,
                    new Vector2(width, height),
                    dpiScale,
                    theme,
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

        /// <summary>创建列表、树和默认展开状态。</summary>
        private void BuildData()
        {
            List<string> items = this.listItems;
            items.Clear();
            for (int index = 0; index < 32; index++)
            {
                items.Add("控件示例 " + (index + 1).ToString("D2", CultureInfo.InvariantCulture));
            }

            this.treeState.ToggleExpanded("root");
            for (int groupIndex = 0; groupIndex < TreeGroupCount; groupIndex++)
            {
                this.treeState.ToggleExpanded(CreateGroupId(groupIndex));
            }

            this.treeState.Select("group-0-leaf-0");
            this.BuildTreeRows();
            this.lastTreeExpansionVersion = this.treeState.ExpansionVersion;
        }

        /// <summary>按当前展开状态重建十万行可见树。</summary>
        private void BuildTreeRows()
        {
            List<TreeViewRow<string>> rows = this.treeRows;
            rows.Clear();
            rows.Add(new TreeViewRow<string>("root", "十万行虚拟化树", 0, true));
            if (this.treeState.IsExpanded("root") == false)
            {
                return;
            }

            for (int groupIndex = 0; groupIndex < TreeGroupCount; groupIndex++)
            {
                string groupId = CreateGroupId(groupIndex);
                string groupLabel = "分组 " + groupIndex.ToString("D3", CultureInfo.InvariantCulture);
                rows.Add(new TreeViewRow<string>(groupId, groupLabel, 1, true));
                if (this.treeState.IsExpanded(groupId) == false)
                {
                    continue;
                }

                for (int leafIndex = 0; leafIndex < TreeLeavesPerGroup; leafIndex++)
                {
                    string leafId = "group-" + groupIndex.ToString(CultureInfo.InvariantCulture) +
                        "-leaf-" + leafIndex.ToString(CultureInfo.InvariantCulture);
                    string leafLabel = "叶节点 " + groupIndex.ToString("D3", CultureInfo.InvariantCulture) +
                        " / " + leafIndex.ToString("D4", CultureInfo.InvariantCulture);
                    rows.Add(new TreeViewRow<string>(leafId, leafLabel, 2, false));
                }
            }
        }

        /// <summary>创建分组稳定 id。</summary>
        private static string CreateGroupId(int groupIndex)
        {
            return "group-" + groupIndex.ToString(CultureInfo.InvariantCulture);
        }
        /// <summary>创建属性面板的显式描述符。</summary>
        private void BuildProperties()
        {
            PropertyAccessor titleAccessor = new PropertyAccessor(
                new Func<string>(this.GetPropertyTitle),
                new Action<string>(this.SetPropertyTitle));
            PropertyAccessor gridAccessor = new PropertyAccessor(
                new Func<string>(this.GetPropertyShowGrid),
                new Action<string>(this.SetPropertyShowGrid));
            PropertyAccessor densityAccessor = new PropertyAccessor(
                new Func<string>(this.GetPropertyDensity),
                new Action<string>(this.SetPropertyDensity));
            PropertyAccessor modeAccessor = new PropertyAccessor(
                new Func<string>(this.GetPropertyMode),
                new Action<string>(this.SetPropertyMode));
            this.properties.Clear();
            this.properties.Add(PropertyDescriptor.CreateText("property-title", "标题", titleAccessor));
            this.properties.Add(PropertyDescriptor.CreateBoolean("property-grid", "显示网格", gridAccessor));
            this.properties.Add(PropertyDescriptor.CreateNumber("property-density", "密度", densityAccessor, 0.2f, 3.0f));
            this.properties.Add(PropertyDescriptor.CreateChoice("property-mode", "模式", modeAccessor, this.modeOptions));
        }

        /// <summary>创建主菜单项。</summary>
        private void BuildMenu()
        {
            this.menuItems.Clear();
            this.menuItems.Add(new PopupMenuItem("theme", "切换浅色/深色主题", true));
            this.menuItems.Add(new PopupMenuItem("auto-scroll", "切换树自动滚动", true));
            this.menuItems.Add(new PopupMenuItem("exit", "退出 UiGallery", true));
        }

        /// <summary>创建键盘与控件覆盖说明。</summary>
        private void BuildHelpLines()
        {
            this.helpLines[0] = "控件覆盖：Label / Button / Toggle / Slider / TextBox / ScrollView";
            this.helpLines[1] = "控件覆盖：Panel / ListView / TreeView / PropertyPanel / Splitter";
            this.helpLines[2] = "控件覆盖：Tooltip / PopupMenu / 主题切换";
            this.helpLines[3] = "Tab：向前移动焦点；Shift+Tab：向后移动焦点";
            this.helpLines[4] = "Enter / Space：激活按钮、开关、折叠按钮或菜单项";
            this.helpLines[5] = "Slider：Left/Down 减小，Right/Up 增大，Home/End 到边界";
            this.helpLines[6] = "ScrollView：Up/Down 逐行，PageUp/PageDown 翻页，Home/End 到边界";
            this.helpLines[7] = "ListView：Up/Down 移动选择，PageUp/PageDown 翻页，Home/End 首尾";
            this.helpLines[8] = "TreeView：Left 折叠或转到父节点，Right 展开或进入子节点";
            this.helpLines[9] = "Splitter：Left/Right 调整比例，Home/End 到最小/最大";
            this.helpLines[10] = "TextBox：支持中文输入法、选区、复制、粘贴和 IME 预编辑";
            this.helpLines[11] = "PopupMenu：方向键移动，Enter 确认，Escape 关闭";
            this.helpLines[12] = "鼠标可拖动 Panel 标题栏和 Splitter，也可点击所有控件";
            this.helpLines[13] = "右侧树默认展开 100 个分组，可见行超过十万行";
            this.helpLines[14] = "树只渲染可见窗口，自动滚动时不会逐行绘制十万行";
            this.helpLines[15] = "菜单位于标题栏，可用键盘或鼠标切换主题和自动滚动";
            this.helpLines[16] = "属性面板使用显式访问器，不依赖反射绑定";
            this.helpLines[17] = "按 Esc 可通过窗口宿主退出";
        }

        /// <summary>读取属性标题。</summary>
        private string GetPropertyTitle()
        {
            return this.propertyTitle;
        }

        /// <summary>写入属性标题。</summary>
        /// <param name="value">新标题。</param>
        private void SetPropertyTitle(string value)
        {
            this.propertyTitle = value;
        }

        /// <summary>读取网格开关文本。</summary>
        private string GetPropertyShowGrid()
        {
            return this.propertyShowGrid;
        }

        /// <summary>写入网格开关文本。</summary>
        /// <param name="value">布尔文本。</param>
        private void SetPropertyShowGrid(string value)
        {
            this.propertyShowGrid = value;
        }

        /// <summary>读取密度文本。</summary>
        private string GetPropertyDensity()
        {
            return this.propertyDensity;
        }

        /// <summary>写入密度文本。</summary>
        /// <param name="value">不变文化浮点文本。</param>
        private void SetPropertyDensity(string value)
        {
            this.propertyDensity = value;
        }

        /// <summary>读取模式。</summary>
        private string GetPropertyMode()
        {
            return this.propertyMode;
        }

        /// <summary>写入模式。</summary>
        /// <param name="value">模式文字。</param>
        private void SetPropertyMode(string value)
        {
            this.propertyMode = value;
        }
        /// <summary>绘制全部 Gallery 区域。</summary>
        private void DrawGallery(UiContext ui, Canvas canvas, IFont activeFont, FrameTime time)
        {
            Vector2 viewport = ui.ViewportSize;
            float margin = 12.0f;
            RectF full = new RectF(margin, margin, viewport.X - margin * 2.0f, viewport.Y - margin * 2.0f);
            UiDockLayout dock = new UiDockLayout(full);
            RectF header = dock.Dock(DockSide.Top, 40.0f, 8.0f);
            RectF footer = dock.Dock(DockSide.Bottom, 220.0f, 8.0f);
            RectF main = dock.Remaining;

            ui.PushId("gallery");
            try
            {
                this.DrawHeader(ui, canvas, header, activeFont, time);
                this.DrawMain(ui, canvas, main, activeFont, time);
                this.DrawFooter(ui, canvas, footer, activeFont);
                this.DrawHelpPanel(ui, canvas, activeFont);
                this.DrawThemeTooltip(ui, canvas, activeFont, time);
                this.DrawPopup(ui, canvas, activeFont);
            }
            finally
            {
                ui.PopId();
            }
        }

        /// <summary>绘制标题栏控件。</summary>
        private void DrawHeader(UiContext ui, Canvas canvas, RectF bounds, IFont font, FrameTime time)
        {
            UiDockLayout dock = new UiDockLayout(bounds);
            RectF titleBounds = dock.Dock(DockSide.Left, 220.0f, 8.0f);
            RectF themeBounds = dock.Dock(DockSide.Left, 112.0f, 8.0f);
            RectF menuBounds = dock.Dock(DockSide.Left, 100.0f, 8.0f);
            RectF toggleBounds = dock.Dock(DockSide.Left, 180.0f, 8.0f);
            RectF sliderBounds = dock.Dock(DockSide.Left, 190.0f, 8.0f);
            RectF textBounds = dock.Dock(DockSide.Left, 280.0f, 8.0f);
            RectF statusBounds = dock.Remaining;
            this.themeButtonBounds = themeBounds;

            UiLabel.Draw(ui, canvas, titleBounds, "ScienceFramework · UiGallery", font);

            ui.PushId("theme-button");
            bool themeClicked = UiButton.Draw(ui, canvas, themeBounds, this.darkTheme ? "浅色主题" : "深色主题", font);
            ui.PopId();
            if (themeClicked)
            {
                this.darkTheme = this.darkTheme == false;
            }

            ui.PushId("menu-button");
            bool menuClicked = UiButton.Draw(ui, canvas, menuBounds, "菜单", font);
            ui.PopId();
            if (menuClicked)
            {
                this.menuState.OpenBelow(menuBounds, 220.0f, 3000.0f);
            }

            ui.PushId("auto-scroll-toggle");
            this.autoScrollTree = UiToggle.Draw(ui, canvas, toggleBounds, "自动滚动树", this.autoScrollTree, font);
            ui.PopId();

            ui.PushId("demo-slider");
            this.demoSliderValue = UiSlider.Draw(ui, canvas, sliderBounds, this.demoSliderValue, 0.0f, 100.0f, 1.0f, font);
            ui.PopId();

            ui.PushId("ime-textbox");
            UiTextBox.Draw(ui, canvas, textBounds, this.inputState, font, "中文输入法测试");
            ui.PopId();

            string status = "FPS " + time.FramesPerSecond.ToString("F1", CultureInfo.InvariantCulture) +
                "  ·  树行 " + this.treeRows.Count.ToString(CultureInfo.InvariantCulture);
            UiLabel.Draw(ui, canvas, statusBounds, status, font);
        }

        /// <summary>绘制列表、树和中间分隔条。</summary>
        private void DrawMain(UiContext ui, Canvas canvas, RectF bounds, IFont font, FrameTime time)
        {
            ui.PushId("main-splitter");
            SplitterLayout split = UiSplitter.Draw(
                ui,
                canvas,
                bounds,
                this.splitterState,
                UiAxis.Vertical,
                8.0f);
            ui.PopId();

            RectF listPane = split.FirstPane;
            RectF treePane = split.SecondPane;
            RectF listHeader = new RectF(listPane.X, listPane.Y, listPane.Width, 26.0f);
            RectF treeHeader = new RectF(treePane.X, treePane.Y, treePane.Width, 26.0f);
            RectF listContent = new RectF(listPane.X, listPane.Y + 26.0f, listPane.Width, MathF.Max(0.0f, listPane.Height - 26.0f));
            RectF treeContent = new RectF(treePane.X, treePane.Y + 26.0f, treePane.Width, MathF.Max(0.0f, treePane.Height - 26.0f));

            UiLabel.Draw(
                ui,
                canvas,
                listHeader,
                "ListView · " + this.listItems.Count.ToString(CultureInfo.InvariantCulture) + " 项",
                font);
            UiLabel.Draw(
                ui,
                canvas,
                treeHeader,
                "TreeView · " + this.treeRows.Count.ToString(CultureInfo.InvariantCulture) + " 可见行",
                font);

            ui.PushId("gallery-list");
            UiListView.Draw(
                ui,
                canvas,
                listContent,
                this.listState,
                this.listItems,
                22.0f,
                this.listRenderer,
                font);
            ui.PopId();

            if (this.autoScrollTree && treeContent.Height > 0.0f)
            {
                float contentHeight = this.treeRows.Count * TreeRowHeight;
                float maximum = MathF.Max(0.0f, contentHeight - treeContent.Height);
                float next = this.treeState.OffsetY + (float)time.DeltaSeconds * 320.0f;
                if (next >= maximum)
                {
                    next = 0.0f;
                }

                this.treeState.SetOffsetY(next, contentHeight, treeContent.Height);
            }

            ui.PushId("gallery-tree");
            UiTreeView.Draw(
                ui,
                canvas,
                treeContent,
                this.treeState,
                this.treeRows,
                TreeRowHeight,
                this.treeRenderer,
                font);
            ui.PopId();

        }

        /// <summary>绘制属性面板。</summary>
        private void DrawFooter(UiContext ui, Canvas canvas, RectF bounds, IFont font)
        {
            ui.PushId("property-panel");
            UiPropertyPanel.Draw(ui, canvas, bounds, this.properties, font);
            ui.PopId();
        }

        /// <summary>绘制可拖动、可折叠的帮助 Panel 与内部 ScrollView。</summary>
        private void DrawHelpPanel(UiContext ui, Canvas canvas, IFont font)
        {
            ui.PushId("help-panel");
            RectF content = UiPanel.Draw(ui, canvas, this.helpPanelState, "键盘与控件覆盖说明", font);
            if (content.Width > 0.0f && content.Height > 0.0f)
            {
                float contentHeight = this.helpLines.Length * 22.0f;
                ui.PushId("help-scroll");
                UiScrollViewScope scope = UiScrollView.Begin(
                    ui,
                    canvas,
                    content,
                    this.helpScrollState,
                    contentHeight);
                for (int index = 0; index < this.helpLines.Length; index++)
                {
                    float rowY = scope.ContentOrigin.Y + index * 22.0f;
                    RectF rowBounds = new RectF(scope.ContentOrigin.X, rowY, content.Width, 22.0f);
                    UiLabel.Draw(ui, canvas, rowBounds, this.helpLines[index], font);
                }

                scope.End();
                ui.PopId();
            }

            ui.PopId();
        }

        /// <summary>在主题按钮上显示延迟提示。</summary>
        private void DrawThemeTooltip(UiContext ui, Canvas canvas, IFont font, FrameTime time)
        {
            if (this.HasOpenPopup())
            {
                return;
            }

            bool hovered = ui.Input.HasMouseFocus && this.themeButtonBounds.Contains(ui.Input.MousePosition);
            UiTooltip.Draw(
                ui,
                canvas,
                this.themeButtonBounds,
                hovered,
                this.themeTooltipState,
                "切换浅色/深色主题，键盘 Enter 同样可操作",
                font,
                (float)time.DeltaSeconds,
                0.4f);
        }

        /// <summary>绘制最高 z 层的主菜单并执行选择。</summary>
        private void DrawPopup(UiContext ui, Canvas canvas, IFont font)
        {
            ui.PushId("main-menu-popup");
            int selected = UiPopupMenu.Draw(ui, canvas, this.menuState, this.menuItems, font);
            ui.PopId();
            if (selected == 0)
            {
                this.darkTheme = this.darkTheme == false;
            }
            else if (selected == 1)
            {
                this.autoScrollTree = this.autoScrollTree == false;
            }
            else if (selected == 2)
            {
                this.RequestExit();
            }
        }

        /// <summary>判断是否有任一弹出菜单打开，避免提示覆盖菜单。</summary>
        private bool HasOpenPopup()
        {
            if (this.menuState.IsOpen)
            {
                return true;
            }

            for (int index = 0; index < this.properties.Count; index++)
            {
                if (this.properties[index].IsChoiceMenuOpen)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
