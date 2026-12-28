# 鹏城校服包

[创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3674253581) · 为《学生时代》提供普通校服、夏季礼服和冬季礼服贴图。

![鹏城校服包预览](preview.jpg)

## 1.94 新版安装

1. 订阅 **[鹏城校服包](https://steamcommunity.com/sharedfiles/filedetails/?id=3674253581)**，在游戏内启用本 Mod，然后**重启游戏**。
2. 新版已内置换肤功能，使用游戏自带的 BepInEx 5，**无需手动复制文件、安装 BepInEx 或订阅独立换肤前置**。
3. 建议禁用不需要的旧换肤前置，并保留配置备份。不要同时启用同一 Mod 的工坊、本地或手动安装副本。

**旧管理器共存：** 检测到 `StudentEdgeTextureReplacer` 时仍会加载校服包和 F6 面板。可通过 F6 →「设置」→「冲突诊断」查看相关 Hook 并调整同组顺序。

若正式版尚不支持插件自动加载，可在 Steam 库右键“学生时代” → 属性 → 测试版，选择 `test-测试版`；或使用下面的旧版安装方式。

### 1.3.0 更新

- 新增设置页，集中管理面板快捷键和冲突诊断入口。
- 冲突诊断改为分组列表，显示来源 Mod、换肤 Hook 和优先级。
- 支持拖动排序、边缘滚动和整组优先级更新；调整失败时回滚。
- 取消旧皮肤管理器的加载互斥。

### 换肤与设置

- 按 **F6** 打开/关闭换肤面板，支持整包预设、搜索、分页、逐项轮换和恢复原版。首次使用自动选择普通校服，之后保留选择。
- 点击面板底部「设置」，在设置页点击快捷键按钮后按新键，即可修改并保存；按 Esc 取消。
- **强制禁用 Live2D 默认开启**，使用静态立绘。面板顶部可切换，重新进入对话后生效，必要时重启游戏；恢复原版皮肤不会重置该开关。

设置保存在游戏目录的 `BepInEx/config/com.aheadalot.studentage.szuniformpack.cfg`，皮肤选择保存在 `BepInEx/config/com.aheadalot.studentage.szuniformpack/skin_config.json`，不修改存档。首次使用新版时，若对应的新配置尚不存在，会复制导入此前独立前置的设置；旧 `StudentEdgeTextureReplacer` 的选择需要备份后自行复制到新的皮肤配置路径。

### 换肤冲突诊断

- F6 →「设置」→「冲突诊断」，按换肤入口和 Hook 类型分组展示列表。
- 每行显示来源 Mod、Harmony owner、补丁方法和 priority，点击该行查看插件信息与 before/after 关系。
- 拖动行左侧手柄，在同组内调整顺序，松开后自动应用优先级。靠近列表上下边缘可滚动；在组外松开取消此次移动。
- 列表采用 Harmony 排序，保留 before/after 关系。优先级调整只在当前运行生效，重启恢复默认。
- 「刷新」重新扫描；「导出日志」将完整来源、DLL 路径和补丁信息写入 `BepInEx/LogOutput.log`。
- 扫描范围包括 `UISprite`、`L2DModel`、`CfgExtension.IsUseImg`，以及部分 Cubism / Image / Material / SpriteRenderer Hook。
- 排序按组更新并支持失败回滚；拒绝跨组排序、过期列表和补丁方法重复注册。

构建：`powershell -ExecutionPolicy Bypass -File scripts/build.ps1`。优先级运行时测试：`powershell -ExecutionPolicy Bypass -File scripts/test-diagnostics.ps1`。

## 旧版安装

仅适用于仍需手动安装 BepInEx 的旧正式版；**不要将此流程用于支持自动加载的 1.94 新版**。

1. 按旧插件说明安装 BepInEx 5 和 [StudentEdgeTextureReplacer](https://steamcommunity.com/sharedfiles/filedetails/?id=3673208723)，订阅 [鹏城校服包](https://steamcommunity.com/sharedfiles/filedetails/?id=3674253581)。
2. 在游戏的创意工坊页面打开鹏城校服包的文件夹。当前包的旧资源位于 `plugins/StudentEdgeTextureReplacer/Textures`；未更新的旧工坊包可能仍位于 `BepInEx/plugins/StudentEdgeTextureReplacer/Textures`。
3. 关闭游戏并备份原资源，将上述 `Textures` 内容复制到游戏目录的 `BepInEx/plugins/StudentEdgeTextureReplacer/Textures`。**不要复制新版 `PengchengUniform.dll` 或将整个 Mod 包合并到游戏根目录**。
4. 启动游戏，按旧插件默认的 **F2** 打开皮肤管理器，选择相应贴图。主要角色可查找以 `_xiaofu` 结尾的条目，其他角色直接选择。

旧版的三个整包预设不会自动启用。需要整包替换时，关闭游戏并备份原 `skin_config.json`，将 `Textures` 下选定的 `*skin_config.json` 复制为 `BepInEx/plugins/StudentEdgeTextureReplacer/skin_config.json`，再重启游戏。

原说明中的 [SABepInExManager](https://github.com/AheadAlot/SABepInExManager/releases/latest) 是旧版安装工具；旧目录版校服包可按原管理器流程与旧换肤插件一起启用。当前包目录已调整，不能假定旧管理器可自动复制；请使用上面的手动方式。更多旧版操作见 [旧版安装说明](docs/LEGACY.md)。

## 常见问题

- **按 F1/F2 没有新版面板？** 新版默认使用 **F6**，原工坊介绍的 F1/F2 操作仅对应旧插件。启用或更新 Mod 后须重启游戏。
- **插件无法运行？** 查看游戏目录的 `BepInEx/LogOutput.log`。建议同时安装 Visual C++ [x64](https://aka.ms/vc14/vc_redist.x64.exe) 和 [x86](https://aka.ms/vc14/vc_redist.x86.exe) 运行库，安装后重启电脑。
- **人物没有换上校服？** Live2D 贴图可能尚未完成，可开启“强制禁用 Live2D”后重新进入对话。旧版该选项位于 F1 → TextureReplacer；部分场景的静态立绘尺寸可能与原模型不同。
- **如何排查多个 Mod 的换肤顺序？** 进入 F6 →「设置」→「冲突诊断」，查看 Hook 来源与优先级，拖动同组条目调整顺序；可导出日志用于反馈。
- **如何反馈？** 在工坊评论区说明游戏版本、安装方式和问题现象，必要时附日志。

## 许可证

本仓库的代码、贴图与预览图按内容分别授权，不适用统一许可：

- **源代码与插件构建产物**（`src/`、`scripts/`、`tests/`、编译生成的 DLL）采用 [MIT 许可证](LICENSE)，允许使用、修改、分发及商业使用。
- **贴图与图片素材**（`plugins/` 下的 PNG 贴图、`preview.jpg`）采用[素材许可](LICENSE-ASSETS)，仅允许非商业使用，**禁止商业使用**。
- 贴图基于《学生时代》的角色立绘与 Live2D 模型制作，相关原始素材版权归该游戏发行方白雨工作室及相关权利人所有；Live2D 由合作画师绘制的部分，权利归相应画师所有。本仓库不授予超出原始授权的权利。
