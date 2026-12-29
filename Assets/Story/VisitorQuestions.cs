// Side conversations never call Choose, Collect or the save callback.
using System;

public static class VisitorQuestions
{
    public static bool CanAsk(string who)=>who=="慧骃屋主"||who=="登记员"||who=="港口管理者"||
        who=="劳动管理者"||who=="议事主持者"||who=="反对居留的律师";

    public static string Suggest(VisitorStory v){
        switch(v.Who){
            case "慧骃屋主":return "您也把我当作耶胡吗？";
            case "登记员":return v.Has("E10")?"Y-07 申请过几次探视？":"调配登记册在哪里？";
            case "劳动管理者":return "通道出了险情，谁该负责？";
            case "港口管理者":return "你们称过货物吗？";
            case "反对居留的律师":return "当时我签了什么？";
            default:return v.S.currentChapter>=2?"第十四席是做什么的？":"我该怎么申辩？";
        }
    }
    public static string Voice(string who){
        switch(who){
            case "慧骃屋主":return "您若愿意，我们就从这里谈起。您在这间书库里看到了什么？";
            case "登记员":return "我只管调配和申请。您想查的是哪个编号？";
            case "劳动管理者":return "我负责工作区域的秩序。您是问通道上的事，还是通行资格？";
            case "港口管理者":return "我能查到的是设备的维修和卸货时的重量。您想核对哪一项？";
            case "反对居留的律师":return "我想听您再说一遍，当初签署那份记录时，您依据的是什么？";
            default:return "请告诉我，您希望委员会重新核对哪一项事实？";
        }
    }
    // An opinion about staying is not a ruling. Only describe decisions already made.
    static string Stay(VisitorStory v){
        if(v.S.hasResidentBadge)return "您的居民徽章已经发放。";
        if(v.BadgeReturned)return "您已经交回了徽章。我记得那是您自己的决定。";
        if(v.S.endingType==VisitorStory.Endings[1])return "您的建议已经记下了。委员会还没有作出决定。";
        switch(v.Who){
            case "慧骃屋主":
                if(v.S.currentChapter==3)return "我倒希望您留下。只是我能请您来家里住，却做不了主，让您在这里有一个自己的家。";
                if(v.S.firstCaseResolved)return "我希望您留下。上回您指出我们错了，我才发觉，有些事我已经太久没问过为什么了。";
                return "我还以为您愿意一直住在我家。您说的留下，是想在这里也有个自己的家吗？";
            case "港口管理者":
                return v.S.firstCaseResolved||v.Submitted("E03")?"要是还有谁拿超载的事为难您，请他来找我。那张清单我亲自核对过。":"先把这批货称清楚。连设备为什么停下都还没弄明白，我凭什么说您不能留下？";
            case "登记员":return "您听到的原话是访期快到了，还是申请被驳回了？这两件事，我可得分开记。";
            case "劳动管理者":return "我不反对您留下。我倒想知道，明天通道上缺个替班的，您肯来搭把手吗？";
            case "议事主持者":return v.S.residencyReviewStarted?"刚才您听到的是反对意见。您还没说完，我们也还没作决定。":"今天并没有审议您的居留资格。您是从哪一句听出我们要您走的？";
            case "反对居留的律师":
                switch(v.S.verdict){
                    case 0:return "您希望我们先听懂您的理由。您签字支持限制 Y-07 的行动时，有把握自己也听懂了他吗？";
                    case 1:return "我记得您替 Y-07 说过的话。那天替他清扫的几位，您又替他们想过多少？";
                    case 2:return "那天您保留了意见，委员会还是限制了他的行动。若您留下，下次还肯把决定交给别的席位吗？";
                }
                break;
        }
        return "您的居留申请还没有结论。";
    }
    // The previous subject belongs to this conversation only, never the next speaker.
    public static string Answer(VisitorStory v,string input,ref string subject){
        string who=v.Who;
        if(!CanAsk(who))return "";
        var q=input.ToUpperInvariant().Replace(" ","").Replace("-","").Replace("０","0").Replace("７","7");
        bool Has(params string[] words)=>Array.Exists(words,w=>q.Contains(w));
        bool follow=Has("为什么","为啥","为何","然后呢","后来呢","怎么会","那呢","所以呢","怎么办","凭什么","谁决定","谁写","谁填","哪儿","还有呢");
        string prior=subject;subject="";
        bool clerk=who=="登记员",labor=who=="劳动管理者",host=who=="慧骃屋主";
        if(Has("你是谁","您的名字","你是做什么","你好","您好"))return "您好，格列佛先生。我是"+who+"。"+Voice(who);
        if(host&&Has("杯具","杯子","水杯","倒水","添水","水房","银踏板","蹄形踏板")){
            if(Has("耶胡渴","谁给耶胡","耶胡喝"))return "水房里就有水。您是问，值班的耶胡忙起来，什么时候有空喝上一口？";
            return "您瞧，托盘边这块银踏板，用前蹄一踩，水房就会落下一颗银珠。值班的耶胡看一眼珠子落在哪一格，就知道该去哪一桌倒水了。";
        }
        if(Has("沙漏","白沙","沙子","珍珠"))return host?"您看漏口。里面的微粒珍珠要筛上十七遍。若有两粒能并肩挤过去，这一刻钟就短了。":"屋主比我更熟悉书库里的计时器，您可以向他讨教。";
        if(Has("地球仪","英格兰","祖国","地图"))return host?"您在找英格兰？请把您来时的航线指给我看。这幅图上，连您上岸的浅滩都有名字。":"您可以去穹顶书库，转一转书架上的地球仪。";
        if(Has("哪里","哪儿","什么地方")&&Has("这里","这是","我在"))return "您在慧骃国。"+(host?"这里是我的书库。穿过珠帘，便是画廊。":Voice(who));
        if(Has("我也是","我是耶胡","把我当","像耶胡","我算","我到底","我和耶胡","我跟耶胡"))
            return host?"我起初确实这么想。可若另一位耶胡也这样问我，我能听懂吗？":"您的身份是外来访客。您问的是登记时填的身份，还是我们如何看待您？";
        if(host&&Has("想念我","想我吗","舍得我","舍不得我","喜欢我","喜欢您","在意我"))
            return v.S.currentChapter>=2?"您不在的时候，我读到有趣的地方，总想着等您回来，听听您会怎么说。":"我还想听听您说海那边的事。您刚来，怎么就谈起分别了？";
        if(host&&Has("想念","思念","惦记")&&Has("耶胡","同伴"))return "我知道它们会找水，也会找个暖和的地方。至于为什么偏偏要找到那一位……我还真没仔细想过。";
        if(who=="反对居留的律师"&&Has("怎么选","怎么做都","无论","反正都"))return "这倒问住我了。我若想不出哪一种回答能让我改主意，又何必请您来答辩？";
        if(Has("居留","留下","我能留","留在这里","留在这儿","定居","住在","不让我留")&&!Has("留下的记录","留下的证据","留下的材料"))return Stay(v);
        if(who=="反对居留的律师"&&v.S.verdict>=0){
            if(Has("回执","申请","探视")&&v.Has("E10")){
                if(v.S.signedExhibits.Contains("E10"))return "回执确实附在原件里。这一点我承认。三次都被驳回，当时您认为他还有什么路可走？";
                int found=v.S.foundIn[v.S.collectedEvidence.IndexOf("E10")];
                return found>=3?"签字以后，您才找到这张回执。如今读过了，您还会写下同样的意见吗？":"您当时读过这张回执，却没有把它附上。我想听听您的理由。";
            }
            if(Has("凭什么","为什么","反对","野蛮","冷漠","感性","质疑","不理性"))return Stay(v);
        }
        if(Has("通行","东廊","东侧","过去吗","徽章"))return v.CanPass?"您的通行资格已经核准，请进。":v.S.eastAccess=="suspended"?v.Nodes["hold"].text:v.S.hasEnvoyBadge?"请向东侧的劳动管理者出示使者徽章。":"通行资格要经过核验。您可以先去问问屋主。";
        if(Has("去哪里","怎么走","电梯","议事厅在哪","怎么去"))return "沿画廊的主廊走到尽头。那部电梯通向议事厅。";
        if(Has("十四席","14席","XIV","记录席","桌子中央","桌上","桌面"))return v.S.residencyReviewStarted?
            "今天第十四席空着。上次您在那里记录，这一次，您站在 Y-07 当时站过的地方。":"那是记录席。站在圆桌中央的那一位，能看清记录席上每一个动作。";
        if(v.S.verdict>=0&&Has("签","上次","意见","判了","结果","处罚","最后","裁决"))
            return "原件上，您的意见是「"+v.Data.opinions[v.S.verdict]+"」。"+v.S.secondCaseOutcome+
                (v.Has("E10")?(v.S.signedExhibits.Contains("E10")?"探视回执也在原卷里。":"当时的卷宗里没有那张探视回执。"):"");
        if(v.Has("E05")&&Has("我可以","我能","我的","我却")&&Has("申诉","复核","复审","重审","上诉","申辩"))
            return "您当时得以补交材料，原认定也撤销了。"+(v.Has("E10")?"可 Y-07 的回执上，连请求复核的去处都没有。":"那是港口事故的复核程序。");
        if(Has("重量","多重","称过","称重","超载","超重","公斤","超负荷")||follow&&prior=="weight"){
            subject="weight";
            if(v.Has("E03"))return "额定八百公斤，实卸四百六十公斤。单看这份清单，超载的说法站不住。";
            return v.PortFiles?"请找出卸货时的重量清单。没有过磅的数字，我不能把推测当成定论。":"您说的是港口的货物吗？这得看卸货时的称重记录。";
        }
        if(Has("维修","齿轮","报修","停用","故障","磨损","港口","设备","事故","申辩")||follow&&prior=="repair"){
            subject="repair";
            if(v.Has("E02"))return "六月十二日就报了磨损，十四日建议停用。十八日又在卸货，零件却还没换。";
            return v.PortFiles?"请把维修登记册和重量清单带来。先看报修是哪天，再看那批货究竟有多重。":"港口的设备由港口管理者经手。您想核对哪一笔记录？";
        }
        if(v.IsLabor||v.S.currentChapter>=2){
            if(labor&&Has("替班","换班","轮班","接替"))return "先让我看看谁能接手那一段。只要车经过时路上有照应，我愿意同您商量探视的时间。";
            if(labor&&Has("只是想见","只是想找","只是想去看"))return "我知道。可那辆车停下来的时候，站在车前的耶胡也有自己的朋友。";
            if(clerk&&v.Has("E10")&&Has("听懂了吗","听明白了吗","他懂了吗"))return "我原以为他听懂了。可是第二天，他又来了。";
            bool appeal=Has("申诉","申述","复核","复审","重审","上诉","向谁","不服","救济","别的办法","其他办法","其他途径");
            bool visits=Has("申请","探视","回执","看望","见他","去看","几次","拒绝","驳回","没批","不批","不让","批准","手势","想见","代录","同意");
            if(appeal||visits||follow&&prior=="visit"){
                subject="visit";
                if(!v.Has("E10"))return clerk?"您可以先核对写字柜前的回执。站到踏垫上，抬头看。":"探视申请由西廊的登记员经手。请先核对原件。";
                if(appeal)return clerk?"没有下一处。您看末尾那一栏，写的是「未设置」。他再到这里来，我也只能再替他填一遍同样的表。":"回执上写着「复核渠道未设置」。他可以再申请，却无处要求重审。";
                if(Has("看谁","找谁","见谁","对象","探视谁"))return "Y-12。回执上写着，他想确认同伴被调走以后过得好不好。";
                if(Has("几次","多少次","几回","几遍","多少回","次数","三次"))return clerk?"三次。Y-07 每次都用手势，我替他填表。三次都是同一个答复，不予批准。":"三次。Y-07 用手势表达，登记员代录。回执上的决定是不予批准。";
                if(Has("手势","代录","谁写","谁填","怎么申请","如何申请","怎么说","不会说"))return clerk?"他指着 Y-12 的编号，一遍又一遍。我替他写的是「确认被调离劳动者的状况」。":"Y-07 用手势表达，由登记员替他填表。";
                if(Has("为何","为什么","为啥","凭什么","不让","不批","不同意","不批准","拒绝","驳回","理由","谁决定","必要")||follow&&prior=="visit")
                    return clerk?"表上问的是「是否为劳动所必需」。他只是想知道 Y-12 过得好不好。您说，我该在哪一格打勾？":"审核的依据是劳动是否需要这次探视。想知道同伴是否安好，在表上不算必要。";
                return "Y-07 想确认 Y-12 的状况。他申请了三次探视，回执写着「不予批准」。";
            }
            if(Has("调配","调走","调离","调去","Y12","同伴","去哪","去了哪","朋友","伙伴","调到")||follow&&prior=="transfer"){
                subject="transfer";
                if(!v.Has("E09"))return "调配登记册放在西廊写字柜旁的条纹扶手椅上。请先翻到这一页。";
                return clerk&&Has("为什么","为何","原因")?"别处缺少劳动者，我就把 Y-12 调了过去。登记册上没有写他哪天回来。":"Y-12 从西侧画廊调走了。登记册没写调到哪儿，也没有写归期。";
            }
            if(Has("受伤","伤亡","撞","伤到","险情","负责","责任","通道","规则","条例","前科","表现","记录好吗")){
                if(v.Has("E08")&&Has("责任","负责","条例","谁"))return "第七条要求劳动者不得擅自离岗。第八条也写着，保障通道畅通是管理者的职责。";
                if(!v.Has("E07")&&!labor)return "珠帘旁有一份离岗公示。请先核对上面的记录。";
                return labor?"没有造成伤亡。不过若运载车晚停一步呢？我得保证明天这条路也能走。":"运输通道发生了险情，未造成伤亡。Y-07 先前的劳动记录一直良好。";
            }
            if(Has("离岗","离开","逃走","Y07","画的","纸上","动机","犯了","处罚","证据")){
                if(v.Has("E10"))return "他想确认 Y-12 的状况，这件事写在申请里。至于离开岗位的那一刻他在想什么，您看过他的手势吗？";
                return labor?v.Nodes["risk"].text:"您可以看看他在圆桌中央比划什么，再去西廊问问和他一起清扫的耶胡。";
            }
        }
        if(Has("公平","公正","理性","平等","权利","资格","凭什么","判断","歧视","标准","说话","发言","区别"))
            return host?v.Nodes["why"].text:clerk?"您问我这样公不公平？这张表上没有那一栏。":labor?"我先得让通道畅通。可您问谁来听他的理由，我得想一想。":
                v.Has("E11")?"准则允许成员和获得授权的访客补交证据。劳动事务另有规定。您认为，两种规定应该一样吗？":"如果换您站到圆桌中央，您希望记录席记下什么？";
        if(Has("耶胡","工作","劳动者","做什么"))return v.Nodes["workers"].text;
        if(Has("书库","楼上","阁楼","借书","书架","建筑"))return host?v.Nodes["architecture"].text:"穹顶书库的南侧有弯梯，可以通到阁楼。";
        if(Has("谢谢","再见","多谢"))return "不必客气，格列佛先生。";
        return Voice(who);
    }
}
