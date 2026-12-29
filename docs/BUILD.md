# 构建与测试

使用 Windows 64 位、PowerShell 和 .NET Framework 4.x 自带的 C# 编译器。需要本地 Steam 版 ROUNDS 的程序集和 [BepInExPack_ROUNDS 5.4.1901](https://thunderstore.io/c/rounds/p/BepInEx/BepInExPack_ROUNDS/v/5.4.1901/)。源码仓库不含游戏程序集。

在仓库根目录运行，先把 `$game` 改为本机的游戏目录。

```powershell
$game = 'C:\Program Files (x86)\Steam\steamapps\common\ROUNDS'
.\scripts\Build.ps1 -Game $game -Test
```

若加载器位于另一目录，增加 `-Core '路径\BepInEx\core'`。输出写入 `build`。脚本不会启动游戏或向游戏目录写入文件。去掉 `-Test` 可以只编译 DLL。

- `tests/Check.cs` 加载指定 DLL，使用 Photon 序列化模拟房间状态，并在内存中的游戏程序集副本里隔离音效、画面等回调，检查原版计分分支。参考版本通过 1,565 项断言。
- `tests/Fixture.cs` 将插件源码和测试替身一起编译，使用 65 张示例卡检查翻页、输入、确认、回退和中途退出。参考版本通过 756 项检查，生成 `menu.png` 和 `book.png`。这些测试不能代替两台电脑实机联调。
- `CS1701` 可由 Photon 的 netstandard 2.0 引用与 Unity 的 2.1 外观程序集产生。测试使用的 Photon 序列化帮助方法可能报告 `CS0612`。

单独验证待发布的 DLL 时运行以下命令。

```powershell
.\scripts\Test.ps1 -Game $game -Dll .\build\PickAnyCard.dll
```

## 生成发布包

使用 Python 3.9+ 标准库。下载指定版本的加载器原始 ZIP，脚本会核对其 SHA-256。构建阶段可以使用游戏目录已有的加载器，发布完整包时仍需原始 ZIP。

```powershell
Invoke-WebRequest -Uri 'https://thunderstore.io/package/download/BepInEx/BepInExPack_ROUNDS/5.4.1901/' -OutFile .\build\loader.zip
python .\scripts\package.py --loader .\build\loader.zip
```

默认读取 `build/PickAnyCard.dll`，生成 `dist/PickAnyCard-v2.0.1-{Full,Plugin,Thunderstore}.zip` 并输出各包 SHA-256。也可用 `--dll` 与 `--out` 指定输入 DLL 和输出目录。手动编译的 .NET Framework DLL 可能带有不同的时间戳和模块标识，校验公开下载时请使用对应 Release 的哈希。

## 代码入口

`src/PickAnyCard.cs` 是插件入口。私人建房时房主写入目标轮数和自由选卡模式，加入者通过 Photon 玩家属性声明兼容版本。每次开局或重赛都读取同一份房间状态。选卡时仅包装本机选手的发牌协程，核对生成的第一张卡与选择一致后，通过游戏原有的 `Pick` 流程提交。

参考 Steam Build 为 `21020021`。其他版本若修改了游戏类或方法签名，应重新构建并测试。
