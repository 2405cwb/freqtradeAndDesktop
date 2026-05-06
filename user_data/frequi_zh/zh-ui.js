(function () {
  const dict = new Map(Object.entries({
    "Freqtrade bot Login": "Freqtrade 机器人登录",
    "Welcome to the Freqtrade UI": "欢迎使用 Freqtrade 控制台",
    "This page allows you to control your trading bot.": "你可以在这里控制交易机器人。",
    "Have fun -": "祝使用顺利 -",
    "wishes you the Freqtrade team": "Freqtrade 团队",
    "API Url": "API 地址",
    "API URL required": "需要填写 API 地址",
    "Username": "用户名",
    "Password": "密码",
    "Login": "登录",
    "Logout": "退出登录",
    "Save": "保存",
    "Cancel": "取消",
    "Close": "关闭",
    "Confirm": "确认",
    "Refresh": "刷新",
    "Reload": "重新加载",
    "Add": "添加",
    "Copy": "复制",
    "Delete": "删除",
    "Actions": "操作",
    "Settings": "设置",
    "Dashboard": "仪表盘",
    "Trading": "交易",
    "Trades": "交易记录",
    "Trade history": "历史交易",
    "Open Trades": "当前持仓",
    "Open trades": "当前持仓",
    "Currently no open trades.": "当前没有持仓。",
    "No open Trades.": "当前没有持仓。",
    "No Trades to show.": "没有交易可显示。",
    "No closed trades so far.": "目前还没有已关闭交易。",
    "Balance": "余额",
    "Bot Name": "机器人名称",
    "Bot name": "机器人名称",
    "Available bots": "可用机器人",
    "Add new bot": "添加机器人",
    "Bot not found": "未找到机器人",
    "Bot not running...": "机器人未运行...",
    "Bot seems to be offline... - retrying later": "机器人似乎离线，稍后重试",
    "Status": "状态",
    "Live": "实盘",
    "Dry": "模拟",
    "Dry-Run": "模拟交易",
    "Offline": "离线",
    "Start Trading": "开始交易",
    "Stop Bot": "停止机器人",
    "Pause - Stop Entering": "暂停开仓",
    "Stop Trading - Also stops handling open trades.": "停止交易，同时停止处理当前持仓。",
    "Force exit all": "强制全部退出",
    "ForceExit all": "强制全部退出",
    "Cancel open orders": "取消未成交订单",
    "Pair": "交易对",
    "Pairlist": "交易对列表",
    "Pair Locks": "交易对锁定",
    "Delete Lock": "删除锁定",
    "Reason": "原因",
    "Until": "直到",
    "Strategy": "策略",
    "Strategy parameters": "策略参数",
    "This strategy has no parameters.": "该策略没有参数。",
    "Strategy settings": "策略设置",
    "Timeframe": "K线周期",
    "Chart": "图表",
    "Charts": "图表",
    "Profit": "收益",
    "Closed Profit": "已实现收益",
    "Open Profit": "浮动收益",
    "Cumulative Profit": "累计收益",
    "Profit Distribution": "收益分布",
    "Profit %": "收益率 %",
    "Profit factor": "收益因子",
    "ROI all trades": "全部交易 ROI",
    "ROI closed trades": "已关闭交易 ROI",
    "Win / Loss": "盈利 / 亏损",
    "Winrate": "胜率",
    "W/L": "胜/负",
    "Best performing": "表现最佳",
    "Performance": "表现",
    "General": "总览",
    "Summary": "摘要",
    "Metric": "指标",
    "Value": "数值",
    "Count": "数量",
    "Long": "做多",
    "Short": "做空",
    "Entries": "入场",
    "Exits": "出场",
    "Enter tag": "入场标签",
    "Exit Reason": "退出原因",
    "Exit Tag": "退出标签",
    "Mix Tag": "混合标签",
    "Avg. Duration": "平均持仓时长",
    "First Trade opened": "第一笔开仓",
    "Latest Trade opened": "最近开仓",
    "Bot started": "机器人启动时间",
    "Trading volume": "交易量",
    "Total Trade count": "总交易数",
    "Closed Trades": "已关闭交易",
    "Trade Detail": "交易详情",
    "Current Rate": "当前价格",
    "Open Rate": "开仓价格",
    "Open date": "开仓时间",
    "Close date": "平仓时间",
    "Amount": "数量",
    "Filter": "筛选",
    "All": "全部",
    "All Trades": "全部交易",
    "Date": "日期",
    "Logs": "日志",
    "Reload Logs": "重新加载日志",
    "Scroll to bottom": "滚动到底部",
    "Backtesting": "回测",
    "Backtesting settings": "回测设置",
    "Backtesting parameters": "回测参数",
    "Backtesting summary": "回测摘要",
    "Run backtest": "运行回测",
    "Backtest running:": "回测运行中：",
    "Available results:": "可用结果：",
    "Load Results": "加载结果",
    "Compare results": "比较结果",
    "Analyze result": "分析结果",
    "Delete result": "删除结果",
    "Visualize result": "可视化结果",
    "Visualize summary": "可视化摘要",
    "Winning Trades": "盈利交易",
    "Losing Trades": "亏损交易",
    "Winning trades": "盈利交易",
    "Losing trades": "亏损交易",
    "Wins": "盈利次数",
    "Losses": "亏损次数",
    "Draws": "打平次数",
    "Win Rate": "胜率",
    "Total Profit": "总收益",
    "Tot Profit %": "总收益率 %",
    "Avg Profit %": "平均收益率 %",
    "Market change %": "市场变化 %",
    "Max open trades:": "最大同时持仓：",
    "Stake amount:": "每笔金额：",
    "Starting capital:": "初始资金：",
    "Use config default": "使用配置默认值",
    "Use strategy default": "使用策略默认值",
    "Unlimited stake": "不限金额",
    "Days": "天",
    "Weeks": "周",
    "Months": "月",
    "Years": "年",
    "Weekday": "星期",
    "Download Data": "下载数据",
    "Downloading Data": "正在下载数据",
    "Start Download": "开始下载",
    "Days to download": "下载天数",
    "Days to download:": "下载天数：",
    "Select Pairs": "选择交易对",
    "Select timeframes": "选择K线周期",
    "Select Candle Types": "选择K线类型",
    "Pairs from template": "从模板选择交易对",
    "All USDT Pairs": "全部 USDT 现货交易对",
    "All USDT Futures Pairs": "全部 USDT 合约交易对",
    "Erase existing data": "清除已有数据",
    "Prepend data when downloading": "下载时追加历史数据",
    "Spot": "现货",
    "Futures": "合约",
    "Funding Rate": "资金费率",
    "Index": "指数",
    "Mark": "标记价格",
    "Premium Index": "溢价指数",
    "Pairlist not found": "未找到交易对列表",
    "Evaluate pairlist": "评估交易对列表",
    "Save configuration": "保存配置",
    "Blacklist": "黑名单",
    "Config": "配置",
    "Results": "结果",
    "Stake currency:": "计价币种：",
    "FreqUI Settings": "FreqUI 设置",
    "UI settings": "界面设置",
    "UI Version:": "界面版本：",
    "Chart settings": "图表设置",
    "Notification Settings": "通知设置",
    "Backtesting metrics": "回测指标",
    "Candle Color Preference": "K线颜色偏好",
    "Green Up/Red Down": "涨绿跌红",
    "Green Down/Red Up": "跌绿涨红",
    "UTC Timezone": "UTC 时区",
    "Show open trades in header": "在顶部显示当前持仓",
    "Show in title": "在标题中显示",
    "Show pill in icon": "在图标中显示标记",
    "Use Heikin Ashi candles in your charts": "图表使用平均K线",
    "Decide if open trades should be visualized": "是否在图表中显示当前持仓",
    "Reset layout": "重置布局",
    "Reset dynamic layouts to how they were.": "将动态布局重置为默认状态。",
    "Layouts have been reset.": "布局已重置。",
    "Left": "左侧",
    "Right": "右侧",
    "Auto Refresh": "自动刷新",
    "Auto Refresh all bots now": "立即刷新所有机器人",
    "Configure pairlist for bot": "配置机器人的交易对列表",
    "Can Run Backtests": "可运行回测",
    "Candle type selection for data download": "选择下载数据的K线类型",
    "Choose": "选择",
    "Choose Date": "选择日期",
    "Choose Month": "选择月份",
    "Choose Year": "选择年份",
    "Apply": "应用",
    "Accept": "接受",
    "Clear": "清除",
    "Completed": "已完成",
    "N/A": "无"
  }));

  const exact = (text) => dict.get(text.trim());

  function translateNode(node) {
    if (!node || node.nodeType !== Node.TEXT_NODE) return;
    const raw = node.nodeValue;
    if (!raw || !raw.trim()) return;
    const translated = exact(raw);
    if (translated && raw !== translated) {
      node.nodeValue = raw.replace(raw.trim(), translated);
    }
  }

  function translateAttributes(el) {
    if (!(el instanceof Element)) return;
    for (const attr of ["title", "aria-label", "placeholder", "alt"]) {
      const value = el.getAttribute(attr);
      if (!value) continue;
      const translated = exact(value);
      if (translated) el.setAttribute(attr, translated);
    }
  }

  function walk(root) {
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let node;
    while ((node = walker.nextNode())) translateNode(node);
    if (root instanceof Element) {
      translateAttributes(root);
      root.querySelectorAll("*").forEach(translateAttributes);
    }
    document.title = "Freqtrade 控制台";
    document.documentElement.lang = "zh-CN";
  }

  function schedule(root = document.body) {
    clearTimeout(schedule.timer);
    schedule.timer = setTimeout(() => walk(root), 40);
  }

  document.addEventListener("DOMContentLoaded", () => {
    walk(document.body);
    new MutationObserver((mutations) => {
      for (const mutation of mutations) {
        if (mutation.type === "characterData") translateNode(mutation.target);
        for (const node of mutation.addedNodes) {
          if (node.nodeType === Node.TEXT_NODE) translateNode(node);
          else if (node.nodeType === Node.ELEMENT_NODE) schedule(node);
        }
      }
    }).observe(document.body, {
      childList: true,
      subtree: true,
      characterData: true
    });
  });
})();
