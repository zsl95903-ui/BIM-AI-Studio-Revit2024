# 2024 工作流移植记录

参考 [2027 AgentLoop](https://github.com/zsl95903-ui/BIM-AI-Studio-App/blob/e7e8e4a/host/hybrid-ui/RevitAi.Core/Agent/AgentLoop.cs)、[原工具实现](https://github.com/zsl95903-ui/BIM-AI-Studio/tree/805e1f3) 与 [2024 基线](https://github.com/zsl95903-ui/BIM-AI-Studio/tree/912c766/revit2024)。仅包含开源代码及自主实现。旧闭源安装版的内部流程无法逐项确认。

| 环节 | 2024 对应入口 | 边界 |
|---|---|---|
| 项目快照与绑定 | RevitHost.ReferenceContext、BindReference | 每次侧栏模型请求前校验已绑定项目，切换文档后不可沿用旧任务 |
| 历史与附件 | Conversation、Attachments、VectorDrawing | 同一项目、服务、模型保留最多 8 组问答，附件传摘要。默认仅驻留内存。可在工具页新建、列出、手动加密保存、恢复、明文导出或删除问答。按项目路径、项目标识与服务隔离，不恢复旧审批和附件 |
| 工具发现 | ReferenceTools、AgentSession.Add | 关键词初筛，按需发现。工具窗口已满时轮换普通定义，保留发现与分页工具 |
| 执行循环 | AgentSession.Run、ModelApi | OpenAI 兼容调用、DSML 和旧 JSON，最多 100 轮及 160 次工具预算，取消或连续错误会提前结束 |
| 回执与压缩 | AgentSession.Feedback、Request | 关联调用 ID，记录耗时、错误及结果。较长历史压缩旧结果，保留最近六项。节选不得用于写入判断 |
| 写入与续跑 | Panel、SidebarExecution、JobInbox | 参考工具经用户确认后回填同轮结果。任务计划和 CSV 有各自的确认流程。未开放任意代码执行 |
| 原生建模 | runtime2024、NativePlanHost | 2024 独立 .NET Framework 4.8 实现，屋顶、楼梯、MEP、标注等需按项目和工具分别验收 |
| 外部接入 | 可选通道适配器 | 构建时编入 C# 适配器。MCP 与 JS SDK 独立进程调用，宿主负责授权和事务 |

界面保留 WPF，未照搬 2027 WebView2、专用命令处理器及完整原始工具轨迹持久化。开发版通过离线测试和模拟文档管道测试，不代表完整实机或闭源功能对等。未对 2027 安装环境进行修改。
