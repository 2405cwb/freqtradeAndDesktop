# Freqtrade 中文量化交易控制台

这是一个基于 [Freqtrade](https://www.freqtrade.io/) 的量化交易机器人项目，并额外集成了一个中文 Avalonia 桌面端控制台。

项目目标是让不熟悉命令行和英文界面的用户，也能通过中文界面完成常用操作：

- 启动、停止、重启 Freqtrade
- 打开 Web UI
- 修改常用机器人配置
- 配置币安等交易所 API
- 下载历史行情数据
- 运行单策略回测或多策略对比，并查看中文摘要
- 检查本地已有历史数据范围，确认回测实际能用哪些数据
- 选择、新建、删除和切换策略
- 调整策略参数
- 调用 DeepSeek、Kimi、OpenRouter 等 AI 分析回测结果

重要说明：本项目用于学习和模拟交易，不保证盈利。新手必须先保持 `dry_run: true` 模拟交易，不要直接实盘。

## 当前项目状态

| 项目 | 当前配置 |
| --- | --- |
| 启动方式 | Docker Compose |
| 机器人容器名 | `freqtrade` |
| Web UI 地址 | `http://127.0.0.1:8080` |
| 默认 Web UI 用户名 | `freqtrader` |
| 默认 Web UI 密码 | `freqtrader` |
| 默认交易所 | Binance |
| 默认交易模式 | 现货 `spot` |
| 默认交易对 | `BTC/USDT`, `ETH/USDT` |
| 默认 K 线周期 | `5m` |
| 默认策略 | `SampleStrategy` |
| 默认模式 | 模拟交易 `dry_run: true` |

## 推荐使用方式：中文桌面端

在项目根目录运行：

```powershell
.\启动中文桌面控制台.ps1
```

也可以直接打开发布后的 exe：

```text
tools\FreqtradeControlCenter\bin\Release\net8.0\win-x64\publish\FreqtradeControlCenter.exe
```

如果需要重新编译桌面端：

```powershell
dotnet build tools\FreqtradeControlCenter\FreqtradeControlCenter.csproj
dotnet publish tools\FreqtradeControlCenter\FreqtradeControlCenter.csproj -c Release -r win-x64 --self-contained false
```

## 桌面端主要功能

### 运行控制

- 启动机器人
- 停止机器人
- 重启机器人
- 刷新 Docker 状态
- 打开网页控制台
- 查看日志输出

### 常用配置

- 交易对列表
- K 线周期
- 每次下单金额
- 模拟钱包金额
- 最多同时持仓数量
- Web UI 用户名和密码
- 是否开启模拟交易

### 交易所 / 币安配置

界面可以填写：

- 交易所名称
- 交易模式，现货或合约
- API Key
- API Secret
- 交易黑名单
- 是否启用 WebSocket

注意：这里填写的是交易所后台创建的 API Key，不是币安登录密码。新手建议 API 只开读取权限，确认策略稳定前不要打开真实交易权限。

### 策略管理

策略文件放在：

```text
user_data/strategies/
```

桌面端策略页按 4 步组织：

1. 选择要操作的策略
2. 复制当前策略并新建副本
3. 调整当前策略参数
4. 删除不用的策略

新建策略的逻辑不是自动生成赚钱策略，而是复制当前选中的策略文件，并把策略类名改成新名字。

例如：

1. 当前选择 `SampleStrategy`
2. 输入新策略名 `MyRsiStrategy`
3. 点击“复制当前策略并新建”
4. 程序生成 `user_data/strategies/MyRsiStrategy.py`
5. 后续可以单独调整这个策略参数，不影响 `SampleStrategy`

删除策略有保护规则：

- 最后一个策略不能删除
- 机器人正在运行的策略不能直接删除
- 如果要删除正在运行的策略，先把另一个策略设为机器人运行策略

### 回测和 AI 分析

桌面端支持：

- 下载历史数据
- 查看本地已有历史数据，包括交易对、K线周期、开始时间、结束时间和K线数量
- 运行回测
- 同时勾选多个策略做回测对比
- 回测并导出交易
- 自动解析回测输出，生成中文摘要
- 自动解析 `STRATEGY SUMMARY`，按总收益率生成中文策略排名
- 将当前策略配置、测试范围和回测结果发送给 AI 分析
- AI 分析窗口会显示发送的问题和 AI 回复

AI 设置保存在：

```text
user_data/ai_settings.local.json
```

这个文件默认不提交到 GitHub。

## 手动 Docker 命令

如果不用桌面端，也可以手动执行命令。

启动：

```powershell
docker compose up -d
```

停止：

```powershell
docker compose down
```

重启：

```powershell
docker compose restart freqtrade
```

查看状态：

```powershell
docker compose ps
```

查看日志：

```powershell
docker compose logs --tail=100
```

下载历史数据：

```powershell
docker compose run --rm freqtrade download-data --config /freqtrade/user_data/config.json --timeframes 5m --days 180
```

运行回测：

```powershell
docker compose run --rm freqtrade backtesting --config /freqtrade/user_data/config.json --strategy SampleStrategy
```

同时对比多个策略：

```powershell
docker compose run --rm freqtrade backtesting --config /freqtrade/user_data/config.json --strategy-list SampleStrategy Strategy001 Strategy002
```

导出回测交易：

```powershell
docker compose run --rm freqtrade backtesting --config /freqtrade/user_data/config.json --strategy SampleStrategy --export trades
```

## 目录说明

| 路径 | 作用 |
| --- | --- |
| `docker-compose.yml` | Docker 启动配置 |
| `user_data/config.json` | 本地机器人配置，包含交易所、交易对、Web UI 等，不提交 |
| `user_data/strategies/` | 策略文件目录 |
| `user_data/frequi_zh/` | 中文化 Web UI 静态文件 |
| `user_data/data/` | 下载的历史行情数据，不提交 |
| `user_data/backtest_results/` | 回测结果，不提交 |
| `user_data/logs/` | 运行日志，不提交 |
| `user_data/tradesv3.sqlite` | 本地交易数据库，不提交 |
| `tools/FreqtradeControlCenter/` | Avalonia 中文桌面端源码 |
| `docs/中文操作手册.md` | 更详细的新手操作文档 |

## GitHub 提交说明

本仓库会提交：

- Freqtrade 项目代码
- Docker Compose 配置
- 中文桌面端源码
- 中文 Web UI 覆盖文件
- 示例策略文件
- 中文操作文档

本仓库不会提交：

- `user_data/config.json`
- API Key / Secret
- AI Key
- 本地 SQLite 数据库
- 日志文件
- 历史行情数据
- 回测结果
- 桌面端 `bin/`、`obj/` 编译产物

## 风险提示

量化交易不等于稳定赚钱。回测赚钱不代表实盘赚钱，常见风险包括：

- 过拟合历史数据
- 手续费和滑点影响
- 极端行情导致止损失效
- API 或网络异常
- 策略逻辑错误
- 交易所规则变化

建议流程：

1. 先学习策略逻辑
2. 小范围下载数据
3. 多时间段回测
4. 保持模拟交易观察
5. 确认风险后再考虑小资金实盘

不要投入无法承受损失的资金。

## 上游项目

本项目基于 Freqtrade 二次整理和扩展。

- Freqtrade 官网：<https://www.freqtrade.io/>
- Freqtrade GitHub：<https://github.com/freqtrade/freqtrade>
