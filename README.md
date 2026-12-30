# 慧骃国：第十四席

**The Fourteenth Seat**

格列佛第一次走到圆桌前，需要为自己申辩。第二次，他坐到记录员的位置。第三次，他站在刚被自己记录过的那名劳动者站过的地方。留在桌上的，是他上一次亲手签下的意见。

## 设计文档

- [三次入厅的故事与四场景配色](Docs/ThreeHearings.md)　两份 Figma 原稿、六张参考页和同机位的游戏画面。
- [自由提问](Docs/Dialogue.md)　试玩问法、本地案卷、可选的 DeepSeek 和本机模型。
- [游戏 UI 说明](Docs/UI.md)　对照实机截图，查看哪些时候只显示白字、哪些时候使用磨砂，以及阅读、翻译、选项和签署的操作规则。
- [设计反馈与实物参考](Docs/Feedback.md)　按主题查找已确认的修改、待看图的方案、走查结果和五件馆藏实物。

## 开始试玩

Unity 源码与 Mac 试玩包已更新至 1.28.3，沿用 1.22 的存档格式。

使用 Unity 6000.6.6f1 打开包含 Assets、Packages 和 ProjectSettings 的文件夹。双击 Assets/Scenes/照片拱廊.unity，按 Play。游戏会先取得画廊中的两个原始角色模型，首次游玩从穹顶书库的珠帘附近开始。通过 Unity 菜单「慧骃国 → 观景电梯 → 构建四场景 Mac 试玩」可从源码构建 Apple Silicon 版本。保留已有场景列表即可。

Mac 试玩压缩包解压后打开 The Fourteenth Seat.app。该版本复用了原工程已有的 Unity 6000.6.6f1 Apple Silicon 播放器、场景和资源，装入新编译的脚本程序集与剧情数据，使用本地临时签名，未经 Apple 公证。首次启动到大厅后，朝慧骃屋主按 X。问完感兴趣的话题，选择四处看看，再交谈一次，才会接到港口事故通知。

| 操作 | 按键 |
| --- | --- |
| 走动、快走、观察 | ↑↓ 前进后退，←→ 左右平移，Shift 快走，鼠标观察。单击画面锁定视角 |
| 交谈、阅读 | X 与角色交流或开始审议，Y 阅读书画、档案和通行牌 |
| 对话与选项 | ↑↓ 选择，A 确认，B 返回。也可用数字键、回车或 Esc |
| 自由提问 | 在可交谈的慧骃发言时按 Q，回车提问，Esc 返回。保留原来的选项和焦点 |
| 第二案审议 | 拖动转环或使用滚轮。键盘 ↑↓ 选层，←→ 旋转。按住顶部马蹄印 0.8 秒签署，松手取消 |
| 任务与方向 | J 短暂显示相对方向与直线距离。遇到墙请沿走廊绕行 |
| 笔记 | Tab 打开，←→ 切换分类，↑↓ 选择，Y 查看或 A 确认，B 返回 |
| 书画 | C 切换封面与内页，←→ 翻页，空格放大画作，L 切换书画语言。主线对白使用中文 |
| 电脑 | 点击照片或按 Y 阅读《慧骃国画报》。左右键、底部箭头或滚轮翻篇，点击配图或按空格放大，L 切换语言，B 返回 |
| 过门 | 珠帘按 E。电梯口按 E 观景、F 直达。乘电梯时，视线移开座椅和按钮，长按 E 约 0.8 秒跳过行程 |
| 重新开始 | Tab → 行程 → 重新开始。再次确认后清空剧情，保留读过的书和画 |
| 重看结局 | 三个结局都可直接回到圆桌重选，或留在原地补查。第二案签名仍然有效 |

游戏在切换房间、记录证据和推进剧情时自动保存。加载后回到该房间的入口，按任务继续。未完成的谈话可重新进入。已有书画收藏与调查档案共用同一组书籍编号，读到第二页才计入。重开后会带回已读书籍关联的两份文献。启动参数 `-walk-only` 可单独查看原工程的自由漫游。

## 1.28.3　走廊圆拱门与三套配色

走廊电梯门改为圆拱。拱顶十四瓣扇窗与门扇上的贝母扇纹相接。门柱、格窗、镶片、灯带和慧骃字随走廊的灯光模式一起切换。可在 Unity 的 Play 模式中查看。

![同一机位下的三种门色](Verification/Arch1283/Looks.jpg)

[暖黄绿与黄铜](Verification/Arch1283/arch0.png) · [蓝灰与冷银](Verification/Arch1283/arch1.png) · [雾绿与青铜](Verification/Arch1283/arch2.png)

[三次换色、门扇边界与直达检查](Verification/Arch1283/Detail.log) · [开门、登梯与抵达记录](Verification/Arch1283/Ride.log)

## 1.28.2　走廊电梯门

走廊端改用方形门框、香槟色金属包边与棕榈叶冠饰。深蓝三角格窗与贝母扇面交错，合门时两扇连成三道弧线。门楣保留慧骃文字，议事厅一侧沿用原门。门扇在运行时生成，进入 Play 模式即可查看。

| 正面 | 镶嵌细节 | 进入观景电梯 |
| --- | --- | --- |
| ![方形门框与冠饰](Verification/Portal1282/front.png) | ![扇形贝母镶片](Verification/Portal1282/detail.png) | ![门扇滑开时的实时轿厢画面](Verification/Portal1282/boarding.png) |

[门扇尺寸与直达检查](Verification/Portal1282/Detail.log) · [观景电梯登梯与到达检查](Verification/Portal1282/Ride.log)

## 1.28.1　走廊电梯门、耶胡和珍珠沙漏

| 走廊电梯门 | 议事厅持纸动作 | 珍珠沙漏 |
| --- | --- | --- |
| ![合拢的双扇门](Verification/Details1281/door.png) | ![手指捏住折纸短边](Verification/Details1281/hand.png) | ![通体白色的沙漏](Verification/Details1281/glass.png) |

- 走廊一侧的门在进入场景时生成。[银色拱框与翡翠门扇](Verification/Details1281/detail.png)沿用原门洞，门扇滑开时[马蹄纹从中缝分开](Verification/Details1281/slide.png)。议事厅一侧保持原样。
- Y-07 改为[后颈低发髻](Verification/Details1281/side.png)，在[工具车旁](Verification/Details1281/hair.png)时手臂自然垂下。[Y-07 递纸](Verification/Details1281/offer.png)和 [Y-09 看画](Verification/Details1281/drawing.png)共用手指夹住纸边的动作，纸随腕部一起转动。
- 穹顶书库四处沙漏的底座、柱子、顶盖和漏体都使用白色材质。远看与按 Y 细看使用同一模型。

[实机检查记录](Verification/Details1281/Details.log)

## 1.28.0　交谈、阅读与审议

[查看新版界面与操作说明](Docs/UI.md) · [交谈与阅读测试](Verification/UI128/InterfaceVisit.log) · [签署与归档测试](Verification/UI128/InstrumentsVisit.log)

| 自由提问 | 电脑画报 | 签署 |
| --- | --- | --- |
| ![屋主的回答](Verification/UI128/Follow.png) | ![考古栏目](Verification/UI128/Report1.png) | ![长按进度](Verification/UI128/I.Holding.png) |

- 点示例把问题填入输入框，按回车发送。等待时按 Esc 可以取消并修改原问题，原有问答会保留。退出提问才会清空。
- 画报可直接点选「航运」「考古」「光学」。笔记的分类、查看和返回各有独立的点击区域。
- 审议器列出准备提交的材料。按住蹄印时可看签署进度，签署后可在调查笔记里查原件。

## 1.27.9　六位慧骃如何回答同一个问题

在对话里按 Q，问一句「哦？你觉得我为什么不能留下来」。屋主会想到你在他家住的日子，律师会翻出你亲手签过的意见。每位慧骃都有自己的说话习惯和立场。游戏会去掉模型误加在句首的「慧骃，」和「耶胡，」，保留正常谈及族群的句子。

[六位角色的回答与游戏截图](Docs/Dialogue.md) · [角色提示词](Assets/Story/DialoguePrompt.cs) · [剧情路线测试](Verification/Dialogue1279/Routes.log)

## 1.27.8　DeepSeek 提问超时修复

解压后双击游戏旁的 [Play-DeepSeek.command](Play-DeepSeek.command)。启动器可以识别 Mac 上以 127.0.0.1 或 localhost 运行的静态 HTTPS 代理。DeepSeek 等待上限从 12 秒延长至 60 秒，本机模型仍为 12 秒。等待期间可按 Esc 取消，超时后不自动重发问题。[配置与排查说明](Docs/Dialogue.md)

Unity 模拟测试中，[等待 12 秒时](Verification/DeepSeek1278/Waiting.png)仍显示计时，[第 13 秒](Verification/DeepSeek1278/Reply.png)收到答复。测试使用模拟响应，不需要真实密钥。[测试记录](Verification/DeepSeek1278/ModelVisit.log) · [启动器检查](Verification/DeepSeek1278/Launcher.log)

## 1.27.7　穹顶书库与自由提问

**用自己的 DeepSeek 密钥试玩**　退出旧版，解压后双击游戏旁的 [Play-DeepSeek.command](Play-DeepSeek.command)。在终端提示处粘贴密钥，按回车启动。输入时字符不会显示。面对慧骃屋主按 X，再按 Q 提问。仅在提交问题时发送对话信息，可能产生 API 费用。直接打开游戏使用本地案卷。[配置与隐私说明](Docs/Dialogue.md)

穹顶一楼 8 处书架有 16 本新书，每本两页，附中英文译文。走近[白色书脊](Verification/Dome1277/DOME_13Shelf.png)按 Y，读到第二页后可以在笔记的「书籍与画作」里再读。北侧两本放在珠帘拱顶上方。试着先看杯具，再读西南侧的《空杯的去向》。

查看道具时整幅背景虚化，左侧单独显示实物。瞄准地球仪上缘也可以按 Y，旁边的沙漏和下层的水壶分别响应。两套杯具都写明了慧骃如何用前蹄踩下踏板，召来耶胡倒水。

| 阅览灯与杯具 | 地球仪与水房的交班簿 |
| --- | --- |
| ![整幅虚化的阅览灯](Verification/Dome1277/readingLight1.png) | ![地球仪](Verification/Dome1277/globeNW.png) |
| ![杯具套组](Verification/Dome1277/cups3.png) | ![空杯的去向](Verification/Dome1277/DOME_12Page.png) |

[穹顶走查](Verification/Dome1277/DomeVisit.log) · [本机与模拟接口检查](Verification/Dome1277/ModelVisit.log) · [剧情回归](Verification/Dome1277/Routes.log)

## 1.27.6　画报照片的复古色调

三张照片的暗部略微提亮，亮部带一点暖色，保留海水的青绿。曲面屏、阅读页和放大图共用同一张带细颗粒的照片。原始 PNG、界面文字和场景光照保持不变。

[黑色电脑](Verification/News1276/black.png) · [雪岭货轮](Verification/News1276/NEWS_06.png) · [海底石门](Verification/News1276/NEWS_07.png) · [亮石影像](Verification/News1276/NEWS_08.png) · [放大查看](Verification/News1276/enlarged.png) · [五台电脑测试](Verification/News1276/CatalogueVisit.log)

## 1.27.5　慧骃国画报

[第一艘越过雪岭的货轮](Verification/News1275/NEWS_06.png) · [海底石门旁的五指印](Verification/News1275/NEWS_07.png) · [亮石里藏着一百年前的河岸](Verification/News1275/NEWS_08.png)

| 黑色电脑 | 打开报道 |
| --- | --- |
| ![黑色电脑上的潜航器](Verification/News1275/black.png) | ![海底石门旁的五指印](Verification/News1275/black-reading.png) |

三间办公舱和两台桌上电脑都能读完本期。点击照片的边缘也能读到对应的正文。读画报不改变证据和书籍进度。

[画报操作](Docs/UI.md#慧骃国画报) · [五台电脑](Verification/News1275/CatalogueVisit.log) · [配图与按钮点击测试](Verification/News1275/ReaderClicks.log) · [剧情路线](Verification/News1275/Routes.log) · [行走检查](Verification/News1275/Walk.log)

## 1.27.4　穹顶书库的烟棕色藏书

![穹顶下的烟棕色书墙](Verification/Pearl1274/Rotunda.png)

[一楼书墙](Verification/Pearl1274/Corner.png)和[阁楼书架](Verification/Pearl1274/Loft.png)采用 D 版的深浅烟棕色。线索书保持白色，纸页边缘保留象牙色。书库源模型与 Unity 材质同步更新。

[通行栏](Verification/Pearl1274/Mark.png)上的两行青绿珠沿浅弧左右对称排列。[书库入口](Verification/Pearl1274/Arch.png)、[拱廊珠帘](Verification/Pearl1274/ArcadeDetail.png)和[办公舱](Verification/Pearl1274/Inside.png)沿用同一组青绿、白贝母和银色。[实机检查记录](Verification/Pearl1274/PearlVisit.log)

## 1.27.3　白贝母、翡翠绿与银色

![通行栏的白贝母与翡翠绿珠](Verification/Pearl1273/Mark.png)

[东侧通行栏](Verification/Pearl1273/ThreeQuarter.png)保留 31 串大小珠。每串 10 颗白珠配 2 颗翡翠绿珠。金属件和穿线沿用办公舱银色，珠子转到侧光下只改变反光明暗。两侧圆拱门、三个办公舱和[画报里的办公舱照片](Assets/StreamingAssets/ReadingRoom/News/Desk.png)同步换色。

| 圆拱门 | 办公舱 |
| --- | --- |
| ![圆拱门珠帘](Verification/Pearl1273/ArcadeDetail.png) | ![办公舱侧帘](Verification/Pearl1273/Inside.png) |

[书库全景](Verification/Pearl1273/Library.png) · [画廊全景](Verification/Pearl1273/Arcade.png) · [通行栏模型](Assets/StreamingAssets/Story/PearlGate.glb) · [配色与穿帘检查](Verification/Pearl1273/PearlVisit.log) · [通行栏升降检查](Verification/Pearl1273/InstrumentsVisit.log)

## 1.27.2　大小珠与四色贝母

![银栏的圆珠、隔珠和椭圆珠](Verification/Pearl1272/Mark.png)

[东侧通行栏](Verification/Pearl1272/ThreeQuarter.png)仍有 31 串、372 颗珠子。每串混搭五种直径的圆珠、扁隔珠和椭圆珠，间距按实际珠高调整。212 颗银白珠之间穿插 72 颗浅青、55 颗香槟白和 33 颗淡粉珠。每颗珠子的底色固定，切面的反光随视角变化。

| 圆拱门 | 办公舱 |
| --- | --- |
| ![圆拱门珠帘近景](Verification/Pearl1272/ArcadeDetail.png) | ![办公舱侧帘](Verification/Pearl1272/Inside.png) |

[书库](Verification/Pearl1272/Library.png)和[画廊](Verification/Pearl1272/Arcade.png)共用一套 27 串的排法，两端都能穿过。三个办公舱保留原有弧形下摆和收束位置。[画报照片](Assets/StreamingAssets/ReadingRoom/News/Desk.png)也已更新。

[正视图](Verification/Pearl1272/Gate.png) · [通行栏模型](Assets/StreamingAssets/Story/PearlGate.glb) · [珠帘双向通行测试](Verification/Pearl1272/PearlVisit.log) · [放行和暂停测试](Verification/Pearl1272/InstrumentsVisit.log)

## 1.27.1　银栏与贝母珠帘

![东侧通行栏实景](Verification/Pearl1271/ThreeQuarter.png)

通行栏从 17 串加密到 31 串，每串 12 颗。立柱、横梁和细丝沿用办公舱银色。主珠和隔珠靠大小区分，走动时能看到切面上很淡的粉白和青白反光。[穹顶书库](Verification/Pearl1271/Library.png)和[画廊](Verification/Pearl1271/Arcade.png)两侧的圆拱门各保留 27 串，与三个办公舱共用贝母光泽。电脑画报里的[办公舱照片](Assets/StreamingAssets/ReadingRoom/News/Desk.png)也已重拍。

| 通行栏立柱与串珠 | 圆拱门珠帘 | 办公舱侧帘 |
| --- | --- | --- |
| ![通行标记](Verification/Pearl1271/Mark.png) | ![圆拱门](Verification/Pearl1271/ArcadeDetail.png) | ![办公舱](Verification/Pearl1271/Inside.png) |

[正视图](Verification/Pearl1271/Gate.png) · [珠子近景](Verification/Pearl1271/GateDetail.png) · [放行后](Verification/Pearl1271/GateOpen.png) · [通行栏模型](Assets/StreamingAssets/Story/PearlGate.glb) · [材质检查](Verification/Pearl1271/PearlVisit.log) · [升降和交互检查](Verification/Pearl1271/InstrumentsVisit.log)

## 1.27.0　画报与通行栏

![东侧银栏，立柱上刻有通行标记](Verification/Seat127/GateDetail.png)

- **东侧通道**　银栏沿用办公舱的银面和珠帘的珠形、材质。看向带字的立柱按 Y，向劳动管理者按 X。核准后[中间的珠栏降下](Verification/Seat127/GateOpen.png)，立柱保留。暂停通行时升起。[通行栏模型](Assets/StreamingAssets/Story/PearlGate.glb)
- **书库电脑**　五台电脑各有一张首页照片，可翻阅同一期的五则双语报道。画报和九本书各自独立，读新闻不会取得书本证据。[黑色电脑](Verification/Seat127/black.png) · [画报选题和操作](Docs/UI.md#慧骃国画报)
- **审议器**　三个转环使用慧骃文字。下层选材料，中层决定是否附上，上层选意见。按住[顶部蹄印](Verification/Seat127/SealDetail.png) 0.8 秒确认。[完整操作](Docs/UI.md#第二案的审议页)
- **离开**　确认归还使者徽章后，[在议事厅道别](Verification/Seat127/Farewell.png)。书库南侧恢复[原书架](Verification/Seat127/Shelves.png)。旧存档如已进入离开步骤，加载后也在厅内结束。
- **操作反馈**　选项、笔记分类、转环和底部命令用伸缩的白色下划线提示悬停。键盘选中时保留短线，长按签署有独立进度。

| 《慧骃国画报》 | 审议器 |
| --- | --- |
| ![清洁机停下的九分钟](Verification/Seat127/NEWS_05.png) | ![附上回执并为耶胡辩护](Verification/Seat127/Ready.png) |

[通行栏和三层审议器](Verification/Seat127/InstrumentsVisit.log) · [五台电脑](Verification/Seat127/CatalogueVisit.log) · [四场景](Verification/Seat127/HallVisit.log) · [剧情路线](Verification/Seat127/Routes.log) · [行走检查](Verification/Seat127/Walk.log)

以下为历次版本记录，旧版截图保留用于设计对照。

## 1.26.0　回到同一张圆桌

| 港口复核 · 受益者 | 耶胡离岗 · 记录者 | 居留审议 · 被审议者 |
| --- | --- | --- |
| ![冷白圆厅](Verification/Hall126/Chamber0.png) | ![冷薄荷圆厅](Verification/Hall126/Chamber1.png) | ![冰蓝圆厅](Verification/Hall126/Chamber2.png) |

[书库、画廊、电梯和议事厅](Docs/ThreeHearings.md)的光色随案件变化。第二次从桌边看见 [Y-07](Verification/Hall126/Sight.png)，第三次格列佛[站上同一处桌心](Verification/Hall126/Residency.png)。反对居留的律师按原签名追问。第十四席的编号改成桌沿上的银色字符。

向登记员[自由提问](Verification/Hall126/AskClerk.png)，再[追问复核渠道](Verification/Hall126/Follow.png)。默认使用本地案卷，模型服务需自行配置。自由提问不改变封卷内容。

[两侧珠帘](Verification/Hall126/Dome.png)统一为同一套 27 串银珠。书库里的 21 件物品可以按 Y 细看，包含[微粒珍珠沙漏](Verification/Hall126/glass0Text.png)和[地球仪](Verification/Hall126/globeSEText.png)。五台终端都可阅读。[银色圆几](Verification/Hall126/SilverWest.png)、[筒式清洁机](Verification/Hall126/Cart.png)、[电梯吊灯](Verification/Hall126/Cabin.png)、[黑色终端](Verification/Hall126/black.png)与[借书条](Verification/Hall126/Slip.png)均已更新。

[场景](Verification/Hall126/Hall.log) · [审议与签署](Verification/Hall126/Instruments.log) · [终端](Verification/Hall126/Terminals.log) · [对话](Verification/Hall126/Dialogue.log) · [剧情组合](Verification/Hall126/Routes.log) · [可达性](Verification/Hall126/Walk.log)

## 1.25.0　转动三层审议器，按下马蹄印

![银白色审议器和右侧案卷。图中已附上探视回执，选中为耶胡辩护，尚未签署](Verification/Rotary125/Ready.png)

第二案在圆桌前按 X，进入材料清单，选择「转动审议器，选择意见」。下层翻看材料，中层决定当前材料是否附上，上层选择立场。三层可以按任意顺序操作。离岗记录必须保留，其他材料可以单独增删。右侧的陈述随回执是否附上更新。

直接按住顶盖的马蹄印 0.8 秒即可签署。也可以按 A 阅读陈述、核对附件，再单独按住 A 签署。中途松开、移出顶盖或切出窗口都会取消按压。签署前按 B 可以返回修改，签署后从笔记的「署名档案」回看。

[模型](Assets/StreamingAssets/Story/SeatPress.glb) · [三个转环的操作与标记](Docs/UI.md#第二案的审议页) · [满卷核对](Verification/Rotary125/FullSignWide.png) · [实机记录](Verification/Rotary125/Instruments.log) · [剧情回归](Verification/Rotary125/Routes.log) · [场景走查](Verification/Rotary125/Walk.log)

## 1.24.1　审议页沿用案卷的磨砂白字（旧版）

![实体键保持清晰，右侧审议文字与选项使用磨砂白字](Verification/ReviewUI/Press.png)

保留左侧按钮的清晰视野，右侧与案卷共用磨砂、纯白文字和短线选中提示。退回材料清单时恢复整屏磨砂。模型与判案规则保持原样。下方 1.24 的蓝底金字截图留作版本对照。

[材料清单](Verification/ReviewUI/File.png) · [签署前](Verification/ReviewUI/Sign.png) · [宽屏](Verification/ReviewUI/SignWide.png) · [封卷后](Verification/ReviewUI/Sealed.png) · [实机记录](Verification/ReviewUI/Instruments.log) · [剧情回归](Verification/ReviewUI/Routes.log)

## 1.24　审议压印机与西廊清洁车（旧版）

![第十四席的审议压印机](Verification/Instruments1240/Press.png)

第二案在圆桌前按 X，附上材料后选择「提交审议意见」。点蓝色实体键，或用 1、2、3 依次选择支持处罚、为耶胡辩护、保留意见。按键会下沉，指针随之偏转。初始没有预选立场，键盘也可用左右键选键、A 确认。

读完陈述，继续核对附件。按住红色 XIV、签署行或 A 键 0.8 秒，八颗灯珠依次亮起，全部亮起才封卷。松手或把鼠标移出按键可以中止，B 可修改意见。签署后无法撤销，回到议事厅仍能看到上次按下的蓝键。

[压印过程](Verification/Instruments1240/Holding.png) · [封卷后](Verification/Instruments1240/Sealed.png) · [压印机近景](Verification/Instruments1240/Detail.png)

![Y-07 的球形清洁车](Verification/Instruments1240/Cart.png)

在画廊西侧看向球形清洁车或底座上的白色名签，按 Y 查看工位。车上原本只有一把刷子。暂缓处罚、等待复查时，Y-07 回到工位，两把刷子并排挂在一起。其他处理决定保留各自的工位文字和名签。

[双刷归位](Verification/Instruments1240/Return.png) · [深蓝银色近景](Verification/Instruments1240/Chassis.png) · [备用银色与珍珠涂装](Verification/Instruments1240/Silver.png)

道具采用米为单位。Unity 直接读取 [SeatPress.glb](Assets/StreamingAssets/Story/SeatPress.glb) 和 [Orbital.glb](Assets/StreamingAssets/Story/Orbital.glb)。[OrbitalSilver.glb](Assets/StreamingAssets/Story/OrbitalSilver.glb) 可替换默认车身，两个版本都保留独立的刷子节点和宽 20、长 24 厘米的马蹄踏板。若需从参数重新生成模型，在工程根目录运行 `python3 Tools/SeatInstruments.py`。此操作会覆盖这三个 GLB 文件。

[实机交互检查](Verification/Instruments1240/Instruments.log) · [路径检查](Verification/Instruments1240/Walk.log) · [剧情回归](Verification/Instruments1240/Routes.log)

## 1.23.2　马蹄踏板与双蹄托

以当前灰马落地时约 16.1 × 20 厘米的前蹄为基准，将踏板外沿统一到宽 20 厘米、长 24 厘米。书库 14 块，画廊 19 块，电梯 4 块。按下 Play 或进入 Mac 试玩版即可看到调整，编辑模式保留原模型。

![斑马纹扶手椅的双蹄托](Verification/Pedals1232/Chair.png)

胶垫、防滑条和铰链随踏面一起调整。双蹄托保留原来的中心间距。为让踏板落在支撑面内，微调了书库两台吸尘器的摆位、书架托盘的踏板朝向、办公舱蹄托的安装高度和画廊圆几上酒具的位置。

[书库吸尘器](Verification/Pedals1232/Cleaner02.png) · [书架托盘](Verification/Pedals1232/tray.png) · [办公舱](Verification/Pedals1232/Office.png) · [画廊圆几](Verification/Pedals1232/TeaTray.png) · [画廊吸尘器](Verification/Pedals1232/Cleaner.png)

[实机尺寸记录](Verification/Pedals1232/Pedals.log)由 [HoofVisit](Tests/HoofVisit.cs) 在各场景按实际缩放逐块测量，允许 1 毫米误差。修改原始书库模型后，可在项目根目录执行 `python3 ExportCleaner.py`，重新提取吸尘器和书库静态合批前的踏板零件。

## 1.23.1　直接与登记员交谈

![移除柜台后的西廊](Verification/NoCounter1231/Clerk.png)

写字柜旁的绿衣灰马是登记员。撤掉了他面前的柜台、窗柱和上方标牌，原处可以通行。靠近灰马按 X 交谈，询问原始申请后，到写字柜前的踏垫上抬头查看回执。

[西廊深处的两轮工具车](Verification/NoCounter1231/Cart.png)属于 Y-07 的清洁工位。对准车上的白色名签按 Y，可查看工位状态。

## 1.23　椅子上的白书与角色高度

![马蹄桌旁的货物重量清单](Verification/Seat123/Book.png)

第一案从珠帘进入主廊，留意两把斑马纹扶手椅。靠珠帘的椅子上是维修登记册，靠马蹄桌的是货物重量清单。第二案中，Y-09 指向西廊写字柜旁的调配登记册。靠近白书，低头按 Y 即可阅读。原来的三副木架及其碰撞已移除，案件编号、收录条件和提交方式不变。

![西廊的深灰马与 Y-09](Verification/Seat123/Corridor.png)

剧情模式里，银灰登记员和西廊深灰马从蹄底到帽顶约 2.16 米。Y-07、Y-09 和 Y-15 等比缩小 18%，手里的折纸、吸尘器握点与交谈焦点同步调整。行走和搭乘电梯时，站立视高从 0.94 米降至 0.80 米。原始模型和独立漫游的视高保持不变。

## 1.22　三位耶胡

![西廊的 Y-07、清洁工 Y-09 与东侧通道的 Y-15](Verification/Yahoos122/Portraits.png)

- 在西廊先记住 Y-07 的发髻和青绿色围裳。到了第二案，拿着折纸站在圆桌边的仍是他。
- Y-09 保留原来的蓬发和橄榄色围裳。赭色护腕会跟随他握杆、接画和指路的手移动。
- 东侧通道前的 Y-15 留着灰白的长须，穿砖红色围裳。他走近栏杆后会转身折返。

模型在 Play 时按角色编号加载。编辑模式下场景仍保留原始人物，退出 Play 后不会把个人造型写回原型。三份可编辑的静态 GLB 在 [SourceModels/Yahoos](SourceModels/Yahoos/README.md)。[实机截图](Verification/Yahoos122/Yahoo-Scenes.png)和[多角度对照](Verification/Yahoos122/Yahoo-Views.png)可直接查看。

## 1.21　证据、签署和结局回访

- 在第一次质询前拿到维修登记册和重量清单，就能直接出示。只有一份时，主持者会点出缺哪份。先出示旧齿轮会得到关于报修日期的追问。
- 第二案仍可只凭公示结案。带着图画按 J 会同时看到返回议事厅和寻找 Y-09 的方向。西廊的提示跟随调查进度。劳动手册与证物 E08 的中文条文一致。
- 意见页不预选立场。签名前核对清单，短按、移开鼠标或切出窗口会取消长按。撤下回执后，辩护措辞随之改变。笔记区分收录时间、原案附件及第三案对照。
- 居留通知不再预设格列佛愿意留下。主持者会回应九种常规答辩。回访 Y-09 时可看到旧案处理结果。平等复核待决期间仍暂停通行。
- 在议事厅找 XIV 席牌。归还徽章以后，穹顶大厅的南侧书架会显出一扇门。结局页可选「重返圆桌，直接重选结局」或「留在此处，继续补查」。
- 从笔记查看材料或书画后，按 B 回到原分类和选中行。H 隐藏提示时仍可按 J 临时查看方向。剧情模式下停用漫游定位键。

**旧档兼容**　Mac 版首次启动会在没有新档时读取同一台 Mac 上 Gallery Books 的剧情与书画记录。新文件写在 `~/Library/Application Support/Studio/The Fourteenth Seat/`。再次启动优先使用新档。此试玩包沿用的播放器对外使用新名称和版本，Unity 内部的 Application.productName 仍为 Gallery Books，存档代码已单独处理该路径。用本项目的构建菜单重新构建时，工程名称为 The Fourteenth Seat。

## 1.20　走廊角色与港口案的齿轮

播放剧情时，书库和走廊的主人马都穿格纹外套、系蓝领带。登记员是银灰马，戴松绿色帽子、系象牙色领巾。经过西廊的马毛色深灰，披蓝斗篷、系橙色领巾。东侧劳动管理者穿酒红色制服，赤褐毛色和服色呼应议事厅第 9 席的礼服。议事厅沿用原有 13 套不同搭配。靠近管理者按 X 交谈，另看向通行牌按 Y 阅读。原模型为静态姿势，保留过道中的位移与转身。

接到港口事故调查后，去西廊书架靠近拱柱的一端，在地面找白色齿轮。低头看向它，按 Y 记录证据。它仍是可选补证，进入第二案后会收起。旧展架、方块零件和支杆碰撞已撤掉。

Unity 编辑模式仍保留原场景锚点。运行剧情后，GalleryCast.cs 将主人马与其他三匹马装配到场景，DamagedGear.cs 生成齿轮。可直接使用随工程提供的 HostTweed.bytes、Silver.bytes 和 Glencheck.png。要重做模型转换，可在工程根目录用 Python 3 和 NumPy 运行 Tools/ConvertHorses.py，依次传入 DetectiveHorse-Lite-V2-Pack.zip 和 DetectiveHorse-Silver.fbx。脚本使用 Blender 5.2 附带的 FBX 解析器，其他安装位置可通过 BLENDER_FBX 指定 io_scene_fbx 文件夹。

Verification/Cast.png 和 Gear.png 为独立存档测试播放器的截图。CastVisit.log 记录 Unity 6000.6.6f1 下的角色位置、交谈与阅读目标、齿轮落地和收录、第二案状态以及议事厅席位数量。Tests/CastVisit.cs 仅用于测试，未装入试玩程序。CastRoutes.log 和 CastWalk.log 分别记录剧情与走位检查。

## 1.19　主廊落地牌

画廊入口、劳动区和靠近议事厅一侧的三块白色落地牌已移除。原牌位没有支杆、底座、碰撞或 Y 键阅读点。可通过登记员的「查看劳动区告示」选项阅读原文。保留通行牌、离岗公示、登记板、窗口标识和画签。书库及议事厅内原有的入口铭文也保留。

Tests/Walk.py 检查导航网格和交互位置，Tests/run.sh 检查剧情路线。结果见 Verification/ClearGalleryWalk.log 和 ClearGalleryRoutes.log。Tests/ClearGalleryVisit.cs 仅供独立播放器复查，未在本次发布时完成画面验证。旧版截图仅展示各自版本。

## 1.18　慧骃文铭牌

两张马蹄桌上的吸尘器和西廊 Y-09 使用的机器共用同一套慧骃文铭牌。红色珐琅上有三组镀铬凸字，字形取自 HouySigns.json。游戏中按 X 与 Y-09 互动，选择「查看设备铭牌」可阅读「公共清洁装置 · 第三型」。这组字形沿用项目的图形文字规则，未给单字增加读音或固定汉字释义。

Assets/Source/Library.glb、Assets/LibraryArt/Meshes/Mesh-237.asset 和 Assets/StreamingAssets/Story/Canister.bytes 均含新铭牌。已有 Mac 播放器载入书库时会用同一份新模型替换旧网格，保留两处原本的摆放、缩放和材质。近景见 Verification/Cleaner-detail.png、Cleaner-table02.png、Cleaner-table03.png 和 Cleaner-westPlate.png。它们使用测试相机，不改变玩家视角。

## 1.17　西廊的筒式吸尘器

在西廊登记柜旁观察 Y-09。靠近按 X，可以看机器铭牌。向他出示画时，他会停机，把吸杆卡到机身侧面，腾出手指向登记板。机身占地，玩家可以跨过软管。按 Play 或运行 Mac 试玩版可看到这一组动作。

机身取自 Assets/Source/Library.glb 中的「复古筒式吸尘器 · 马蹄桌 · 02」，保留原有提手、端盖、红色铭牌、滑架和马蹄踏板。书库原有的两台机器均保留。Assets/StreamingAssets/Story/Canister.bytes 已随工程提供。只有源模型更新时才需要在工程根目录运行 python3 ExportCleaner.py 重新提取。软管、握把、吸杆、地刷和卡座由 Assets/Story/GalleryCleaner.cs 创建。画廊可直接载入，不依赖书库场景常驻。

Tests/CleanerVisit.cs 在独立 Unity 测试播放器内运行，使用隔离存档和指定剧情进度。测试通过游戏函数检查清扫、让路、观察铭牌、出示画、走到登记板和回执的流程。记录见 Verification/CleanerVisit.log 和 Cleaner- 开头的实机截图。正式包不含测试入口。

## 1.16　白色书脊与纸件

在场景里找白色书脊，靠近后按 Y。东桥习字簿、西桥借书条与北侧未寄信各对应一组薄册。阅读时左侧显示原封面或马蹄火漆信封，右侧显示正文。按 Tab 回看「阁楼手记」也可看到这些图案。画廊九本藏书保留原书位，靠近时不会向外滑动。在马蹄桌找平摊的白书，在东廊圆几找叠在最上面的白书。电脑保持 1.15 的内容和操作。

游戏启动时按实际书位替换外观。请在 Play 模式查看。原编辑器场景与装帧贴图保留。场景采用纯白底色，亮度随灯光和阴影变化。告示、通行牌、回执、画签和案件纸件也采用白底，保留墨迹和慧骃字形。画作和家具保留原色。港口案的齿轮自 1.20 起使用同样的白色交互材质。

独立测试播放器运行 Tests/WhiteVisit.cs，记录见 Verification/WhiteVisit.log 和 White- 开头的实机截图。测试自动沿楼梯走到阁楼，在画廊按书位定位，通过游戏的拾取、阅读和翻页函数验证。正式版不包含该测试入口。下文的历史版本说明仅记录各次变更，当前摆放见 1.23 及下方的坐标表。

## 1.15　阁楼的未寄信

沿南侧弯梯上到阁楼，走到北侧环廊。书架上的信封中央是切面红色火漆与同色马蹄浮雕，浮雕效果绘制在信封正面贴图中。按 Y 展开信件，阅读后可在「阁楼手记」里回看。

新版印章素材位于 BindingSource/CrimsonSeal.png，信封贴图位于 Assets/StreamingAssets/Bindings/L03.jpg。使用 swift BindingSource/Finish.swift 可重新生成。Tests/SealVisit.cs 与 Verification/SealVisit.log 记录独立播放器的测试。L03-shelf.png 展示正常视角，letter-detail.png 为拍摄细节而拉近。与 1.14 相比，仅替换了信封正面贴图，电脑目录和书封没有变化。

## 1.14　电脑目录

四台电脑采用白底黑字。书名上方是书封上的马主题图标，下方的圆点标记当前选中的书。靠近并看向电脑时自动放大，转头或后退时恢复。按 ← → 切换，按 Y 阅读，按 B 返回。书封和书脊保持原样。

目录使用 Assets/StreamingAssets/Bindings 下的九张 BOOK_0x_screen.jpg。运行 swift BindingSource/Finish.swift 可重新生成贴图。Tests/CatalogueVisit.cs 和 Verification/CatalogueVisit.log 记录四台电脑的独立播放器自动测试。

## 1.13　马蹄印与阅览电脑

阁楼北环廊的未寄信使用新的马蹄火漆和细线折边。L03.jpg 是信封正面贴图，原始火漆图案位于 BindingSource/Wax.png。信件依然按 Y 阅读。

面向书库的电脑并靠近时，视野自动收窄。后退或转头可恢复。用 ← → 选书，按 Y 阅读，按 B 回到选中的封面。三台办公舱电脑和马蹄桌电脑共用九张 BOOK_0x_screen.jpg。装帧与终端画面均由 BindingSource/Finish.swift 输出。

Verification/StationeryVisit.log 记录独立播放器的四台电脑、阁楼信件和画廊九本书交互测试。LensVisit.log 记录沿固定视线改变测试相机距离后的视角变化。letter-detail.png 为测试时拉近的特写，正常游玩距离见 L03-shelf.png。silver.png 为电脑自动放大的实际画面。

## 1.12　画廊装帧

九本画廊藏书使用九枚不同的马主题徽记。阁楼的蓝布习字簿和夹有借书条的酒红色册子沿用同一套设计。书封、书脊均保留慧骃原字形，翻译在阅读时出现。书架上可交互的九本书有相应的书脊，其他背景书保留原模型。

按 Y 阅读，左边可拖动精装书，右边是当前页的译文。按 C 切换封面和内页，左右键翻页，B 返回。查看封面不会自动把该书算作已读。

运行中的装帧取自 Assets/StreamingAssets/Bindings。书架和阅读界面共用每一本的封面及书脊贴图。要在 Mac 上重新生成贴图，在工程根目录运行 swift BindingSource/Finish.swift。图案源文件是 BindingSource/Equine.png，慧骃字形来自 HouySigns.json，书名和底色在 Assets/StreamingAssets/ReadingRoom/books.json。原来的 Bindings.swift 供原版书页、终端与旧图生成使用。

独立播放器专项检查见 Tests/BindingsVisit.cs 与 Verification/BindingsVisit.log。脚本沿楼梯和环廊行走，再直接加载画廊、定位九个书位，通过游戏的阅读和按键处理逻辑核对封面、内页、翻页与退出。没有用实体按键逐一测试每本书。

## 1.10　主人马的阁楼

从书库南侧沿弯梯上到圆塔。过东桥找蓝布习字簿，过西桥找夹着两张借书条的书，沿环廊到北侧找一封信。走到书柜前按 Y 阅读，按 A 合上或 B 返回。三份材料随时可读，顺序自由。打开 Tab 后按一次左键可回看「阁楼手记」。这些私人材料不加入案件，不影响结局。旧存档首次进入时手记为空。

马蹄桌上的银色球形电脑与三台办公舱电脑都能翻选九本书。看向屏幕按左右键切换，Y 阅读，B 返回。书页依旧用左右键翻动。

Verification/LoftVisit.log 记录独立测试进程从南侧入口沿弯梯走到东桥，经北环廊走至西桥的结果。三处以自动对准、调用交互的方式验证，另核对存盘回读和笔记。Verification/TerminalInput.log 记录四台电脑的目录遍历与银色电脑的按键检查。此前的剧情路线及按键记录来自 1.9。

## 本版交互调整

- 主厅、走廊和电梯共用方向键。看向目录终端时，左右键用于浏览，后退即可离开。对话和书页打开时暂停移动。

- Y-07 递纸与 Y-09 指路等动作期间取消磨砂条、地点标题和动作复述。指路动作结束才出现下一步提示。审议决定与署名档案保留完整文字。
- 查看回执时只提取原件上的慧骃文字、横线和印章，改为纯白。场景中写字柜上的原件仍保留物理纸张。
- 东侧通行牌、窗口铭牌、走廊告示和工位沿用工程里的慧骃笔画。读通行牌和向管理者出示徽章各自独立。通行牌的三种译文分别为“凭证通行”“可以通行”和“通行暂停”。
- 独立测试进程收到键盘输入后，四个方向均产生对应位移，行走时按 A 的位移为零。X 开始交谈，A 进入话题，上下键切换选项，B 返回。随后直接加载画廊并预设通行许可，点击牌子、按 E 或 X 均未打开译文，按 Y 才打开。见 Verification/SignInput.log 和 gate-locked、gate-read 两张画面。

## 五步设计与实现

下表的数字对应总剧情稿。走廊专项稿中的空间、档案、角色、书画和四个环境事件，另按下方探索顺序拆分。

| 步骤 | 对应参考文本 | 玩家要做的事 | 实现和验收要点 |
| --- | --- | --- | --- |
| 1　进入大厅 | 01–05、12、14 | 自由观察，靠近主人马，选择四个话题中的任意一个或直接告辞 | 不放强制开场长文。再谈话才触发第一案。对白可退出，返回房间不会重置调查 |
| 2　为自己申辩 | 06、13 | 第一次穿过主廊就可取证，也可听完初步意见再折返 | 先用维修册证明旧故障，再用重量清单说明 460 公斤低于 800 公斤。错交可重试或离席。复核后发放使者徽章和 E05 |
| 3　记录别人的案件 | 07、11、15 | 询问管理者，决定要不要追随 Y-07 的手势，选择提交哪些材料和哪种意见 | E07 是唯一必需的第二案证据。图画、规定、调配和回执均可选。签名前可撤下补充材料，签后冻结清单、意见、结果和签名 |
| 4　回到审议席 | 08–09、14 | 读自己的旧档、回应质询、出示对照材料，或中止后补查 | 处罚、辩护、保留意见各有独立问题和三种回应。只有曾提交回执的辩护者才可明确说“我在原案里交过”。新证据只能改变这次答辩 |
| 5　让空间回应选择 | 10–11、15–18 | 在书架、画作、清洁装置和写字柜间主动探索，完成结尾行动 | 保留原建筑、天气、四场景、电梯、九本双语书和七块可交互画牌。新增界面用原镜头的磨砂模糊和纯白字。手势时保持完整视野，只叠加必要的白字操作提示，书画保留实物和原作 |

### 三个收尾动作

- **成为例外**　收下居民徽章，乘电梯回画廊，看西廊的 Y-09。第二案处理结果仍然有效。
- **提出异议**　再看圆桌上的制度复核提案。提案已收件，个人居留资格仍待审议。
- **主动离开**　归还徽章，乘电梯、穿过画廊和珠帘，走向穹顶大厅南端，再确认离开。

三条路线都以“谁被包含在‘我们’之中？”结束。没有善恶分、隐藏评分或标准答案。

## 调查路线与材料

珠帘和电梯分别在主廊的南北两端。以下坐标采用场景各自的 X、Z 轴。由电梯往珠帘走时，西廊在右侧。

| 地点 | 交互 | 条件或后果 |
| --- | --- | --- |
| 穹顶大厅珠帘右侧 | 主人马、附近铭文 | 开场和第三案通知。另一端是离开路线的出口 |
| 画廊南端公示架，约 1.27、4.93 | E01 初步报告 / E07 离岗记录 | 共用一个架子，按案件替换。E01 可跳过，E07 可单独支撑结案 |
| 主廊橄榄色西装马，约 −0.88、9.50 | 主人马 | 第一案后接受记录员邀请 |
| 主廊靠珠帘的扶手椅，约 1.24、19.99 | E02 维修登记册 | 第一案必需，6 月 12 日已出现磨损 |
| 主廊靠马蹄桌的扶手椅，约 1.24、23.38 | E03 货物重量清单 | 第一案必需，不能代替维修记录 |
| 西廊书架与拱柱交界的地面，约 −8.18、19.84 | E04 破损的传动齿轮 | 可选补证 |
| 圆桌南侧，约 0、−4.94 | E05 复核报告、Y-07 和 E06 图画 | 第二次位于侧方记录席。先看向 Y-07 交谈，想回到记录席时退一步，面向桌面 |
| 第四、六册书 | E08 劳动规定、E11 审议准则 | 翻到第二页解锁。书库电脑也可阅读。第八册只提供观察记录 |
| 写字柜旁，约 −2.06、22.14 | Y-09、清洁装置 | 出示图画后，他会指向扶手椅上的白色登记册。仍需亲自翻阅 |
| 西廊写字柜旁的扶手椅，约 −6.16、22.78 | E09 调配登记 | 读到 Y-12 调离后可向登记员追问 |
| 写字柜东侧，约 −1.22、24.76 | 绿衣灰马登记员 | 询问原始申请只会得到方向提示 |
| 写字柜前踏垫，约 −3.44、22.14 | E10 申请回执 | 站上踏垫抬头看纸。可在第三案补查。只有 E05、E10 齐备才开放完整对照 |
| 议事厅桌面 | Y-07-D 署名档案、制度复核提案 | 交案前核对材料，长按“签署并提交”。居留审议回显保存的原文 |
| 西廊深处，约 −9.86、22.88 | Y-07 的工具车 | 受罚后工位空置。辩护后本人在工位等候复查。保留意见后可见临时调度牌 |
| 东侧通行牌，约 15.15、32.16 | 阅读当前通行状态 | 两面均为慧骃文字。准星朝向牌子，按 Y 查看中文。靠近、点击和撞到挡杆时都不会出现译文 |
| 东侧短廊，约 16.20、32.12 | 管理者与通行杆 | 获徽章后可主动出示。居留审议开庭时暂停通行，沿东侧外环绕开。西廊回执不受影响 |

## 走廊专项稿的分步任务

| 步骤 | 对应章节 | 实现 | 可复核的结果 |
| --- | --- | --- | --- |
| 1　区分路线 | 一、二 | 保留建筑平面、灯光和画作。主廊提供公共材料，西廊留下个人经历，东侧短廊体现身份差别 | 跳过支线仍可走完三案。禁止通行时可经东外环绕行 |
| 2　拆开两项指控 | 三 | 分开放置维修册和重量清单，加入可选零件，按案号筛选材料 | 先交重量清单能收到针对性追问。维修与重量均核实后才发徽章 |
| 3　把图画交给另一个人看 | 四 A–D | 议事厅可接纸。西廊 Y-09 停下清洁、转身、低头、指向写字柜旁的白色登记册 | 选择“沿着手指看去”会转动视线。玩家仍需走过去，按 Y 查看 Y-12 调离记录 |
| 4　向登记员追问 | 四 E–F | 看过登记册才出现调离追问。申请、异议和归档位置可分别询问 | 谈话只提供线索。到踏垫抬头查验 V-024 后才记录三次被拒和缺少复核渠道 |
| 5　让读物影响发言 | 五、六、七 | 保留九本双语读物和七块画牌，保留写字柜标识、登记员处的劳动区告示及设备说明 | 第四、第六册共用 E08、E11。翻到第二页才记入笔记。重复阅读不重复收录 |
| 6　回访原来的位置 | 八 | 接近时 Y-09 给过路马让道。东侧劳动者被管理者劝回。第二案改变工位。第三案暂停使者的通行权 | 临时门禁仅限制东侧短廊。工位看第二案结果，通行牌看当前身份，两者分别更新 |
| 7　保留选择的后果 | 九、十 | 记录图画、展示、询问、调配登记、回执、书画、意见、工位及权限。签名时留存提交清单 | 第三案可以回去补查。已签的原案不被补交材料改写，调查笔记可回看署名原件 |

## 实现位置

| 文件 | 可修改的内容 |
| --- | --- |
| Assets/StreamingAssets/Story/visitor.json | 143 个节点、15 个任务阶段、11 件证据、2 份居留文书、3 份阁楼手记、三组意见与结果。每个节点的 choices 按顺序列出 label、to、when 和 act |
| Assets/StreamingAssets/Story/places.json | 23 个剧情交互目标的场景、坐标、距离和提示。登记员的交谈位置随角色朝向调整 |
| Assets/StreamingAssets/ReadingRoom/books.json、paintings.json | 沿用原书画文本、封面标识、双语页及图注 |
| Assets/Story/VisitorStory.cs | 纯 C# 规则、条件、证据、签名快照、第三案分支和重选结局 |
| Assets/Story/VisitorSession.cs | 房间衔接、输入分配与存档。剧情文件为 persistentDataPath 下的 visitor-v1.json，备份后缀为 .bak。旧书画进度另存 |
| Assets/Story/VisitorWorld.cs | 场景摆放、视线、站位、角色网格动作和新增碰撞范围 |
| Assets/Story/CorridorEvents.cs、CorridorRules.cs | 清洁、让路、读画、指向、工位、门禁及场景内铭牌 |
| Assets/Story/VisitorInterface.cs、VisitorSound.cs | 白字对话、档案、字幕、方向提示、纸页、落笔、徽章与清洁装置音效 |
| Assets/ReadingRoom 下的 GalleryReader、BookLayout、ReadingFocus、ReceiptView | 共用阅读镜头、笔记、收集和输入。旧回执编号同步更新 |
| Assets/Scripts 下的 LibraryWalker、GalleryEntry、GalleryEntryUI | 行走碰撞、交互优先级，防止旧公示与剧情同时响应 |
| Assets/Editor/GalleryOpeningAuthor.cs、Assets/Scenes/照片拱廊.unity | 将公示对象的旧名称 Y-17 更正为 Y-07，原场景其余结构保留 |
| Tests/Routes.cs、Tests/run.sh、Tests/Walk.py | 剧情组合、存档重载、极简路线和导航网格检查 |

例如，`when` 中的 `E10` 表示已经看过回执，`+E10` 表示回执已放进当前材料清单，`signed:E10` 只读取签署时的清单。感叹号表示取反，空格连接多个同时满足的条件。普通 `to` 指向下一段对白，以 @ 开头的值由规则层打开证据选择、原件或对应分支。改文案时请保留稳定的 id。

## 验收记录与范围

| 指定路径 | 已通过的逻辑检查 |
| --- | --- |
| 官方记录 → 处罚 → 留下 | 第二案只提交 E07 也能签名，结尾保留限制结果 |
| 调配与回执 → 辩护 → 平等复核 | E09、E10 可提交，旧案中的回执可被引用，提案进入档案 |
| 保留意见 → 离开 | 委员会独立采取临时限制，归还徽章后开放出口 |
| 第三案才拿到 E10 | 可对照 E05，签名原文和旧案提交清单保持不变 |
| 第一案错交 | 错交重量清单有专门回应，其他材料可重试，返回调查和重载后均可继续 |

### 1.21 播放器回归

在 Apple Silicon 上以 Unity 6000.6.6f1、Metal、1440 × 900 运行独立测试版。记录在 Verification/Review121。测试版在隔离目录读取 1.20 的剧情样本和阅读样本，核对签名、回执对照和书目，写入新目录后重新读档，旧样本文件的 SHA-256 保持一致。随后清空测试剧情，重新走三案。正式版未包含探针。

| 文件 | 检查范围 |
| --- | --- |
| Player.log | 13 段实际移动、26 次定位交互、珠帘双向通行、电梯双向直达、长按和取消、三次直接重选。另有 9 次脚本切换房间 |
| 03-seat.png、06-sign.png、11-farewell.png | Y-07 与席牌、签署前的卷宗、交还徽章后的告别 |
| Routes.log、Walk.log | 剧情规则组合、地图可达性 |

脚本调用游戏的选择和计时函数，分别模拟按住、提前松开和移出按钮。没有用实体键鼠逐步走完全部分支。构建时分别编译运行时和含编辑器代码的程序集，没有在 Unity 编辑器中重新导入、烘焙或从零构建场景。

### 早期版本的 Mac 播放器实测

在 Unity 6000.6.6f1 的独立测试进程中使用 Metal，画面为 1440 × 900。测试程序将剧情写入单独的测试存档。先错交重量清单再纠正，随后取得图画和回执，为 Y-07 辩护并签名。从磁盘重新读取后，核对递交材料、签名原文、展示图画和登记员状态。第三案回读旧案，检查门禁、工具车和笔记，依次触发平等复核、留下、离开三个结局。三个结局共用同一份辩护记录。

| 记录 | 如何阅读 |
| --- | --- |
| Verification/PlayerRoute.log | 12 段 WalkTowards 使用实际移动与碰撞逻辑。28 条 focus 为定位后调用交互检查，包含重复交互。direct load 为脚本直接切换房间 |
| Verification/Transit.log | 播放器日志摘录。珠帘双向穿过，电梯实际登梯和到站各两次。每程在轿厢可操作后调用 Skip |
| Verification 下的 52 张 PNG | 由测试进程直接截取。02-choices 查看第一案选材，03-paper 看递纸，04-read、04-point、04-board 看引导，05-slip 看回执，06-sign、07-signed、08-notebook 对照签名前后，08-hold 看通行暂停 |
| Tests/PlayerProbe.cs | 1.21 已改为测试电梯直达与新签署流程。脚本在 Assets 之外。仅测试版连接初始化、独立存档和分场景协程，正式试玩包无此测试入口 |

### 逻辑与地面检查

在工程根目录执行 `bash Tests/run.sh` 与 `python3 Tests/Walk.py` 可分别复查下列两类结果。前者使用 Unity 自带的 .NET 8，路径可用 UNITY_DOTNET 指定。

- **规则测试**　108 组组合涵盖 3 种记录意见、3 个结局、4 种回执取得或提交时机、3 种回答。连同最短路线、撤件、身份、让道与工位共 12,143 次断言。另行运行 2,187 种组合，覆盖四种可选材料各自未读、只读和已附的 81 种情况与三种意见、三种常规答辩、三个结局。见 Verification/Review121/Routes.log。
- **静态地图**　从原始地面网格、部分场景碰撞和通行杆范围推算，24 个剧情目标及 17 个接近位置可达。见 Verification/Review121/Walk.log。
- **编译与封装**　运行时和含编辑器工具的 C# 分别编译通过。旧编辑器工具有 54 条警告。解压后通过本地签名验证，发行程序集、剧情数据与打包前一致。

**未覆盖**　自动化中多处直接设置站位、选择对白或加载房间。没有使用实体键鼠逐步走完全部分支，也没有完整等待每段电梯行程。当前环境中的 Unity 编辑器未能建立本地通信，未验证编辑器导入、Play 或从零构建。其他屏幕比例、音量平衡、长时间游玩仍需人工检查。

**美术状态**　主人马使用格纹侦探马 V2，登记员、过路马和通道管理者共用 Silver 网格，各有不同配色。圆桌角色保留各自的礼服。Y-07 与 Y-09 使用原有耶胡网格。动作由程序调整姿势，没有独立骨骼或配音。工具车、徽章、纸张等为简模。齿轮包含缺齿与键槽，吸尘器采用场内的筒式模型。画面中的 trial version 为原播放器标识。原版说明保存在 GalleryBooks-Original.md 与 GalleryBooks-Original-Checks.txt。
