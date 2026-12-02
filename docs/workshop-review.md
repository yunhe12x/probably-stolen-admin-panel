# Workshop v1.4.3 review · 创意工坊 v1.4.3 排查记录

**December 2, 2026** · [Steam Workshop item 3832398374](https://steamcommunity.com/sharedfiles/filedetails/?id=3832398374)

Thank you to **Village Idiot** for reporting the warning about the mod continuing to run after deactivation, and to **Thee Collector** for reporting unexpected files and behavior when Task Manager opened.

## What we checked

Steam's live Workshop record and the local Steam download pointed to the same content manifest, `620479014906125072`. The Workshop package contained these two files, and both matched our local v1.4.3 release byte for byte.

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| `AdminPanel.dll` | 483,840 | `0fa8b2dc633ef9b08d1e8e3858d51fdf42904e04793634d1abd4716f5cfa2376` |
| `manifest.xml` | 1,035 | `1c084f4e544aef0e6ce1a10a0686acd4989d4799dc7bea78f0cd3c0ace1c6057` |

### Deactivating the mod

The game's Mods menu says “Mod changes take effect after the game restarts.” **Deactivate** saves the new setting immediately. The game can keep running the loaded DLL for the rest of that session. Once you exit the game completely and reopen it, the game skips loading a disabled DLL. Without a screenshot, we can't confirm the exact prompt shown on the reporting player's build. [Official modding guide](https://github.com/dragonpan2/probably-stolen-modding#write-your-mod)

The v1.4.3 update added cleanup when Unity signals that the game is quitting. It stops the panel's per-frame work and coroutines, saves settings, and destroys the panel object. This review verified the shipped cleanup code statically. [Quit handler](../AdminPanel/src/AdminMod.cs#L127) · [Workshop change notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/3832398374)

### Unexpected files and Task Manager

Static inspection of the distributed DLL found no code for sending data over the network, starting or enumerating system processes, detecting Task Manager, or directly writing or hiding files on disk. The panel saves preferences through Unity `PlayerPrefs` under the `adminpanel.` prefix. Unity stores these settings in the game's registry key on Windows. The Unity `HideAndDontSave` flag in the code applies to in-game UI textures and skins. [Settings](../AdminPanel/src/Core/Core.cs#L55) · [UI textures](../AdminPanel/src/Core/Skin.cs#L30)

We haven't identified the files described in the report or reproduced that behavior on the player's PC. If you encounter this, please [open an Issue](https://github.com/yunhe12x/probably-stolen-admin-panel/issues/new/choose) with the file name and path, the time it appeared, the game and mod versions, and relevant excerpts from `Player.log` or `mod-audit.log`. Redact personal details before posting. [Pull Requests](https://github.com/yunhe12x/probably-stolen-admin-panel/pulls) with fixes and documentation improvements are welcome.

## 中文

感谢 **Village Idiot** 反馈「禁用后仍会运行」的提示，也感谢 **Thee Collector** 报告可疑文件以及打开任务管理器时观察到的现象。

- **创意工坊版本。** Steam 服务器记录和本机下载指向同一个内容编号 `620479014906125072`。分发包只有上表列出的两个文件，均与本地 v1.4.3 发布文件逐字节一致。
- **禁用提示。** 游戏会立即记录禁用选择，但本次运行里已经加载的 DLL 仍可继续执行。完全退出并重启后，游戏会跳过已禁用的 DLL。我们还没有收到玩家看到的弹窗截图。v1.4.3 加入了收到 Unity 退出信号时的清理逻辑，本次通过静态检查核对了这段代码。[官方 Mod 文档](https://github.com/dragonpan2/probably-stolen-modding#write-your-mod)
- **可疑文件。** 静态检查分发的 DLL，没有发现联网传输、启动或枚举系统进程、检测任务管理器、直接写入或隐藏磁盘文件的代码。面板通过 Unity `PlayerPrefs` 保存 `adminpanel.` 设置，Windows 上由 Unity 写入游戏的注册表项。代码中的 `HideAndDontSave` 用于游戏内的 UI 贴图与皮肤。我们还没有确认报告中的文件，也没有在玩家电脑上复现该现象。

如果遇到类似情况，欢迎开 [Issue](https://github.com/yunhe12x/probably-stolen-admin-panel/issues/new/choose)，附上文件名和路径、发现时间、游戏和 mod 版本，以及 `Player.log` 或 `mod-audit.log` 中相关的片段。请先遮去个人信息。欢迎通过 [Pull Request](https://github.com/yunhe12x/probably-stolen-admin-panel/pulls) 提交修复或文档改进。
