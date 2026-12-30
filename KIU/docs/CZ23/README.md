# 长二、长三发动机特效与声音

本目录保存 YF-20 系列的粒子源。游戏运行时只读取 KCLV 的配置与 FX 资源。玩家无需安装 Python 或新的插件。

## 对应的发动机

| KIU 部件 | Engine ID | Waterfall |
| --- | --- | --- |
| `KCLV_YF-20_Series_Engine` | `YF-25` | 每个助推器有一个主喷口，另有独立的小排气口 |
| `KCLV_YF-21C` | `YF-25` | 芯级四个主喷口共用一个发动机模块，各自跟随摆动。下游另有汇合的尾流 |
| `KCLV_YF22` | `YF-22` | 二级主机使用同族的常温推进剂尾焰，单独对齐旁侧排气口 |
| `KCLV_YF23V` | `YF-23` | 二级四台游机沿用原来的小喷口模板，单独设置声音 |
| `KCLV_YF75` | `YF-75` | 长三上面级保留氢氧模板及声音，油门控制器绑定现有发动机 ID |

`KIU_Chinese_Launch_Vehicle_pack/Compatibility/Waterfall` 内的 YF-20、YF-21、YF24B 和 YF-75 配置负责各部件的声音和模块。共享的控制器、模板及烟雾位于 `Compatibility/zz_Integration/YF20_Waterfall.cfg`。它在两个一级发动机的 `EFFECTS` 和模块创建后加载，只匹配指定的 KIU 部件。原版 Waterfall 模板、推力方向、物理参数均保持不变。

## 为什么旧版有火焰却没有烟

旧 Waterfall 补丁删除了部件原有的 `EFFECTS`，重新建立时只保留音效。挂在 `SmokePoint` 上的发光模型跟随小排气口，无法产生在发射台停留的烟团。游戏发射台自带的白烟也与引擎发射器分开工作。

新版有三种独立的发射器。点火红烟随启动消散，台边烟团只由芯级在稠密大气中短时释放，飞行中的淡尾迹同时受油门和大气密度控制。烟雾在世界空间扩散。`Roll` 以芯级四个喷口各自的外向轴为参考，在离台后停止发射。烟团模拟台边卷起的烟尘，方向不依赖特定地图或塔架。一级的主焰以喷口实际轴线为起点，芯级尾流在下游汇合。气压降低时，尾焰扩张，烟粒子消失。

| 安装组合 | 激活的路径 |
| --- | --- |
| Waterfall + SmokeScreen | `MODEL_MULTI_SHURIKEN_PERSIST`。点火用 `engage` 单次计时，持续排气用 `running_closed`。单次计时从 `singleEmitTimer` 倒数 |
| Waterfall，未安装 SmokeScreen | 两个附加模板 `KIU-YF20-residual` 和 `KIU-YF21-entrainment` 直接使用同一批粒子资源。点火时钟从零递增。发射率初值为零，先加目标发射率，再乘油门和密度系数 |
| 未安装 Waterfall | 不加载这些模板或额外发射器。保留部件原有的特效路径 |
| Rocket Sound Enhancement 及其 Default 包齐全 | `zzz_RocketSoundEnhancement/Engines.cfg` 接管持续运转声，保留点火、关机和粒子。单独限制四个助推器同时分离时的音量及长三两道级间环的音量和音调 |

没有 RSE Default 时，Waterfall 配置直接引用已安装的声音资源。助推器、芯级和二级主机分别使用 Heavy、VeryHeavy、Heavy 循环，游机使用 Light。各路音量按整箭叠加调整。验证时应同时听四个助推器和芯级，留意同一音源的叠加和火箭分离的瞬间。

## 喷口和比例

- 一级主喷口半径约 0.49 米，`SmokePoint` 对应的出口半径约 0.115 米。二级主机出口约 0.56 米，旁口约 0.15 米。
- YF-22 模型没有给旁口独立的变换。其位置基于现有主推力变换的局部坐标，父级含 100 倍缩放。修改模型后需要重新量出口中心与端面法向。
- Waterfall 的模板尺寸和 SmokeScreen 的 `fixedScale` 读取部件最终的 `rescaleFactor`。全局尺寸补丁保持原样。Waterfall 的 `atmosphereDepth` 控制器读的是经过指数变换的大气密度，SmokeScreen 的 `density` 曲线独立设置。

## 低空长度与高空扩张

助推器和芯级的主喷管共用近喷口特效。低空时，`Hot streaks` 连接喷口和明亮的混合区，`Turbulent wake` 控制破碎的暖色流线。`Afterburn` 让每台助推器的亮焰延伸得更远。芯级四股气流下游汇合的部分由 `Confluent gas` 单独控制。调助推器时要从侧面看外侧两束，不能只看整箭最亮的中心或台边的烟团。

随着空气变稀，橙色混合焰淡出，以下三层逐渐接替。各层继续跟随原有的油门和大气密度控制器。原有的烟雾发射器、发动机声音和喷口变换保持不变。

- `Underexpanded core` 在喷口附近形成短弧。`RarefiedEnvelope` 沿流向先迅速张开，再逐渐减缓扩张。`AxialMist` 在内侧形成更长、更淡的流线，避免真空尾焰看起来只剩两条短弧。
- 三个膨胀参数共同决定半径。`_ExpandBounded` 负责近端曲率，`_ExpandLinear` 和 `_ExpandSquare` 控制后段的开度。单独增大某一项可能导致末端外翻或回缩。修改后要检查相邻密度关键帧之间的插值，并在游戏中看完整的尾端。
- ModuleManager 从 `KIU-YF20-fan` 复制出 `KIU-YF21-fan` 和 `KIU-YF22-fan`。三个模板共用密度曲线，分别调整三个特效的满油门亮度。部件沿用既有的喷口尺寸和 RealFuels 或原版缩放。

| 每喷口亮度键 | 助推器 YF-20 | 芯级 YF-21C | 二级 YF-22 |
| --- | ---: | ---: | ---: |
| `Afterburn` | 0.535 | 0.119 | 0.152 |
| `RarefiedEnvelope` | 0.192 | 0.071 | 0.401 |
| `AxialMist` | 0.0188 | 0.010 | 0.062 |

比较时用同一艘长二 F、同一机位和视场，分别看夜间与白天的低空亮焰、稀薄大气中的过渡、助推器分离、二级真空尾焰和关机。检查流动用原速，检查透明度时在星空和地表背景间切换。无 SmokeScreen 时另看 Waterfall 自带的粒子路径。

夜间可对照[神舟二十一号穿月镜头](https://tv.cctv.com/2025/11/01/VIDE7f4Cuo73foWoq2MnjXnc251101.shtml)的 01:06 附近。晨光侧拍和高空跟踪可对照[神舟二十四号直播](https://tv.cctv.com/2026/11/25/VIDE82o6EI3J8Q3KW6BTYn2A261125.shtml)的 00:47 和 04:08 附近。夜景过曝、黑白跟踪和不同的拍摄角度都会改变观感，只用来判断相对长度、扩散和分离顺序。

高空另参考[神舟二十二号](https://tv.cctv.com/2025/11/25/VIDExdGT7k6Dd7KgEsnRaiVo251125.shtml)、[神舟二十号](https://tv.cctv.com/2025/04/25/VIDE2t0eTHaXlOvL8dcgQ8je250425.shtml)、[联盟 MS-15](https://www.nasa.gov/image-article/soyuz-ms-15-crew-ship-ascending-into-space/)、[联盟号分离](https://www.planetary.org/space-images/korolev-cross)、[James Knauf 的猎鹰 9 号二级照片](https://aviationweek.com/aviation-week-space-technology/photo-contest/aviation-week-2025-photo-contest-winning-entries)和[猎鹰 9 号暮光侧拍](https://wccftech.com/spacexs-rocket-presents-mindblowing-visuals-at-8000-km-h/)。不同发动机的照片只供参考轮廓和透光感，保留长征系列原有的暖色。

## 重建资源

在仓库根目录运行以下命令，输出到一个已有的目录。可先指定空目录复核，再更新 `FX`。

```text
python KIU/docs/CZ23/plume_particles.py KIU/KIU_Chinese_Launch_Vehicle_pack/FX
```

脚本只用 Python 3 标准库，固定随机种子，写入 `KIU-CZ23-Start.mu`、`KIU-CZ23-Roll.mu` 和 `KIU-CZ23-Trail.mu`，同时生成两张 256 × 256 纹理。点火与淡尾迹使用 `KIU-CZ23-Wisp.png`。台边烟团使用 `KIU-CZ23-Billow.png`，在构建时对多层噪声累积透射率和斜向遮光，给烟团增加内部明暗变化。运行时不需要额外的着色器。三个模型只包含 KSP 粒子、材质和纹理引用，没有发动机网格或碰撞体。未打包外部音频或新闻视频。

## 复核

在 KSP 1.12.3、Waterfall 0.11.0 下以 KIU 自带的长二 F 和长三 B 整箭为主进行验证。可选插件包括 SmokeScreen 2.8.14、Rocket Sound Enhancement 0.9.13 及 Default 包。使用 ModuleManager 缓存核对两条粒子路径互斥，每个发动机只有一个 Waterfall 模块、一路持续音效。未点火时没有新粒子，点火后长二 F / 长三 B 有八路主烟迹和四路芯级台边烟，长三 C 则有六路主烟迹和四路台边烟。关机后检查残焰和残留发射器。KSP 发射台自己的白烟 `PadSmokeLvl3` 单独统计。

点火和尾流的画面参考[神舟二十号发射直播，CGTN](https://news.cgtn.com/news/2025-04-24/Rocket-carrying-China-s-Shenzhou-20-crewed-spaceship-blasts-off-1CPNCym3FYc/p.html)，台面和跟拍参考[酒泉卫星发射中心提供、新华网发布的现场视频](https://www.news.cn/video/20250425/3f5d4204b1a344998441ea582d83b07f/c.html)。这些镜头用于对照相对颜色、透明度和出现时机。不同光照、发射台和录音设备不能用来直接标定绝对亮度或声压。
