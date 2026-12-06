# 从 RimWorld 1.7 解出原生图标

1.7 的贴图打包在 `Assets.zip`（游戏根目录和 `Data/<DLC>/`）里，zip 用 zstd 压缩，
贴图是 `*.dds.split`（BC7 块被拆成多路数据流，普通 DDS 工具读不了）。

1. 解压（Windows 自带 tar 支持 zstd）：
   `tar -xf <Assets.zip> --include '*Textures/UI/*'`（每个包解到 `<包名>/` 下）
2. 还原成标准 DDS：调用游戏自己的 `Waylith.Graphics.Textures.DdsFile.TryJoin`，
   需要本机装有 .NET 10 运行时（csproj 用 RollForward=LatestMajor）：
   `dotnet run -c Release -- <游戏目录> <split 根目录> <dds 输出目录>`
3. 转 PNG，按 UI 子文件夹各拼一张总览图（Pillow 12 能解 BC7）：
   `python topng.py <dds 目录> <png 输出目录>`
