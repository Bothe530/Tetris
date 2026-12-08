# 俄罗斯方块 · 单人初版

## 运行
使用 C#、.NET 10 和 Blazor 本地交互界面。Windows、Linux 或 macOS 均可使用带键盘的现代浏览器游玩。游戏运行在本机，无需外部游戏服务。

Windows 解压整个压缩包后双击 Play.cmd，根据窗口提示打开 http://127.0.0.1:5180 。运行发布包需要 **ASP.NET Core Runtime 10** 或 **.NET 10 SDK**。保持终端开启，Ctrl+C 停止。本机端口已占用时，可改用下方命令并更换端口。

从发布目录运行：
```sh
cd publish
dotnet Desktop.dll --urls http://127.0.0.1:5180
```

从源码构建（.NET 10 SDK，在解压目录执行）：
```sh
dotnet build Tetris.slnx
dotnet test Tests
dotnet run --project Desktop -- --urls http://127.0.0.1:5180
dotnet publish Desktop -c Release -p:UseAppHost=false -o publish
```
首次构建测试项目需从 NuGet 还原测试依赖。

## 玩法
左右方向键横移，上键顺时针旋转，下键下移一格，空格直落并锁定，P 暂停或继续。点击“重新开始”开启新局。游戏区为 12 列 × 16 行，七种方块等类别伪随机抽取。旋转后如越界或重叠，保持原位。向下移动受阻时锁定，满行同时移除，上方各行保持次序下移。新方块出生位置被占用即结束。

一次消 k 行得 100k 分，分数和纪录以十六进制显示，例如消两行增加 0xC8。初始等级 1，每累计 10 行升一级。初始下落间隔 700 ms，每级缩短 60 ms，最快 100 ms。暂停后重置下落计时。刷新页面会开启新局。

## 结构与扩展位置
- Core/Game.cs 只处理游戏状态与规则。Apply(Move) 是按键和时钟共用的动作入口。Copy() 复制棋盘、活动方块、统计量及随机源状态，可供以后模拟落点。
- Core/Pieces.cs 中 IScoreRule 是计分策略，通过 Game 构造函数传入。默认 StandardScore 使用线性计分。策略须无状态。IPieceSource 封装方块生成，实现 Next 和独立的 Copy 即可替换生成器。单元测试用固定方块源复现指定局面。
- Desktop/Play.razor 将输入转换为动作，驱动时钟，读取状态绘制棋盘。Core 没有界面依赖。每个打开的页面独立游戏，本机同一服务进程内共享最高分。
- Core/Records.cs 在得分变化时保存纪录。Windows 路径为 %LOCALAPPDATA%\TetrisCourse\highscore.xml，其他平台位于当前用户的 LocalApplicationData 下。XML 保存十进制整数，与界面格式独立。
- Tests 包含核心规则、深复制和 XML 异常恢复测试。

## 异常演示
先取得分数，关闭程序，修改 highscore.xml 为损坏的 XML，再启动。应看到文件损坏提示，仍可操作棋盘。下次取得正分时会重建有效纪录。文件缺失时从 0 开始；文件被独占或目录不可写时保留会话内纪录，并在下次得分或重开时重试。若写入权限一直未恢复，退出进程会失去尚未保存的纪录。
