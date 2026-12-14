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

> 以下内容在本项目任何情况下均不构成法律意见，亦不构成对任何具体情形的法律保证。使用者应就自身情况咨询有资质的专业人士。

**一、项目性质**

- 本项目是一个非官方的第三方《火山的女儿》BepInEx 插件，仅供个人学习、程序研究与单机娱乐使用。
- 本仓库只包含独立编写的源代码、说明文档与自行编译的 DLL，不包含游戏本体、游戏安装文件、美术素材、剧情文本、音频或任何受版权保护的原始资源，也未提供游戏本体下载或绕过付费购买的手段。
- 下载、安装、使用本工具即视为你已阅读、理解并同意本免责声明的全部内容；不同意者请立即停止使用并删除本工具。

**二、与官方无关**

- 本项目与《火山的女儿》的开发者 EggHatcher、其发行方、发行平台及其他任何官方主体均无关联，未获其授权、认可或赞助。
- 「火山的女儿」「Volcano Princess」等名称及相关商标、标识的权利归各自权利人所有。本仓库提及这些名称仅为说明兼容的游戏与项目用途，不表示任何归属、合作或背书关系。

**三、知识产权与侵权处理**

- 本工具通过运行时反射调用游戏自身的方法来修改本地存档数据，不修改游戏本体文件，不破解、不反编译、不传播游戏程序或资源。
- 游戏及其全部内容的著作权、商标权等合法权益归其权利人所有。本仓库中独立编写的源代码与文档采用 MIT 许可（见本仓库 LICENSE）。
- 若权利人认为本仓库的任何内容侵犯了其合法权益，请通过本仓库的 Issues 页面或 GitHub 站内方式联系维护者，并提供具体内容与权利证明；核实后我们会在合理期限内移除、修改相关内容或停止分发。
- 使用者在转载、引用或分发本工具时，不得删除或篡改本免责声明，并应保留本仓库链接。

**四、使用限制**

- 仅限在你本人合法拥有、合法安装的游戏与存档上使用。
- 请勿将本工具用于商业用途、付费代练、代改存档牟利，或用于任何违反所在地法律法规、游戏用户协议及平台规则的行为。
- 请勿用于多人联机作弊、破坏他人游戏体验、制作传播恶意程序或任何侵害他人合法权益的活动。
- 因使用者违规使用、违反地方性法律法规或第三方协议而产生的任何责任与后果，均由使用者自行承担。

**五、风险自担**

- 本工具按「现状」提供，不附带任何明示或默示的保证，包括但不限于可用性、稳定性、适销性、特定用途适用性与不侵权保证。
- 修改存档可能导致存档损坏、成就异常、剧情错乱、任务卡死、游戏崩溃或其他不可预期的问题；风险功能（游戏加速、跳回合、年龄/学年跳转、指定结局、战斗实时修改、存档槽复制/删除等）尤甚。
- 使用前请自行备份存档（`%USERPROFILE%\AppData\LocalLow\EggHatcher\VolcanoPrincess`）。因使用或无法使用本工具所导致的任何直接或间接损失（包括存档丢失、游戏进度损失、设备数据损坏等），作者与贡献者不承担责任。
- 游戏版本更新后本工具可能失效或行为异常，本项目不保证对任何特定版本持续提供支持。
- 本工具不联网、不收集任何个人数据、不上传存档；但因使用本工具接入的任何第三方软件或服务所产生的后果，与本项目无关。

**六、法律适用**

- 本免责声明不排斥或限制任何依法不得排除或限制的责任。
- 若本免责声明的任何条款在特定法域下被认定为无效或不可执行，不影响其余条款的效力。
- 若你所在的国家或地区不允许使用此类工具，请勿下载、安装或使用本工具。

## 许可

MIT
