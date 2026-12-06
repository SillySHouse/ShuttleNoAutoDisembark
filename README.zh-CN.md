# 给我呆在穿梭机里 / Just Stay in the Passenger Shuttle

提供对载客穿梭机卸载的精细控制。着陆后乘客与货物默认留在舱内；可按殖民地内、殖民地外分别设置是否自动卸货、自动卸人，并提供一键卸下全部乘客或全部货物的按钮。

适用 RimWorld **1.6 / 1.7**，依赖 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)（在 Harmony 之后加载）。

**[在 Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3708816802)**

## 要解决的问题

原版的着陆自动卸载在穿梭机一落地就触发，而且**只卸殖民者**——访客、囚犯和货物都还留在船上。
没有办法先让它降落、再由你决定谁下来。

## 功能

### 降落后留在船上

乘客会一直留在穿梭机里，直到你主动卸载。**不影响手动卸载**：穿梭机自带的卸载／释放按钮行为完全不变。

### 三个可选按钮

每个都可以在 Mod 设置里单独控制是否显示：

| 按钮 | 作用 |
|---|---|
| **殖民地内／外自动卸载设置** | 两个按钮：一个管在殖民地（家园地图）着陆，一个管在其它地图着陆。点击展开「自动卸货」「自动卸人」两个开关按钮，再点收起；这四个开关在 Mod 设置里也能直接改。着陆后自动执行对应的手动卸载：只卸货、只卸人，或两项都开时卸**全部**（货物和乘客一起卸下；原版只卸殖民者）。改动从下一次着陆起生效。 |
| **卸载所有乘客** | 只卸人，货物留在船上。 |
| **卸载所有货物** | 只卸货，人留在船上。 |

### 下机时保留携带物品

可选。防止小人一下船就把手上拿着的东西扔在地上。运送指定物品、不希望它被丢在降落点时有用。

## 设置

全部开关都在 **选项 → Mod 设置** 里。有一个总开关，关掉就退回原版行为，其他选项不会丢失。

## 安装

**[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3708816802)**：订阅后确认加载顺序在 Harmony **之后**。

**手动**：把 `ShuttleNoAutoDisembark` 整个文件夹放进 RimWorld 的 `Mods/` 下，最终形如
`...\RimWorld\Mods\ShuttleNoAutoDisembark\`。

## 兼容性

支持 1.6 的 **Odyssey（奥德赛）** 穿梭机——判定穿梭机时不要求一定有 `CompShuttle`。

本 Mod 通过 Harmony 拦截穿梭机的“到达”和“卸载”流程：在到达／着陆相关方法执行期间打一个临时标记，
只在该标记存在时阻止卸载，因此玩家手动卸载不会被拦。

不同版本和扩展可能重命名方法，所以补丁点是运行时从一组候选名里解析的。如果没匹配上，Mod 会把找不到的
东西写进日志并继续运行，而不是直接让存档崩掉：

```
[ShuttleNoAutoDisembark] Type RimWorld.TransportShip not found; ...
[ShuttleNoAutoDisembark] No arrival methods found ...
```

看到这两行里的任何一行，请带上你的 RimWorld 版本和日志开 issue。

## 从源码编译

游戏引用来自 NuGet 包 `Krafs.Rimworld.Ref` 1.6（`NuGet.config` 指向 nuget.org，编译时自动还原），
Harmony 用 `Source/ShuttleNoAutoDisembark/Libs/0Harmony.dll`，不需要本机装游戏。
故意按 1.6 接口编译：这样的 DLL 在 1.6 上原生运行，在 1.7 上经兼容层运行。

```
dotnet build Source/ShuttleNoAutoDisembark/ShuttleNoAutoDisembark.csproj -c Release
```

生成结果输出到 `Assemblies/ShuttleNoAutoDisembark.dll`。

`tools/` 里是用来定位补丁点的反射和 IL dump 脚本，移植到新版本 RimWorld 时会用得上。

## 更新记录

- **V1.1** —— 新增“下机时保留携带物品”选项
- **V1.0** —— 新增三个可选卸载按钮

---

- 作者：侯傻傻
- packageId：`sillyshouse.shuttleNoAutoDisembark`
- [English README](README.md)
