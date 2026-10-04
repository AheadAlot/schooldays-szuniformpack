# 鹏城校服包

[创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3674253581) · 为《学生时代》提供普通校服、夏季礼服和冬季礼服贴图。

![鹏城校服包预览](preview.jpg)

完整工坊介绍（BBCode）保存在 [docs/WORKSHOP.bbcode](docs/WORKSHOP.bbcode)；`manifest.json` 仅保留游戏内显示用的简洁纯文本说明。

## 1.94 新版安装

1. 订阅 **[鹏城校服包](https://steamcommunity.com/sharedfiles/filedetails/?id=3674253581)**，在游戏内启用本 Mod，然后**重启游戏**。
2. 新版已内置换肤功能，使用游戏自带的 BepInEx 5，**无需手动复制文件、安装 BepInEx 或订阅独立换肤前置**。
3. 升级前禁用旧 `StudentEdgeTextureReplacer`（工坊 `3673208723`）及此前的独立换肤前置，移走手动安装的旧换肤 DLL，保留配置备份。不要同时启用同一 Mod 的工坊、本地或手动安装副本。

**临时互斥机制：** BepInEx 检测到旧版 **[贴图替换 Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3673208723)**（`StudentEdgeTextureReplacer`）插件 DLL 时，会跳过新版鹏城校服包插件的加载，新版换肤功能及 F6 面板不会启用，不会自动禁用或删除旧插件。要使用新版，请禁用上述贴图替换 Mod、移走手动安装的该插件 DLL 后重启游戏；仅保留旧版贴图资源不会触发互斥。

若正式版尚不支持插件自动加载，可在 Steam 库右键“学生时代” → 属性 → 测试版，选择 `test-测试版`；或使用下面的旧版安装方式。

### 换肤与设置

- 按 **F6** 打开/关闭换肤面板，支持整包预设、搜索、分页、逐项轮换和恢复原版。首次使用自动选择普通校服，之后保留选择。
- 点击面板底部的快捷键按钮后按新键，即可修改并保存；按 Esc 取消。
- **强制禁用 Live2D 默认开启**，使用静态立绘。面板顶部可切换，重新进入对话后生效，必要时重启游戏；恢复原版皮肤不会重置该开关。

设置保存在游戏目录的 `BepInEx/config/com.aheadalot.studentage.szuniformpack.cfg`，皮肤选择保存在 `BepInEx/config/com.aheadalot.studentage.szuniformpack/skin_config.json`，不修改存档。首次使用新版时，若对应的新配置尚不存在，会复制导入此前独立前置的设置；旧 `StudentEdgeTextureReplacer` 的选择需要备份后自行复制到新的皮肤配置路径。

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
- **与其他角色或剧情 Mod 冲突？** 其他 Mod 若自行覆盖同一角色贴图，本包可能无法生效；请先检查重复安装及资源覆盖。不承诺与所有替换同一资源的 Mod 兼容。
- **如何反馈？** 在工坊评论区说明游戏版本、安装方式和问题现象，必要时附日志。

## 许可证

本仓库的代码、贴图、预览图等作者拥有相应授权权利的内容统一采用 [MIT 许可证](LICENSE)，允许使用、修改、分发及商业使用。第三方素材仍遵循原权利人的授权，本仓库不授予超出原授权的权利。
