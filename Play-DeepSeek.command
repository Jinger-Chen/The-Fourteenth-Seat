#!/bin/zsh -f
set +x
app="$(dirname "$0")/The Fourteenth Seat.app/Contents/MacOS/The Fourteenth Seat"
if [[ ! -x "$app" ]]; then
  print -u2 '请先解压，并把本启动器和 The Fourteenth Seat.app 放在同一个文件夹。'
  exit 1
fi
# Unity Mono may miss the Mac's local HTTPS proxy. Read only its port
# before accepting a key. Leave exclusions and automatic profiles alone.
unset SEAT_CHAT_PROXY_PORT
port="$(/usr/sbin/scutil --proxy 2>/dev/null | /usr/bin/awk '
  $1=="HTTPSEnable" {enabled=$3}
  $1=="HTTPSProxy" {host=$3}
  $1=="HTTPSPort" {port=$3}
  ($1=="ProxyAutoConfigEnable" || $1=="ProxyAutoDiscoveryEnable") && $3==1 {skip=1}
  $1~/^[0-9]+$/ && $2==":" {
    domain=tolower($3)
    if (domain=="*" || domain=="*.com" || domain=="*.deepseek.com" ||
        domain=="deepseek.com" || domain=="api.deepseek.com" || domain==".deepseek.com") skip=1
  }
  END {if (!skip && enabled==1 && (host=="127.0.0.1" || host=="localhost") &&
           port~/^[0-9]+$/ && port>0 && port<65536) print port}
')"
print '第十四席 · DeepSeek 自由提问'
if [[ -n "$port" ]]; then
  export SEAT_CHAT_PROXY_PORT="$port"
  print '已识别 Mac 的本机 HTTPS 代理。'
fi
print '仅在提交问题时，才向 DeepSeek 发送问题、角色台词、相关案情和上一轮问答，可能产生 API 费用。'
print '密钥只用于本次游戏。想离线游玩，直接打开游戏即可。'
print -n '粘贴 DeepSeek API Key 后按回车（输入不可见，留空取消）　'
IFS= read -rs key || exit 1
print
[[ -n "$key" ]] || exit 0
if [[ "$key" == *[[:space:][:cntrl:]]* ]]; then
  print -u2 '密钥含有空格或换行，请重新复制。'
  exit 1
fi
export SEAT_CHAT_PROVIDER=deepseek
export DEEPSEEK_API_KEY="$key"
unset key
exec "$app"
