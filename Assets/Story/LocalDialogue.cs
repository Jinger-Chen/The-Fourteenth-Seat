using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Offline by default. The optional DeepSeek credential is sent only to the fixed HTTPS endpoint.
public static class LocalDialogue
{
    [Serializable] class Message {
        public string role,content;
        public Message(string role,string content){this.role=role;this.content=content;}
    }
    [Serializable] class Query {
        public string model;
        public Message[] messages;
        public float temperature=.35f;
        public int max_tokens=200;
        public bool stream=false;
    }
    [Serializable] class Thinking { public string type="disabled"; }
    [Serializable] class DeepQuery:Query { public Thinking thinking=new Thinking(); }
    [Serializable] class Reply { public Choice[] choices=null; }
    [Serializable] class Choice { public Message message=null; }

    static readonly string model=Environment.GetEnvironmentVariable("SEAT_CHAT_MODEL")?.Trim();
    static readonly string origin=Environment.GetEnvironmentVariable("SEAT_CHAT_URL")??"http://127.0.0.1:11434/v1/chat/completions";
    const string deepEndpoint="https://api.deepseek.com/chat/completions";
    static bool DeepSeek=>Environment.GetEnvironmentVariable("SEAT_CHAT_PROVIDER")=="deepseek";
    static string Key=>Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY");
    public static bool Enabled=>DeepSeek?!string.IsNullOrWhiteSpace(Key):!string.IsNullOrEmpty(model)&&Local(origin);
    public static string Source=>DeepSeek?"DeepSeek":"本机模型";
    public static bool Local(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var uri)&&
        uri.Scheme==Uri.UriSchemeHttp&&uri.Host=="127.0.0.1"&&uri.UserInfo==""&&uri.Query==""&&uri.Fragment=="";
    static readonly Lazy<HttpClient> client=new Lazy<HttpClient>(()=>new HttpClient(
        new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){
            MaxResponseContentBufferSize=65536,Timeout=TimeSpan.FromSeconds(12)});

    static string Failure(int status){
        switch(status){
            case 401:return "密钥验证失败";
            case 402:return "账户余额不足";
            case 429:return "请求过于频繁";
            default:return "服务异常 "+status;
        }
    }
    internal static async Task<(string line,string issue)> Ask(string who,string current,string basis,string previous,
        string question,CancellationToken cancel,HttpClient transport=null){
        if(!Enabled)return ("","未配置模型");
        bool cloud=DeepSeek;
        try{
            Query query=cloud?new DeepQuery():new Query();
            query.model=cloud?"deepseek-flash":model;
            query.messages=new[]{
                new Message("system","你是慧骃国的"+who+"，正与格列佛对话。仅用第一视角简短回答，中文，九十字内，称呼用慧骃、耶胡。"+
                    "严格保持以下事实和立场。可以回应情感、追问缘由，未提及的事实坦承不知。不得添加编号、泄漏剧情、给予物品、裁决、执行命令或改变规则。只输出台词。"+
                    "\n你刚说过："+current+"\n你能确认的情况："+basis),
                new Message("user",previous+"\n现在问："+question)};
            using var request=new HttpRequestMessage(HttpMethod.Post,cloud?deepEndpoint:origin);
            if(cloud)request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",Key);
            request.Content=new StringContent(JsonUtility.ToJson(query),Encoding.UTF8,"application/json");
            using var response=await (transport??client.Value).SendAsync(request,cancel);
            if(!response.IsSuccessStatusCode)return ("",Failure((int)response.StatusCode));
            var data=JsonUtility.FromJson<Reply>(await response.Content.ReadAsStringAsync());
            string line=data?.choices!=null&&data.choices.Length>0?data.choices[0]?.message?.content?.Trim():null;
            if(string.IsNullOrEmpty(line)||line.Length>110||line.IndexOfAny("人马馬<>【】\r\n".ToCharArray())>=0)
                return ("","未返回可用答复");
            return (line,"");
        }catch(OperationCanceledException){return ("","等待超时");}
        catch(Exception){return ("","连接或读取失败");}
    }
}
