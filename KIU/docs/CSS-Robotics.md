# 中国空间站机械臂与舱段转位

天和可装七关节机械臂，也可装专用转位机构。两者共用节点舱上的一个安装位，每次选一套。天和原有的展示臂、问天小机械臂与旧载具保持原样。

## 先选载具

需要 KSP 1、已安装的 KIU 中国载人航天包及其依赖、ModuleManager 和 Breaking Ground（开辟新天地）。转位使用游戏自带的机械关节、KAL 和对接口。若 `KIU/Common/Extra/KCHS_RealScalePatch` 中天和、实验舱和机械臂三个实尺补丁都已生效，选 `CraftFiles/RO/KCHS`。没有安装该组补丁时选 `CraftFiles/Non-RO/KCHS`。不要交叉使用两套预设。

以下为在轨操作样例。演示总装已经接好前向舱段，适合在沙盒轨道试验。分开发射时，请自行配置运载工具、支撑、入轨和交会。先复制样例到存档的 `Ships/VAB` 下，再在副本上改装。

| 样例文件 | 用途 |
| --- | --- |
| `KIU-CSS-Arm-Wentian-Demo.craft` | 天和、机械臂、前向问天，先试左转 |
| `KIU-CSS-Transfer-Mengtian-Demo.craft` | 天和、转位机构、前向梦天，先试右转 |
| `KIU-CSS-Tianhe-Arm.craft` | 有完整左右轨迹的机械臂版天和 |
| `KIU-CSS-Tianhe-Transfer.craft` | 有完整左右轨迹的转位机构版天和 |
| `KIU-CSS-Wentian.craft` | 配好抓取座和前端对接口的问天 |
| `KIU-CSS-Mengtian.craft` | 配好抓取座和前端对接口的梦天 |

左右轨迹以 `CSS 90 L` 和 `CSS 90 R` 保存在载具内。单独拖入零件时，KAL 不知道其他关节的飞行器编号。自建空间站建议从对应的天和样例开始，保留节点舱、整条传动链和两个控制器。在编辑器里确认自定义动作组没有与自己的火箭、整流罩或逃逸装置冲突。

### 在哪里检查轨迹

两条轨迹各有自己的 KAL，集成在下列关节里。右击对应零件即可检查播放位置，标准转位不需要自己编辑关键帧。

| 机构 | 左转 · 按 3 · CSS 90 L | 右转 · 按 4 · CSS 90 R |
| --- | --- | --- |
| 七关节臂 | A1 | A3 |
| 专用转位机构 | T1 | T2 |

若在转位中途发现目标侧口被挡，先按正在运行的方向键暂停。确认原口空闲、回程通畅、抓手仍在承载、两只主口已分离，再按 **8** 选择反向。用刚才的同一方向键恢复，等轨迹回到 0 秒，按 **7** 复位方向。等前向口重新锁定后，按下文第 5、6 步交接并缩回 W1。若仍在捕获范围内或舱口状态不明，保留支撑连接，先确认状态。

## 机构与舱口

- **天和侧**　节点舱空余安装面接 A1 至 A7，或接 T1 和 T2。两套设备的末端都依次接 W1 进给器和 W2 末端执行器。回转轴穿过节点舱中心。标准转位用 A1 转向，A3、A4、A5 配合外移并维持腕端姿态。专用机构用 T1 转向、T2 直线外移。
- **实验舱侧**　问天或梦天大柱段外侧需要 G1 抓取座。进站时 G1 与 W2 在同一侧，并沿同一个半径方向对准。抓取只能在这对专用接头之间完成。
- **主口**　样例用 B1 做天和前口、左口、右口，用 B2 做实验舱前口。它们保留 KIU 对接口外观，针对近距离转位缩短捕获距离，并取消解锁时的弹射。不要用普通口替换后直接假定抓取时序仍然适用。
- **两条轨迹**　控制器随天和保存。请先装好对应尺寸的实尺补丁或默认缩比配置，再载入对应样例。相同尺寸的两种实验舱可使用同一套机构。

在实尺下，抓取座距舱轴约 2.33 米，滚转误差 1° 就会让接口错开约 41 毫米。建议把误差压到 0.5° 以内，并由侧面观察抓手中心和抓取座是否正对。若只完成了前口对接，G1 却偏向一侧，先缩回抓手、重新对准实验舱。不要在滚转错位时松开支撑舱段的接口。

## 一次转位

从安装机构的一面正对节点舱，将前向口放到画面上方。左侧是 L，右侧是 R。屏幕方向会随相机转动，先核对舱口，再选轨迹。

1. **准备。** 在设置中开启「高级微调 / Advanced Tweakables」。右击 W1 末端进给器，找到单独的关节锁，建议提前固定右键菜单。保持正常物理时间、充足电量和稳定姿态。关闭会主动抢姿态的 RCS、SAS 与自动驾驶。收起太阳翼与伸展附件，关闭跨关节的自动加固。检查目标侧口和扫过的空间。检查 W1 已缩回，W2 显示可启用抓取。单独飞来的实验舱先在前向口对接，滚转对准 G1 和 W2，再次确认抓取座正对腕端。
2. **先抓取。** 按一次自定义组 1。先让进给器伸到位，再等三个导向块闭合。整个过程约 6.3 秒，建议至少等 9 秒再检查。分别右击实验舱 G1 和腕端 W2，至少一端应出现解除对接的选项（英文为 Undock）。此时只检查，先别点它。仅看到进给器伸出，或只看到“设为主对接口”，都不能证明抓取成功。
3. **释放原主口。** 只解开实验舱前端与节点舱前口之间的连接。两边菜单都可检查。松开后等 1 至 2 秒再操作。确认抓手仍连接、舱段仍在同一艘飞船上。若保留的连接只显示「设为主对接口 / Make Primary Docking Node」，可在提供此选项的一端切换后再检查。
4. **运行一条轨迹。** 按 7 设置正向，然后按 3 去左口，或按 4 去右口。控制器先外移舱段，再转 90°，最后缓慢回收。实尺机械臂单程 296 秒，专用机构单程 268 秒。默认缩比对应 204 秒与 144 秒。转到 45° 时两条轨迹都有一段缓冲，等它自动继续。要主动暂停或恢复，按同一个方向键。不要在半途切到另一条轨迹。
5. **侧口接管。** 等控制器播完，检查实验舱前端和目标侧口。轨迹播完时磁吸可能还在继续，先保持抓取，给对接口约 30 秒时间消摆和锁定。确认锁定后再等至少 3 秒，观察是否还有回摆。确认新主口能解除对接，先保留两对连接。按一次 **9** 锁住运动关节，再等 3 秒。检查关节锁确实生效，确认两对接口仍连接，避免带着关节弹性载荷直接松爪。
6. **松爪、收腕。** 只解开 G1 与 W2，保留刚接好的 B1 与 B2。等 1 至 2 秒，检查新主口已经接管。若只有「设为主对接口」，在新主口执行一次并复查。右击 **W1 末端进给器**，只解除 W1 的关节锁（英文界面将 `Locked` 从 `Yes` 切到 `No`），保持其余关节锁定。按一次 **6** 缩回 W1 并关闭 W2。等待至少 8 秒，确认抓手已离开抓取座，W2 再次显示「启用抓取」。按 **0** 解锁其余运动关节，等 3 秒再继续。
7. **回中待命。** 保持抓手缩回。按 8 切到反向，再按刚才用的 3 或 4。等同一个控制器回到 0 秒，再按 7 恢复正向。前口现在可以接收下一舱。若要把已转位的舱段搬回前口，请在仍停靠于该侧时先重新抓取、确认连接，解开侧口后再反向运行。

停在侧口时，确认进给器已缩回、KAL 已停，再按一次 **9** 锁住关节。需要重新运动时先按 **0** 解锁。空载回中的速度维持 100%。

不要在带载转动中加速时间。优先在主口锁定、抓手已收回、运动全部停止时存档或切换载具。若经过暂停存档，恢复后先复查抓手连接、所选轨迹和时间位置。

## 如何辨认两个解锁位置

| 当前阶段 | 可以解开 | 必须保持连接 |
| --- | --- | --- |
| 进给器尚未锁定 | 无 | B1 与 B2 |
| 抓取确认、准备出发 | 原位置 B1 与 B2 | G1 与 W2 |
| 舱段转动中 | 无 | G1 与 W2 |
| 新位置主口确认、准备收臂 | G1 与 W2 | 新位置 B1 与 B2 |

右键菜单中的按钮名称表示**点下去会执行的动作**。看到「关闭抓取」表示当前已启用抓取，仍需查看 G1 / W2 的解锁选项才能判断是否真正接上。解锁只在其中一侧可用时，从有选项的一侧执行一次即可。两套控制器都在同一艘船上，务必等当前轨迹归零后再用另一侧。

## 控制与排查

| 自定义动作组 | 功能 |
| --- | --- |
| 1 / 6 | 伸出 / 缩回 W1。两键都会切换 W2 保险，每步只按一次 |
| 3 / 4 | 左 / 右。按同一个键播放、暂停或恢复 |
| 7 / 8 | 正向 / 反向，只改方向 |
| 9 / 0 | 锁定 / 解锁运动关节。依赖高级微调选项，请在静止时操作 |
| 2 / 5 | 手动外移 / 回收。维护用，KAL 运行时不要使用 |

- **安装高度不匹配**　检查天和节点舱、实验舱与 W1 是否使用同一组尺寸。请一并保留或省略 `Tianhe.cfg`、`ExperimentModule.cfg` 和 `CSS_Robotics.cfg` 三个实尺补丁。不要把实尺补丁单独放进使用默认缩比的安装中。
- **抓取失败**　保持主口对接，先检查滚转、电量、W1 行程和 W2 保险状态。若重复按过 1 或 6，请在 W2 菜单核对「启用抓取 / 关闭抓取」再操作。
- **侧口未锁定**　保留抓手。检查目标口是否空闲、朝向是否正确、关节是否被锁、KAL 是否到达端点。不要以距离近或磁吸开始替代已对接。确认主口未接上且路径畅通后，可反放原轨迹返回。
- **动作组无反应**　核对电量、关节锁、自定义动作组与 KAL 绑定。需要改装时保留原控制器引用。机械臂的 A2、A6、A7 用于独立姿态微调，标准转位时保持在零位锁定。
- **松爪后手腕回弹**　先等新主口锁定，再按 9 固定关节。收腕时只解开 W1 的关节锁。若腕部已经回弹，先稳定姿态，核实新主口仍连接后再收腕，切勿再次解开主口。
- **旧臂没有动作**　原有的展示零件不会自动变成七个关节。请使用带 `KIU-CSS-` 前缀的样例。

---

## Tianhe robotics and module transfer

These optional craft use **Breaking Ground**, **ModuleManager** and the existing KIU Chinese Human Spaceflight pack with its dependencies. The mechanisms run on stock servo drives, KAL sequencers and docking ports. No separate arm plugin is required. The original display arm and the Wentian small arm are unchanged.

Use `KIU/CraftFiles/RO/KCHS` with the KIU real-scale patch or `KIU/CraftFiles/Non-RO/KCHS` with the default scale. The three files `Tianhe.cfg`, `ExperimentModule.cfg` and `CSS_Robotics.cfg` in `KIU/Common/Extra/KCHS_RealScalePatch` must be active together for the real-scale craft. Leave all three out for the default scale. Copy the selected .craft files to the VAB folder in your save. These are orbital examples. Supply your own launcher and arrange rendezvous. Retain both KAL controllers and the entire chain from the same Tianhe example. Rebuilding or replacing a joint can invalidate the saved part references.

- **Start with a joined example.** `KIU-CSS-Arm-Wentian-Demo.craft` carries Wentian on the forward port. Try the left track. `KIU-CSS-Transfer-Mengtian-Demo.craft` carries Mengtian. Try the right track.
- **For separate arrivals**, choose `KIU-CSS-Tianhe-Arm.craft` or `KIU-CSS-Tianhe-Transfer.craft`, plus `KIU-CSS-Wentian.craft` and `KIU-CSS-Mengtian.craft`. Both laboratories carry G1 and B2. Align the roll of the arriving module so G1 faces the retracted W2 at the forward berth.
To check playback, look for the KAL on A1 (left) or A3 (right) for the arm, or T1 (left) or T2 (right) for the dedicated mechanism. The controllers are named `CSS 90 L` and `CSS 90 R`.

To abort in mid-swing, pause with the active direction key. Confirm the forward port and return path are free, the grapple is secured and both main ports are clear of capture. Press **8**, then resume with the same direction key. At zero, press **7**. Confirm a hard dock at the forward berth before following the normal lock, release and W1 retraction steps. Keep the supporting connection if the port state is uncertain.

- **Install one mechanism.** Use the dedicated empty face of the Tianhe node. A1 slews the arm. A3, A4 and A5 fold its two links while holding the laboratory attitude. Leave A2, A6 and A7 locked at zero during transfer. The other option pairs T1 azimuth with T2 translation. Both chains end with W1 and W2. Keep the B1 rings on the node and the B2 ring on the laboratory. They use short capture distances and zero ejection force.

The controllers are named `CSS 90 L` and `CSS 90 R`. In the real-scale setup a roll error of 1° offsets the grapple by about 41 mm. Aim for less than 0.5° and check the fixture visually. If G1 and W2 do not line up, keep the main berth secure and correct the alignment before release.

### In orbit

Face the installed mechanism with the forward docking port at the top of your view. Check left and right on the station before selecting a track. Use normal physics time. Fold the arrays, keep the sweep clear, ensure sufficient charge, disable RCS, SAS and autopilots during handling, and remove any struts across moving links. Check launch vehicle action groups for conflicts.

1. Enable Advanced Tweakables. Find the individual joint lock on W1 and pin its part menu. Press **1** once. W1 advances first and the three guides on W2 engage afterwards. Allow at least nine seconds. Check both G1 and W2 for an active *Undock* event on one side. An extended wrist alone does not establish a connection.
2. Release **only the original B1/B2 pair** using the part menu. Wait one to two seconds. The module must stay connected through G1/W2. Check both port menus. If necessary use *Make Primary Docking Node* on the appropriate pair, then check again. That option alone does not prove capture.
3. Press **7** for forward, then **3** for left or **4** for right. Press the same track key to pause or resume. The course includes a dwell near 45°. At full scale allow 296 seconds for the arm or 268 seconds for the dedicated mechanism. At default scale allow 204 or 144 seconds respectively. Wait until the sequence ends and the structure settles.
4. Keep the grip while the ports settle. Acquisition can take up to 30 seconds after the track stops. Verify that the new B1/B2 pair has a working undock event. Wait at least another three seconds and check for motion. Keep both connections and press **9** to lock the moving joints. Wait three seconds, then verify both connections and the locks again.
5. Release **only G1/W2**. After one to two seconds, verify the new B1/B2 connection. Use *Make Primary Docking Node* on the new pair if needed. Unlock **only the W1 feed joint** by switching `Locked` from `Yes` to `No` in W1’s part menu. Press **6** once and allow at least eight seconds for W1 to withdraw. When the hand is clear and W2 offers *Arm grapple* again, press **0** to unlock the remaining drives. Wait three seconds.
6. For an empty return press **8**, then the same track key. Let it run to zero before pressing **7**. For a loaded return, grapple the side module again and verify G1/W2 before releasing its main berth. Reverse the same track. Never drive the other track in the middle of a crossing.

If docking is incomplete, keep the supporting pair attached. Check alignment, charge, lock status, obstruction and the KAL playhead. Do not warp during transfer. Prefer saving and switching vessels at rest after the main port is secured and the grapple has retracted.

For parking or time warp, allow W1 and the KAL to stop, press **9** and verify the joint locks. Press **0** before operating the drives again. Use 100 percent playback speed on the empty return.

### Action groups

| Key | Action |
| --- | --- |
| 1 / 6 | Extend / retract W1. Both keys also toggle the W2 latch. Press once per step. |
| 3 / 4 | Left / right track. The same key plays, pauses and resumes. |
| 7 / 8 | Set playback direction to forward / reverse. |
| 9 / 0 | Request lock / unlock for moving joints with Advanced Tweakables enabled. Verify that the drives have stopped before locking. |
| 2 / 5 | Manual extension / return for maintenance. Never override an active KAL run. |
