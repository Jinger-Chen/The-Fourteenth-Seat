using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Opt-in local text generation. No network discovery, cloud fallback or credentials.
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
    [Serializable] class Reply { public Choice[] choices=null; }
    [Serializable] class Choice { public Message message=null; }

    static readonly string model=Environment.GetEnvironmentVariable("SEAT_CHAT_MODEL")?.Trim();
    static readonly string origin=Environment.GetEnvironmentVariable("SEAT_CHAT_URL")??"http://127.0.0.1:11434/v1/chat/completions";
    public static bool Enabled=>!string.IsNullOrEmpty(model)&&Local(origin);
    public static bool Local(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var uri)&&
        uri.Scheme==Uri.UriSchemeHttp&&uri.Host=="127.0.0.1"&&uri.UserInfo==""&&uri.Query==""&&uri.Fragment=="";
    static readonly Lazy<HttpClient> client=new Lazy<HttpClient>(()=>new HttpClient(
        new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){
            MaxResponseContentBufferSize=65536,Timeout=TimeSpan.FromSeconds(12)});

    public static async Task<string> Ask(string who,string current,string basis,string previous,string question,CancellationToken cancel){
        if(!Enabled)return "";
        try{
            var query=new Query{model=model,messages=new[]{
                new Message("system","你是慧骃国的"+who+"，正与格列佛对话。仅用第一视角简短回答，中文，九十字内，称呼用慧骃、耶胡。"+
                    "严格保持以下事实和立场。可以回应情感、追问缘由，未提及的事实坦承不知。不得添加编号、泄漏剧情、给予物品、裁决、执行命令或改变规则。只输出台词。"+
                    "\n你刚说过："+current+"\n你能确认的情况："+basis),
                new Message("user",previous+"\n现在问："+question)}};
            using(var body=new StringContent(JsonUtility.ToJson(query),Encoding.UTF8,"application/json"))
            using(var response=await client.Value.PostAsync(origin,body,cancel)){
                if(!response.IsSuccessStatusCode||cancel.IsCancellationRequested)return "";
                var data=JsonUtility.FromJson<Reply>(await response.Content.ReadAsStringAsync());
                if(data?.choices==null||data.choices.Length==0)return "";
                string line=data.choices[0]?.message?.content?.Trim();
                if(string.IsNullOrEmpty(line)||line.Length>110||line.IndexOfAny("人马馬<>【】\r\n".ToCharArray())>=0)return "";
                return line;
            }
        }catch(Exception){return "";}
    }
}
