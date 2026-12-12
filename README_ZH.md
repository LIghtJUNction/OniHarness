# OniHarness

<!-- readmeter:views -->
![README](https://github.com/LIghtJUNction/gh-readmeter/releases/download/portfolio-readmeters/repo-1424874545.gif)![README views (estimated)](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fapi.github.com%2Frepos%2FLIghtJUNction%2Fgh-readmeter%2Freleases%2Fassets%2F872082239&query=%24.download_count&label=README%20%E6%9F%A5%E7%9C%8B%E6%AC%A1%E6%95%B0%EF%BC%88%E4%BC%B0%E7%AE%97%EF%BC%89&style=flat-square&labelColor=24292f&color=087f70)
<!-- /readmeter:views -->

## Python 库

`uv add oniharness` 或 `uv pip install oniharness` 安装。
使用 uv + Python 3.15 开发，提供原生 JSON/C# 测试和先暂停再读取 OniMcp 的接口。
原生测试需要单独的 .NET 后端和本机游戏文件。
完整说明和可运行示例见 [Python 使用指南](docs/python.md)。

**《缺氧》Mod 测试工具：独立物理用例，以及运行真实游戏逻辑的无头模式。**

[English](README.md) · [能力边界](docs/capabilities.md) · [架构](docs/architecture.md)

需要测殖民地行为时，使用[无头模式](docs/runtime.md)：通过 Steam 运行真实 ONI
进程，但**不创建游戏窗口、不初始化图形设备**。`python3 scripts/runtime.py launch`
默认传入 `-batchmode -nographics`，核对实际运行状态，失败不会退回普通窗口。
文本观看是独立开关，显示 AI 读到的同一份地图、图例和动作记录。该模式仍在实验中，
要按游戏版本、存档和 Mod 组合验证，不能承诺所有功能兼容。

原来的独立测试进程仍可直接调用本地安装游戏的真实模拟库，不启动 ONI、Steam 或
Unity Player，不需要显卡、桌面和殖民地存档。

当前是 **0.1.0 预览版**。已验证的真实模拟后端支持 **Linux x64、游戏版本
744825**，并核对具体文件指纹。其他版本会明确报不支持。

现在可以测：气体质量守恒、液体下落、固体热交换、自定义材料参数、单格修改、
加热，以及脱离游戏运行的 C# Mod 逻辑。也能执行一部分不依赖 Unity 的真实游戏
C# 方法，或单独检查游戏方法是否存在。

独立测试进程不能验证完整读档、复制人 AI、建筑生命周期、UI 和 Harmony 补丁运行。
默认材料是测试输入，不是游戏完整数据库；当前关闭相变、疾病和辐射。

## 开始使用

无窗口运行真实游戏、可选观看文本地图，见[运行说明](docs/runtime.md)。
下面的命令是完全不启动游戏的测试。

需要 .NET SDK 10。框架自测无需安装游戏；真实模拟测试需要本地游戏文件。

```sh
git clone https://github.com/LIghtJUNction/OniHarness.git
cd OniHarness
dotnet build OniHarness.slnx -c Release
dotnet run --project tests/OniHarness.Tests -c Release --no-build

export ONIHARNESS_GAME_PATH="$HOME/.local/share/Steam/steamapps/common/OxygenNotIncluded"
dotnet run --project src/OniHarness.Cli -c Release --no-build -- doctor
dotnet run --project src/OniHarness.Cli -c Release --no-build -- \
  test examples/scenarios --repeat 3 --report artifacts/native.json
dotnet run --project src/OniHarness.Cli -c Release --no-build -- \
  test --assembly examples/ModTests/bin/Release/net10.0/ModTests.dll
```

也可以从 [Release](https://github.com/LIghtJUNction/OniHarness/releases) 下载 CLI 和
Core 包。具体安装、JSON 场景格式与 C# 用例写法见 [README](README.md)。

每个用例、每次重复都启动新的测试进程。框架等待一帧处理完成后才推进下一帧；
超时会终止测试进程树。失败、崩溃、不支持、没有选中任何测试都不会算通过。
重复执行会比较真实模拟场景的最终状态指纹。

测试结果明确标出证据类型：真实原生模拟、独立 C# 宿主、静态元数据。
这些结果不等于完整游戏内验收，也不能用来声称游戏 FPS 提升。

## 验证

完整框架验证需要 .NET SDK 10、Python 3.10+ 及其 `venv`、`pip`（CI 使用
Python 3.14）。不带 `--game-path` 时也会检查真实 TOON 解码，因此必须安装
`scripts/requirements-runtime.txt`。在仓库根目录创建隔离环境，用同一个环境的
Python 安装依赖和执行验证；无需激活环境。

Linux/macOS：

```sh
python3 -m venv .venv-runtime
./.venv-runtime/bin/python -m pip install --require-hashes -r scripts/requirements-runtime.txt
./.venv-runtime/bin/python scripts/verify.py
```

Windows PowerShell：

```powershell
py -3 -m venv .venv-runtime
./.venv-runtime/Scripts/python.exe -m pip install --require-hashes -r scripts/requirements-runtime.txt
./.venv-runtime/Scripts/python.exe scripts/verify.py
```

依赖文件固定解码器版本和 wheel 哈希。验证中的所有 Python 子检查沿用所选解释器；
缺依赖时会明确失败并提示安装步骤，不会自动安装到系统 Python。Linux/Windows CI
也使用同样的隔离环境、哈希校验安装和无游戏验证流程。

两种平台都运行全部 TOON、可移植参数与网络、独立 C# 宿主检查。
[实验性 Linux 实例控制器](docs/multi-instance.md)、`/proc` 采样、POSIX 安装视图
和离线文件所有权检查在 Windows 上明确报告平台不适用；这些断言在 Linux 全部执行。
缺少 Python 依赖或 TOON 解码失败仍会让验证失败。

已安装受支持游戏版本的本地环境，可用同一个解释器追加真实游戏库测试、C# 示例
和物理回放实验：

```sh
./.venv-runtime/bin/python scripts/verify.py --game-path /path/to/OxygenNotIncluded
```

Windows PowerShell：

```powershell
./.venv-runtime/Scripts/python.exe scripts/verify.py --game-path C:\path\to\OxygenNotIncluded
```

用自己的 runner 提供本地游戏安装，公共 CI 不需要、也不会下载游戏文件。

## 配套技能与连续实验

仓库内附带 [oni-harness 技能](.agents/skills/oni-harness/SKILL.md)。技能和下述实验
在 v0.1.0 发布后加入源码仓库，使用当前源码即可运行：

```sh
python3 scripts/physics_playground.py --game-path /path/to/OxygenNotIncluded \
  --repeat 2 --output artifacts/physics-playground
```

实验会观察水落入槽底，再移除三个隔板格；观察到足够的水流入右槽后，给一个实际
水格加热。操作以读回的状态为依据，等待超限就停止，不继续发出后续操作。

打开输出目录里的 `index.html` 可以播放和拖动回放，查看每格质量、温度、操作与
检查结果。`trace.json` 保留真实采样和材料参数，`summary.json` 比较重复运行结果。
每次运行使用新目录，避免失败后读到上次留下的状态。

环境已有 Pillow 时可追加 `--gif`，生成 GIF 和四阶段概览图。默认 HTML 无需额外
Python 依赖。回放来自物理测试数据，不是游戏画面，也不代表已经实现复制人游玩。

![真实原生模拟数据回放](docs/images/physics-playground.gif)

本轮[实测记录](docs/verification/playground.json)附带文件指纹、检查结果和观察预算不足
时的拒绝结果。12,000 kg 水的最终变化约 0.22 kg，位于预先设定的 0.5 kg 容差内。

测试代码拥有普通本地程序权限。子进程隔离用于处理超时和崩溃，不是权限沙箱。

OniHarness 是独立 Git 项目，通过 submodule 接入 OniMods，其他作者可以单独使用。
原创新代码沿用 **AUL 1.0-draft.1**；它是自定义许可证，尚未获 OSI 批准。
游戏文件和第三方软件保持各自条款，不随项目分发。

## 局部迭代

使用已有 Cargo 测试执行 Mod 原生库的局部回归。Cargo 每次核对源码和依赖，复用增量产物。默认使用开发配置，按测试名或 `oniharness.json` 中的测试组选择范围。

```sh
python3 scripts/test_mod.py --native-project /path/to/Mod/native --suite liquid-unit --report artifacts/liquid-unit.json
python3 scripts/test_mod.py --native-project /path/to/Mod/native --changed-file src/liquid_transport.rs
python3 scripts/test_mod.py --native-project /path/to/Mod/native --filter liquid_transport::tests::waterfall
python3 scripts/verify.py --only local
```

`--changed-file` 相对于 Cargo.toml，通过测试组的 `paths` 匹配。多个测试组取并集，各组排除项仅作用于该组。未匹配的文件、测试名或空选择报错。使用 `--all` 显式运行该原生库全部测试。

报告分别记录 `buildSeconds`、`discoverySeconds`、`executionSeconds` 和 `totalSeconds`，并记录可执行文件哈希、选中的测试、Cargo 产物复用状态、超时和失败。此路线的证据为 `native-library-tests`。

托管测试必须指定相关测试程序集，`--filter` 选择用例，`--skip-build` 复用指定的 Mod DLL。`test_mod.py --headless` 会明确报告当前入口缺少实机执行能力。需要实机时使用独立 runtime 工作流。
