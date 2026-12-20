# 雪晶 · 星核觉醒

Windows 版 ChatGPT 的非官方启动动画。星环点亮双翼，冰晶在掌心聚集，最后浮现「欢迎进入 AGI 时代。」。主片 10.5 秒，1080p / 60 fps，立体声配乐和空间音效，无对白。片中有短暂亮光。

![动画结尾的掌心星环与欢迎词](Preview.jpg)

## 直接使用

1. [下载完整 ZIP](https://github.com/ggbond-gpt/ChatGPT-loading-animation/archive/refs/heads/main.zip)，解压到长期保留的位置。日常使用只需保留里面的 **SnowCrystalAGI** 文件夹，两个程序和 media 文件夹放在一起。
2. 双击 **Preview.exe** 先看效果。预览不会启动或退出 ChatGPT。
3. 已安装兼容的官方桌面版时，双击 **SnowCrystalAGI.exe** 启动 ChatGPT。如果应用已经在后台运行，程序会直接唤起应用。要看完整开场，先保存工作并从托盘完全退出应用，再使用这个入口。
4. 右键点击 **SnowCrystalAGI.exe**，选择「显示更多选项」→「发送到」→「桌面快捷方式」。也可以通过 Windows 右键菜单将这个启动器固定到任务栏。原 ChatGPT 图标保持原行为。

**随时跳过**可单击画面。播放器有焦点时，Esc 或空格也可以跳过，M 切换静音。应用提前加载好也会播完主片。仍需等待时，尾部的 4 秒静音画面循环播放，界面就绪后淡出。

## 支持范围

- 目标环境为 Windows 10/11 x64，具备 .NET Framework 4.8、WPF 和 H.264/AAC 播放能力。本项目在一台 Windows 11 x64 设备上验证过播放器和已运行窗口识别。macOS、Linux、浏览器和网页版快捷方式不在适配范围内。
- 启动器从 Windows 应用列表查找名称为 ChatGPT 的商店应用，支持识别的应用标识见 [Player.cs](src/Player.cs)。安装渠道、应用标识或进程名不同可能无法识别。没有安装客户端仍可独立预览。
- 应用主窗口出现后，播放器覆盖内容区，首次绘制可能短暂可见。通过窗口是否响应和界面控件类型估计就绪状态，无法判断网络连接或模型是否可用。查找主窗口最多约 30 秒，进入播放器后最多等待约 45 秒。最小化或关闭主窗口也会结束动画。
- 发行程序未签名，可对照 [SHA256SUMS.txt](SHA256SUMS.txt) 校验文件，或自行从源码构建。启动器不修改官方客户端文件，不要求管理员权限，不写入开机启动项。停用时直接使用官方入口即可。

## 从源码构建

在仓库根目录打开 PowerShell。仅编译启动器时使用 Windows 自带的 .NET Framework 64 位编译器和仓库内成片。输出到 build/SnowCrystalAGI。

```powershell
.\build.ps1 -Check
```

如需重新制作视频，请使用干净的构建目录，准备 .NET 8 SDK、Python 3.12、NumPy、SciPy、带 libx264 的 FFmpeg，以及系统中可用的「华文中宋」和 Times New Roman 字体。项目不附带字体和第三方构建工具。渲染不会覆盖已有视频。若先前已经构建，请换到新的工作副本。

```powershell
.\build.ps1 -Render -Check -FFmpeg ffmpeg
python -B tests/Validate.py ffmpeg build/SnowCrystalAGI/media/Starlight.mp4
```

[Film.cs](studio/Film.cs) 负责镜头和粒子，[Score.py](studio/Score.py) 生成配乐与音效，[Title.cs](studio/Title.cs) 绘制欢迎词，[Render.py](studio/Render.py) 合成主片及等待段。build/Preview.mp4 为独立预览。不同字体、编码器及运行环境可能改变输出字节。

运行 `./build.ps1 -Check -OutputDir tests/out` 可额外构建隐藏窗口测试程序。在 tests/out/SnowCrystalAGI 中运行 `./Playback.exe click`、`./Playback.exe space` 或 `./Playback.exe esc`，可分别检查三种跳过操作。播放器参数 `--verify` 用于静音隐藏播放验证，`--probe` 只检查当前应用窗口。

## 授权

[源代码采用 MIT 许可证](LICENSE)。动画、音效、配乐与画面仅授权个人非商业使用，详见[媒体许可](MEDIA-LICENSE.md)。本项目为独立社区作品，未经 OpenAI 官方背书。
