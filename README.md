<img align="right" width="256" src="art/preview.png" alt="OstraCN 简体中文汉化封面">

# OstraCN · Ostranauts 简体中文汉化

由月之神社同人社团开发维护

**[下载 0.32.0 安装包](https://github.com/byayoi-org/OstraCN/releases/download/v0.32.0/OstraCN-0.32.0.zip)**　·　[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3864233910)　·　[社团官网](https://byayoi.org/)　·　[反馈问题](https://github.com/byayoi-org/OstraCN/issues)

适用于 Windows x64 版 **Ostranauts 1.1.0.13**（Steam Build 27517461）。需要系统字体微软雅黑。包内已带 BepInEx 5.4.23.6 和 HarmonyX，无需单独安装。

角色创建、新手教程、舱室与物品管理、导航、对接、零工、社交和剧情均有中文支持。游戏内部分手册与海报可以切换中文和原图。保留人名、编号、仪表缩写和原有双语标牌，部分图片和少见的动态组合仍可能出现英文。

<br clear="right">

## 安装和更新

1. 退出游戏。下载上面的 **OstraCN-0.32.0.zip**，完整解压到游戏目录和工坊目录以外。请保留该文件夹以便卸载。GitHub 的 Source code 压缩包供开发使用。
2. 双击 `install.cmd`，按提示操作。脚本会查找 Steam 游戏库。找不到或存在多个副本时，把包含 `Ostranauts.exe` 的游戏文件夹拖入提示窗口并按回车。也可以把游戏文件夹直接拖到脚本上。
3. 从 Steam 启动游戏。主菜单应显示“新游戏”“继续”等中文按钮。本地数据模组名为 `OstraCNPreview`。

**创意工坊用户**可在订阅并下载完成后，打开游戏所在 Steam 库的 `steamapps/workshop/content/1022980/3864233910`，将其中的压缩包按上面的步骤解压安装。无需重复下载或额外启用工坊安装包。订阅和取消订阅只控制安装包的下载，更新和卸载仍需运行相应脚本。

请使用默认 Mods 目录，停用其他汉化、加载器及修改相同内容的模组。版本校验失败时请保留报错内容，勿手动覆盖 DLL。未改动的 0.18.0 至 0.31.0 可直接用新版安装脚本升级。

**卸载**时先退出游戏，再运行对应安装包中的 `uninstall.cmd`。卸载保留新增的配置、日志和手动修改过的文件。

## 反馈漏译或显示问题

欢迎在 [Issues](https://github.com/byayoi-org/OstraCN/issues) 提供游戏版本、汉化版本、发生位置和截图。若是动态对话，请附上前一步选项或动作。上传前请遮挡个人信息。

## 从源码构建

需要 Windows x64、PowerShell 7、Node.js 22 或更新版本、.NET Framework 4.x 编译器以及对应版本的本地游戏。仓库未包含游戏本体。首次构建会下载并校验指定版本的 BepInEx 和许可文件。

```powershell
pwsh -NoProfile -File .\tools\build.ps1 -GamePath "E:\SteamLibrary\steamapps\common\Ostranauts"
```

请替换为实际路径。输出位于 `build/OstraCN-0.32.0.zip`。构建时会校验原版文件、生成模组数据、运行回归测试并编译界面插件。自行编译的插件有单独的模块标识，后续改用发布包时请先用自行编译的同一包卸载。

- [translations](translations) 保存译文和文本匹配规则。
- [runtime](runtime) 提供字体、动态文本和界面排版支持。
- [installer](installer) 包含安装、升级校验和卸载脚本。
- 第三方依赖的原始声明、版本和源码见 [BepInEx 许可](BepInEx-LICENSE.txt) 和 [依赖清单](installer/THIRD-PARTY/SOURCES.txt)。

本项目为非官方社区汉化，与游戏开发商无隶属关系。
