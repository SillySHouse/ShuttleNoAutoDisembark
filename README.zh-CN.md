## 这个 Mod 做什么

- **给我呆在穿梭机里**：客运穿梭机降落后，小人不自动下船（英文名：Just Stay in the Passenger Shuttle；packageId：`houshasha.juststayinthepassengershuttle`）
- **可在 Mod 选项里开关**
- **不影响手动卸载/释放**：你仍然可以点穿梭机的卸载/释放按钮让小人下船

已针对你说的 **RimWorld 1.6 + Odyssey（奥德赛）穿梭机** 做了更宽松的识别（不要求一定有 `CompShuttle`）。

## 新增按钮（可在 Mod 设置里控制显示）

- **自动卸载开关**：开启/关闭“着陆自动卸载”（Install 图标；右上角打勾=开启，打叉=关闭）。原版着陆自动卸货**只会卸殖民者**，不会自动卸访客、囚犯或货物。
- **卸载所有乘客**：只卸人（Pawns only）
- **卸载所有货物**：只卸货（Cargo only）

## 文件位置

把整个文件夹 `ShuttleNoAutoDisembark` 放进你的 RimWorld `Mods/` 下即可（例如：`...\RimWorld\Mods\ShuttleNoAutoDisembark\`）。

## 编译（Windows + Visual Studio）

1. 用 VS 打开 `Source/ShuttleNoAutoDisembark/ShuttleNoAutoDisembark.csproj`
2. 给工程添加 RimWorld 的引用（在 RimWorld 安装目录的 `RimWorldWin64_Data/Managed/`）：
   - `Assembly-CSharp.dll`
   - `0Harmony.dll`
   - `UnityEngine.dll`
   - `UnityEngine.CoreModule.dll`
   - `Verse.dll`（有些版本在同目录）
3. 生成后会输出到 `ShuttleNoAutoDisembark/Assemblies/ShuttleNoAutoDisembark.dll`
4. 进游戏 → Mods → 启用本 Mod → 在 Mod 选项里打开/关闭开关

## 兼容性说明

这个实现通过 Harmony 对 `RimWorld.TransportShip` 的“到达”和“卸载”流程做拦截：

- 在“到达/着陆”相关方法执行期间打一个临时标记
- 只在该标记存在时阻止卸载（因此玩家手动卸载不会被阻止）

不同版本/扩展可能会重命名方法，所以代码用了一组候选方法名并做了容错；如果你的版本结构差异很大，游戏日志里会看到类似：

- `[ShuttleNoAutoDisembark] Type RimWorld.TransportShip not found; ...`
- `[ShuttleNoAutoDisembark] No arrival methods found ...`

这通常意味着 Odyssey 的穿梭机不走 `TransportShip` 这条链路，需要改成对 Odyssey 自己的“到达/卸载”方法打补丁（告诉我你日志里出现的实际类型/方法名即可，我可以把补丁点换过去）。

