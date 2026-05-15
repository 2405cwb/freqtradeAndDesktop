using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using System.Net.Http.Headers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace FreqtradeControlCenter;

public sealed class MainWindow : Window
{
    private static readonly JsonSerializerOptions JsonWriteOptions = new()
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    private readonly string _repoRoot;
    private readonly List<TextBox> _outputBoxes = [];
    private readonly TextBlock _status = new() { Text = "状态：正在读取", FontWeight = FontWeight.SemiBold };
    private readonly TextBox _pairs = new();
    private readonly ComboBox _timeframe = new();
    private readonly NumericUpDown _stakeAmount = new() { Minimum = 1, Maximum = 100000, Increment = 1 };
    private readonly NumericUpDown _dryWallet = new() { Minimum = 10, Maximum = 100000000, Increment = 100 };
    private readonly NumericUpDown _maxTrades = new() { Minimum = 1, Maximum = 100, Increment = 1 };
    private readonly CheckBox _dryRun = new() { Content = "只模拟交易，不实盘下单" };
    private readonly TextBox _apiUser = new();
    private readonly TextBox _apiPassword = new();
    private readonly ComboBox _exchangeName = new();
    private readonly TextBox _exchangeKey = new() { PasswordChar = '*' };
    private readonly TextBox _exchangeSecret = new() { PasswordChar = '*' };
    private readonly TextBox _pairBlacklist = new();
    private readonly CheckBox _exchangeWs = new() { Content = "启用交易所 WebSocket" };
    private readonly ComboBox _tradingMode = new();
    private readonly NumericUpDown _downloadDays = new() { Minimum = 1, Maximum = 3000, Value = 180, Increment = 10 };
    private readonly ComboBox _downloadTimeframe = new();
    private readonly TextBox _timerange = new() { Watermark = "例如 20251107-20260506，可留空" };
    private readonly TextBlock _localDataInfo = new() { Text = "还没有检查本地数据。建议回测前先点“检查本地数据”。", Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _localDataChoices = new() { Spacing = 4 };
    private readonly TextBlock _selectedLocalDataInfo = new() { Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly NumericUpDown _buyRsi = new() { Minimum = 1, Maximum = 50, Increment = 1 };
    private readonly NumericUpDown _sellRsi = new() { Minimum = 50, Maximum = 100, Increment = 1 };
    private readonly NumericUpDown _stoploss = new() { Minimum = 1, Maximum = 50, Increment = 0.5m, FormatString = "0.##" };
    private readonly NumericUpDown _roi0 = new() { Minimum = 0.1m, Maximum = 100, Increment = 0.1m, FormatString = "0.##" };
    private readonly NumericUpDown _roi30 = new() { Minimum = 0.1m, Maximum = 100, Increment = 0.1m, FormatString = "0.##" };
    private readonly NumericUpDown _roi60 = new() { Minimum = 0.1m, Maximum = 100, Increment = 0.1m, FormatString = "0.##" };
    private readonly ComboBox _strategySelect = new();
    private readonly TextBox _newStrategyName = new() { Watermark = "例如 MyRsiStrategy" };
    private readonly TextBlock _selectedStrategyInfo = new() { Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _backtestStrategyChecks = new() { Spacing = 4 };
    private readonly TextBlock _backtestStrategyInfo = new() { Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel _backtestResultChoices = new() { Spacing = 4 };
    private readonly TextBlock _selectedBacktestResultInfo = new() { Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _strategyComparisonInfo = new() { Text = "还没有策略对比结果。运行多策略回测或选择历史回测记录后，这里会显示关键差异。", Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _aiProvider = new();
    private readonly TextBox _aiBaseUrl = new();
    private readonly TextBox _aiModel = new();
    private readonly TextBox _aiApiKey = new() { PasswordChar = '*' };
    private readonly CheckBox _aiEnabled = new() { Content = "启用 AI 回测分析" };
    private string _lastBacktestOutput = "";
    private string _lastBacktestCommand = "";
    private LocalDataRow? _selectedLocalData;
    private BacktestResultRecord? _selectedBacktestResult;

    public MainWindow()
    {
        _repoRoot = FindRepoRoot();
        Title = "Freqtrade 中文控制台";
        Width = 1160;
        Height = 780;
        MinWidth = 980;
        MinHeight = 640;
        Background = Brushes.White;

        Content = BuildLayout();
        Opened += async (_, _) =>
        {
            LoadConfig();
            RefreshStrategies();
            await CheckLocalDataAsync();
            RefreshBacktestResults();
            LoadStrategy();
            LoadAiSettings();
            await RefreshStatusAsync();
        };
    }

    private Control BuildLayout()
    {
        ConfigureTooltips();

        var tabs = new TabControl
        {
            Margin = new Thickness(16),
            ItemsSource = new[]
            {
                new TabItem { Header = "运行控制", Content = BuildRunTab() },
                new TabItem { Header = "配置", Content = BuildConfigTab() },
                new TabItem { Header = "交易所/币安", Content = BuildExchangeTab() },
                new TabItem { Header = "策略参数", Content = BuildStrategyTab() },
                new TabItem { Header = "数据和回测", Content = BuildBacktestTab() },
                new TabItem { Header = "AI设置", Content = BuildAiTab() },
                new TabItem { Header = "日志输出", Content = BuildLogTab() }
            }
        };

        return new DockPanel
        {
            Children =
            {
                BuildHeader(),
                tabs
            }
        };
    }

    private Control BuildHeader()
    {
        var root = new Border
        {
            Padding = new Thickness(18, 14),
            Background = new SolidColorBrush(Color.FromRgb(245, 247, 250))
        };
        DockPanel.SetDock(root, Dock.Top);

        root.Child = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children =
            {
                new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = "Freqtrade 中文控制台", FontSize = 24, FontWeight = FontWeight.Bold },
                        new TextBlock { Text = _repoRoot, Foreground = Brushes.DimGray }
                    }
                },
                _status
            }
        };
        Grid.SetColumn(_status, 1);
        _status.VerticalAlignment = VerticalAlignment.Center;
        return root;
    }

    private Control BuildRunTab()
    {
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Card(
                    "机器人开关",
                    "这里负责 Docker 里的 Freqtrade 机器人启动、停止和重启。刚改完配置或策略后，一般需要重启才会让正在运行的机器人生效。",
                    ButtonRow(
                        Button("启动机器人", async () => await RunDockerAsync("compose up -d")),
                        Button("停止机器人", async () => await RunDockerAsync("compose down")),
                        Button("重启机器人", async () => await RunDockerAsync("compose restart freqtrade")),
                        Button("刷新状态", RefreshStatusAsync),
                        Button("打开网页控制台", () => OpenUrl("http://127.0.0.1:8080"))),
                    new TextBlock { Text = "网页账号默认是：freqtrader / freqtrader。修改密码请到“配置”页保存后重启。", Foreground = Brushes.DimGray }),
                OutputPanel("命令输出", 420)
            }
        };
    }

    private Control BuildConfigTab()
    {
        _timeframe.ItemsSource = new[] { "1m", "3m", "5m", "15m", "30m", "1h", "4h", "1d" };

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    Card(
                        "交易和资金",
                        "这块决定机器人交易哪些币、每次用多少钱、最多同时拿几笔单。新手建议交易对少一点，金额小一点。",
                        FormRow("交易对，每行一个", _pairs),
                        FormRow("K线周期", _timeframe),
                        FormRow("每次下单金额 USDT", _stakeAmount),
                        FormRow("模拟钱包金额 USDT", _dryWallet),
                        FormRow("最多同时持仓", _maxTrades),
                        _dryRun),
                    Card(
                        "网页控制台登录",
                        "这是本机 http://127.0.0.1:8080 的网页控制台账号，不是币安账号。",
                        FormRow("Web 用户名", _apiUser),
                        FormRow("Web 密码", _apiPassword),
                        ButtonRow(
                            Button("读取配置", () => { LoadConfig(); AppendLine("已重新读取配置。"); }),
                            Button("保存配置", SaveConfig),
                            Button("保存并重启", async () => { SaveConfig(); await RunDockerAsync("compose restart freqtrade"); })),
                        new TextBlock { Text = "建议保持模拟交易开启。关闭模拟交易前必须确认策略、API Key 和风险控制。", Foreground = Brushes.Firebrick })
                }
            }
        };
    }

    private Control BuildExchangeTab()
    {
        _exchangeName.ItemsSource = new[] { "binance", "okx", "bybit", "gate", "kraken" };
        _tradingMode.ItemsSource = new[] { "spot", "futures" };
        _pairBlacklist.AcceptsReturn = true;

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    Card(
                        "交易所和账户连接",
                        "这里不是输入币安账号密码，而是输入币安后台创建的 API Key 和 Secret。新手建议 API 只开读取权限，确认策略稳定前不要开真实交易权限。",
                        FormRow("交易所", _exchangeName),
                        FormRow("交易模式", _tradingMode),
                        FormRow("API Key", _exchangeKey),
                        FormRow("API Secret", _exchangeSecret)),
                    Card(
                        "交易过滤和网络",
                        "黑名单里的交易对不会被机器人交易。WebSocket 用于实时行情，网络不稳定时可以关闭。",
                        FormRow("交易黑名单，每行一个", _pairBlacklist),
                        _exchangeWs,
                        ButtonRow(
                            Button("读取交易所配置", () => { LoadConfig(); AppendLine("已读取交易所配置。"); }),
                            Button("保存交易所配置", SaveConfig),
                            Button("保存并重启", async () => { SaveConfig(); await RunDockerAsync("compose restart freqtrade"); })),
                        new TextBlock
                        {
                            Text = "建议先保持 dry_run 模拟交易。即使填写了 API Key，只要 dry_run 开启，机器人也不会真实下单。",
                            Foreground = Brushes.DimGray,
                            TextWrapping = TextWrapping.Wrap
                        })
                }
            }
        };
    }

    private Control BuildStrategyTab()
    {
        _strategySelect.SelectionChanged += (_, _) => LoadStrategy();

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    Card(
                        "1. 选择要操作的策略",
                        "下拉框里的每一项，对应 user_data/strategies 里的一个 Python 策略文件。后面的参数修改、回测，都会针对这里选中的策略。",
                        FormRow("当前策略", _strategySelect),
                        _selectedStrategyInfo,
                        ButtonRow(
                            Button("刷新策略列表", () => { RefreshStrategies(CurrentStrategyName()); AppendLine("已刷新策略列表。"); }),
                            Button("设为机器人运行策略", SetSelectedStrategyAsRuntime),
                            Button("设为运行策略并重启", async () => { SetSelectedStrategyAsRuntime(); await RunDockerAsync("compose restart freqtrade"); }))),
                    Card(
                        "2. 新建一个策略副本",
                        "新建策略不是凭空生成赚钱策略，而是复制当前选中的策略，另存为一个新名字。这样你可以在副本上改参数、回测，不破坏原来的策略。",
                        FormRow("新策略英文名", _newStrategyName),
                        ButtonRow(Button("复制当前策略并新建", CreateStrategyFromSelected))),
                    Card(
                        "3. 调整当前策略参数",
                        "这些参数会直接写入当前选中的策略文件。保存后建议先回测，不要直接实盘。",
                        FormRow("买入 RSI 阈值", _buyRsi),
                        FormRow("卖出 RSI 阈值", _sellRsi),
                        FormRow("止损百分比", _stoploss),
                        FormRow("立即止盈百分比", _roi0),
                        FormRow("30分钟后止盈百分比", _roi30),
                        FormRow("60分钟后止盈百分比", _roi60),
                        ButtonRow(
                            Button("读取策略参数", () => { LoadStrategy(); AppendLine("已重新读取策略参数。"); }),
                            Button("恢复默认参数", RestoreDefaultStrategyInputs),
                            Button("保存策略参数", SaveStrategy),
                            Button("保存并重启", async () => { SaveStrategy(); await RunDockerAsync("compose restart freqtrade"); }))),
                    Card(
                        "4. 删除不用的策略",
                        "删除只针对当前下拉框选中的策略文件。为了避免误操作，最后一个策略不能删，机器人正在运行的策略也不能直接删。",
                        ButtonRow(DangerButton("删除当前策略", DeleteSelectedStrategy)))
                }
            }
        };
    }

    private Control BuildBacktestTab()
    {
        _downloadTimeframe.ItemsSource = new[] { "1m", "3m", "5m", "15m", "30m", "1h", "4h", "1d" };
        _downloadTimeframe.SelectedItem = "5m";

        return new Grid
        {
            RowDefinitions = new RowDefinitions("*,220"),
            RowSpacing = 12,
            Children =
            {
                new ScrollViewer
                {
                    Content = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitions("1.05*,1.05*,1.2*"),
                        ColumnSpacing = 12,
                        Children =
                        {
                            new StackPanel
                            {
                                Spacing = 12,
                                Children =
                                {
                                    Card(
                                        "1. 选择策略",
                                        "勾选一个策略就是普通回测；勾选多个策略就是策略对比。",
                                        _backtestStrategyInfo,
                                        new Border
                                        {
                                            BorderBrush = Brushes.Gainsboro,
                                            BorderThickness = new Thickness(1),
                                            CornerRadius = new CornerRadius(6),
                                            Padding = new Thickness(8),
                                            Child = new ScrollViewer { Height = 155, Content = _backtestStrategyChecks }
                                        },
                                        ButtonRow(
                                            Button("只选当前策略", SelectOnlyCurrentBacktestStrategy),
                                            Button("全选策略", SelectAllBacktestStrategies),
                                            Button("清空选择", ClearBacktestStrategies)),
                                        ButtonRow(
                                            DangerButton("删除勾选策略", DeleteCheckedBacktestStrategies))),
                                    Card(
                                        "2. 选择测试数据",
                                        "先选本地已经下载好的 K 线数据。选择后会自动填入回测 K线周期和时间范围。",
                                        _localDataInfo,
                                        _selectedLocalDataInfo,
                                        new Border
                                        {
                                            BorderBrush = Brushes.Gainsboro,
                                            BorderThickness = new Thickness(1),
                                            CornerRadius = new CornerRadius(6),
                                            Padding = new Thickness(8),
                                            Child = new ScrollViewer { Height = 140, Content = _localDataChoices }
                                        },
                                        ButtonRow(
                                            Button("刷新本地数据列表", CheckLocalDataAsync),
                                            DangerButton("删除选中数据", DeleteSelectedLocalData),
                                            Button("打开数据目录", () => OpenFolder(Path.Combine(_repoRoot, "user_data", "data")))))
                                }
                            },
                            Card(
                                "3. 回测记录",
                                "这里显示已经生成的回测结果。选中某一条后，可以查看摘要或手动发给 AI 分析。",
                                _selectedBacktestResultInfo,
                                new Border
                                {
                                    BorderBrush = Brushes.Gainsboro,
                                    BorderThickness = new Thickness(1),
                                    CornerRadius = new CornerRadius(6),
                                    Padding = new Thickness(8),
                                    Child = new ScrollViewer { Height = 360, Content = _backtestResultChoices }
                                },
                                ButtonRow(
                                    Button("刷新记录", RefreshBacktestResults),
                                    Button("查看选中摘要", ShowSelectedBacktestSummary),
                                    Button("AI分析选中记录", AnalyzeSelectedBacktestAsync)),
                                ButtonRow(
                                    DangerButton("删除选中记录", DeleteSelectedBacktestResult),
                                    Button("打开回测目录", () => OpenFolder(Path.Combine(_repoRoot, "user_data", "backtest_results"))))
                            ).Also(card => Grid.SetColumn(card, 1)),
                            new StackPanel
                            {
                                Spacing = 12,
                                Children =
                                {
                                    Card(
                                        "4. 下载和运行",
                                        "下载完成会刷新测试数据列表。运行回测只会生成记录，不会自动调用 AI。",
                                        FormRow("下载天数", _downloadDays),
                                        FormRow("下载K线周期", _downloadTimeframe),
                                        FormRow("回测时间范围", _timerange),
                                        ButtonRow(
                                            Button("下载历史数据", async () => await DownloadDataAsync()),
                                            Button("运行回测/对比", async () => await BacktestAsync(false)),
                                            Button("回测并导出交易", async () => await BacktestAsync(true)))),
                                    Card(
                                        "5. 策略对比",
                                        "重点看总收益率、交易次数、胜率、盈亏因子和回撤。胜率高但总收益低，也不代表好策略。",
                                        new ScrollViewer
                                        {
                                            Height = 190,
                                            Content = _strategyComparisonInfo
                                        })
                                }
                            }.Also(panel => Grid.SetColumn(panel, 2))
                        }
                    }
                },
                OutputPanel("回测输出", 0).Also(panel => Grid.SetRow(panel, 1))
            }
        };
    }

    private Control BuildAiTab()
    {
        _aiProvider.ItemsSource = new[] { "DeepSeek", "Kimi", "OpenRouter", "自定义" };
        _aiProvider.SelectionChanged += (_, _) => ApplyProviderDefaults(false);

        return new ScrollViewer
        {
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    Card(
                        "AI 服务商",
                        "支持 DeepSeek、Kimi、OpenRouter 和自定义 OpenAI 兼容接口。AI 只用于解释回测结果，不会替你保证收益。",
                        FormRow("服务商", _aiProvider),
                        FormRow("接口地址 Base URL", _aiBaseUrl),
                        FormRow("模型名", _aiModel),
                        FormRow("API Key", _aiApiKey),
                        _aiEnabled,
                        ButtonRow(
                            Button("读取AI设置", () => { LoadAiSettings(); AppendLine("已读取 AI 设置。"); }),
                            Button("保存AI设置", SaveAiSettings),
                            Button("测试AI连接", TestAiConnectionAsync),
                            Button("AI分析选中回测", AnalyzeSelectedBacktestAsync)),
                        new TextBlock
                        {
                            Text = "API Key 会保存在 user_data/ai_settings.local.json。AI 不会在回测结束后自动调用，需要你在“数据和回测”页选中某条记录后手动分析。",
                            Foreground = Brushes.DimGray,
                            TextWrapping = TextWrapping.Wrap
                        })
                }
            }
        };
    }

    private Control BuildLogTab()
    {
        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Card(
                    "排查问题",
                    "如果机器人没启动、回测失败、网页打不开，先看这里的日志和容器状态。",
                    ButtonRow(
                        Button("查看最近日志", async () => await RunDockerAsync("compose logs --tail=160")),
                        Button("查看容器状态", RefreshStatusAsync),
                        Button("打开本地日志文件", () => OpenFile(Path.Combine(_repoRoot, "user_data", "logs", "freqtrade.log"))))),
                OutputPanel("日志", 560)
            }
        };
    }

    private Control OutputPanel(string title, double height)
    {
        var output = new TextBox { AcceptsReturn = true, IsReadOnly = true, TextWrapping = TextWrapping.Wrap };
        _outputBoxes.Add(output);

        var scrollViewer = new ScrollViewer { Content = output };
        if (height > 0)
        {
            scrollViewer.Height = height;
        }

        return new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            RowSpacing = 6,
            Children =
            {
                new TextBlock { Text = title, FontWeight = FontWeight.SemiBold },
                new Border
                {
                    BorderBrush = Brushes.Gainsboro,
                    BorderThickness = new Thickness(1),
                    Child = scrollViewer
                }.Also(border => Grid.SetRow(border, 1))
            },
        };
    }

    private static StackPanel ButtonRow(params Button[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var button in buttons) row.Children.Add(button);
        return row;
    }

    private static Button Button(string text, Func<Task> action)
    {
        var button = new Button { Content = text, Padding = new Thickness(14, 8), MinWidth = 108 };
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try { await action(); }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    private static Button Button(string text, Action action) => Button(text, () =>
    {
        action();
        return Task.CompletedTask;
    });

    private static Button DangerButton(string text, Action action)
    {
        var button = Button(text, action);
        button.Foreground = Brushes.White;
        button.Background = new SolidColorBrush(Color.FromRgb(185, 28, 28));
        return button;
    }

    private static Border Card(string title, string description, params Control[] children)
    {
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeight.SemiBold });
        stack.Children.Add(new TextBlock
        {
            Text = description,
            Foreground = Brushes.DimGray,
            TextWrapping = TextWrapping.Wrap
        });

        foreach (var child in children)
        {
            stack.Children.Add(child);
        }

        return new Border
        {
            Padding = new Thickness(14),
            CornerRadius = new CornerRadius(10),
            BorderBrush = new SolidColorBrush(Color.FromRgb(220, 226, 235)),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(Color.FromRgb(250, 252, 255)),
            Child = stack
        };
    }

    private static Grid FormRow(string label, Control control)
    {
        control.MinWidth = 280;
        if (control is TextBox textBox) textBox.AcceptsReturn = label.Contains("交易对", StringComparison.Ordinal);

        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("180,*"),
            Margin = new Thickness(0, 2),
            Children =
            {
                new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold },
                control
            }
        }.Also(grid => Grid.SetColumn(control, 1));
    }

    private void ConfigureTooltips()
    {
        ToolTip.SetTip(_pairs, "机器人只会交易这里列出的币对。每行一个，例如 BTC/USDT。新手建议先少量币对，方便观察。");
        ToolTip.SetTip(_timeframe, "K线周期。5m 表示每根K线代表5分钟。周期越短，信号越频繁，噪音也越多。");
        ToolTip.SetTip(_stakeAmount, "每次买入使用多少 USDT。模拟交易也会按这个金额计算。");
        ToolTip.SetTip(_dryWallet, "模拟账户的初始资金，只影响 dry-run 和回测观察，不是真实余额。");
        ToolTip.SetTip(_maxTrades, "最多同时持有几笔交易。数字越大，风险暴露越多。");
        ToolTip.SetTip(_dryRun, "开启后只模拟下单，不会动真实资金。新手建议一直保持开启。");
        ToolTip.SetTip(_apiUser, "网页控制台登录用户名。");
        ToolTip.SetTip(_apiPassword, "网页控制台登录密码，建议不要长期使用默认密码。");
        ToolTip.SetTip(_downloadDays, "下载多少天历史行情。回测只能使用已经下载的数据。");
        ToolTip.SetTip(_downloadTimeframe, "要下载的K线周期，需要和策略周期一致或包含策略需要的周期。");
        ToolTip.SetTip(_timerange, "限制回测时间范围。例如 20251107-20260506 表示从 2025-11-07 到 2026-05-06。留空则使用已有数据范围。");
        ToolTip.SetTip(_localDataInfo, "本地已有历史数据范围。回测不会自动凭空产生数据，必须先下载到这里。");
        ToolTip.SetTip(_localDataChoices, "选择一组本地历史数据。界面会用它的周期和时间范围作为回测输入。");
        ToolTip.SetTip(_backtestStrategyChecks, "勾选要参与回测的策略。勾多个时会自动使用 Freqtrade 的 --strategy-list 做对比。");
        ToolTip.SetTip(_backtestResultChoices, "这里是已经生成的回测 zip 结果。选中后可以查看中文摘要或发给 AI 分析。");
        ToolTip.SetTip(_strategyComparisonInfo, "多个策略一起回测后，这里会按总收益率排序显示关键指标差异。");
        ToolTip.SetTip(_strategySelect, "选择当前要查看、修改、回测的策略。这里会读取 user_data/strategies 里的策略文件。");
        ToolTip.SetTip(_newStrategyName, "输入一个英文策略名后点击新建策略，会复制当前策略并改成新名字。只能使用英文字母、数字和下划线，且不能以数字开头。");
        ToolTip.SetTip(_buyRsi, "RSI 是相对强弱指标。买入 RSI 阈值越低，通常越偏向等待跌深反弹。");
        ToolTip.SetTip(_sellRsi, "卖出 RSI 阈值越高，通常越偏向等价格涨热后卖出。");
        ToolTip.SetTip(_stoploss, "止损百分比。比如 10 表示亏损约10%时强制退出。止损太大可能一次亏掉多次小盈利。");
        ToolTip.SetTip(_roi0, "刚开仓后达到多少盈利可以止盈。4 表示盈利约4%可卖出。");
        ToolTip.SetTip(_roi30, "持仓超过30分钟后，达到多少盈利可以止盈。");
        ToolTip.SetTip(_roi60, "持仓超过60分钟后，达到多少盈利可以止盈。");
        ToolTip.SetTip(_aiProvider, "选择 AI 服务商。只要兼容 OpenAI 的 /chat/completions 接口，都可以用。");
        ToolTip.SetTip(_aiBaseUrl, "AI 接口基础地址。例如 DeepSeek 是 https://api.deepseek.com/v1。");
        ToolTip.SetTip(_aiModel, "模型名称。不同服务商模型名不同，例如 deepseek-chat。");
        ToolTip.SetTip(_aiApiKey, "AI 服务商给你的密钥。不要发给别人，也不要提交到代码仓库。");
        ToolTip.SetTip(_aiEnabled, "开启后才允许调用 AI 分析回测。");
        ToolTip.SetTip(_exchangeName, "选择交易所。当前项目默认是 binance，也就是币安。");
        ToolTip.SetTip(_tradingMode, "spot 是现货；futures 是合约。新手建议使用 spot。");
        ToolTip.SetTip(_exchangeKey, "币安后台创建的 API Key，不是登录密码。模拟交易不需要填写。");
        ToolTip.SetTip(_exchangeSecret, "币安 API Secret，只在你要连接真实账户时才需要。不要发给别人。");
        ToolTip.SetTip(_exchangeWs, "交易所 WebSocket 用来实时收行情。网络不稳定时建议关闭，改用普通接口轮询。");
        ToolTip.SetTip(_pairBlacklist, "黑名单里的交易对不会被交易。支持正则，例如 BNB/.* 表示排除所有 BNB 相关交易对。");
    }

    private async Task RefreshStatusAsync()
    {
        var result = await RunProcessAsync("docker", "compose ps");
        AppendLine(result);
        _status.Text = result.Contains("Up", StringComparison.OrdinalIgnoreCase) ? "状态：运行中" : "状态：未运行";
    }

    private async Task RunDockerAsync(string args)
    {
        await RunDockerForResultAsync(args);
        await RefreshStatusAsync();
    }

    private async Task<string> RunDockerForResultAsync(string args)
    {
        AppendLine($"> docker {args}");
        return await RunProcessStreamingAsync("docker", args);
    }

    private async Task DownloadDataAsync()
    {
        var timeframe = _downloadTimeframe.SelectedItem?.ToString() ?? "5m";
        var days = (int)(_downloadDays.Value ?? 180);
        await RunDockerAsync($"compose run --rm freqtrade download-data --config /freqtrade/user_data/config.json --timeframes {timeframe} --days {days}");
        RefreshLocalDataChoicesFromFiles();
        await CheckLocalDataAsync();
    }

    private async Task CheckLocalDataAsync()
    {
        _localDataInfo.Text = "正在读取本地历史数据时间范围...";
        var result = await RunDockerForResultAsync("compose run --rm freqtrade list-data --config /freqtrade/user_data/config.json --show-timerange");
        AppendLocalDataSummary(result);
        await RefreshStatusAsync();
    }

    private void RefreshLocalDataChoicesFromFiles()
    {
        var dataDir = Path.Combine(_repoRoot, "user_data", "data");
        var rows = Directory.Exists(dataDir)
            ? Directory.EnumerateFiles(dataDir, "*.feather", SearchOption.AllDirectories)
                .Select(LocalDataRow.FromFile)
                .Where(row => row is not null)
                .Select(row => row!)
                .OrderBy(row => row.Timeframe, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Pair, StringComparer.OrdinalIgnoreCase)
                .ToList()
            : [];

        UpdateLocalDataChoices(rows);
        _localDataInfo.Text = rows.Count == 0
            ? "本地还没有发现历史数据。请先下载数据。"
            : $"已发现 {rows.Count} 组本地数据，正在等待读取完整起止时间。";
    }

    private void UpdateLocalDataChoices(IReadOnlyList<LocalDataRow> rows)
    {
        _localDataChoices.Children.Clear();

        if (rows.Count == 0)
        {
            _selectedLocalData = null;
            _selectedLocalDataInfo.Text = "未选择测试数据。";
            return;
        }

        // 先决定本次应该选中哪一条
        var selectedRow = _selectedLocalData is null
            ? rows[0]
            : rows.FirstOrDefault(row => row.SelectionKey == _selectedLocalData.SelectionKey) ?? rows[0];

        foreach (var row in rows)
        {
            var button = new RadioButton
            {
                GroupName = "LocalBacktestData",
                Content = row.DisplayText,
                Tag = row,
                IsChecked = row.SelectionKey == selectedRow.SelectionKey
            };

            button.IsCheckedChanged += (_, _) =>
            {
                if (button.IsChecked == true && button.Tag is LocalDataRow selected)
                {
                    SelectLocalData(selected);
                }
            };

            _localDataChoices.Children.Add(button);
        }

        // 最后统一设置当前选中的数据
        SelectLocalData(selectedRow);
    }

    

    private void RefreshBacktestResults()
    {
        var records = LoadBacktestResultRecords();
        _backtestResultChoices.Children.Clear();

        if (records.Count == 0)
        {
            _selectedBacktestResult = null;
            _selectedBacktestResultInfo.Text = "本地还没有回测记录。运行一次回测后会出现在这里。";
            return;
        }

        foreach (var record in records)
        {
            var button = new RadioButton
            {
                GroupName = "BacktestResults",
                Content = record.DisplayText,
                Tag = record,
                IsChecked = _selectedBacktestResult is null
                    ? _backtestResultChoices.Children.Count == 0
                    : string.Equals(record.ZipPath, _selectedBacktestResult.ZipPath, StringComparison.OrdinalIgnoreCase)
            };
            button.IsCheckedChanged += (_, _) =>
            {
                if (button.IsChecked == true && button.Tag is BacktestResultRecord selected)
                {
                    SelectBacktestResult(selected);
                }
            };
            _backtestResultChoices.Children.Add(button);
        }

        var checkedRecord = _backtestResultChoices.Children
            .OfType<RadioButton>()
            .FirstOrDefault(button => button.IsChecked == true)?
            .Tag as BacktestResultRecord;
        SelectBacktestResult(checkedRecord ?? records[0]);
    }

    private void SelectBacktestResult(BacktestResultRecord record)
    {
        _selectedBacktestResult = record;
        _selectedBacktestResultInfo.Text =
            $"已选择：{record.RunTimeText}，策略：{record.StrategyText}，周期：{record.Timeframe}，数据：{record.RangeText}";
        _strategyComparisonInfo.Text = BuildBacktestRecordComparisonText(record);
    }

    private void DeleteSelectedLocalData()
    {
        if (_selectedLocalData is null)
        {
            AppendLine("请先在“选择测试数据”里选中一组数据。");
            return;
        }

        var dataDir = Path.Combine(_repoRoot, "user_data", "data");
        var fileName = $"{_selectedLocalData.Pair.Replace("/", "_")}-{_selectedLocalData.Timeframe}.feather";
        var files = Directory.Exists(dataDir)
            ? Directory.EnumerateFiles(dataDir, fileName, SearchOption.AllDirectories).ToList()
            : [];

        if (files.Count == 0)
        {
            AppendLine($"没有找到要删除的数据文件：{fileName}");
            RefreshLocalDataChoicesFromFiles();
            return;
        }

        foreach (var file in files)
        {
            File.Delete(file);
        }

        AppendLine($"已删除测试数据：{_selectedLocalData.Pair} {_selectedLocalData.Timeframe}，共 {files.Count} 个文件。");
        _selectedLocalData = null;
        RefreshLocalDataChoicesFromFiles();
    }

    private void DeleteSelectedBacktestResult()
    {
        if (_selectedBacktestResult is null)
        {
            AppendLine("请先在“回测记录”里选中一条结果。");
            return;
        }

        var deleted = new List<string>();
        foreach (var file in new[] { _selectedBacktestResult.MetaPath, _selectedBacktestResult.ZipPath })
        {
            if (File.Exists(file))
            {
                File.Delete(file);
                deleted.Add(Path.GetFileName(file));
            }
        }

        AppendLine(deleted.Count == 0
            ? "没有找到要删除的回测记录文件。"
            : $"已删除回测记录：{string.Join(", ", deleted)}");
        _selectedBacktestResult = null;
        RefreshBacktestResults();
    }

    private void DeleteCheckedBacktestStrategies()
    {
        var selected = SelectedBacktestStrategies();
        if (selected.Count == 0)
        {
            AppendLine("请先勾选要删除的策略。");
            return;
        }

        DeleteStrategies(selected);
    }

    private async Task BacktestAsync(bool exportTrades)
    {
        var strategies = SelectedBacktestStrategies();
        if (strategies.Count == 0)
        {
            var current = CurrentStrategyName();
            strategies.Add(current);
            SelectOnlyCurrentBacktestStrategy();
            AppendLine($"没有勾选回测策略，已自动使用当前策略：{current}");
        }

        var strategyArgs = strategies.Count == 1
            ? $"--strategy {strategies[0]}"
            : $"--strategy-list {string.Join(' ', strategies)}";
        var args = $"compose run --rm freqtrade backtesting --config /freqtrade/user_data/config.json {strategyArgs}";
        if (_selectedLocalData is not null) args += $" --timeframe {_selectedLocalData.Timeframe}";
        if (!string.IsNullOrWhiteSpace(_timerange.Text)) args += $" --timerange {_timerange.Text.Trim()}";
        if (exportTrades) args += " --export trades";
        _lastBacktestCommand = $"docker {args}";
        AppendPlannedBacktestDataUsage(strategies);
        var result = await RunDockerForResultAsync(args);
        _lastBacktestOutput = result;
        AppendBacktestSummary(result);
        RefreshBacktestResults();
        await RefreshStatusAsync();
    }

    private void LoadConfig()
    {
        var root = JsonNode.Parse(File.ReadAllText(ConfigPath()))!.AsObject();
        _stakeAmount.Value = root["stake_amount"]?.GetValue<decimal>() ?? 30;
        _dryWallet.Value = root["dry_run_wallet"]?.GetValue<decimal>() ?? 1000;
        _maxTrades.Value = root["max_open_trades"]?.GetValue<decimal>() ?? 3;
        _dryRun.IsChecked = root["dry_run"]?.GetValue<bool>() ?? true;
        _timeframe.SelectedItem = root["timeframe"]?.GetValue<string>() ?? "5m";
        _pairs.Text = string.Join(Environment.NewLine, root["exchange"]?["pair_whitelist"]?.AsArray().Select(x => x?.GetValue<string>()).Where(x => !string.IsNullOrWhiteSpace(x)) ?? []);
        _apiUser.Text = root["api_server"]?["username"]?.GetValue<string>() ?? "";
        _apiPassword.Text = root["api_server"]?["password"]?.GetValue<string>() ?? "";
        _exchangeName.SelectedItem = root["exchange"]?["name"]?.GetValue<string>() ?? "binance";
        _tradingMode.SelectedItem = root["trading_mode"]?.GetValue<string>() ?? "spot";
        _exchangeKey.Text = root["exchange"]?["key"]?.GetValue<string>() ?? "";
        _exchangeSecret.Text = root["exchange"]?["secret"]?.GetValue<string>() ?? "";
        _exchangeWs.IsChecked = root["exchange"]?["enable_ws"]?.GetValue<bool>() ?? false;
        _pairBlacklist.Text = string.Join(Environment.NewLine, root["exchange"]?["pair_blacklist"]?.AsArray().Select(x => x?.GetValue<string>()).Where(x => !string.IsNullOrWhiteSpace(x)) ?? []);
    }

    private void SaveConfig()
    {
        var root = JsonNode.Parse(File.ReadAllText(ConfigPath()))!.AsObject();
        root["stake_amount"] = decimal.ToDouble(_stakeAmount.Value ?? 30);
        root["dry_run_wallet"] = decimal.ToDouble(_dryWallet.Value ?? 1000);
        root["max_open_trades"] = (int)(_maxTrades.Value ?? 3);
        root["dry_run"] = _dryRun.IsChecked == true;
        root["timeframe"] = _timeframe.SelectedItem?.ToString() ?? "5m";
        root["trading_mode"] = _tradingMode.SelectedItem?.ToString() ?? "spot";

        var pairs = new JsonArray();
        foreach (var pair in (_pairs.Text ?? "").Split(["\r\n", "\n", ",", ";"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            pairs.Add(pair.ToUpperInvariant());
        }

        root["exchange"]!.AsObject()["pair_whitelist"] = pairs;
        root["exchange"]!.AsObject()["name"] = _exchangeName.SelectedItem?.ToString() ?? "binance";
        root["exchange"]!.AsObject()["key"] = _exchangeKey.Text ?? "";
        root["exchange"]!.AsObject()["secret"] = _exchangeSecret.Text ?? "";
        root["exchange"]!.AsObject()["enable_ws"] = _exchangeWs.IsChecked == true;
        var blacklist = new JsonArray();
        foreach (var pair in (_pairBlacklist.Text ?? "").Split(["\r\n", "\n", ",", ";"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            blacklist.Add(pair);
        }
        root["exchange"]!.AsObject()["pair_blacklist"] = blacklist;
        root["api_server"]!.AsObject()["username"] = _apiUser.Text ?? "";
        root["api_server"]!.AsObject()["password"] = _apiPassword.Text ?? "";

        var json = root.ToJsonString(JsonWriteOptions);
        File.WriteAllText(ConfigPath(), json, new UTF8Encoding(false));
        AppendLine("配置已保存：user_data/config.json");
    }

    private void LoadAiSettings()
    {
        _aiProvider.ItemsSource ??= new[] { "DeepSeek", "Kimi", "OpenRouter", "自定义" };

        if (!File.Exists(AiSettingsPath()))
        {
            _aiProvider.SelectedItem = "DeepSeek";
            ApplyProviderDefaults(true);
            _aiEnabled.IsChecked = false;
            return;
        }

        var root = JsonNode.Parse(File.ReadAllText(AiSettingsPath()))?.AsObject();
        _aiProvider.SelectedItem = root?["provider"]?.GetValue<string>() ?? "DeepSeek";
        _aiBaseUrl.Text = root?["base_url"]?.GetValue<string>() ?? "";
        _aiModel.Text = root?["model"]?.GetValue<string>() ?? "";
        _aiApiKey.Text = root?["api_key"]?.GetValue<string>() ?? "";
        _aiEnabled.IsChecked = root?["enabled"]?.GetValue<bool>() ?? false;
    }

    private void SaveAiSettings()
    {
        var root = new JsonObject
        {
            ["provider"] = _aiProvider.SelectedItem?.ToString() ?? "DeepSeek",
            ["base_url"] = _aiBaseUrl.Text?.Trim() ?? "",
            ["model"] = _aiModel.Text?.Trim() ?? "",
            ["api_key"] = _aiApiKey.Text ?? "",
            ["enabled"] = _aiEnabled.IsChecked == true,
            ["auto_analyze"] = false
        };

        File.WriteAllText(AiSettingsPath(), root.ToJsonString(JsonWriteOptions), new UTF8Encoding(false));
        AppendLine("AI 设置已保存：user_data/ai_settings.local.json");
    }

    private void ApplyProviderDefaults(bool force)
    {
        var provider = _aiProvider.SelectedItem?.ToString() ?? "DeepSeek";
        var (baseUrl, model) = provider switch
        {
            "Kimi" => ("https://api.moonshot.cn/v1", "moonshot-v1-8k"),
            "OpenRouter" => ("https://openrouter.ai/api/v1", "deepseek/deepseek-chat-v3.1"),
            "自定义" => ("", ""),
            _ => ("https://api.deepseek.com/v1", "deepseek-chat")
        };

        if (force || string.IsNullOrWhiteSpace(_aiBaseUrl.Text)) _aiBaseUrl.Text = baseUrl;
        if (force || string.IsNullOrWhiteSpace(_aiModel.Text)) _aiModel.Text = model;
    }

    private async Task TestAiConnectionAsync()
    {
        SaveAiSettings();
        try
        {
            var reply = await CallAiAsync("请只回复：连接成功。");
            AppendLine($"AI 测试回复：{reply}");
        }
        catch (Exception ex)
        {
            AppendLine($"AI 连接失败：{ex.Message}");
        }
    }

    private async Task AnalyzeLastBacktestAsync()
    {
        if (string.IsNullOrWhiteSpace(_lastBacktestOutput))
        {
            AppendLine("还没有可分析的回测输出。请先运行一次回测。");
            return;
        }

        if (_aiEnabled.IsChecked != true)
        {
            AppendLine("AI 分析未启用。请先到“AI设置”页启用并保存。");
            return;
        }

        SaveAiSettings();
        var prompt = BuildAiBacktestPrompt(_lastBacktestOutput);
        var dialog = new AiAnalysisWindow(prompt);
        dialog.Show(this);

        try
        {
            dialog.SetAnswer("正在请求 AI 分析，请等待...");
            var answer = await CallAiAsync(prompt);
            dialog.SetAnswer(answer);
        }
        catch (Exception ex)
        {
            dialog.SetAnswer($"AI 分析失败：{ex.Message}");
        }
    }

    private async Task AnalyzeSelectedBacktestAsync()
    {
        if (_selectedBacktestResult is null)
        {
            AppendLine("请先在“回测记录”里选择一条结果。");
            return;
        }

        _lastBacktestCommand = $"历史回测记录：{Path.GetFileName(_selectedBacktestResult.ZipPath)}";
        _lastBacktestOutput = BuildBacktestRecordAnalysisText(_selectedBacktestResult);
        await AnalyzeLastBacktestAsync();
    }

    private void ShowSelectedBacktestSummary()
    {
        if (_selectedBacktestResult is null)
        {
            AppendLine("请先在“回测记录”里选择一条结果。");
            return;
        }

        var text = BuildBacktestRecordAnalysisText(_selectedBacktestResult);
        _lastBacktestCommand = $"历史回测记录：{Path.GetFileName(_selectedBacktestResult.ZipPath)}";
        _lastBacktestOutput = text;
        AppendLine(text);
    }

    private string BuildAiBacktestPrompt(string backtestOutput)
    {
        // Only send non-secret strategy and runtime settings to the AI provider.
        // Exchange API key/secret and Web UI password are intentionally excluded.
        var config = BuildSafeConfigSummary();
        var strategy = BuildStrategySummary();
        var clippedOutput = backtestOutput.Length > 18000 ? backtestOutput[^18000..] : backtestOutput;

        return $"""
你是一名严谨的量化交易策略分析师。请用中文分析下面这个 Freqtrade 回测结果，要求通俗易懂，适合新手。

请输出这些部分：
1. 一句话结论：是否适合实盘。
2. 关键指标解释：总收益、胜率、最大回撤、Profit Factor、Sharpe、交易次数。
3. 主要问题：指出策略为什么赚钱或亏钱。
4. 风险：哪些地方可能误导新手。
5. 下一步建议：给出 3 到 5 条可执行的调整方向。

不要承诺收益，不要建议直接实盘。

【当前策略配置】
{strategy}

【当前机器人配置】
{config}

【回测命令】
{_lastBacktestCommand}

【回测输出】
{clippedOutput}
""";
    }

    private string BuildSafeConfigSummary()
    {
        var root = JsonNode.Parse(File.ReadAllText(ConfigPath()))!.AsObject();
        var pairs = string.Join(", ", root["exchange"]?["pair_whitelist"]?.AsArray().Select(x => x?.GetValue<string>()).Where(x => !string.IsNullOrWhiteSpace(x)) ?? []);

        return $"""
交易所：{root["exchange"]?["name"]?.GetValue<string>()}
交易对：{pairs}
K线周期：{root["timeframe"]?.GetValue<string>()}
模拟交易：{root["dry_run"]?.GetValue<bool>()}
每次下单金额：{root["stake_amount"]?.GetValue<decimal>()} {root["stake_currency"]?.GetValue<string>()}
最多同时持仓：{root["max_open_trades"]?.GetValue<int>()}
模拟钱包：{root["dry_run_wallet"]?.GetValue<decimal>()}
""";
    }

    private string BuildStrategySummary() =>
        $"""
策略页当前选择：{CurrentStrategyName()}
本次回测勾选策略：{string.Join(", ", SelectedBacktestStrategies().DefaultIfEmpty(CurrentStrategyName()))}
买入 RSI 阈值：{_buyRsi.Value}
卖出 RSI 阈值：{_sellRsi.Value}
止损：-{_stoploss.Value}%
立即止盈：{_roi0.Value}%
30分钟后止盈：{_roi30.Value}%
60分钟后止盈：{_roi60.Value}%
""";

    private async Task<string> CallAiAsync(string prompt)
    {
        var baseUrl = (_aiBaseUrl.Text ?? "").Trim().TrimEnd('/');
        var model = (_aiModel.Text ?? "").Trim();
        var apiKey = _aiApiKey.Text ?? "";

        if (string.IsNullOrWhiteSpace(baseUrl)) throw new InvalidOperationException("请填写 AI 接口地址 Base URL。");
        if (string.IsNullOrWhiteSpace(model)) throw new InvalidOperationException("请填写模型名。");
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("请填写 API Key。");

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        http.DefaultRequestHeaders.TryAddWithoutValidation("HTTP-Referer", "http://localhost/freqtrade-control-center");
        http.DefaultRequestHeaders.TryAddWithoutValidation("X-Title", "Freqtrade Control Center");

        // DeepSeek, Kimi and OpenRouter all expose OpenAI-compatible chat completions.
        // Keeping this generic avoids provider-specific code paths in the UI.
        var payload = new JsonObject
        {
            ["model"] = model,
            ["temperature"] = 0.2,
            ["messages"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "system",
                    ["content"] = "你是一个量化交易回测分析助手，只用中文回答，表达要通俗、谨慎、可执行。"
                },
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = prompt
                }
            }
        };

        using var response = await http.PostAsync($"{baseUrl}/chat/completions", new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"));
        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {content}");
        }

        var root = JsonNode.Parse(content);
        return root?["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? content;
    }

    private void LoadStrategy()
    {
        var path = StrategyPath();
        if (!File.Exists(path))
        {
            RestoreDefaultStrategyInputs();
            AppendLine($"没有找到策略文件：{Path.GetRelativePath(_repoRoot, path)}");
            return;
        }

        var text = File.ReadAllText(path);
        _buyRsi.Value = ReadInt(text, @"buy_rsi\s*=.*?default=(\d+)", 30);
        _sellRsi.Value = ReadInt(text, @"sell_rsi\s*=.*?default=(\d+)", 70);
        _stoploss.Value = Math.Abs(ReadDecimal(text, @"stoploss\s*=\s*(-?\d+(?:\.\d+)?)", -0.10m)) * 100;
        _roi60.Value = ReadDecimal(text, @"""60""\s*:\s*(\d+(?:\.\d+)?)", 0.01m) * 100;
        _roi30.Value = ReadDecimal(text, @"""30""\s*:\s*(\d+(?:\.\d+)?)", 0.02m) * 100;
        _roi0.Value = ReadDecimal(text, @"""0""\s*:\s*(\d+(?:\.\d+)?)", 0.04m) * 100;
    }

    private void RestoreDefaultStrategyInputs()
    {
        _buyRsi.Value = 30;
        _sellRsi.Value = 70;
        _stoploss.Value = 10;
        _roi0.Value = 4;
        _roi30.Value = 2;
        _roi60.Value = 1;
        AppendLine("已恢复界面默认参数。需要点击“保存策略参数”才会写入策略文件。");
    }

    private void SaveStrategy()
    {
        var text = File.ReadAllText(StrategyPath());
        text = Regex.Replace(text, @"(buy_rsi\s*=.*?default=)\d+", match => $"{match.Groups[1].Value}{(int)(_buyRsi.Value ?? 30)}");
        text = Regex.Replace(text, @"(sell_rsi\s*=.*?default=)\d+", match => $"{match.Groups[1].Value}{(int)(_sellRsi.Value ?? 70)}");
        var stoplossRatio = -PercentToRatio(_stoploss.Value ?? 10);
        text = Regex.Replace(text, @"stoploss\s*=\s*-?\d+(?:\.\d+)?", $"stoploss = {stoplossRatio.ToString("0.####", CultureInfo.InvariantCulture)}");
        text = Regex.Replace(text, @"""60""\s*:\s*\d+(?:\.\d+)?,", $"\"60\": {PercentToRatio(_roi60.Value ?? 1).ToString("0.####", CultureInfo.InvariantCulture)},");
        text = Regex.Replace(text, @"""30""\s*:\s*\d+(?:\.\d+)?,", $"\"30\": {PercentToRatio(_roi30.Value ?? 2).ToString("0.####", CultureInfo.InvariantCulture)},");
        text = Regex.Replace(text, @"""0""\s*:\s*\d+(?:\.\d+)?,", $"\"0\": {PercentToRatio(_roi0.Value ?? 4).ToString("0.####", CultureInfo.InvariantCulture)},");
        File.WriteAllText(StrategyPath(), text, new UTF8Encoding(false));
        AppendLine($"策略参数已保存：user_data/strategies/{CurrentStrategyName()}.py");
    }

    private void RefreshStrategies(string? preferredStrategy = null)
    {
        Directory.CreateDirectory(StrategiesDir());

        var strategies = AvailableStrategyNames();

        _strategySelect.ItemsSource = strategies;
        var runtimeStrategy = ReadCurrentStrategyFromCompose();
        var selected = strategies.FirstOrDefault(x => x == preferredStrategy)
            ?? strategies.FirstOrDefault(x => x == runtimeStrategy)
            ?? strategies.FirstOrDefault(x => x == "SampleStrategy")
            ?? strategies.FirstOrDefault();

        if (selected is not null)
        {
            _strategySelect.SelectedItem = selected;
        }

        RefreshBacktestStrategyChecks(strategies, selected ?? runtimeStrategy);
        UpdateSelectedStrategyInfo();
    }

    private List<string> AvailableStrategyNames() =>
        Directory
            .EnumerateFiles(StrategiesDir(), "*.py")
            .SelectMany(ReadStrategyClassNames)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private void RefreshBacktestStrategyChecks(IReadOnlyCollection<string> strategies, string? preferredStrategy)
    {
        var selectedBefore = SelectedBacktestStrategies();
        _backtestStrategyChecks.Children.Clear();

        foreach (var strategy in strategies)
        {
            var shouldCheck = selectedBefore.Count > 0
                ? selectedBefore.Contains(strategy, StringComparer.Ordinal)
                : string.Equals(strategy, preferredStrategy, StringComparison.Ordinal);
            var checkBox = new CheckBox
            {
                Content = strategy,
                IsChecked = shouldCheck
            };
            checkBox.IsCheckedChanged += (_, _) => UpdateBacktestStrategyInfo();
            _backtestStrategyChecks.Children.Add(checkBox);
        }

        UpdateBacktestStrategyInfo();
    }

    private List<string> SelectedBacktestStrategies()
    {
        return _backtestStrategyChecks.Children
            .OfType<CheckBox>()
            .Where(box => box.IsChecked == true)
            .Select(box => box.Content?.ToString())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();
    }

    private void SelectOnlyCurrentBacktestStrategy()
    {
        var current = CurrentStrategyName();
        foreach (var box in _backtestStrategyChecks.Children.OfType<CheckBox>())
        {
            box.IsChecked = string.Equals(box.Content?.ToString(), current, StringComparison.Ordinal);
        }

        UpdateBacktestStrategyInfo();
    }

    private void SelectAllBacktestStrategies()
    {
        foreach (var box in _backtestStrategyChecks.Children.OfType<CheckBox>())
        {
            box.IsChecked = true;
        }

        UpdateBacktestStrategyInfo();
    }

    private void ClearBacktestStrategies()
    {
        foreach (var box in _backtestStrategyChecks.Children.OfType<CheckBox>())
        {
            box.IsChecked = false;
        }

        UpdateBacktestStrategyInfo();
    }

    private void UpdateBacktestStrategyInfo()
    {
        var selected = SelectedBacktestStrategies();
        _backtestStrategyInfo.Text = selected.Count switch
        {
            0 => "当前未勾选策略。运行时会自动使用策略页当前选择的策略。",
            1 => $"当前将回测 1 个策略：{selected[0]}",
            _ => $"当前将对比 {selected.Count} 个策略：{string.Join(", ", selected)}"
        };
    }

    private IEnumerable<string> ReadStrategyClassNames(string path)
    {
        var text = File.ReadAllText(path);
        foreach (Match match in Regex.Matches(text, @"class\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(\s*IStrategy\s*\)\s*:"))
        {
            yield return match.Groups[1].Value;
        }
    }

    private string CurrentStrategyName()
    {
        var selected = _strategySelect.SelectedItem?.ToString();
        if (!string.IsNullOrWhiteSpace(selected)) return selected.Trim();

        var fromCompose = ReadCurrentStrategyFromCompose();
        return string.IsNullOrWhiteSpace(fromCompose) ? "SampleStrategy" : fromCompose;
    }

    private void CreateStrategyFromSelected()
    {
        var newName = (_newStrategyName.Text ?? "").Trim();
        if (!Regex.IsMatch(newName, @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            AppendLine("新策略名称不合法。请使用英文、数字、下划线，并且不要以数字开头，例如 MyRsiStrategy。");
            return;
        }

        var targetPath = StrategyPath(newName);
        if (File.Exists(targetPath))
        {
            AppendLine($"策略已存在：user_data/strategies/{newName}.py");
            return;
        }

        var sourcePath = StrategyPath();
        if (!File.Exists(sourcePath))
        {
            AppendLine($"当前策略文件不存在，无法复制：{Path.GetRelativePath(_repoRoot, sourcePath)}");
            return;
        }

        // 新建策略采用复制当前策略的方式，避免新手从空文件开始写 Python。
        var text = File.ReadAllText(sourcePath);
        text = Regex.Replace(
            text,
            @"class\s+[A-Za-z_][A-Za-z0-9_]*\s*\(\s*IStrategy\s*\)\s*:",
            $"class {newName}(IStrategy):",
            RegexOptions.None,
            TimeSpan.FromSeconds(1));

        File.WriteAllText(targetPath, text, new UTF8Encoding(false));
        _newStrategyName.Text = "";
        RefreshStrategies();
        _strategySelect.SelectedItem = newName;
        LoadStrategy();
        UpdateSelectedStrategyInfo();
        AppendLine($"已新建策略：user_data/strategies/{newName}.py。回测和运行前请先检查参数。");
    }

    private void DeleteSelectedStrategy()
    {
        DeleteStrategies([CurrentStrategyName()]);
    }

    private void DeleteStrategies(IReadOnlyCollection<string> strategiesToDelete)
    {
        var requested = strategiesToDelete
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (requested.Count == 0)
        {
            AppendLine("没有选择要删除的策略。");
            return;
        }

        var strategies = Directory
            .EnumerateFiles(StrategiesDir(), "*.py")
            .SelectMany(ReadStrategyClassNames)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (strategies.Count <= requested.Count)
        {
            AppendLine("不能删除全部策略。至少要保留一个策略给机器人和回测使用。");
            return;
        }

        var runtimeStrategy = ReadCurrentStrategyFromCompose();
        if (requested.Contains(runtimeStrategy, StringComparer.Ordinal))
        {
            AppendLine("不能删除机器人正在运行的策略。请先切换运行策略并重启，再删除它。");
            return;
        }

        var deleted = new List<string>();
        foreach (var strategy in requested)
        {
            var path = StrategyPath(strategy);
            if (!File.Exists(path))
            {
                AppendLine($"没有找到策略文件：{Path.GetRelativePath(_repoRoot, path)}");
                continue;
            }

            File.Delete(path);
            deleted.Add(strategy);
        }

        AppendLine(deleted.Count == 0
            ? "没有删除任何策略。"
            : $"已删除策略：{string.Join(", ", deleted.Select(name => $"user_data/strategies/{name}.py"))}");
        RefreshStrategies(runtimeStrategy);
        LoadStrategy();
    }

    private void SetSelectedStrategyAsRuntime()
    {
        var strategy = CurrentStrategyName();
        var composePath = Path.Combine(_repoRoot, "docker-compose.yml");
        if (!File.Exists(composePath))
        {
            AppendLine("没有找到 docker-compose.yml，无法设置机器人运行策略。");
            return;
        }

        var text = File.ReadAllText(composePath);
        var updated = Regex.IsMatch(text, @"--strategy\s+\S+")
            ? Regex.Replace(text, @"--strategy\s+\S+", $"--strategy {strategy}")
            : text.TrimEnd() + $"{Environment.NewLine}      --strategy {strategy}{Environment.NewLine}";

        File.WriteAllText(composePath, updated, new UTF8Encoding(false));
        UpdateSelectedStrategyInfo();
        AppendLine($"已设置机器人运行策略：{strategy}。如果机器人正在运行，请重启后生效。");
    }

    private string ReadCurrentStrategyFromCompose()
    {
        var composePath = Path.Combine(_repoRoot, "docker-compose.yml");
        if (!File.Exists(composePath)) return "";

        var match = Regex.Match(File.ReadAllText(composePath), @"--strategy\s+([A-Za-z_][A-Za-z0-9_]*)");
        return match.Success ? match.Groups[1].Value : "";
    }

    private void UpdateSelectedStrategyInfo()
    {
        var strategy = CurrentStrategyName();
        var runtime = ReadCurrentStrategyFromCompose();
        var file = Path.GetRelativePath(_repoRoot, StrategyPath(strategy));
        _selectedStrategyInfo.Text = $"当前下拉选择：{strategy}。机器人启动策略：{(string.IsNullOrWhiteSpace(runtime) ? "未配置" : runtime)}。策略文件：{file}";
    }

    private static decimal PercentToRatio(decimal value) => value / 100m;

    private static int ReadInt(string text, string pattern, int fallback) =>
        Regex.Match(text, pattern).Success ? int.Parse(Regex.Match(text, pattern).Groups[1].Value, CultureInfo.InvariantCulture) : fallback;

    private static decimal ReadDecimal(string text, string pattern, decimal fallback) =>
        Regex.Match(text, pattern).Success ? decimal.Parse(Regex.Match(text, pattern).Groups[1].Value, CultureInfo.InvariantCulture) : fallback;

    private async Task<string> RunProcessAsync(string fileName, string arguments)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = _repoRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = Process.Start(startInfo)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return string.IsNullOrWhiteSpace(stderr) ? stdout : stdout + Environment.NewLine + stderr;
    }

    private async Task<string> RunProcessStreamingAsync(string fileName, string arguments)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            WorkingDirectory = _repoRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        var output = new StringBuilder();
        using var process = Process.Start(startInfo)!;

        async Task ReadLinesAsync(StreamReader reader)
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                output.AppendLine(line);
                AppendLine(line);
            }
        }

        await Task.WhenAll(ReadLinesAsync(process.StandardOutput), ReadLinesAsync(process.StandardError));
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            AppendLine($"命令执行失败，退出码：{process.ExitCode}");
        }

        return output.ToString();
    }

    private void AppendBacktestSummary(string output)
    {
        if (!output.Contains("SUMMARY METRICS", StringComparison.OrdinalIgnoreCase))
        {
            AppendLine("没有识别到完整回测结果。请检查上面的英文输出，或打开 user_data/backtest_results 查看结果文件。");
            return;
        }

        var metrics = ParseBacktestMetrics(output);
        if (metrics.Count == 0)
        {
            AppendLine("回测完成，但没有解析出关键指标。结果文件已保存在 user_data/backtest_results。");
            return;
        }

        var summary = new StringBuilder();
        summary.AppendLine("========== 中文回测摘要 ==========");
        AppendMetric(summary, metrics, "Backtesting from", "开始时间");
        AppendMetric(summary, metrics, "Backtesting to", "结束时间");
        AppendMetric(summary, metrics, "Total/Daily Avg Trades", "总交易数 / 日均交易数");
        AppendMetric(summary, metrics, "Starting balance", "初始资金");
        AppendMetric(summary, metrics, "Final balance", "结束资金");
        AppendMetric(summary, metrics, "Absolute profit", "绝对收益");
        AppendMetric(summary, metrics, "Total profit %", "总收益率");
        AppendMetric(summary, metrics, "Profit factor", "盈亏因子");
        AppendMetric(summary, metrics, "Sharpe", "夏普比率");
        AppendMetric(summary, metrics, "Absolute drawdown", "最大回撤");
        AppendMetric(summary, metrics, "Market change", "同期市场变化");
        summary.AppendLine();
        summary.AppendLine(BuildBacktestVerdict(metrics));
        summary.AppendLine("结果文件位置：user_data/backtest_results");
        summary.AppendLine("==================================");
        AppendLine(summary.ToString());
        AppendStrategyComparisonSummary(output);
    }

    private void AppendLocalDataSummary(string output)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => AppendLocalDataSummary(output));
            return;
        }

        var rows = ParseLocalDataRows(output);

        if (rows.Count == 0)
        {
            _localDataChoices.Children.Clear();
            _selectedLocalData = null;
            _selectedLocalDataInfo.Text = "未选择测试数据。";
            _localDataInfo.Text = "没有解析到本地历史数据。请先下载数据，或检查 user_data/data 目录。";
            AppendLine(_localDataInfo.Text);
            return;
        }

        var summary = new StringBuilder();
        summary.AppendLine("========== 本地回测数据 ==========");

        foreach (var row in rows)
        {
            summary.AppendLine($"{row.Pair}，{row.Timeframe}，{row.CandleType}，{row.From} 到 {row.To}，{row.Candles} 根K线");
        }

        summary.AppendLine("================================");

        _localDataInfo.Text =
            $"已找到 {rows.Count} 组本地数据：\n" +
            string.Join("\n", rows.Select(row =>
                $"• {row.Pair}，{row.Timeframe}，{row.CandleType}，{row.From} 到 {row.To}，{row.Candles} 根K线"));

        UpdateLocalDataChoices(rows);

        AppendLine(summary.ToString());
    }
    private void SelectLocalData(LocalDataRow row)
    {
        _selectedLocalData = row;

        _selectedLocalDataInfo.Text =
            $"当前选择：{row.Pair}，{row.Timeframe}，{row.CandleType}，{row.From} 到 {row.To}，{row.Candles} 根K线";

        // 自动把回测周期改成本地数据的周期
        _downloadTimeframe.SelectedItem = row.Timeframe;

        // 自动填入回测时间范围，例如 20251107-20260509
        var from = ToFreqtradeDate(row.From);
        var to = ToFreqtradeDate(row.To);

        if (!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to))
        {
            _timerange.Text = $"{from}-{to}";
        }
    }

    private static string ToFreqtradeDate(object? value)
    {
        var text = value?.ToString()?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(text))
            return "";

        // 兼容 2025-11-07 00:00:00
        var match = Regex.Match(text, @"\d{4}-\d{2}-\d{2}");
        if (match.Success)
        {
            return match.Value.Replace("-", "");
        }

        // 兼容 DateTime.ToString()
        if (DateTime.TryParse(text, out var date))
        {
            return date.ToString("yyyyMMdd");
        }

        return "";
    }
    private void AppendPlannedBacktestDataUsage(IReadOnlyCollection<string> strategies)
    {
        var pairs = (_pairs.Text ?? "")
            .Split(["\r\n", "\n", ",", ";"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(pair => pair.ToUpperInvariant())
            .ToList();
        var timeframe = _timeframe.SelectedItem?.ToString() ?? _downloadTimeframe.SelectedItem?.ToString() ?? "5m";
        var timerange = string.IsNullOrWhiteSpace(_timerange.Text) ? "未限制，使用本地数据可用范围" : _timerange.Text.Trim();

        AppendLine($"""
========== 本次回测将使用 ==========
策略：{string.Join(", ", strategies)}
交易对：{string.Join(", ", pairs.DefaultIfEmpty("配置中未读取到交易对"))}
K线周期：{timeframe}
时间范围：{timerange}
说明：实际可用时间以“检查本地数据”显示的 From/To 为准；策略自身 timeframe 或配置 timeframe 可能会影响最终使用周期。
================================
""");
    }

    private List<BacktestResultRecord> LoadBacktestResultRecords()
    {
        var resultDir = Path.Combine(_repoRoot, "user_data", "backtest_results");
        if (!Directory.Exists(resultDir)) return [];

        return Directory.EnumerateFiles(resultDir, "*.meta.json")
            .Select(ReadBacktestResultRecord)
            .Where(record => record is not null)
            .Select(record => record!)
            .OrderByDescending(record => record.RunTime)
            .ToList();
    }

    private BacktestResultRecord? ReadBacktestResultRecord(string metaPath)
    {
        try
        {
            var baseName = Path.GetFileName(metaPath).Replace(".meta.json", "", StringComparison.OrdinalIgnoreCase);
            var zipPath = Path.Combine(Path.GetDirectoryName(metaPath)!, $"{baseName}.zip");
            if (!File.Exists(zipPath)) return null;

            var root = JsonNode.Parse(File.ReadAllText(metaPath))?.AsObject();
            if (root is null || root.Count == 0) return null;

            var strategies = root.Select(item => item.Key).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var first = root.First().Value?.AsObject();
            var timeframe = first?["timeframe"]?.GetValue<string>() ?? "?";
            var from = FromUnix(first?["backtest_start_ts"]?.GetValue<long?>());
            var to = FromUnix(first?["backtest_end_ts"]?.GetValue<long?>());

            return new BacktestResultRecord(
                zipPath,
                metaPath,
                File.GetLastWriteTime(metaPath),
                strategies,
                timeframe,
                from,
                to);
        }
        catch
        {
            return null;
        }
    }

    private string BuildBacktestRecordAnalysisText(BacktestResultRecord record)
    {
        var comparison = BuildBacktestRecordComparisonText(record);
        var jsonSnippet = ReadMainBacktestJson(record.ZipPath, 12000);
        return $"""
========== 历史回测记录 ==========
文件：{Path.GetFileName(record.ZipPath)}
生成时间：{record.RunTimeText}
策略：{record.StrategyText}
K线周期：{record.Timeframe}
测试数据范围：{record.RangeText}

{comparison}

========== 原始结果片段 ==========
{jsonSnippet}
================================
""";
    }

    private string BuildBacktestRecordComparisonText(BacktestResultRecord record)
    {
        try
        {
            var json = ReadMainBacktestJson(record.ZipPath);
            if (string.IsNullOrWhiteSpace(json)) return "没有读取到回测结果 JSON。";

            var root = JsonNode.Parse(json)?.AsObject();
            var comparison = root?["strategy_comparison"]?.AsArray();
            if (comparison is null || comparison.Count == 0) return "这条回测记录没有策略对比数据。";

            var rows = comparison
                .Select(node => node?.AsObject())
                .Where(node => node is not null)
                .Select(node => new BacktestJsonComparisonRow(
                    node!["key"]?.GetValue<string>() ?? "?",
                    node!["trades"]?.GetValue<int>() ?? 0,
                    node!["profit_total_pct"]?.GetValue<decimal>() ?? 0,
                    node!["winrate"]?.GetValue<decimal>() ?? 0,
                    node!["profit_factor"]?.GetValue<decimal>() ?? 0,
                    node!["sharpe"]?.GetValue<decimal>() ?? 0,
                    node!["max_drawdown_account"]?.GetValue<decimal>() ?? 0))
                .OrderByDescending(row => row.TotalProfitPercent)
                .ToList();

            if (rows.Count == 0) return "没有解析到策略对比指标。";

            var output = new StringBuilder();
            output.AppendLine("策略结果对比（按总收益率排序）");
            output.AppendLine("排名 | 策略 | 交易数 | 总收益率 | 胜率 | 盈亏因子 | 夏普 | 最大回撤");
            output.AppendLine("--- | --- | --- | --- | --- | --- | --- | ---");
            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                output.AppendLine($"{index + 1} | {row.Name} | {row.Trades} | {row.TotalProfitPercent:0.##}% | {row.Winrate * 100:0.##}% | {row.ProfitFactor:0.##} | {row.Sharpe:0.##} | {row.Drawdown * 100:0.##}%");
            }

            var best = rows[0];
            output.AppendLine();
            output.AppendLine(best.TotalProfitPercent > 0
                ? $"当前最好：{best.Name}，总收益率 {best.TotalProfitPercent:0.##}%。还需要扩大币种、时间范围和 dry-run 验证。"
                : "当前这组策略总收益率都不理想，不建议直接进入实盘。");
            return output.ToString();
        }
        catch (Exception ex)
        {
            return $"读取回测记录失败：{ex.Message}";
        }
    }

    private static string ReadMainBacktestJson(string zipPath, int maxChars = int.MaxValue)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        var entry = archive.Entries.FirstOrDefault(item =>
            item.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            && !item.FullName.EndsWith("_config.json", StringComparison.OrdinalIgnoreCase));
        if (entry is null) return "";

        using var stream = entry.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var text = reader.ReadToEnd();
        return text.Length > maxChars ? text[..maxChars] : text;
    }

    private static string FromUnix(long? timestamp)
    {
        if (timestamp is null or <= 0) return "?";
        return DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    private static string ToFreqtradeDate(string value)
    {
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date)
            ? date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)
            : "";
    }

    private static List<LocalDataRow> ParseLocalDataRows(string output)
    {
        var rows = new List<LocalDataRow>();
        foreach (var line in output.Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            if (!line.Contains('│')) continue;

            var columns = line
                .Split('│')
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .ToList();

            if (columns.Count < 6) continue;
            if (columns[0].Equals("Pair", StringComparison.OrdinalIgnoreCase)) continue;
            if (!int.TryParse(columns[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var candles)) continue;

            rows.Add(new LocalDataRow(columns[0], columns[1], columns[2], columns[3], columns[4], candles));
        }

        return rows;
    }

    private sealed record LocalDataRow(
        string Pair,
        string Timeframe,
        string CandleType,
        string From,
        string To,
        int Candles)
    {
        public string SelectionKey => $"{Pair}|{Timeframe}|{CandleType}";
        public bool HasTimerange => !string.IsNullOrWhiteSpace(From) && From != "?" && !string.IsNullOrWhiteSpace(To) && To != "?";
        public string DisplayText => $"{Pair}  {Timeframe}  {From} 到 {To}";

        public static LocalDataRow? FromFile(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var match = Regex.Match(name, @"^(.+)-([0-9]+[mhdw])$", RegexOptions.IgnoreCase);
            if (!match.Success) return null;

            var pair = match.Groups[1].Value.Replace("_", "/");
            var timeframe = match.Groups[2].Value;
            return new LocalDataRow(pair, timeframe, "spot", "?", "?", 0);
        }
    }

    private sealed record BacktestResultRecord(
        string ZipPath,
        string MetaPath,
        DateTime RunTime,
        IReadOnlyList<string> Strategies,
        string Timeframe,
        string From,
        string To)
    {
        public string RunTimeText => RunTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        public string StrategyText => Strategies.Count == 0 ? "未知策略" : string.Join(", ", Strategies);
        public string RangeText => $"{From} 到 {To}";
        public string DisplayText => $"{RunTimeText}  |  {Timeframe}  |  {StrategyText}  |  {RangeText}";
    }

    private sealed record BacktestJsonComparisonRow(
        string Name,
        int Trades,
        decimal TotalProfitPercent,
        decimal Winrate,
        decimal ProfitFactor,
        decimal Sharpe,
        decimal Drawdown);

    private void AppendStrategyComparisonSummary(string output)
    {
        var rows = ParseStrategyComparisonRows(output);
        if (rows.Count <= 1) return;

        var ranked = rows
            .OrderByDescending(row => row.TotalProfitPercentValue)
            .ToList();

        var summary = new StringBuilder();
        summary.AppendLine("========== 中文策略对比摘要 ==========");
        summary.AppendLine("排名按“总收益率”从高到低排列。这里只是回测结果，不代表实盘一定赚钱。");
        summary.AppendLine();
        summary.AppendLine("排名 | 策略 | 交易数 | 总收益率 | 总收益 | 胜率 | 回撤");
        summary.AppendLine("--- | --- | --- | --- | --- | --- | ---");

        for (var index = 0; index < ranked.Count; index++)
        {
            var row = ranked[index];
            summary.AppendLine($"{index + 1} | {row.Name} | {row.Trades} | {row.TotalProfitPercent} | {row.TotalProfit} | {row.WinStats} | {row.Drawdown}");
        }

        var best = ranked[0];
        summary.AppendLine();
        summary.AppendLine(best.TotalProfitPercentValue > 0
            ? $"当前回测里表现最好的是 {best.Name}，总收益率 {best.TotalProfitPercent}。建议继续扩大时间范围和币种验证，不要直接实盘。"
            : "这组策略在当前数据范围内全部没有正收益。建议先不要用于实盘，优先检查策略逻辑、市场环境和回测时间范围。");
        summary.AppendLine("====================================");
        AppendLine(summary.ToString());
    }

    private static List<StrategyComparisonRow> ParseStrategyComparisonRows(string output)
    {
        var markerIndex = output.LastIndexOf("STRATEGY SUMMARY", StringComparison.OrdinalIgnoreCase);
        if (markerIndex < 0) return [];

        var tableText = output[markerIndex..];
        var rows = new List<StrategyComparisonRow>();
        foreach (var line in tableText.Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            if (!line.Contains('│')) continue;

            var columns = line
                .Split('│')
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .ToList();

            if (columns.Count < 8) continue;
            if (columns[0].Equals("Strategy", StringComparison.OrdinalIgnoreCase)) continue;
            if (!int.TryParse(columns[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var trades)) continue;

            rows.Add(new StrategyComparisonRow(
                columns[0],
                trades,
                columns[3],
                columns[4],
                ExtractDecimal(columns[4]),
                columns[6],
                columns[7]));
        }

        return rows;
    }

    private sealed record StrategyComparisonRow(
        string Name,
        int Trades,
        string TotalProfit,
        string TotalProfitPercent,
        decimal TotalProfitPercentValue,
        string WinStats,
        string Drawdown);

    private static Dictionary<string, string> ParseBacktestMetrics(string output)
    {
        var metrics = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in Regex.Matches(output, @"│\s*([^│]+?)\s*│\s*([^│]+?)\s*│"))
        {
            var key = match.Groups[1].Value.Trim();
            var value = match.Groups[2].Value.Trim();
            if (!string.IsNullOrWhiteSpace(key) && !metrics.ContainsKey(key))
            {
                metrics[key] = value;
            }
        }

        return metrics;
    }

    private static void AppendMetric(StringBuilder summary, Dictionary<string, string> metrics, string key, string label)
    {
        if (metrics.TryGetValue(key, out var value))
        {
            summary.AppendLine($"{label}：{value}");
        }
    }

    private static string BuildBacktestVerdict(Dictionary<string, string> metrics)
    {
        var profitText = metrics.GetValueOrDefault("Total profit %", "0");
        var factorText = metrics.GetValueOrDefault("Profit factor", "0");
        var profit = ExtractDecimal(profitText);
        var factor = ExtractDecimal(factorText);

        if (profit <= 0 || factor < 1)
        {
            return "判断：这次回测不适合实盘。总收益为负或盈亏因子小于 1，说明亏损大于盈利。";
        }

        if (profit > 0 && factor >= 1.2m)
        {
            return "判断：结果有进一步观察价值，但仍需要做更长周期回测和模拟交易。";
        }

        return "判断：结果偏弱，建议继续调整策略并扩大回测周期。";
    }

    private static decimal ExtractDecimal(string text)
    {
        var match = Regex.Match(text, @"-?\d+(?:\.\d+)?");
        return match.Success ? decimal.Parse(match.Value, CultureInfo.InvariantCulture) : 0;
    }

    private void AppendLine(string text)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {text.Trim()}{Environment.NewLine}{Environment.NewLine}";
            foreach (var output in _outputBoxes)
            {
                output.Text += line;
                output.CaretIndex = output.Text.Length;
            }
        });
    }
     
    private string ConfigPath() => Path.Combine(_repoRoot, "user_data", "config.json");
    private string StrategiesDir() => Path.Combine(_repoRoot, "user_data", "strategies");
    private string StrategyPath() => StrategyPath(CurrentStrategyName());
    private string StrategyPath(string strategyName) => Path.Combine(StrategiesDir(), $"{strategyName}.py");
    private string AiSettingsPath() => Path.Combine(_repoRoot, "user_data", "ai_settings.local.json");

    private static void OpenUrl(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    private static void OpenFolder(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    private static void OpenFile(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    private static string FindRepoRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (File.Exists(Path.Combine(current, "docker-compose.yml")) && Directory.Exists(Path.Combine(current, "user_data")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName ?? "";
        }

        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    }
}

internal static class ControlExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
