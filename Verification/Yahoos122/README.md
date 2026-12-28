# 1.22 验证记录

Unity 6000.6.6f1，Apple Silicon，Metal。沿用现有 Mac 播放器与场景，重新编译运行脚本和编辑器脚本。编辑器脚本编译有 54 条警告，其中 7 条是旧版 API 提示，47 条来自未直接赋值的字段。未在 Unity 编辑器手动重建全部场景。

- Player.log 记录角色加载、原型保护、空手姿态、清扫、通道和议事厅折纸测试。Yahoo-Scenes.png 按左上、右上、左下、右下依次为西廊 Y-07、圆桌 Y-07、工作中的 Y-09、栏杆旁的 Y-15。
- Portraits.png 与 Yahoo-Views.png 在 Unity 中用独立相机和角色的静置网格渲染。Y-09 的静置姿势与 GLB 对应，游戏中则按动作握杆。
- Cleaner.log 记录单独一轮清扫、收杆、查看铭牌、接画、指向登记板及碰撞测试。
- Geometry.log 由 python3 Tests/YahooModels.py 生成。Walk.log 和 Routes.log 分别由 python3 Tests/Walk.py 与 bash Tests/run.sh 生成。

两轮实机测试在单独的 Mac 测试副本中运行，存档路径隔离。测试时分别编入 Tests/YahooVisit.cs 和 Tests/CleanerVisit.cs，在 EnterStory 载入剧情前调用 BootProbe，在 PrepareSound 之后调用 BeginProbe。可选的 Y-09 静置渲染用 Tools/YahooForms.py 中的 Figure(9, list(original()), True) 导出至测试输出目录。正式版本不包含测试代码。
