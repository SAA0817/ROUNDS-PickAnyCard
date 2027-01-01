<img src="thunderstore/icon.png" width="76" align="right" alt="Pick Any Card">

# Pick Any Card · ROUNDS

[![License: MIT](https://img.shields.io/github/license/SAA0817/ROUNDS-PickAnyCard?style=flat)](LICENSE)
[![CI](https://img.shields.io/github/actions/workflow/status/SAA0817/ROUNDS-PickAnyCard/ci.yml?branch=main&style=flat&label=CI)](https://github.com/SAA0817/ROUNDS-PickAnyCard/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/SAA0817/ROUNDS-PickAnyCard?style=flat)](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/latest)

每次选卡都能从全部卡牌里任选一张，并支持在私人房间和本地双人中自定义先赢 **5–20 轮**（默认 **10 轮**）。  
Pick any card from the full deck on every pick, and set a custom **5–20** round win target (default **10**) in private online or local 2P matches.

[中文说明](#下载与安装) · [English Guide](#english-guide) · [快捷键 / Hotkeys](#快捷键--hotkeys) · [构建与测试](docs/BUILD.md) · [更新日志](CHANGELOG.md)

---

## 下载与安装

### [⬇ 下载完整包（Windows · 2 MB）](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Full.zip)

**联机时双方都要安装，下面三个包只选一个。** 安装或更新前请先退出游戏。

| 你的环境 | 下载 | 安装步骤 |
| --- | --- | --- |
| 第一次给 ROUNDS 装 Mod（干净的游戏目录） | [Full 完整包](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Full.zip) | 解压 ZIP，在 Steam 库右键 **ROUNDS → 管理 → 浏览本地文件**，将 `BepInEx`、`corlibs`、`winhttp.dll` 和 `doorstop_config.ini` 复制到 `ROUNDS.exe` 旁边，启动游戏。 |
| 已经装过 BepInEx 5 或升级旧版 | [Plugin 插件包](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Plugin.zip) | 只把 `PickAnyCard.dll` 放进现有的 `BepInEx\plugins` 目录。 |
| 使用 r2modman / Thunderstore 模组管理器 | [Thunderstore 格式包](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Thunderstore.zip) | 先在 ROUNDS 配置中安装 **[BepInExPack_ROUNDS 5.4.1901](https://thunderstore.io/c/rounds/p/BepInEx/BepInExPack_ROUNDS/v/5.4.1901/)**，再打开 **Settings → Import local mod** 选择整个 ZIP 导入，并通过管理器的 **Start modded** 启动游戏。 |

> **⚠️ 重要提醒**
> - **切勿覆盖已有加载器**：如果游戏目录已经存在 `winhttp.dll` 或 `doorstop_config.ini`，**不要**使用完整包覆盖它们，请改用 **Plugin 插件包**（或只复制 `BepInEx\plugins\PickAnyCard.dll`）。
> - **Steam 版本说明**：本模组面向 **当前默认 Steam 分支**（参考 Windows Steam Build `21020021`，含 `Unity.Localization`），**不需要**切换到旧版 `old-rounds-for-mods` 测试分支。
> - **从旧版 `FirstTo` 升级**：请先将旧的 `FirstTo.dll` 移出 `BepInEx\plugins` 目录，避免重复加载。原有配置文件会自动保留。

## 怎么玩

1. **房主建房前**在主菜单右上角设置获胜轮数（**5–20 轮**，默认 **10 轮**），选择「自由选卡」或「原版随机」。
2. 通过 Steam 邀请好友或发送房间码加入私人房间。进入对局后可按 **F6** 查看当前生效的规则。
3. 自由选卡模式下，轮到你选卡时会弹出卡册。点选卡牌查看属性，再点「确认选择」（或按回车）。原版随后会短暂播放发牌与确认动画，无需再选一次；想临时使用原版随机可按 **F9**。

![私人对局设置面板](docs/menu.png)

<details open>
<summary>选卡卡册界面预览（点击展开/收起）</summary>

![卡册、稀有度筛选与确认按钮](docs/book.png)

*说明：以上两张预览图由 `tests/Fixture.cs` 界面测试生成，用于展示面板排版；实际游戏中会读取游戏内卡牌，卡名与描述跟随游戏语言，面板控件为简体中文。*

</details>

## 联机与模组兼容性

| 对局场景 / 双方版本 | 获胜轮数 | 选卡方式 |
| --- | --- | --- |
| 私人房间：双方均为 `2.0.x` | 房主设置（5–20） | 房主选择（自由选卡 / 原版随机） |
| 私人房间：一方 `1.0.x`，另一方 `2.0.x` | 房主设置（5–20） | 原版随机（自动降级） |
| 私人房间：仅一方安装 / 公开快速匹配 | 5（原版默认） | 原版随机 |
| 本地双人（Local） | 本机设置（5–20） | 两位玩家轮流操作 |

- 仅针对双人私人房间与本地双人验证；未验证与改写选卡、发牌、计分或多人大厅（如 `RoundsWithFriends`）的其他模组的兼容性。
- 自由选卡保留卡牌原本的叠加与生效规则；重复选择「不可叠加」的卡牌可能导致原版发牌校验回退至原版选卡界面。

## 配置文件与排查

- **配置文件路径**：`BepInEx\config\mao.rounds.firstto.cfg`（为兼容旧版 `FirstTo` 设置而保留原插件 ID `mao.rounds.firstto`）。
  - `Match.RoundsToWin`：获胜轮数，整数范围 `5`–`20`，默认 `10`。
  - `Match.FreePick`：是否开启自由选卡，`true` / `false`，默认 `true`。
- **排查问题**：
  - 进游戏没有右上角面板：检查 `BepInEx\LogOutput.log` 是否出现 `Loading [Pick Any Card 2.0.1]` 与 `Pick Any Card HUD initialized.`。
  - 联机只能随机选卡：确认双方均已安装 `2.0.x` 且通过私人房间邀请，检查开局日志中的 `FreePick=True`。反馈问题时只贴相关日志片段，不要上传可能包含登录凭据的完整游戏日志。
- **卸载**：退出游戏，将 `PickAnyCard.dll` 从 `BepInEx\plugins` 移出（或在模组管理器中禁用）。

---

## English Guide

**Pick Any Card** lets players choose any card from the full deck during every pick phase and configure a **5–20** round win target (default **10**) in ROUNDS private online and local 2P matches.

> **Compatibility Note**: Built and tested on the **current default Windows Steam branch** of ROUNDS (reference Steam Build `21020021` with `Unity.Localization`), **not** the legacy `old-rounds-for-mods` beta branch. The in-game HUD and settings panel are currently in Simplified Chinese, while card titles, descriptions, and stats follow your ROUNDS game language.

### Quickstart Installation (Both players must install for online play)

Close ROUNDS first and choose **one** package from [Releases](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/latest):

1. **First-time manual install ([Full ZIP](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Full.zip))**:
   - Extract the archive. In Steam, right-click **ROUNDS → Manage → Browse local files**.
   - Copy `BepInEx`, `corlibs`, `winhttp.dll`, and `doorstop_config.ini` next to `ROUNDS.exe`, then launch the game.
   - **Warning**: If `winhttp.dll` or `doorstop_config.ini` already exist in your game folder, **do not overwrite them** — use the **Plugin ZIP** instead.
2. **Existing BepInEx 5 setup ([Plugin ZIP](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Plugin.zip))**:
   - Drop `PickAnyCard.dll` into `BepInEx\plugins`. If upgrading from v2.0.0 (`FirstTo`), delete `FirstTo.dll` first; your existing settings are preserved.
3. **r2modman / Thunderstore Mod Manager ([Thunderstore ZIP](https://github.com/SAA0817/ROUNDS-PickAnyCard/releases/download/v2.0.1/PickAnyCard-v2.0.1-Thunderstore.zip))**:
   - Install **[BepInExPack_ROUNDS 5.4.1901](https://thunderstore.io/c/rounds/p/BepInEx/BepInExPack_ROUNDS/v/5.4.1901/)** in your ROUNDS profile first.
   - Open **Settings → Import local mod**, select the downloaded Thunderstore ZIP, and launch via **Start modded**.

### How to Use & Config

- Before hosting a private match, use the top-right menu panel (or hotkeys below) to set **RoundsToWin** (`5`–`20`, default `10`) and toggle **Free Pick** (`自由选卡`) vs **Vanilla Random** (`原版随机`).
- Both players evaluate the same Photon private-room snapshot (`mao.ft1.*` / `mao.ft2.*`). Quick Match and matches with an unmodded partner automatically fall back to vanilla 5 rounds + random cards.
- Config file: `BepInEx\config\mao.rounds.firstto.cfg` (`Match.RoundsToWin`, `Match.FreePick`). To uninstall, remove `PickAnyCard.dll` from `BepInEx\plugins`.

---

## 快捷键 / Hotkeys

| 场景 / Context | 按键 / Key | 说明 / Action |
| --- | --- | --- |
| 主菜单 / 对局 (`Menu / Match`) | `F6` / `Home` | 展开或收起设置面板 / 查看当前规则 (`Toggle panel / show active rules`) |
| 主菜单 (`Main Menu`) | `F7` / `PageDown` | 获胜轮数 `-1` (`Decrease rounds to win`) |
| 主菜单 (`Main Menu`) | `F8` / `PageUp` | 获胜轮数 `+1` (`Increase rounds to win`) |
| 主菜单 (`Main Menu`) | `F10` | 切换自由选卡 / 原版随机 (`Toggle Free Pick / Vanilla Random`) |
| 卡册 (`Card Book`) | `Tab` | 切换稀有度筛选 (`Cycle rarity filter`) |
| 卡册 (`Card Book`) | 滚轮 / `PageUp` / `PageDown` | 上一页 / 下一页 (`Previous / next page`) |
| 卡册 (`Card Book`) | 方向键 / `Enter` | 移动选择 / 确认选卡 (`Navigate / confirm card`) |
| 卡册 (`Card Book`) | `F9` | 仅本次回退为原版随机 (`Fall back to vanilla random for this pick`) |

---

## 开发与许可 / Development & License

- [构建与测试指南 (`docs/BUILD.md`)](docs/BUILD.md) · [更新日志 (`CHANGELOG.md`)](CHANGELOG.md) · [第三方组件与声明 (`third-party/SOURCES.md`)](third-party/SOURCES.md)
- Source code is licensed under the [MIT License](LICENSE). The Full ZIP also bundles unmodified runtime files from `BepInExPack_ROUNDS 5.4.1901` under their respective upstream licenses in [`third-party/`](third-party/SOURCES.md).
