# KIU 可选音效适配

安装位置为 `GameData/KIU/zzz_RocketSoundEnhancement`。整个目录可以独立移除。目录名前缀使这组补丁在 KIU 各零件的 Waterfall 音效定义之后处理。

需要 ModuleManager、[Rocket Sound Enhancement](https://github.com/KSPModStewards/RocketSoundEnhancement/releases/tag/0.9.13) 和 [Default 音效包](https://github.com/KSPModStewards/RocketSoundEnhancementDefault/releases/tag/1.3.1)。缺少后两者中的任意一个时保持原配置。这里仅引用音效包的声音，不分发音频或 DLL。

- `Engines.cfg` 按海平面、真空、轨道机动和固推配置持续音效。保留原点火、关机、熄火和喷焰。天鹊 12A 集群为原版的四个 engineID 分别绑定声层，RF 版本跟随单一 engineID。
- `RCS.cfg` 按喷口类型和每个零件集成的喷口数量设置增益。天舟、梦舟的两个舱独立适配。RSE 会按喷口数缩放，单个喷口的参数不直接套用到整舱。
- 仅匹配指定零件，已有相应 RSE 模块时让已有配置优先。旧版 CZ-12B 与 APP 可能共用内部名，两套适配不会叠加。YF-105 由 APP 适配。

通过 ModuleManager 4.2.3 离线配置检查。增益是按原版参照和先前实测设置的初值。更新后尚未在 KSP 复测单机、集群峰值与小输入听感。
