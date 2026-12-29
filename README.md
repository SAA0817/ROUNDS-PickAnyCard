<img src="thunderstore/icon.png" width="88" align="right" alt="First To">

# First To · ROUNDS

和朋友约好先赢几轮，再决定输掉一轮后是碰运气，还是直接拿到想要的卡。

房主可设 **5–20 轮**，默认先赢 **10 轮**，每轮仍需 2 分。支持 Windows Steam 版的双人私人房间和本地双人，界面为简体中文。

[下载 v2.0.0](https://github.com/SAA0817/ROUNDS-FirstTo/releases/tag/v2.0.0) · [快捷键](#快捷键) · [从源码构建](docs/BUILD.md) · [反馈问题](https://github.com/SAA0817/ROUNDS-FirstTo/issues)

## 下载和安装

**双方各装一份，下面三个包只选一个。** 更新前退出游戏。在 Steam 库右键 ROUNDS，选择「管理 → 浏览本地文件」即可找到 `ROUNDS.exe`。

| 你的环境 | 下载 | 怎么装 |
| --- | --- | --- |
| 第一次装模组，游戏目录是干净的 | [Full 完整包](https://github.com/SAA0817/ROUNDS-FirstTo/releases/download/v2.0.0/FirstTo-v2.0.0-Full.zip) | 先解压到临时目录，将 `BepInEx`、`corlibs`、`winhttp.dll` 和 `doorstop_config.ini` 复制到 `ROUNDS.exe` 旁边。 |
| 已有 BepInEx 5 或升级旧版 | [Plugin 插件包](https://github.com/SAA0817/ROUNDS-FirstTo/releases/download/v2.0.0/FirstTo-v2.0.0-Plugin.zip) | 只将 `FirstTo.dll` 放到当前使用的 `BepInEx\plugins` 下。仅保留一份插件。 |
| 使用支持本地模组导入的管理器 | [Thunderstore 格式包](https://github.com/SAA0817/ROUNDS-FirstTo/releases/download/v2.0.0/FirstTo-v2.0.0-Thunderstore.zip) | 在 ROUNDS 配置中安装 [BepInExPack_ROUNDS 5.4.1901](https://thunderstore.io/c/rounds/p/BepInEx/BepInExPack_ROUNDS/)，用本地模组导入功能选择整个 ZIP，再从管理器启动。 |

如果游戏目录已有 `winhttp.dll` 或 `doorstop_config.ini`，先确认当前加载器。不要用完整包覆盖已有模组环境。GitHub 自动生成的 Source code 压缩包供开发使用。

## 两个人怎么玩

1. **房主建房前**在主菜单右上角点加减调整获胜轮数，选择「自由选卡」或「原版随机」。设置会保存在本机。
2. 通过 Steam 邀请好友或发送房间码。进入对局后按 **F6** 查看规则。要换规则就回到主菜单重新建房。
3. 自由选卡时，轮到自己才会弹出卡册。点卡名查看效果，点「确认选择」即可。原版会短暂播放发牌动画，无需再选一次。想临时碰运气可按 **F9**。

![主菜单的私人对局面板](docs/menu.png)

<details>
<summary>查看选卡界面预览</summary>

![卡册、稀有度筛选和确认按钮](docs/book.png)

两张预览由界面测试生成。示例卡名、数量和属性仅用于展示排版，实际卡册读取游戏中的卡牌，名称与描述跟随游戏语言。
</details>

## 联机兼容性

| 双方版本或模式 | 获胜轮数 | 选卡 |
| --- | --- | --- |
| 私人房间，双方均为 2.0.0 | 房主设置 | 房主选择自由或随机 |
| 私人房间，一方为 1.0.x，另一方为 2.0.0 | 房主设置 | 原版随机 |
| 一方未安装，或快速匹配 | 5 | 原版随机 |
| 本地双人 | 本机设置 | 两位玩家轮流操作 |

参考环境为 Windows Steam Build `21020021`、BepInExPack_ROUNDS `5.4.1901`。未验证其他改动选卡、发牌或计分的模组。自由选卡保留原卡牌效果，重复选择不可叠加的卡可能没有额外收益。

## 快捷键

| 场景 | 按键 | 操作 |
| --- | --- | --- |
| 主菜单 / 对局 | F6 或 Home | 展开或收起设置 / 查看当前规则 |
| 主菜单 | F7 / F8 或 Page Down / Page Up | 减少 / 增加一轮 |
| 主菜单 | F10 | 切换选卡模式 |
| 卡册 | Tab、滚轮或 Page Up / Page Down | 切换稀有度、翻页 |
| 卡册 | 方向键、回车 | 移动选择、确认 |
| 卡册 | F9 | 仅本次回到原版随机 |

## 排查和卸载

- **没有面板**　检查 `BepInEx\LogOutput.log` 中是否出现 `Loading [First To 2.0.0]` 和 `First To HUD initialized`。模组管理器的日志在当前配置目录。
- **只有随机选卡**　确认双方版本和私人房间设置。在开局日志中查找 `FreePick=True`。反馈问题时只贴相关几行，完整游戏日志可能含登录凭据。
- **修改配置**　退出游戏后可编辑 `BepInEx\config\mao.rounds.firstto.cfg` 中的 `RoundsToWin` 和 `FreePick`。
- **卸载**　退出游戏，将 `FirstTo.dll` 移出插件目录，或在管理器内禁用该模组。保留加载器和其他模组。

[构建与测试](docs/BUILD.md) · [第三方组件和声明](third-party/SOURCES.md)

First To is an unofficial ROUNDS mod for Windows. Host a first-to-5–20 match with a friend and choose between a full card list and the original random draw. Install v2.0.0 on both PCs for free picks. The controls are in Chinese.
