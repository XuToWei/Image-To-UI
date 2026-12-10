# Unity Prefab 生成工具

在 Unity 编辑器中选择 `ui_structure.json` 和切图目录，即可生成可编辑的原生 UGUI Prefab。每个已声明的状态都会生成一个 GameObject 分组，默认激活当前状态。按钮事件、状态切换和业务逻辑由项目接入。

支持 Unity 2022.3+。从设计图开始的测量、校验与复核流程见[仓库中文说明](../README.zh-CN.md#完整运行流程)。已有结构文件时可直接生成 Prefab。

## 安装

在目标工程的 Package Manager 中选择 **Add package from disk**，打开本仓库的 `Unity/package.json`。也可以使用 **Add package from git URL** 安装：

```text
https://github.com/XuToWei/Image-To-UI.git?path=Unity
```

Package Manager 会安装所需的 uGUI 和 Newtonsoft.Json 等依赖。等待编译完成，在 Edit Mode 中打开 **Tools > Image to UI > Generate Prefab**。

## 生成 Prefab

用仓库自带的 Emberfall 示例可以直接试用这个窗口。

1. 在 **Structure JSON** 点击 **Browse…**，从仓库选择 `test/output/ui_structure.json`。如果刚完成一次分析，选择本次输出目录中的 JSON。
2. 在 **Sprite folders (one per line)** 点击 **Add folder…**，从仓库选择 `test/source/sprites`。可多次添加目录，也可以每行输入一个目录。
3. 在 **Output prefab** 填写 `Assets/Generated/EmberfallMainUI.prefab`，或点击 **Browse…** 在目标工程的 `Assets/` 下选择 `.prefab` 路径。生成时会创建缺失的父目录。
4. 点击 **Generate Prefab**。成功后会在 Project 窗口选中 Prefab。展开 **Build report** 可复制完整报告，包括资源目录、元素数量、`stateObjects` 和警告。

默认保留已有 Prefab。重新生成到同一路径时，勾选 **Overwrite existing prefab** 后再次生成，Prefab 的 GUID 会保留。生成操作不支持 Undo。

### 多个切图目录

切图目录可以位于 Unity 工程内或工程外。手动输入时可以使用绝对路径或相对 Unity 工程根目录的路径。工具递归查找 PNG/JPG，并按实际文件路径去重。

JSON 中只写文件名时，文件名必须在所有目录中唯一。遇到重名时，在 JSON 里写相对切图根目录的路径，例如 `buttons/confirm.png`。如果多个目录下都有同一个相对路径，请选择共同上级目录，并在 JSON 中使用更完整的路径。

### 字体

展开 **Fonts (optional)**。**Default font** 接受 TTF/OTF 文件，用于替换找不到的字体。需要为特定 `fontFamily` 指定字体时，在 **Font map (JSON)** 填入映射，例如：

```json
{
  "C:/Windows/Fonts/georgiab.ttf": "Assets/Fonts/MyUI-Bold.ttf"
}
```

## 在场景中使用

1. 在 Project 窗口找到返回的 `prefabPath`，双击进入 Prefab Mode 检查层级。
2. 将 Prefab 拖入 Hierarchy。它自带 Canvas、CanvasScaler 和 GraphicRaycaster，
   通常作为场景根对象使用。检查目标 Game View 尺寸下的锚点、文字和裁剪。
3. `resourceFolder` 非空时保留该目录。需要导入或派生资源时使用固定的
   `Assets/Generated/EmberfallMainUI_Resources` 并复用已有条目；全部直接引用
   工程资源时返回 `null`，不创建空目录。
4. 对 JSON 已声明的状态，在 Inspector 中切换相应 GameObject 的激活复选框，
   或在项目脚本中使用 `SetActive`。下一节说明具体层级。
5. 为按钮配置 `onClick`，由项目更新进度和业务数据。需要点击、拖拽或滚轮时，
   场景应有 EventSystem 及与项目输入系统匹配的输入模块。

## 显隐状态的层级

例如 JSON 声明 `mode.state.current = "normal"`：

```text
Prefab
└── root
    └── mode
        └── States
            ├── normal             [激活]
            │   └── Content        [普通外观及完整子层级]
            └── selected           [关闭]
                └── Content        [选中外观及完整子层级]
```

每个声明的状态都从基础结构生成完整分支，应用该状态的素材、文字、颜色和显隐覆盖。
嵌套状态会保留父状态覆盖，再应用子状态。素材在分支之间复用。

`Content` 保留该状态自身的 `visible`：即使当前状态表示完全隐藏，仍保留一个被选中
的状态分组及其关闭的内容，其他状态的图像也不会丢失。

开发者可直接控制普通 GameObject：

```csharp
var states = instance.transform.Find("root/mode/States");
states.Find("normal").gameObject.SetActive(false);
states.Find("selected").gameObject.SetActive(true);
```

示例路径需要替换为实际层级；也可使用生成报告中的 `stateObjects.objectPath`。
状态名中的路径分隔符会转义，冲突名称会唯一化。不会生成控制显隐、切换状态、
更新进度或驱动业务的脚本，也不会为 Button 接入事件。

普通 Image、Text、Outline、Button 直接挂在 JSON 对应节点上，不再为每个组件
额外创建子对象。进度裁剪、滚动视口、文字横向缩放或同节点图文等需要独立变换时，
才保留 `ProgressClip`、`Viewport`、`Text`、`Image` 等辅助节点。

## 组装内容

| JSON | 生成结果 |
| --- | --- |
| `canvas` | Canvas、CanvasScaler、GraphicRaycaster，以设计尺寸为参考分辨率。 |
| 层级、坐标、尺寸 | RectTransform，转换左上原点和 y 轴方向。 |
| `anchor`、`responsive` | 原生锚点、拉伸范围与偏移；可跟随父尺寸。 |
| `layout` | row/column/grid 分别生成 HorizontalLayoutGroup、VerticalLayoutGroup、GridLayoutGroup。 |
| `align`、`vAlign` | 布局组对齐或独立节点锚点；布局内的微调用必要的槽位保留。 |
| `image`、`rect`、`overlay` | Image、Sprite、颜色、局部透明度和九宫格。 |
| `hueShift` | 生成时烘焙为 PNG，保留 alpha，使用标准 UI 材质。 |
| `text` | UGUI Text、字体、字号、对齐、行距、横向缩放和 Outline。 |
| `button` | 标准 Button 与点击区域，事件留空。 |
| `state` | `States/<状态>/Content` 分支，默认仅当前状态激活。 |
| `progress` | 完整填充内容、原生裁剪视口和初始数值文字。 |
| `scroll` | ScrollRect、视口、RectMask2D、内容引用和初始滚动位置。 |
| `visible` | GameObject 初始显隐；参考布局保留其位置。 |

进度条的裁剪范围写入 `ProgressClip` 的锚点，完整素材保留在其
`Content` 中；零进度时关闭裁剪分组。运行时进度、数值文字、状态切换、按钮行为
及动态增删列表项由开发者接线。拖拽与点击需要场景中的 EventSystem。

`canvas.safeArea` 作为提供的边距烘焙进锚点偏移。设备安全区变化、超出参考布局范围的
特殊重排等由项目处理，导入器不生成持续更新脚本。文字和 Outline 采用 Unity 的实现，
应在目标字体和 Canvas 设置下复核显示效果。

## 资源与保存

- `Assets/` 或已注册 `Packages/` 内已有的整图 Sprite 和 TTF/OTF 直接引用，不复制、不修改源 importer。
- 项目内图片若没有整图 Sprite（例如 Default 纹理或空的 Multiple 模式），只生成
  引用原纹理的 `.asset` Sprite；不会随意选用图集里的第一个局部 Sprite。
- 仅工程外图片和字体需要导入。basename 不唯一时仍须使用相对素材根目录的完整路径。
- 九宫格参数已匹配时复用原 Sprite；需要其他边距时生成引用同一纹理的 Sprite。
  色相变体才烘焙 PNG。保留源 Sprite 的 PPU，并调整 Image 的倍率以维持边框尺寸。
- 导入和派生资源使用内容／来源版本与处理参数确定的文件名，保存在固定的
  `<PrefabName>_Resources`。相同输入再次导出复用路径和 GUID，不增加编号目录。
  源内容或参数变化时生成新条目，保留旧条目，避免破坏已有引用。
- 没有资源需要生成时不创建资源目录，`resourceFolder` 为 `null`。
  `resourceUsage` 返回直接引用、复制、派生和缓存复用数量，可用于核对实际行为。
- 生成失败只清理本轮新建的资源及空目录，保留旧缓存、源资源和原 Prefab。
- 在临时预览场景中组装，保存后清理临时对象，不改变当前场景或保存无关脏资源。
- 覆盖保留 Prefab GUID；不会自动删除历史版本工具留下的编号资源目录。

此前导出的带 `UiPrefabController` 的 Prefab 需要重新生成。

## 常见问题

| 现象 | 处理 |
| --- | --- |
| Git 安装提示仓库根目录找不到 `package.json` | 使用带 `?path=Unity` 的完整 UPM 地址。 |
| 找不到生成菜单 | 确认安装了 Image to UI 包，并查看 Console 中的编译错误。 |
| 提示需要 Edit Mode | 退出 Play Mode 后再点击 **Generate Prefab**。 |
| 提示 Prefab 已存在 | 更换输出路径，或勾选 **Overwrite existing prefab**。 |
| 找不到素材或素材名有歧义 | 检查切图目录和 JSON 引用，遇到重名时使用相对根目录的完整路径。 |
| 文字字体不符 | 检查 `warnings`，在 **Fonts (optional)** 中指定对应字体后重新生成。 |
| 看不到另一个状态 | 该分组默认关闭；按 `stateObjects.objectPath` 找到它，并检查状态分组及其 `Content` 的激活状态。 |
| 按钮或滚动区不响应 | 检查场景的 EventSystem、输入模块，以及项目是否接好了按钮事件。 |

## 测试

在工程 manifest 的 `testables` 中加入 `me.xw.imagetoui`，
运行 EditMode 的 `ImageToUI.Tests`。测试实际保存、重新加载 Prefab，并检查状态分支、
显隐、嵌套覆盖、进度裁剪、滚动、原生锚点、资源持久化和场景隔离，还会断言生成物
没有本导入器的脚本或资源依赖。完整仓库可用时会导入 91 节点、5 组双状态的 Emberfall 案例。

### 原生排列与网格

`layout.type` 支持 `row`、`column`、`grid`，对应三种标准 LayoutGroup。
不生成 LayoutElement，也不生成 LayoutGap。横排和竖排关闭子项尺寸控制、
强制扩展和缩放控制，由 RectTransform 保留元素尺寸，增删直接子项后自动重排。
网格需要 `columns`、`cellSize: {width,height}`，可选 `spacing: {x,y}`；
直接子项尺寸必须等于 cellSize，生成 FixedColumnCount 的 GridLayoutGroup。
改变父尺寸不会自动更换网格列数。

`space-between/around/evenly` 按参考尺寸折算为固定 spacing 和端部 padding，
后续父尺寸或项数变化时不会自动重新计算均匀间隔。between 靠起点排列，
around/evenly 整组居中。Python 的其他尺寸预览仍按原始分布规则计算，
因此此类布局应在 Unity 中另行检查。

仅有偏移、单项跨轴对齐或隐藏占位需求的元素增加 `<name>_LayoutSlot`，
槽位同样只用 RectTransform。单项跨轴覆盖按参考尺寸保留；后续由整组统一对齐。
删除项目时删除整个槽位，切换槽位内元素显隐则保留位置。状态路径以
`stateObjects` 返回值为准。带独立文字等视觉辅助节点时，用 `LayoutContent`
承载排列项，避免视觉节点参与布局；普通容器直接挂 LayoutGroup。
不自动添加 ContentSizeFitter 或自定义运行时脚本。
