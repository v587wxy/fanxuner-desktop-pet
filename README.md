# 梵醺儿桌宠 v0.2

Windows 透明桌宠。C# WinForms 使用 UpdateLayeredWindow 显示逐像素透明窗口，102 张 PNG 和时间表嵌入单个 EXE。运行时无需 Python。程序不联网，不添加开机启动项。

[免费下载 Windows 便携包](https://github.com/v587wxy/fanxuner-desktop-pet/releases/download/v0.2/Fanxuner-v0.2-win-x64.zip) · [查看十个动作](https://github.com/v587wxy/fanxuner-desktop-pet/releases/tag/v0.2)

本项目为同人三创。美术与动画素材原作者为 YouTube 的 마나필요（manapilyo）。原视频 https://www.youtube.com/watch?v=jc680xCXfMw 。代码采用 MIT 许可证，角色、美术、动画和预览图不在 MIT 授权范围内。

## 操作

在 Windows 10/11 x64 双击 Fanxuner-v0.2.exe。首次启动出现在主屏右下角。升级前请从右键菜单退出旧版。

- 单击角色上部按顺序切换动作。按住左键拖动。
- 点酒杯或吧台，依次触发举杯欢呼、一饮而尽、变身炸毛、醉倒再起。两次间隔超过 30 秒就从举杯开始。
- 右键直接选动作、调大小、暂停或退出。点选动作会恢复播放。
- 默认每隔 8～15 秒随机切换。取消右键菜单中的“随机待机”即可保持选中的循环动作。
- 位置、大小和随机开关保存在 %LOCALAPPDATA%\Fanxuner\settings.txt。退出后删除此文件可恢复默认值。

| 播放方式 | 动作 |
| --- | --- |
| 循环 | 闭眼摇晃、螺旋眼、歪头晃动、鼓脸放空、醉步摇摆 |
| 播完回到闭眼摇晃 | 偷偷探头、举杯欢呼、一饮而尽、变身炸毛、醉倒再起 |

## 构建

自行构建时请自备有权使用的素材，分享含动画的版本前请确认分发授权。

在根目录放置唯一的 MP4。提取脚本针对《脸颊肥嘟嘟的坨坨脸Q版梵醺儿》这一剪辑版本编写，1920×1080、24 fps、786 帧。时间轴或构图不同会导致提取错误。建议使用 Python 3.11 和系统 .NET Framework 自带的 64 位 C# 编译器。在 PowerShell 中运行以下命令。

~~~powershell
python -m pip install -r requirements.txt
python tools/extract.py
.\build.ps1
~~~

也可以将自己的透明 PNG 放在 assets 目录，按 clips.txt 中的帧编号命名，推荐尺寸 520×400。每行由动作名、loop 或 once、若干个“帧号:持续帧数”组成，时间单位为 1/24 秒。代码中的吧台互动使用固定的动作顺序。准备好图片后只需运行构建脚本。重新编译前请关闭旧版本。dist 目录下生成 EXE 和便携 ZIP。

## 素材处理和局限

脚本从零开始编号，通过不同光照下的背景参考、轮廓填充和局部蒙版提取角色。新增吧台衔接半身截面。探头和醉倒的回程使用倒放，部分宽幅姿势调整过比例，被告示牌挡住的发梢做了近似补绘。动作切换直接切帧，部分轮廓仍有残留或缺口。本版无声音，程序未进行数字签名。
