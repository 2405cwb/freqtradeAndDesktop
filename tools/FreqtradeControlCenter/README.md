# Freqtrade 中文桌面控制台

这是一个 Avalonia/.NET 桌面端控制台，用来代替手动输入 Docker 命令。

## 运行

在项目根目录执行：

```powershell
dotnet run --project tools\FreqtradeControlCenter
```

## 功能

- 启动、停止、重启 Freqtrade
- 打开 Web UI
- 查看 Docker 状态和日志
- 修改常用配置
- 在下拉框中选择当前策略
- 复制当前策略并新建一个命名策略副本
- 删除不再使用的策略
- 将选中的策略设置为机器人运行策略
- 修改当前选中策略的常用参数
- 下载历史数据
- 运行回测并导出交易
- 回测输出实时显示
- 回测完成后自动追加中文摘要
- 策略参数支持恢复默认值
- AI 设置页支持 DeepSeek、Kimi、OpenRouter 和自定义 OpenAI 兼容接口
- 回测后可弹出 AI 分析对话框，显示发送问题和 AI 回复
- 交易所/币安配置页支持填写 API Key、Secret、交易模式、WebSocket 和黑名单
- 常见术语有鼠标悬浮说明

保存配置或策略后，建议运行一次回测，再决定是否重启机器人。

## 策略管理建议

策略文件放在：

```text
user_data/strategies/
```

新建策略时建议使用英文类名，例如 `MyRsiStrategy`。

新建策略的逻辑是：

1. 先在下拉框选择一个已有策略。
2. 输入一个新的英文策略名。
3. 点击“复制当前策略并新建”。
4. 程序会复制当前策略文件，并把策略类名改成新名字。
5. 之后你可以单独调整这个新策略的参数并回测，不会影响原策略。

删除策略有保护规则：

1. 最后一个策略不能删除。
2. 机器人正在运行的策略不能直接删除。
3. 如果要删除正在运行的策略，先把另一个策略设为机器人运行策略，再删除。

回测结果文件保存在：

```text
user_data/backtest_results/
```

AI 设置保存在：

```text
user_data/ai_settings.local.json
```

不要把 API Key 发给别人。币安 API Key/Secret 不会发送给 AI，只会保存在本地配置里。
