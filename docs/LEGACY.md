# 鹏城校服包：同包旧正式版资源安装说明

适用于尚无官方插件自动加载支持、已经手动安装 BepInEx 5 和旧 `StudentEdgeTextureReplacer` 的正式版玩家。

统一发布目录为 `dist/szuniformpack`。其中 `plugins/StudentEdgeTextureReplacer/Textures` 保留校服贴图与原来的三个预设，**不含旧插件 DLL 或 BepInEx 运行库**。同包的 `plugins/PengchengUniform.dll` 仅供 1.94 新版使用，旧正式版不要复制或加载它。旧插件参考来源为工坊 `3673208723` 的 `StudentEdgeTextureReplacer.dll` 1.2.1；该版本是否支持你的正式版，仍需按原插件说明确认。

## 安装

1. 关闭游戏，备份现有 `BepInEx/plugins/StudentEdgeTextureReplacer`。
2. 按原插件说明安装相匹配的 BepInEx 和旧插件。
3. 从统一发布包或已下载的工坊 Mod 目录中，只复制 `plugins/StudentEdgeTextureReplacer/Textures` 到游戏的同名资源目录，最终路径必须是：

   `StudentAge/BepInEx/plugins/StudentEdgeTextureReplacer/Textures/`

   不要复制新版 `PengchengUniform.dll`，也不要将整个 `szuniformpack` 合并到游戏根目录。

4. 在旧插件换肤界面选择皮肤。整包预设仍位于 `Textures` 下；如原先通过复制预设使用，请将选定的 `*skin_config.json` 另存为 `StudentEdgeTextureReplacer/skin_config.json`，不要覆盖备份。

已手动安装的内容不会因为订阅新版工坊包而自动删除；继续使用本包无需新版插件。也不需要改存档。仓库与统一工坊包均保留 `plugins/StudentEdgeTextureReplacer/Textures`，与新版 `PengchengUniform` 资源目录同级；旧游戏安装路径不变。新版只扫描新版目录，保留旧资源不会导致重复换肤。

## 限制

- 保留旧插件的原始行为，不为正式版注入新版 UI/Hook。
- 旧插件 1.2.1 的 Live2D 加载器读取的是 `l2d/模型/皮肤名/texture_00.png` 子目录；本包部分资源采用平铺 `皮肤名.png`，旧加载器不会读取它们。这是已有格式限制，新版校服包内置的换肤能力已兼容平铺图，但不代表旧 DLL 自动获得修复。
- 正式版更新带来的原插件兼容问题不由此资源包解决。

## 切换到 1.94 测试版

1. Steam 游戏属性 → 测试版 → `test-测试版`。
2. 禁用旧插件 Mod；移走手动安装的旧插件 DLL（保留资源和配置备份），不要覆盖官方自带的 BepInEx / `doorstop_config.ini` / `winhttp.dll`。
3. 仅订阅、启用新版鹏城校服包，移除此前的独立换肤前置，重启游戏。新版默认按 F6 打开/关闭面板，无屏幕“换肤”入口按钮；可在面板底部点击「设置」，进入设置页后点击快捷键按钮并按新键，立即生效并保存，Esc 取消；设置页也提供换肤冲突诊断入口。也可关闭游戏后修改 `BepInEx/config/com.aheadalot.studentage.szuniformpack.cfg` 的 `[UI]/ToggleKey`。
4. 可在关闭游戏后，将旧 `skin_config.json` 复制到 `BepInEx/config/com.aheadalot.studentage.szuniformpack/skin_config.json`；不迁移也能自动使用普通校服。

正式版是否已具备与测试版同样的自动加载支持，以官方更新说明为准。
