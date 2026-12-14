# VolcanoCheat · 火山的女儿 内部修改器

一个 BepInEx 5 插件：不扫内存、不改游戏文件，直接调用《火山的女儿》运行时对象与公开方法，改完即生效、随存档保存。

游戏版本：v2.03.10（Mono x64）
依赖：BepInEx 5.4.23.3 x64

![screenshot](docs/screenshot.png)

## 安装

1. 安装 [BepInEx 5.4.23.3 x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) 到游戏目录（`VolcanoPrincess.exe` 所在文件夹），先启动一次游戏让它生成 `BepInEx/` 再退出。
2. 把 `VolcanoCheat.dll` 放进 `BepInEx/plugins/`。
3. 启动游戏，读档后按 **F1** 打开面板。

卸载：删掉 `BepInEx/plugins/VolcanoCheat.dll` 即可，游戏本体文件一个没动；不想要注入则再删掉 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version` 和 `BepInEx/` 整个文件夹。

## 使用

进游戏读档后按 **F1** 开关面板。面板只有一个窗口，顶部四个标签页：

| 标签 | 内容 |
|---|---|
| 总览 | 精确定值、四维/三维/资源行内 `+9/+99/+999/+9999/满`、快捷操作、解锁与剧情 |
| 物品 | 搜索 + 35 个分类、逐项 `+1/+10/+100/+1000/+1万/-1万/复制/还原/清零`、批量设值 |
| 好感度 | 52 位 NPC 的好感 / 关系等级，逐项加值、剧情全开、恋爱 9999、送礼重置 |
| 风险功能 | 游戏加速、赛马必胜、回合控制、存档槽复制/删除、自定义热键等（见下） |

默认热键：

| 键 | 作用 |
|---|---|
| F1 | 开关面板 |
| F8 | 切到「物品」页 |
| F9 | 切到「好感度」页 |
| F2 | 三维（武力/头脑/魅力）+999 |
| F3 | 四维（体质/智力/情感/想象）→ 9999 |
| F4 | 金币 +10 万 |
| F5 | 资源全满 |
| F6 | 天赋点 +100 |
| F7 | 物品全满 |

- 顶部右侧有缩放 `- 100% +`（0.6 ~ 1.2）和最右边的 `×`；`×` 只关面板，F1 可再开。
- 窗口可拖标题栏移动，拖右下角小方块改大小（480×420 ~ 1400×1040）。
- 改完去游戏里做一个动作（上课、买东西、做早操之类），左下角面板和顶部数值才会重画。

## 风险功能页

- **游戏加速**：开关 + 1.5x / 2x / 3x（`Time.timeScale`），关掉恢复 1x。
- **赛马必胜**：开关，每 2 秒把马匹的 `raceWin[]` 写满。
- **回合控制**：开关；回合 ±1、跳到指定回合、锁定当前回合。`DataSys.turn` 会同步顶部时间 UI。
- **存档槽**：选源槽 / 目标槽（0~7），复制或删除 `ArchiveSave_newN.sav` + `CommonArchive_newN.sav`，重启游戏后生效。
- **自定义热键**：9 个动作的按键名可改，填完点「应用热键」生效；关掉用回默认。
- **年龄/学年跳转**：`Constant.stage1Turn / stageTurn`。
- **指定结局**：调 `EndingSys.Instan.ChooseEnding`。
- **战斗实时修改**：开关，每 1 秒把战斗属性写满。

> 风险功能会影响剧情推进，先用「存档备份」或自己复制好存档。

## 已知限制

- 物品全满里有一小部分特殊/装备类道具 `AddItem` 会抛异常，加不进去（约 76 种）。
- 物品分类名是手工对照起的，个别可能不贴切。
- 赛马必胜、战斗实时修改、跳到少年期后的剧情连贯性没有实机验证过；面板上都有对应开关，出了问题在游戏里动一下就能看出来。
- 只对 2.03.10 验证过，别的版本可能找不到方法，状态栏会显示「没找到可用的重载」。

## 编译

源码在 `src/VolcanoCheat.cs`，只依赖 BepInEx 本体和游戏目录下的 `Managed` 程序集。用 .NET Framework 4.8 自带的 `csc.exe`（C# 5）编译：

```powershell
$g='D:\SteamLibrary\steamapps\common\VolcanoPrincess'
$m="$g\VolcanoPrincess_Data\Managed"
$core='D:\Deepseek\mod\bepinex5\BepInEx\core'   # 改成你的 BepInEx 解压位置
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:library /platform:x64 /optimize+ `
  /out:out\VolcanoCheat.dll `
  /r:"$core\BepInEx.dll" /r:"$m\netstandard.dll" `
  /r:"$m\UnityEngine.CoreModule.dll" /r:"$m\UnityEngine.IMGUIModule.dll" `
  /r:"$m\UnityEngine.InputLegacyModule.dll" /r:"$m\UnityEngine.TextRenderingModule.dll" /r:"$m\UnityEngine.dll" `
  src\VolcanoCheat.cs
```

`netstandard.dll` 那条引用必须加，缺了会报 `CS0012 类型“System.Object”在未引用的程序集中定义`。仓库根有一个 `build.ps1` 做同样的事。

## 实现要点

- 全部走**反射**：`FindType("DauSys")` 在已加载程序集里找类型，`Instan` 取单例，`Call` 按方法名+参数匹配重载；不直接引用 `Assembly-CSharp.dll`，所以游戏小更新不会编译失败，只是运行时找不到方法会报在状态栏。
- 数据写入主要走游戏自己的接口：`DauSys.AddNature / AddInAttri / AddMood / AddMotivation / AddInspiration / AddFame / AddTalentPoint`、`DataSys.AddCoin / AddEnergy / AddMaxEnergy`、`ItemSys.AddItem / AddFurniture`、`CollectSys.Instan.DoneAchievement` 等。
- 物品页直接读 `ItemSys.ownItems`（`Dictionary<int,int>`）和 `ownFurnitures` 显示持有数；家具走实例方法 `ItemSys.AddFurniture(Item)`。
- 好感度读 `DataSys.Instan.dataCfg.people` 里 `isNpc` 为真的 `Person`，写 `favor` 和 `relationLevel`。

## 免责声明

- 本项目仅供学习、研究与个人单机娱乐使用，请在你自己拥有的游戏与存档上使用。
- 与《火山的女儿》开发团队 EggHatcher 及任何官方发行方无关，未获其认可或授权。
- 使用前请自行备份存档（`%USERPROFILE%\AppData\LocalLow\EggHatcher\VolcanoPrincess`）。因使用本工具造成的存档损坏、数据丢失、成就异常或其他任何后果，由使用者自行承担。
- 风险功能（游戏加速、跳回合、年龄/学年跳转、指定结局、战斗实时修改等）可能让剧情错乱、卡死或存档异常，用前务必备份。
- 请勿用于商业用途或二次分发牟利；转载或引用请注明出处并保留本仓库链接。
- 本工具不联网、不收集任何个人数据、不上传存档。
- 若官方认为本项目侵犯了其合法权益，请联系删除。

## 许可

MIT
