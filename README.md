# All-Seeing Admin Panel for Probably Stolen

[Project homepage · Trade advisor demo](https://yunhe12x.github.io/projects/probably-stolen/)

An in-game admin panel for **Probably Stolen** with customer and item inspection, a trade advisor, inventory highlights, and sandbox tools. Press **F7** for the panel and **F6** for the status HUD. Switch between English and Simplified Chinese in the title bar.

## Install and use

1. Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3832398374).
2. Open the in-game **Mods** menu and activate **Admin Panel**.
3. Close the game completely and relaunch it. Activation and deactivation both take effect after a restart.

An old manual install with the same mod ID takes precedence over the Workshop copy in that game installation.

### Junker update · v1.4.5

If F6 and F7 stopped responding, check that the Mods menu shows **1.4.5**, then restart the game. If the game offers **Review and enable**, review the updated entry first. F7 also works in the main menu. F6 controls the HUD during a run.

Thanks to Martenzo, St.Andrew.Moskvin and kubym for the shortcut reports and scanner logs. The item catalog now builds in batches during gameplay. The global run counter editor was removed so the panel no longer reads or writes the save index. First-run perk selection is still available. This version also preserves custom difficulty settings, shows fractional reputation in the HUD and corrects retail markup estimates.

## Player reports and contributions

Thank you to **Village Idiot** for flagging the warning about deactivation and to **Thee Collector** for reporting unexpected files and what happened when Task Manager opened. We compared the Workshop v1.4.3 download with our local release and inspected the distributed DLL. [Read the findings and SHA-256 hashes](docs/workshop-review.md).

Please open a [GitHub Issue](https://github.com/yunhe12x/probably-stolen-admin-panel/issues/new/choose) with your game and mod versions, steps to reproduce, and any relevant screenshots or log excerpts. [Pull Requests](https://github.com/yunhe12x/probably-stolen-admin-panel/pulls) for fixes, documentation, and translations are welcome.

## Build from source

You need a .NET SDK with netstandard2.1 support and a local installation of Probably Stolen. Pass the game's install folder to the project. For example, in PowerShell

~~~powershell
dotnet build .\AdminPanel\AdminPanel.csproj -c Release '-p:GameDir=C:\Games\Probably Stolen'
~~~

The build emits `AdminPanel.dll` under `AdminPanel/mod/`, alongside `manifest.xml`. For a manual test, copy both files into an `AdminPanel` subfolder under the game's `Mods` folder. Activate the mod and restart the game. The project references the managed libraries from your installation.

To check the package with the installed game's scanner and verify Harmony patch targets, run the following from the repository root in PowerShell 7.

~~~powershell
pwsh -NoProfile -File .\tools\Test-Release.ps1 -GameDir 'C:\Games\Probably Stolen'
~~~

## 中文

这是《深空当铺：可能是偷的》的管理员面板，包含上帝视角、交易助手、背包高亮和沙盒工具。**F7** 打开面板，**F6** 开关局势小窗，标题栏可以切换中文和英文。

在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3832398374) 订阅后，到游戏的 **Mods** 菜单启用，再完全退出并重新启动。禁用也需要重启才生效。同一个游戏安装目录里如果还有同 ID 的手动安装版，游戏会优先加载手动版。

**Junker 更新后 F6、F7 失效时**，请确认 Mods 菜单显示 **1.4.5**。若提示重新审核，请检查后启用，再重启游戏。F7 在主菜单也能打开面板，F6 在局内控制小窗。

感谢 Martenzo、St.Andrew.Moskvin 和 kubym 提供快捷键反馈与扫描日志。物品目录改为局内分帧建立。为避免读写存档索引，已移除全局总局数编辑器，保留首局自选特性。此版本还修复了自定义难度标记丢失、小窗声望不显示小数和交易估价误算加价的问题。

感谢 **Village Idiot** 提醒我们关注禁用提示，也感谢 **Thee Collector** 报告可疑文件以及打开任务管理器时的现象。我们核对了创意工坊 v1.4.3 的文件指纹，并检查了分发的 DLL。具体结果见[排查记录](docs/workshop-review.md)。

欢迎开 [Issue](https://github.com/yunhe12x/probably-stolen-admin-panel/issues/new/choose) 补充游戏和 mod 版本、复现步骤、截图或相关日志，也欢迎通过 [Pull Request](https://github.com/yunhe12x/probably-stolen-admin-panel/pulls) 提交代码修复、文档和翻译。
