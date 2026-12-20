# PresentationFramework.Theme

> 本项目仅适用于 Windows XP；此项目由 AI (DeepSeek) 完成。

[English](README.md) | 简体中文

在 WPF 中直接使用 **Win32 视觉样式（UXTHEME）** 的控件主题库。

引入一个 `ResourceDictionary` 后，已映射的 WPF 控件会使用当前 Windows 主题的真实部件绘制，
而不是 WPF 自带皮肤的近似效果。库同时提供**无过渡**和**带过渡**两个版本。

## 与原生 Win32 对比

`NativeComparison.exe` 是一个纯 Win32/WinForms 对照窗口，使用 `Application.EnableVisualStyles()` +
comctl32 v6 manifest，直接创建原生 Button / CheckBox / ComboBox / TrackBar / ProgressBar /
TabControl / ScrollBar / StatusBar / ToolTip / ContextMenu：

```powershell
.\NativeComparison\bin\Release\NativeComparison.exe --out=native.png
```

![WPF vs native](docs/native-vs-wpf.png)

### 哪些部分是 UxTheme，哪些不是

- **是**：背景/边框像素通过 `OpenThemeData(hwnd, class)` + `DrawThemeBackground` 绘制；
  尺寸与九宫格来自 `GetThemePartSize` / `GetThemeMargins`。
- **不是**：文字没有用 `DrawThemeText`，仍是 WPF `ContentPresenter`（字体、行高、内边距由
  WPF/模板决定）；ScrollBar 箭头叠加了 WPF `Path`；顶级菜单用系统色高亮；部分部件在缺失时
  使用 fallback margin/近似布局。
- `HackImage` 会把主题部件先渲染成 64×40 或自然尺寸的图片再九宫格拉伸；原生控件是在最终
  尺寸上直接 `DrawThemeBackground`，所以边角、圆角、细线可能有细微差别。
- 因此准确说法是：**用 UxTheme 的真实部件图作为 WPF 模板的背景素材**，不是“整个控件由
  UxTheme 原生绘制”。
## 快速使用

把主题字典合并到应用（或窗口）资源即可，隐式样式会自动生效：

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceDictionary Source="pack://application:,,,/PresentationFramework.Theme;component/theme.xaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

带过渡效果（状态切换时交叉淡入，150 ms）：

```xml
<ResourceDictionary Source="pack://application:,,,/PresentationFramework.Theme;component/theme.withtransition.xaml" />
```

引用程序集：`PresentationFramework.Theme.dll`、`ThemeExplorer.Core.dll`。

> 请在创建窗口/控件之前合并字典；运行中替换字典只影响之后创建的控件。

## XAML 命名空间

`Hack*` 控件（`System.Windows.Controls`）和 `Microsoft.Windows.Themes` 里的辅助类型同时也声明在
WPF 的 presentation XML 命名空间下，所以在引用本程序集之后可以省略 `xmlns` 前缀——与
`System.Windows.Controls.Ribbon` 用的是同一种机制：

```xml
<HackBorder ThemeImage.Class="TaskBar" ThemeImage.Part="1" CornerRadius="4" Padding="6">
  <TextBlock Text="inside the part" />
</HackBorder>
```

显式写法仍然有效，本库自己的字典里用的就是这种写法：

```xml
<Window xmlns:pt="clr-namespace:System.Windows.Controls;assembly=PresentationFramework.Theme"
        xmlns:th="clr-namespace:Microsoft.Windows.Themes;assembly=PresentationFramework.Theme"
        ...>
```

注意事项：

- 编译 XAML 的项目必须引用 `PresentationFramework.Theme.dll`；标记编译器从被引用程序集的
  `XmlnsDefinitionAttribute` 中解析无前缀名称。
- 编译后的 XAML（BAML）只要引用了程序集就能解析。传给 `XamlReader.Parse` 的松散 XAML 必须先加载
  该程序集，否则会报“无法创建未知类型 …”。先创建过一个使用这些控件的编译窗口即可。
- presentation 命名空间由 WPF 以及所有映射进来的库共享，类型名必须保持唯一。本库映射的 25 个名称
  目前与 `PresentationFramework` / `PresentationCore` / `WindowsBase` / `System.Xaml` 均无冲突。


## Hack* 组件

`HackImage`、`HackBorder` 和 `Hack*` 按钮把 UxTheme 部件或九宫格位图变成普通的 WPF 元素，
也是本库自定义模板的基础。

| 组件 | 基类 | 作用 |
| --- | --- | --- |
| [`HackImage`](docs/hack-components.zh-CN.md#hackimage) | `FrameworkElement` | 无子节点、无控件外观的九宫格图片。 |
| [`HackBorder`](docs/hack-components.zh-CN.md#hackborder) | `Border` | 以主题部件为表面、布局与 Border 一致的边框。 |
| [`HackImageTransitions`](docs/hack-components.zh-CN.md#hackimagetransitions) | 附加属性 | 由 `To`/`Duration`/`Easing` 驱动的声明式交叉淡入。 |
| [`HackImageTransition`](docs/hack-components.zh-CN.md#hackimagetransition手动-api) | `IDisposable` | 附加属性背后的手动过渡对象。 |
| [`HackButton`](docs/hack-components.zh-CN.md#hackbutton-与-hackrepeatbutton) / `HackRepeatButton` | `Button` / `RepeatButton` | 每个状态一张图，不使用 `ControlTemplate`。 |
| [`HackToggleButton`](docs/hack-components.zh-CN.md#hacktogglebutton) | `ToggleButton` | 五张状态图，外加可选的勾选态图。 |

`HackImage` 和 `HackBorder` 可以通过 `ThemeImage.Class/Part/State` 加载主题部件；
`Hack*` 按钮使用显式图片源，与主题无关。属性、测量规则、状态回退表、示例和限制见完整文档：

[English guide](docs/hack-components.md) | [简体中文文档](docs/hack-components.zh-CN.md)

`HackImage` 还能把当前表面烘焙成一张带 alpha 的位图——`StretchedImage`：懒加载、弱缓存，尺寸/源变化
或卸载即丢弃；有效图像真正变化时触发 `SourceChanged`。详见
[HackImage 文档](docs/hack-components.zh-CN.md#stretchedimage)。

## 公开资源键

资源常量在 `Microsoft.Windows.Themes.ThemeResourceKeys` 中，常量值就是 XAML 资源键。

```xml
xmlns:th="clr-namespace:Microsoft.Windows.Themes;assembly=PresentationFramework.Theme"
```

### 任务栏与通知区域

| 常量 | XAML 键 | 类型 |
| --- | --- | --- |
| `TaskbarBackgroundBottom` | `ThemeTaskbarBackgroundBottomTemplate` | `ControlTemplate` |
| `TaskbarBackgroundRight` | `ThemeTaskbarBackgroundRightTemplate` | `ControlTemplate` |
| `TaskbarSizingBarBottom` | `ThemeTaskbarSizingBarBottomTemplate` | `ControlTemplate` |
| `TaskbarBackgroundBottomRotated` | `ThemeTaskbarBackgroundBottomRotatedTemplate` | `ControlTemplate` |
| `TrayNotifyBackground` | `ThemeTrayNotifyBackgroundTemplate` | `ControlTemplate` |
| `TaskbarForeground` | `ThemeTaskbarForegroundBrush` | `SolidColorBrush` |
| `TrayNotifyForeground` | `ThemeTrayNotifyForegroundBrush` | `SolidColorBrush` |
| `GlobalForeground` | `GlobalForegroundBrush` | `SolidColorBrush` |

### 窗口边框、标题和内容区

| 常量 | XAML 键 | 类型 |
| --- | --- | --- |
| `NormalWindowBorder` | `ThemeNormalWindowBorderTemplate` | `ControlTemplate` |
| `ToolWindowBorder` | `ThemeToolWindowBorderTemplate` | `ControlTemplate` |
| `NormalWindowForeground` | `ThemeNormalWindowForegroundBrush` | `SolidColorBrush` |
| `ToolWindowForeground` | `ThemeToolWindowForegroundBrush` | `SolidColorBrush` |
| `WindowContentBackground` | `ThemeWindowContentBackgroundTemplate` | `ControlTemplate` |
| `WindowContentForeground` | `ThemeWindowContentForegroundBrush` | `SolidColorBrush` |
| `GlobalFlyoutForeground` | `GlobalFlyoutForegroundBrush` | `SolidColorBrush` |

### ToolTip 气泡

| 常量 | XAML 键 | 类型 |
| --- | --- | --- |
| `ToolTipEdgeFill` | `ThemeToolTipEdgeFillBrush` | `SolidColorBrush` |
| `ToolTipEdgeLight` | `ThemeToolTipEdgeLightBrush` | `SolidColorBrush` |
| `ToolTipEdgeHighlight` | `ThemeToolTipEdgeHighlightBrush` | `SolidColorBrush` |
| `ToolTipEdgeShadow` | `ThemeToolTipEdgeShadowBrush` | `SolidColorBrush` |
| `ToolTipEdgeDarkShadow` | `ThemeToolTipEdgeDarkShadowBrush` | `SolidColorBrush` |
| `ToolTipCloseNormalImage` | `ThemeToolTipCloseNormalImage` | `BitmapSource`（像素透明） |
| `ToolTipCloseHotImage` | `ThemeToolTipCloseHotImage` | `BitmapSource`（像素透明） |
| `ToolTipClosePressedImage` | `ThemeToolTipClosePressedImage` | `BitmapSource`（像素透明） |

### 窗口尺寸与标题字号

| 常量 | XAML 键 | 类型 | 含义 |
| --- | --- | --- | --- |
| `NormalWindowContentMargin` | `ThemeNormalWindowContentMargin` | `Thickness` | 左、标题高度、右、底 |
| `ToolWindowContentMargin` | `ThemeToolWindowContentMargin` | `Thickness` | 左、标题高度、右、底 |
| `NormalWindowTitleMargin` | `ThemeNormalWindowTitleMargin` | `Thickness` | 仅左、右 |
| `ToolWindowTitleMargin` | `ThemeToolWindowTitleMargin` | `Thickness` | 仅左、右 |
| `NormalWindowTitleHeight` | `ThemeNormalWindowTitleHeight` | `Double` | `SM_CYCAPTION`，DIP |
| `ToolWindowTitleHeight` | `ThemeToolWindowTitleHeight` | `Double` | `SM_CYSMCAPTION`，DIP |
| `WindowBorderWidth` | `ThemeWindowBorderWidth` | `Double` | 左右边框宽度，DIP |
| `WindowBorderHeight` | `ThemeWindowBorderHeight` | `Double` | 底边框高度，DIP |
| `NormalWindowTitleFontSize` | `ThemeNormalWindowTitleFontSize` | `Double` | `TMT_CAPTIONFONT`，DIP |
| `ToolWindowTitleFontSize` | `ThemeToolWindowTitleFontSize` | `Double` | `TMT_SMALLCAPTIONFONT`，DIP |

### 测算的窗口圆角半径

这些值通过分析标题栏和底边主题图片的 alpha 像素得到，单位是 DIP，类型是 Radius，不是
`CornerRadius` 对象。边框模板不会自动按这些半径裁剪。

| 常量 | XAML 键 | 类型 |
| --- | --- | --- |
| `NormalWindowCornerRadius` | `ThemeNormalWindowCornerRadius` | `Double`，四个圆角最大值 |
| `ToolWindowCornerRadius` | `ThemeToolWindowCornerRadius` | `Double`，四个圆角最大值 |
| `NormalWindowTopLeftCornerRadius` | `ThemeNormalWindowTopLeftCornerRadius` | `Double` |
| `NormalWindowTopRightCornerRadius` | `ThemeNormalWindowTopRightCornerRadius` | `Double` |
| `NormalWindowBottomLeftCornerRadius` | `ThemeNormalWindowBottomLeftCornerRadius` | `Double` |
| `NormalWindowBottomRightCornerRadius` | `ThemeNormalWindowBottomRightCornerRadius` | `Double` |
| `ToolWindowTopLeftCornerRadius` | `ThemeToolWindowTopLeftCornerRadius` | `Double` |
| `ToolWindowTopRightCornerRadius` | `ThemeToolWindowTopRightCornerRadius` | `Double` |
| `ToolWindowBottomLeftCornerRadius` | `ThemeToolWindowBottomLeftCornerRadius` | `Double` |
| `ToolWindowBottomRightCornerRadius` | `ThemeToolWindowBottomRightCornerRadius` | `Double` |

也可以直接读取 `ThemeWindowMetrics`，例如：

```csharp
double radius = ThemeWindowMetrics.NormalWindowTopLeftCornerRadius;
```

### 用法

```xml
<Control Template="{DynamicResource {x:Static th:ThemeResourceKeys.TaskbarBackgroundBottom}}" />
<Control Template="{DynamicResource {x:Static th:ThemeResourceKeys.NormalWindowBorder}}" />

<TextBlock Foreground="{DynamicResource {x:Static th:ThemeResourceKeys.NormalWindowForeground}}" />

<Border Margin="{DynamicResource {x:Static th:ThemeResourceKeys.NormalWindowContentMargin}}" />

<Rectangle RadiusX="{DynamicResource {x:Static th:ThemeResourceKeys.NormalWindowTopLeftCornerRadius}}"
           RadiusY="{DynamicResource {x:Static th:ThemeResourceKeys.NormalWindowTopLeftCornerRadius}}" />
```

C#：

```csharp
ControlTemplate template = ThemeResourceKeys.FindTemplate(
    ThemeResourceKeys.TrayNotifyBackground, this);
```

`ThemeResourceKeys.All` 只包含背景模板键，不包含画刷、尺寸和圆角。

## 与已有样式组合

WPF 的资源字典不会合并 Style 的 Setter。对于隐式样式键 `{x:Type Button}`，同一个键最终只有一个字典生效：后合并的字典覆盖前面的字典。`DynamicResource` 也只是解析一个键，不会合并样式。

如果应用已有隐式样式，请保留主题字典，并让应用样式基于带键的主题基础样式：

```xml
<Style TargetType="Button" BasedOn="{StaticResource ThemeButtonStyle}">
  <Setter Property="Margin" Value="4" />
</Style>
```

所有已映射控件都有对应的键：

```text
ThemeButtonStyle、ThemeCheckBoxStyle、ThemeTextBoxStyle……
```

推荐顺序：

```xml
<ResourceDictionary.MergedDictionaries>
  <ResourceDictionary Source="app.styles.xaml" />
  <ResourceDictionary Source="pack://application:,,,/PresentationFramework.Theme;component/theme.xaml" />
</ResourceDictionary.MergedDictionaries>
```

主题放在最后，主题隐式样式才会生效；如果应用样式必须优先，则放在主题之后，并用 `BasedOn="{StaticResource ThemeXxxStyle}"` 组合。

Windows 系统主题（例如 Classic）位于应用字典之下。主题隐式样式会替换对应的系统样式，而不会自动继承它。若某个控件的系统样式能作为资源访问，可以在自己的样式中使用 `BasedOn`；否则需要把那部分 Classic Setter 显式复制到组合样式中。

运行中替换 `MergedDictionaries[i]` 不会重新应用到已经存在的控件；应在创建窗口前应用，或重新创建/重新赋值样式。

## 示例覆盖

`ThemeDemo` 是一个可滚动/可截图的控制面板画廊，覆盖：

- **已映射控件**：`Button`、`RepeatButton`、`ToggleButton`、`CheckBox`（三态）、`RadioButton`、
  `TextBox`、`PasswordBox`、`RichTextBox`、`ComboBox`、`Slider`、`ScrollBar`、`ProgressBar`、
  `GroupBox`、`TabControl`/`TabItem`、`StatusBar`/`StatusBarItem`、`ContextMenu`/`MenuItem`、
  `Menu`、`ToolTip`、`Separator`。
- **全部状态条**：`Button` part 1 的 6 个状态、`CheckBox` part 3 的 12 个状态、
  `RadioButton` part 2 的 8 个状态、`Edit` part 1 的 5 个状态，用 `HackImage` 直接逐状态渲染。
- **仍使用 WPF 内建样式**：`ListBox`、`ListView`、`TreeView`、`DataGrid`、`Calendar`、
  `DatePicker`、`Expander`、`ToolBar`、`Label`、`Hyperlink`、`Image`。

| 控件 | 主题映射 | 覆盖状态 |
| --- | --- | --- |
| Button / RepeatButton / ToggleButton | ✅ | Normal / Hot / Pressed / Disabled / Default（Toggle 的 Checked） |
| CheckBox | ✅ | Unchecked / Checked / Mixed × Normal / Hot / Pressed / Disabled |
| RadioButton | ✅ | Unchecked / Checked × Normal / Hot / Pressed / Disabled |
| TextBox / PasswordBox / RichTextBox | ✅ | Normal / Hot / Focused / Disabled / ReadOnly |
| ComboBox | ✅ | Normal / Hot / Focused / Disabled，下拉项 Normal / Highlighted |
| ScrollBar | ✅ | 箭头 Normal / Hot / Pressed / Disabled；Thumb Normal / Hot / Pressed / Disabled |
| Slider | ✅ | Track / Thumb 的 Normal / Hot / Pressed / Focused / Disabled |
| ProgressBar | ✅ | Bar / Fill（Normal） |
| GroupBox | ✅ | Normal / Disabled |
| TabControl / TabItem | ✅ | Normal / Hot / Selected / Disabled / Focused（顶部页签） |
| StatusBar / ContextMenu / Menu / ToolTip / Separator | ✅ | 基础 Win32 边框/项/分隔线 |

> 说明：要字面覆盖 **WPF 的所有控件和所有状态**，需要为 ComboBox、ScrollBar、DataGrid、
> Calendar、Ribbon 等逐一实现完整模板（微软自带的 Aero 主题约 6000 行 XAML）。当前版本先完成
> 了最常用的输入/按钮类控件及它们的全部主题状态；画廊把其余控件也放进同一窗口，便于后续逐个
> 替换。

## 懒加载与资源回收

- **仅合并 XAML 不会加载任何图片。** 样式和模板由 WPF 延迟实例化，`ThemeImage` 附加属性只
  记录 class/part/state；真正的绘制发生在元素 `Loaded` 时。
- **只加载进入可视化树的部件。** 每个 `HackImage` 在加载时向 `ThemeImageProvider` 取图；
  同主题、同状态、同尺寸的图片通过**弱引用缓存**共享。
- **卸载即释放。** 元素 `Unloaded` 时立即把 `HackImage.Source` 置空、取消进行中的过渡，
  宿主同时释放对 `ThemeImageData` 的强引用；缓存只保留 `WeakReference`，没有任何静态强引用。
- **本机资源即用即毁。** 每次生成图片使用一个 DIB section + memory DC，绘制完立即
  `SelectObject` 还原、`DeleteObject`、`DeleteDC`；主题句柄 `HTHEME` 用 `using` 关闭。
- **过渡资源同样释放。** `HackImageTransition` 在完成或被打断时 `Dispose` 掉 9 个
  `WriteableBitmap`，并取消 `CompositionTarget.Rendering` 订阅。

自检可以量化这些行为：

```text
ThemeDemo.exe --selftest --out=<目录>
ThemeDemo.exe --transition --selftest --out=<目录>
```

输出示例（Windows 11 / 125% DPI，画廊实例）：

```text
images-created-after-merge=0       # 只合并字典：0 张
images-created-before-show=0       # 窗口构造但未显示：0 张
images-created-after-show=55       # 显示后按需创建（画廊全部状态 + 新控件）
images-cached-while-open=55        # 由控件持有
images-cached-after-close=0        # 关闭 + GC 后缓存归零
```

带过渡版本还会验证：状态切换后 50 ms 图片仍是旧的，350 ms 后已切换到新图；无过渡版本则
立即切换。实际日志：`transition-check=early-changed:False;late-changed:True`（过渡）与
`early-changed:True;late-changed:True`（无过渡）。弹层模板也会被真实打开验证：
`contextmenu-open=True`、`tooltip-open=True`、`combobox-open=True`。

## 自定义模板

在任意 `HackImage` 上使用 `ThemeImage` 附加属性即可：

```xml
<Window xmlns:pt="clr-namespace:System.Windows.Controls;assembly=PresentationFramework.Theme"
        xmlns:th="clr-namespace:Microsoft.Windows.Themes;assembly=PresentationFramework.Theme">
  <pt:HackImage th:ThemeImage.Class="Button"
                th:ThemeImage.Part="1"
                th:ThemeImage.State="1"
                th:ThemeImage.TransitionDuration="0:0:0.15" />
</Window>
```

- `Class` / `Part` / `State` 使用 Windows SDK 的 `xxx_P_*` / `xxx_S_*` 常量值。
- `HackThickness` 由库根据主题的 `TMT_SIZINGMARGINS` 自动设置，无需手写。
- 固定尺寸的字形（复选框/单选框）使用 `Image` 目标也可以；附加属性同时支持 `HackImage` 和
  `Image`。
- 过渡只对 `HackImage` 生效（`Image` 没有中间缓冲）；`TransitionDuration` 为 0 时立即切换。

## HackBorder 与便捷控件

`HackBorder` 继承自 `Border`，`Background`、`BorderBrush`、`BorderThickness`、`CornerRadius`、
`Padding` 全部按 `Border` 的语义工作；主题部件画在边框线内侧、按圆角裁剪，唯一的子节点放在
`Padding` 内。

布局与参考实现 `Slice9Image` 一致、与位图无关：期望尺寸取「固定切片边（`HackThickness` 加
`BorderThickness`）」与子节点尺寸中较大者，部件本身从不主张自己的自然尺寸，也不按父约束截断。
因此没有子节点、也没设 `HackThickness` 的 `HackBorder` 量出来是 0 x 0，给它多少空间就填多少。

描述符直接写在边框上即可，内部那张图会跟着它走：

```xml
<pt:HackBorder th:ThemeImage.Class="TaskBar" th:ThemeImage.Part="1"
               th:ThemeImage.TransitionDuration="0:0:0.15"
               CornerRadius="4" Padding="6">
  <TextBlock Text="inside the part" />
</pt:HackBorder>
```

`HackButton`、`HackRepeatButton`、`HackToggleButton` 是"每个状态一张图"的便捷封装：不使用
`ControlTemplate`，也不属于主题，图片由使用者自己提供。

| 控件 | 图片来源属性 |
|---|---|
| `HackButton`、`HackRepeatButton` | `NormalSource`、`HoverSource`、`ActiveSource`、`FocusSource`、`DisabledSource` |
| `HackToggleButton` | 上述五个，外加 `CheckedNormalSource`、`CheckedHoverSource`、`CheckedActiveSource`、`CheckedFocusSource`、`CheckedDisabledSource` |

- 三者都用同一个 `HackThickness`：以图像像素为单位的九宫格切片。
- 优先级为 禁用 > 按下 > 悬停 > 焦点 > 常态；缺哪一张就退回静止态，所以只给 `NormalSource`
  也能用。
- 只要提供了任意一张 `Checked*`，勾选态就使用自己那一套，缺失的那张退回
  `CheckedNormalSource`，**不会**借用该状态未勾选的图。
- `TransitionDuration` / `TransitionEasing` 走与附加属性完全相同的 `HackImageTransitions`
  路径做交叉淡入；为 0 时立即切换。

## 诊断接口

```csharp
int created = ThemeImageDiagnostics.CreatedImageCount; // 累计创建张数
int cached  = ThemeImageDiagnostics.CachedImageCount;  // 弱缓存中仍存活张数
ThemeImageDiagnostics.ClearCache();                    // 清空缓存键（被控件引用的图片仍存活）
```

## 便携测试包（TestDemo）

`TestDemo/` 是可直接复制到 Windows XP 的发布目录，包含：

```text
ThemeDemo.exe
PresentationFramework.Theme.dll
ThemeExplorer.Core.dll
NativeComparison.exe
Run-All.bat
Run-Plain.bat
Run-Transition.bat
Run-Native.bat
Run-Demo.bat
```

在 XP 上双击 `Run-All.bat`，会在 `TestDemo\logs` 下生成：

```text
logs\plain\selftest.log
logs\plain\theme-plain.png
logs\transition\selftest.log
logs\transition\theme-withtransition.png
logs\native-win32.png
```

`NativeComparison.exe` 是原生 Win32 对照窗口，用来判断当前 XP 主题的真实外观。
## 构建

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release -SelfTest
```

`build.ps1 -SelfTest` 会依次运行无过渡/带过渡两套自检并检查日志。

### 版本号规则

`AssemblyVersion` 固定为 **1.0.13.0**（1.x 二进制兼容），只有明确要求时才改。文件版本（以及 NuGet
包版本）跟随发布标签：`v1.0.17` 生成 `FileVersion 1.0.17`。CI 从标签读取版本并传 `-FileVersion`，
发布新版本不需要改源码里的任何版本号。

## 兼容性与限制

- .NET Framework 4.0 及以上、C# 6、AnyCPU；Windows XP 及以上（WPF 4.0 + UXTHEME）。
- 使用 `VisualStyle.Open(className)` 的零窗口模式，不需要 `HwndHost`/隐藏窗口。
- XP 上没有 `TMT_SIZINGMARGINS` 的类使用边框宽度或保守默认值做九宫格切片。
- 主题在运行中改变时，已加载的控件不会自动换肤；新加载的控件会使用新主题（缓存键包含主题
  文件/配色/尺寸）。
- 当前版本的 **Win32 映射**覆盖上表；`ListBox`、`ListView`、`TreeView`、`DataGrid`、
  `Calendar`、`DatePicker` 等仍是 WPF 内建样式，已放进画廊便于后续补齐。
- Slider 的刻度线（`TickPlacement`）、ComboBox 的完整可编辑体验、ScrollBar 的平滑 Thumb 外观、
  TabControl 的左/下/右页签、MenuItem 的勾选/图标列仍是简化实现；复杂状态会继续补。
- 字形图片以 `SystemColors.Control` 为背景合成；如果控件放在白色/自定义背景上，复选框角上
  可能看到一小块控件色。
- 仅处理系统 DPI，没有逐显示器 DPI 切换（net40 限制）。
- 过渡是图片交叉淡入，不是 WPF 动画属性；不会产生布局抖动。

## 目录

```
PresentationFramework.Theme/   类库（HackImage、ThemeImage、DIB 渲染、主题字典）
ThemeDemo/                     画廊演示 + 懒加载/回收/过渡自检
WpfApplicationTest/            原 HackImage/过渡测试程序
NativeComparison/              纯 Win32/WinForms 对照窗口
build.ps1                      编译 + 两套自检
docs/                          两套主题截图
```

## 参考和借用

- **Theme Explorer**：用于查看 Win32 UxTheme class / part / state 与属性的参考项目。  
  本项目的 part ID、state 映射以及 Theme Explorer 预览方式均参考了该项目。  
  项目地址：https://github.com/mity/theme-explorer

## 许可证

本项目以 [MIT + NO CLAUDE 许可证（MITNC-1.0）](LICENSE) 发布。第三方声明（包括上游
Theme Explorer 的 MIT 许可证）见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
