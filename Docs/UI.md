# 《慧骃国：第十四席》游戏 UI 说明

[返回项目](../README.md) · [设计反馈与实物参考](Feedback.md) · 对应 Unity 源码 1.28.0

**看动作时，画面保持清晰，只留必要的白字。停下来读内容时，用磨砂玻璃和纯白文字。** 金属、珠宝和装饰纹样留给场景里的实物。

| 看动作 | 读材料 |
| --- | --- |
| ![Y-09 指路时，画面下方只有白字操作提示](../Verification/04-point.png) | ![案卷在模糊的议事厅背景上显示白字和选项](../Verification/Rotary125/File.png) |
| 先让玩家看见手指向哪里，动作结束再提示下一步。 | 先读问题，再看材料。短白线标明当前选项，底部显示按键。 |

## 新版界面实拍

标题下的三颗菱形银珠取自书库珠帘的大小节奏。白字保留原有字体，阅读时画面上下缘略微压暗，行走和手势场景保留原照明。

| 自由提问 | 近看道具 | 电脑画报 |
| --- | --- | --- |
| ![屋主追问](../Verification/UI128/Follow.png) | ![阅览灯](../Verification/UI128/readingLight1.png) | ![考古](../Verification/UI128/Report1.png) |
| [悬停](../Verification/UI128/Rollover.png) · [已填入](../Verification/UI128/Draft.png) | [白书内页](../Verification/UI128/Spread.png) | [悬停照片](../Verification/UI128/PhotoHover.png) |

| 调查笔记 | 审议器 | 署名档案 |
| --- | --- | --- |
| ![离岗证物](../Verification/UI128/Evidence.png) | ![五份附件](../Verification/UI128/I.Full.png) | ![署名原件](../Verification/UI128/I.SignedNote.png) |
| [操作指南](../Verification/UI128/Controls.png) | [签署中](../Verification/UI128/I.Holding.png) | [1280 × 720 的居留审议](../Verification/UI128/Compact.png) |

截图来自 Unity 独立测试存档。悬停截图使用固定位置的指针回放。[等待](../Verification/UI128/M.Waiting.png)和[超时](../Verification/UI128/Timeout.png)展示模拟请求状态。测试覆盖了[交谈与阅读](../Verification/UI128/InterfaceVisit.log)、[模拟接口](../Verification/UI128/ModelVisit.log)、[审议器](../Verification/UI128/InstrumentsVisit.log)和[剧情路线](../Verification/UI128/Routes.log)。

## 指针与键盘反馈

鼠标移到可操作的文字上，白线从左往右展开，约 0.15 秒到达全长。移开时收回，按下时线条加粗。方向键选中的项目保留一条短线。翻到第一页或最后一页时，失效的翻页命令不响应悬停。

移动指针不会签署、改变立场或切换附件。拖动转环时即使指针越过其他层，最初按住的转环仍跟随指针。按住蹄印显示独立的签署进度，松开、拖出或窗口失焦都会取消。

## 不同场景怎么显示

| 玩家正在做什么 | 显示规则 | 画面示例 |
| --- | --- | --- |
| 走动、找路、靠近物件 | 临时任务和方向在上，当前操作在下。无底框，亮处用轻微字影。靠近白色线索才提示阅读。 | [椅子上的白书](../Verification/Seat123/Book.png) |
| 看递纸、指路、让路 | 保留镜头和手势。不加地名条，不用字幕再描述一次动作。 | [递纸](../Verification/03-paper.png) |
| 正式交谈、出示证据 | 背景磨砂，依次显示说话人、正文、选项。用短白线和轻微缩进表示焦点。 | [质询](../Verification/02-choices.png) |
| 通行标记与回执 | 看向银栏立柱上的四个慧骃字，按 Y 读通行状态。立柱两面均可读。按 X 与劳动管理者交谈。 | [银栏与刻字](../Verification/Seat127/GateDetail.png) · [回执](../Verification/05-slip.png) |
| 查笔记、翻旧案 | 分类置顶，左侧选条目，右侧读内容。区分已读、原案已提交和事后补查。退出详情时保留分类与选中行。 | [署名档案](../Verification/UI128/I.SignedNote.png) |
| 操作电脑 | 点击曲面屏上的照片或按 Y 展开图文报道，保留磨砂底和白字。 | [黑色电脑](../Verification/News1276/black.png) · [报道](../Verification/News1276/NEWS_07.png) |

## 自由提问和道具近看

| 自由提问 | 道具近看 |
| --- | --- |
| ![问题草稿](../Verification/UI128/Draft.png) | ![阅览灯](../Verification/UI128/readingLight1.png) |

[交谈底部的 Q](../Verification/UI128/Rollover.png)进入提问。输入线、说话者与答复沿用磨砂白字，右上角显示「本地案卷」「本机模型」或「DeepSeek」。点示例只填入草稿，回车提交。等待时，答复区显示计时，Esc 取消并恢复草稿和上一轮对话。调用失败时显示本地答复和原因，可点击「编辑原问题」。输入中文时可选字。退出提问按 Esc。输入期间屏蔽动作和数字快捷键。退出后不在存档里保留提问。详见[自由提问](Dialogue.md)。

看向白色道具按 Y。整个房间沿用书籍界面的磨砂效果，左侧单独显示清晰的原场景模型，右侧显示格列佛的观察。合上时保留原来的站位与视角。看向地球仪、沙漏和水壶时，提示优先跟随视线碰到的部件。

穹顶书架的 16 组白书沿用书画按键。Y 打开，左右键翻页，L 切换中英文，B 合上。读完第二页后，按 Tab 在「书籍与画作」里重读。[查看《空杯的去向》](../Verification/Dome1277/DOME_12Page.png)

[场景光色](ThreeHearings.md)随案件变化。文字、线索与签署操作的含义始终相同，不能用颜色暗示哪种意见正确。

## 慧骃国画报

顶栏可直接选择航运、考古和光学。切换后机身照片同步更新，指向正文配图时，照片下沿展开白线。

画报照片模拟旧彩印的暖白纸色和细颗粒。颗粒固定在照片上，翻篇和放大时保持稳定。文字、书画与场景保留原色。

五台电脑均可翻看本期三篇中英文报道。走近后点击照片的任意位置，或按 Y 查看正文。可用左右键、滚轮或底部箭头切换文章。点击正文配图或按空格[放大图片](../Verification/News1276/enlarged.png)，L 切换中英文，B 或 Esc 先缩回照片再关闭报道。各台电脑分别保留上一次选择，重新进入书库时恢复首页。

| 初始位置 | 报道 | 现场 |
| --- | --- | --- |
| [办公舱一](../Verification/News1276/office.png)、[银色电脑](../Verification/News1276/silver.png) | [第一艘越过雪岭的货轮](../Verification/News1276/NEWS_06.png) | 北岭的幼驹头一次吃到西岸刚收的鲜草。 |
| 办公舱二、黑色电脑 | [海底石门旁的五指印](../Verification/News1276/NEWS_07.png) | 一名卸货的耶胡发现了石板背后的机关。 |
| 办公舱三 | [亮石里藏着一百年前的河岸](../Verification/News1276/NEWS_08.png) | 工区来信想在旧影像里找回同伴。 |

[上期稿件](Archive/dispatches-1.27.4.json)已留档。画报不写入读书进度或证据清单。

编辑[双语报道](../Assets/StreamingAssets/ReadingRoom/News/dispatches.json)时，一并核对机身照片、图注与标题。请保留独立的 NEWS 编号。

## 第二案的审议页

![左侧保留金属转环的清晰视野，右侧显示选择、陈述和一同提交的材料](../Verification/UI128/I.Full.png)

转环正面的竖刻线对准当前慧骃字。右侧短线标出当前操作层，白色下划线随指针移动。回到材料清单时恢复整屏磨砂。

| 位置 | 操作 | 画面反馈 |
| --- | --- | --- |
| 下层 | 翻看离岗记录、折叠画、条例、调配登记和探视回执 | 慧骃字转到正前方，右栏显示材料名。未取得的材料只显示序号。 |
| 中层 | 决定是否把当前材料和意见一起提交 | 显示「附上这份材料」或「不附上」。离岗记录必须附上。签署后律师可以在第三次审议时引用附上的材料。 |
| 上层 | 支持处罚、为耶胡辩护或保留意见 | 初始留空，三种意见各有一个慧骃字。附上或撤回探视回执会改变辩护陈述。 |
| 顶盖 | 长按马蹄印 0.8 秒 | 顶盖下沉，进度线走完后封卷。提前松开、移出顶盖或切出窗口都会取消。 |

- **鼠标**　左右拖动任意一层，或将指针放到转环上滚动。拖动中跨到相邻层，仍只操作最先按住的那一层。也可点击右侧的左右箭头。
- **键盘**　↑↓ 选层，←→ 旋转，1、2、3 可直接选立场。按 A 阅读陈述，再按 A 核对附件，重新按住 A 才会签署。B 返回修改。
- **签署**　[尚未选择立场](../Verification/Seat127/Press.png)时不能签署。选好后可直接按住蹄印，或先打开[核对页](../Verification/Seat127/Sign.png)。[长按中](../Verification/UI128/I.Holding.png)可取消，[签署后](../Verification/Seat127/Sealed.png)可从笔记的「署名档案」回看。
- **材料齐全时**　[五份材料](../Verification/UI128/I.Full.png)分两列列出，提交前可在[核对页](../Verification/Seat127/FullSign.png)查看。

## 排版和按键

以 1380 × 900 为设计基准，按屏幕宽、高中较小的缩放比等比布局。中文沿用项目字体 `HuiwenMinchoGBK`，拉丁字母和页码沿用项目字体。界面文字为纯白 `#FFFFFF`。选中、未选中和三种立场均不用颜色区分。

| 用途 | 常用设计字号 | 摆放 |
| --- | --- | --- |
| 案卷标题、说话人 | 36、30 | 正文上方，与正文左对齐 |
| 对话、档案正文 | 30、25 | 长签署清单用 22，优先让玩家看全附件和撤回条件 |
| 选项、按键说明 | 25、22 | 选项通常每行 58，底部提示距下缘 87 |
| 任务、近处交互 | 23、27 | 任务短暂出现，近处提示用「Y　阅读」一类短语 |

| 情境 | 常用按键 |
| --- | --- |
| 走动 | 方向键移动，鼠标观察，Shift 快走。J 查看方向，H 隐藏提示，Tab 查看笔记。 |
| 交互 | X 交谈或入席，Y 阅读、查看或翻译。E 过门或观景，F 在电梯口直达。 |
| 选择 | ↑ ↓ 选择，A 确认，B 返回上一层。离席、放弃调查和重新开始要写明后果。 |
| 笔记与书画 | ← → 切换分类或翻页。C 切换封面和内页，空格放大画作，L 切换书画语言。 |

## 提交前检查

- [ ] 从亮窗走到暗廊，白字都能读清。用最亮背景检查常规文字，对比度以 4.5∶1 为目标。参考 [Xbox 游戏文字显示指南](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-101-text-display) 和 [对比度示例](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-102-contrast)。
- [ ] 在 16∶9 和 16∶10 下检查最长案卷，选项、附件和页脚互不遮挡，鼠标命中位置与显示一致。
- [ ] 看手势时没有遮挡，翻译只在主动阅读后出现。读完回到原物件或笔记的原选中行。
- [ ] 空选时连按 A 不会替玩家表态。短按不签署，返回不改变已封存记录。

实现位置见 [字体](../Assets/ReadingRoom/GalleryType.cs)、[磨砂效果](../Assets/ReadingRoom/ReadingFocus.cs)、[对话与笔记](../Assets/Story/VisitorInterface.cs)、[书画排版](../Assets/ReadingRoom/BookLayout.cs) 和 [审议页](../Assets/Story/SeatPress.cs)。[实机测试记录](../Verification/Rotary125/Instruments.log)列出已验证的项目。[宽屏实测](../Verification/Rotary125/SignWide.png)和[对应记录](../Verification/Rotary125/InstrumentsWide.log)可供复核。
