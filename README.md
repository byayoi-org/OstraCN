<img align="right" width="256" src="art/preview.png" alt="OstraCN 简体中文汉化封面">

# OstraCN · Ostranauts 简体中文汉化

**[0.37.0-fix5 发布页](https://github.com/byayoi-org/OstraCN/releases/tag/v0.37.0-fix5)**　已正常使用 0.37.0 的玩家无需重装。

在主菜单或游玩时按 **Shift+F10** 即可切换，无需重启游戏。左右 Shift 都能用。首次启动默认中文，下次启动时沿用上次选择。历史消息和部分已经生成的动态文本可能保留原来的语言。

由月之神社同人社团开发维护 · [社团官网](https://byayoi.org/) · [GitHub 项目](https://github.com/byayoi-org/OstraCN) · [反馈问题](https://github.com/byayoi-org/OstraCN/issues)

**[Steam 创意工坊订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3864233910)**　·　[GitHub 备用下载 · 0.37.0-fix5 安装器](https://github.com/byayoi-org/OstraCN/releases/download/v0.37.0-fix5/OstraCN-Setup-0.37.0-fix5.exe)

适用于 Windows x64 版 **Ostranauts 1.1.0.13**（Steam Build 27517461）。需要系统字体微软雅黑。安装器已包含 BepInEx 5.4.23.6 和 HarmonyX，无需另装。

角色创建、新手教程、舱室与物品管理、导航、对接、零工、社交和剧情均有中文支持。部分手册与海报可以切换中文和原图。保留人名、船舶编号、仪表缩写和原有双语标牌，部分图片和少见的动态组合仍可能出现英文。

<br clear="right">

## 从 Steam 安装或更新

1. 退出游戏，打开 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3864233910)，点击 **订阅**，等待下载完成。
2. 在 Steam 库中右键 Ostranauts，选择 **管理 → 浏览本地文件**。在资源管理器中按两次 **Alt + ↑** 回到 `steamapps`，打开 `workshop\content\1022980\3864233910`。
3. 双击 `OstraCN-Setup-0.37.0-fix5.exe`，点 **安装汉化** 或 **更新汉化**。看到“汉化已就绪”后，从 Steam 启动游戏。

订阅只负责下载安装包。首次安装或从旧版升级时，需要退出游戏并运行新版安装器。请勿在游戏的模组列表里额外启用工坊安装包。

**GitHub 备用下载**　也可以直接[下载安装器](https://github.com/byayoi-org/OstraCN/releases/download/v0.37.0-fix5/OstraCN-Setup-0.37.0-fix5.exe)，从第 3 步开始。两种渠道提供相同的安装器，任选其一即可。

安装器会自动查找 Steam 游戏库。找不到游戏或有多个副本时，点“选择游戏”并选中 `Ostranauts.exe`。未改动的 0.18.0 至 0.36.0 可直接升级。游戏自动将本项目的工坊目录加入加载顺序时，也可直接安装或升级。

**卸载**　退出游戏，重新打开当前版本的安装器，点“卸载汉化”。取消订阅不会卸载汉化。卸载会保留新增配置、日志和手动修改过的文件。

### 安装修复与问题反馈

退出游戏后运行安装器。如果安装记录丢失，点“修复汉化”。若显示“本版已安装”，先点“校验安装”，按提示补齐缺失的文件。

遇到报错时，请点“查看详情”并复制报错和文件名。反馈前可隐去用户名和完整路径。请保留游戏目录里的安装记录，不要直接删除整个游戏或 BepInEx 文件夹。

<details>
<summary>兼容性、校验和 ZIP 备用安装方式</summary>

安装器离线运行，未做代码签名。可在[发布页](https://github.com/byayoi-org/OstraCN/releases/tag/v0.37.0-fix5)核对 SHA-256。请使用默认 Mods 目录，停用其他汉化和修改相同数据的模组。已有 BepInEx 时，安装器仅复用完整且与本包匹配的加载器。校验失败时请保留报错内容，勿手动覆盖 DLL。

也可[下载 ZIP 包](https://github.com/byayoi-org/OstraCN/releases/download/v0.37.0-fix5/OstraCN-0.37.0-fix5.zip)，或在上述工坊目录中找到同一压缩包。完整解压到游戏目录和工坊目录以外，再运行 `install.cmd`。找不到游戏时把游戏文件夹拖入窗口，按回车。卸载用 `uninstall.cmd`。请勿下载 GitHub 自动生成的 Source code 压缩包来安装。

</details>

## 反馈漏译或显示问题

欢迎在 [Issues](https://github.com/byayoi-org/OstraCN/issues) 提供游戏版本、汉化版本、发生位置和截图。若是动态对话，请附上前一步选项或动作。上传前请遮挡个人信息。

## 从源码构建

需要 Windows x64、PowerShell 7、Node.js 22 或更新版本、.NET Framework 4.x 编译器以及对应版本的本地游戏。仓库未包含游戏本体。首次构建会下载并校验指定版本的 BepInEx 和许可文件。

```powershell
pwsh -NoProfile -File .\tools\build.ps1 -GamePath "E:\SteamLibrary\steamapps\common\Ostranauts"
pwsh -NoProfile -File .\desktop\build.ps1
```

请替换为实际路径。第一条命令生成 `build/OstraCN-0.37.0.zip`，第二条将它打包为 `build/OstraCN-Setup-0.37.0-fix5.exe`。根目录的 `version.txt` 指定汉化版本，`desktop/version.txt` 指定安装器版本，可在汉化版本后附加 `-fixN`。构建时会校验原版文件、生成模组数据、运行回归测试并编译界面插件。自行编译的插件有单独的模块标识，后续改用发布包时请先用自行编译的同一包卸载。

- [translations](translations) 保存译文和文本匹配规则。
- [runtime](runtime) 提供字体、动态文本和界面排版支持。
- [desktop](desktop) 包含 Windows 图形安装器源码和构建脚本。
- [installer](installer) 包含安装、升级校验和卸载脚本。
- 第三方依赖的原始声明、版本和源码见 [BepInEx 许可](BepInEx-LICENSE.txt) 和 [依赖清单](installer/THIRD-PARTY/SOURCES.txt)。

本项目为非官方社区汉化，与游戏开发商无隶属关系。
