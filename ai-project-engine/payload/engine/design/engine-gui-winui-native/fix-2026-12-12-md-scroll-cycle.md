# /fix 报告：技术栈 markdown 阅读器滚动崩溃（2026-12-12）

## 问题陈述
用户在技术栈详情的 markdown 阅读器里往下翻，客户端直接崩溃。实例日志在崩溃时刻（启动后 93 秒）记录
`Layout cycle detected. Layout could not complete.`；WER 事件 21:35:33（Application Error/1000）：
出错模块 Microsoft.UI.Xaml.dll，异常代码 0xc000027b（XAML 布局死循环 failfast）。

## 根因
MarkdownView 表格块的窄列实现为 `Width="Auto" MaxWidth="160"`：Auto 列按内容度量、单元格
（RichTextBlock，换行）高度依赖列宽——两者构成度量反馈环；文档阅读器根是 ItemsRepeater 块级虚拟化，
滚动反复 realize/重测，命中该环即 XAML 布局死循环 → 原生层 failfast。属 microsoft-ui-xaml #6637/
#3989 一类的「内容度量在布局中变化」问题（公开_workaround_即消除度量反馈或给内嵌元素显式尺寸）。

## 改了什么
- `Views/Controls/MarkdownView.Render.cs` AddTable：窄列 `Auto + MaxWidth=160` → 固定 `Width=120`
  （列宽分类规则不变：≤12 字符仍算窄列）；附根因注释
- `App.xaml.cs`：全局未处理异常日志加异常类型 + 栈首帧（今后这类 failfast 的日志可直接指到打环代码）
- `engine/design/engine-gui-winui-native/12-design-p3.md`：版本表加 v1.3 修订行

## 验证了什么
- dotnet build 0 警告 0 错误
- 元素级冒烟全量 237/237 exit 0（表格断言、P3 段全过——窄列改固定宽不影响文本断言）
- 隔离实例滚动探针（真实栈资产 3 个 .md 各 22 秒爆式滚轮 + 回滚，宽窗口 2400×1300）：无崩溃、日志零异常

## 没验证什么
- 用户原始场景的**精确复现**未达成（4 轮探针滚动未触发同一死循环——合成文档与用户所读文档形态有差异），
  修复依据是错误类别证据（Layout cycle + Auto 度量反馈 + 公开同类案例）而非精确复现
- 用户真机复测（修复后同一阅读器同一文档滚动）
- 全量门控未跑（本轮为 /fix 轻量验证；如需升级用 /validate）
