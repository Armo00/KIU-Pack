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

## 高空轮廓与流动

低空保留主喷口边缘的稀薄外层，各层噪声采用不同的纵向速度和横向漂移。随着空气变稀，橙色混合焰淡出，主喷口附近的短焰、轴向亮迹和外缘分别控制。三层都跟随原有油门，烟迹仍单独控制。

上一版的外层主要沿直线张开，亮度沿长度衰减过快。即使真空中的 `_ExpandLinear` 已经很大，从侧面仍只看得到中心。复核时需要在游戏里看可见轮廓。仅看材质的膨胀数值容易漏掉这个问题。

- `RarefiedEnvelope` 用 `_ExpandBounded` 让喷流离开喷口时迅速张开，沿程张角逐渐减小。`_ExpandLinear` 保留后段的扩散。`_Falloff` 从 3.84 降至 1.44，配合边缘着色让两侧弧线可见，中心仍能透出星点。
- `KIU-YF20-fan` 定义一套随大气密度变化的曲线。ModuleManager 在加载时复制出 `KIU-YF21-fan` 和 `KIU-YF22-fan`，只调整外层的满油门亮度。助推器每个喷口取 0.310，芯级四股叠加时每个取 0.142，二级单台主机取 0.428。各自沿用原主喷口的挂点和最终缩放，不增加发动机模块。
- 检查长二 F 连续上升、助推器分离、芯级单飞、二级点火和关机。侧面拉远到能容纳整个外缘，再切换星空和地表背景，确认能透过气流看清背景。要比较流动速度请使用原速片段。

轮廓参考[神舟二十二号发射，央视新闻 30 分](https://tv.cctv.com/2025/11/25/VIDExdGT7k6Dd7KgEsnRaiVo251125.shtml)和[神舟二十号发射特别报道，央视中文国际](https://tv.cctv.com/2025/04/25/VIDE2t0eTHaXlOvL8dcgQ8je250425.shtml)。黑白跟踪画面仅用来观察扩散和分离顺序，无法确定可见光颜色和绝对亮度。

另外对照了 [NASA 拍摄的联盟 MS-15 上升画面](https://www.nasa.gov/image-article/soyuz-ms-15-crew-ship-ascending-into-space/)、[联盟号助推器分离的两个机位](https://www.planetary.org/space-images/korolev-cross)和 [James Knauf 拍摄的 Falcon 9 二级羽流](https://aviationweek.com/aviation-week-space-technology/photo-contest/aviation-week-2025-photo-contest-winning-entries)。这些照片只用于判断外缘弯曲和透光感。保留长征系列的暖色，未照搬其他火箭在特殊光照下的颜色、亮度或绝对尺度。

## 重建资源

在仓库根目录运行以下命令，输出到一个已有的目录。可先指定空目录复核，再更新 `FX`。

```text
python KIU/docs/CZ23/plume_particles.py KIU/KIU_Chinese_Launch_Vehicle_pack/FX
```

脚本只用 Python 3 标准库，固定随机种子，写入 `KIU-CZ23-Start.mu`、`KIU-CZ23-Roll.mu` 和 `KIU-CZ23-Trail.mu`，同时生成两张 256 × 256 纹理。点火与淡尾迹使用 `KIU-CZ23-Wisp.png`。台边烟团使用 `KIU-CZ23-Billow.png`，在构建时对多层噪声累积透射率和斜向遮光，给烟团增加内部明暗变化。运行时不需要额外的着色器。三个模型只包含 KSP 粒子、材质和纹理引用，没有发动机网格或碰撞体。未打包外部音频或新闻视频。

## 复核

在 KSP 1.12.3、Waterfall 0.11.0 下以 KIU 自带的长二 F 和长三 B 整箭为主进行验证。可选插件包括 SmokeScreen 2.8.14、Rocket Sound Enhancement 0.9.13 及 Default 包。使用 ModuleManager 缓存核对两条粒子路径互斥，每个发动机只有一个 Waterfall 模块、一路持续音效。未点火时没有新粒子，点火后长二 F / 长三 B 有八路主烟迹和四路芯级台边烟，长三 C 则有六路主烟迹和四路台边烟。关机后检查残焰和残留发射器。KSP 发射台自己的白烟 `PadSmokeLvl3` 单独统计。

点火和尾流的画面参考[神舟二十号发射直播，CGTN](https://news.cgtn.com/news/2025-04-24/Rocket-carrying-China-s-Shenzhou-20-crewed-spaceship-blasts-off-1CPNCym3FYc/p.html)，台面和跟拍参考[酒泉卫星发射中心提供、新华网发布的现场视频](https://www.news.cn/video/20250425/3f5d4204b1a344998441ea582d83b07f/c.html)。这些镜头用于对照相对颜色、透明度和出现时机。不同光照、发射台和录音设备不能用来直接标定绝对亮度或声压。
