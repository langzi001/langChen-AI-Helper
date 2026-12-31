# 命理系统 · 需求文档

在 AI 助手面板「生活」模块中新增「命理」能力：输入四柱八字 → 调用云端聊天大模型 → 生成「人生 K 线」流年运势图 + 多维度命理报告，GDI+ 自绘展示。

## 背景与定位

参考开源项目 [curionox/lifekline](https://github.com/curionox/lifekline)（人生 K 线，八字命理可视化）的**思路**：用股票 K 线形式展示 1–100 岁运势起伏，直观呈现人生「牛市 / 熊市」。

**关键判断**：lifekline 本质 = 「一段中文命理提示词 + 一个 JSON 输出协议 + 一次 `/chat/completions` 调用」，无独立后端、无私有 API。这正好能被本项目的现有能力直接消化：

- **复用聊天接口**：`DeepSeekService.BuildEndpoint` / `ListModelsAsync` / `AnalyzeAsync` 已实现 OpenAI 兼容 `/chat/completions` 调用；
- **复用 AI 配置**：`ConfigService` 的 `AiConfigItem`（baseUrl + 加密 key + 聊天 model）现成；
- **复用页面骨架**：生图页 `ImageGenPage` 的「配置下拉 + 异步调用 + 防重入 + 预览」范式可直接**仿写**（在 `FatePage` 内重新实现，**不引用/不改动**生图页源码）。

## 选型结论

命理是**文本生成**（非生图），走聊天接口。模型复用现有 AI 配置里的聊天模型即可：

| 场景 | 模型 | 说明 |
|---|---|---|
| 默认 | 现有配置的聊天模型 | 4sapi 的 deepseek 系列、智谱 glm 系列均可 |
| 免费兜底 | `glm-4-flash`（智谱） | 已实测免费可用；输出量不大，免费档完全够 |

> 命理单次输出约 100 条流年详批 + 15 个文字字段，估算 3–8k token，远小于生图前整理。免费档或体验包均可承受。

## 文档索引

| 文档 | 内容 |
|---|---|
| [对接文档.md](./对接文档.md) | 复用接口、命理提示词（自研重写）、JSON 输出结构、大运排法、版权与合规 |
| [开发文档.md](./开发文档.md) | 架构复用、改动清单、`FateService`/`FatePage`/`FateKLineRenderer` 代码骨架、导航接入、MVP 分期、测试与打包 |

## 核心设计

- **复用**：`DeepSeekService` 聊天接口、`ConfigService` 加密多配置、`ImageGenPage` 页面范式（仿写）、`MainForm` 导航、`Theme` 配色、GDI+ 渲染（`CatRenderer`/`BallRenderer` 同款思路）。
- **新增**：`Services/FateService.cs`（调用 + 解析）、`Pages/FatePage.cs`（UI）、`Pages/FateKLineRenderer.cs`（GDI+ 画 K 线）。
- **纯 HTTP**：无 GPU / Python / 本地模型依赖，不破坏单文件 exe。
- **异步不阻塞 UI**：命理生成 10–60s，全程 `async/await` + 进度提示。
- **模块自包含（隔离红线）**：新增三文件**不引用生图模块 `ImageService`**，模型过滤/聊天兜底逻辑自带；只读复用 `DeepSeekService`/`ConfigService` 两个共享基础服务且不改其源码；仅 `MainForm` 做最小化导航注册。

## 版权与合规（重要）

- lifekline 仓库**无 LICENSE 文件**，默认「保留所有权利」。因此**不直接复制其提示词文字与代码**，只借鉴**思路**（八字排盘规则、K 线可视化形式均为公共知识）。
- 命理提示词由本项目**自研重写**；JSON 字段沿用其**数据协议约定**（字段名不构成版权保护）。
- 定位为**娱乐 / 文化研究**工具，界面保留「仅供娱乐，理性看待」免责声明。

## 状态

- [x] 需求分析与 lifekline 源码调研（2026-12-31）
- [x] 对接文档 / 开发文档
- [ ] MVP 编码实现（待启动）
