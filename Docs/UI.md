# 《慧骃国：第十四席》游戏 UI 说明

[返回项目](../README.md) · [设计反馈与实物参考](Feedback.md) · 对应 Unity 源码 1.24.1

**看动作时，画面保持清晰，只留必要的白字。停下来读内容时，用磨砂玻璃和纯白文字。** 金属、珠宝和装饰纹样留给场景里的实物。

| 看动作 | 读材料 |
| --- | --- |
| ![Y-09 指路时，画面下方只有白字操作提示](../Verification/04-point.png) | ![案卷在模糊的议事厅背景上显示白字和选项](../Verification/ReviewUI/File.png) |
| 先让玩家看见手指向哪里，动作结束再提示下一步。 | 先读问题，再看材料。短白线标明当前选项，底部显示按键。 |

## 不同场景怎么显示

| 玩家正在做什么 | 显示规则 | 画面示例 |
| --- | --- | --- |
| 走动、找路、靠近物件 | 临时任务和方向在上，当前操作在下。无底框，亮处用轻微字影。靠近白色线索才提示阅读。 | [椅子上的白书](../Verification/Seat123/Book.png) |
| 看递纸、指路、让路 | 保留镜头和手势。不加地名条，不用字幕再描述一次动作。 | [递纸](../Verification/03-paper.png) |
| 正式交谈、出示证据 | 背景磨砂，依次显示说话人、正文、选项。用短白线和轻微缩进表示焦点。 | [质询](../Verification/02-choices.png) |
| 看通行牌、回执、书画 | 现场保留慧骃文字，按 Y 后再显示中文。需要对照时左侧放原件，右侧放译文。回执只提取白色笔画、线和印章，去掉米色纸底。 | [通行牌原文](../Verification/gate-locked.png) · [译文](../Verification/gate-read.png) · [回执](../Verification/05-slip.png) |
| 查笔记、翻旧案 | 分类置顶，左侧选条目，右侧读内容。区分已读、原案已提交和事后补查。退出详情时保留分类与选中行。 | [署名档案](../Verification/08-notebook.png) |
| 操作电脑 | 机身上的屏幕用白底黑字和小图标，保留书封原有图案。打开阅读内容后沿用磨砂白字。独立档案和译文分屏仍待确认。 | [现有目录](../Verification/White-desk10.png) |

## 第二案的审议页

| 选择意见 | 签署前核对 |
| --- | --- |
| ![左边的实体按键清晰，右边列出三种等权意见](../Verification/ReviewUI/Press.png) | ![核对附件和意见后，单独长按签名](../Verification/ReviewUI/Sign.png) |
| 三种意见同色、同字号，初始不选中任何一项。按键编号与文字顺序一致。 | 显示提交材料、意见和不可撤回的后果。签署需要重新按住 A 或实体 XIV 键 0.8 秒。 |

- **选意见**　按 1、2、3，或点实体键。也可用方向键选择、A 确认。选择只生成草稿。
- **核对**　提交前可修改意见、更换附件或离席。读过但未附卷的回执不能写成已提交。
- **签署**　[长按过程中](../Verification/ReviewUI/Holding.png)松开、把鼠标移出按键或切出窗口均取消。[封卷后](../Verification/ReviewUI/Sealed.png)从笔记的「署名档案」回看。

左侧控制器需要看清和点击，只有右侧文字区使用磨砂。回到材料清单时恢复整屏磨砂。移除[旧版](../Verification/Instruments1240/Press.png)的实色蓝底、金字、边框和装饰分隔线。实体按钮、指针与灯珠属于上一版模型，造型精简另行看图确认。

## 排版和按键

以 1380 × 900 为设计基准，按屏幕宽、高中较小的缩放比等比布局。中文沿用项目字体 `HuiwenMinchoGBK`，拉丁字母和页码沿用项目字体。界面文字为纯白 `#FFFFFF`。选中、未选中和三种立场均不用颜色区分。

| 用途 | 常用设计字号 | 摆放 |
| --- | --- | --- |
| 案卷标题、说话人 | 35、24 | 正文上方，与正文左对齐 |
| 对话、档案正文 | 30、25 | 长签署清单用 22，优先让玩家看全附件和撤回条件 |
| 选项、按键说明 | 25、20 | 选项通常每行 58，底部提示距下缘 87 |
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

实现位置见 [字体](../Assets/ReadingRoom/GalleryType.cs)、[磨砂效果](../Assets/ReadingRoom/ReadingFocus.cs)、[对话与笔记](../Assets/Story/VisitorInterface.cs)、[书画排版](../Assets/ReadingRoom/BookLayout.cs) 和 [审议页](../Assets/Story/SeatPress.cs)。[实机测试记录](../Verification/ReviewUI/Instruments.log)列出已验证的项目。[宽屏实测](../Verification/ReviewUI/SignWide.png)和[对应记录](../Verification/ReviewUI/InstrumentsWide.log)可供复核。
