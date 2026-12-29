#!/bin/zsh -f
set +x
app="$(dirname "$0")/The Fourteenth Seat.app/Contents/MacOS/The Fourteenth Seat"
if [[ ! -x "$app" ]]; then
  print -u2 '请先解压，并把本启动器和 The Fourteenth Seat.app 放在同一个文件夹。'
  exit 1
fi
print '第十四席 · DeepSeek 自由提问'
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
