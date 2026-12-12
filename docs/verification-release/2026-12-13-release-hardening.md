# Edge Rush · 2026-12-13 发布前检查及 Android 内测包

日期按 Asia/Singapore。源码 [9a6a1f4](https://github.com/wkeong00/EdgeRush/commit/9a6a1f48def098e0f225ec539dd3ee856a83a39a)，从 `ce0c6f1` 的 12 月 11 日暂停点恢复。已核对本机有原草稿，再完成修改和验证。当前 main 不应重放 [旧补丁](2026-12-11-pause-checkpoint.md)。

**结论**　隔离 Editor 和 Play Mode 检查共 298 项通过，新 Development APK 已生成并静态核验。包内有 Mock，使用 Debug 签名。未提交商店，无正式投放或收入。11 月 25 日 [模拟器记录](2026-11-25-android-emulator-smoke.md)仅对应旧包。

## 1. 本轮代码

- `AdManager` 将展示结束和奖励确认分开。正常关闭后允许同一次展示的首次合法奖励，只有明确跳过、失败或取消才封闭尚未获得的资格。已入账的奖励不会被后续失败撤销。旧展示的迟到事件不能关闭新广告或改变其音量。销毁后拒收回调，不建立无限增长的待领奖励列表。
- 复活绑定当前跑局。先关闭时暂停等待，玩家可主动继续结算，离开后迟到的奖励不能影响新一局。翻倍绑定原局和基础金币，按局记录回执。每日奖励和皮肤进度在回调到达时保存，按可见页面刷新。菜单金币和每日／任务跨日显示已回归。
- 每轮初始化、单个广告位加载各最多尝试 4 次，超时 20 秒。失败退避期间保持单个在途请求，等待前台恢复时才解锁已耗尽的下一轮，保留原退避时间。**没有监听或证明真实网络恢复。** 测试通过受控 Provider 和调整内部计时模拟断网、无填充、超时及旧请求迟到。
- 仅运行时构造的字段标记为不参与 Unity 序列化。首次执行旧版发布检查时，写入 Android API 23 触发一条编辑器错误。将旧值迁移逻辑独立验证，实际写入 API 26，保留高于最低要求的配置。复测通过，未清理 Console 来掩盖历史错误。

## 2. 验证范围

| 环境或入口 | 最终运行结果 |
| --- | --- |
| `tools/compilecheck.ps1` | Development 117、Editor 9、普通运行时 117 个源文件分别编译通过，文件数不计入断言 |
| Unity 6000.6.7f1 / CLI 1.3.0 / Pipeline 1.0.0 | 本地 Android 批处理实例，`-edgeRushVerification` 隔离存档，重编译无错误。CLI 未登录，本次没有新增账号或改云端配置 |
| `ReleaseSetupChecks.Run` | 71 项，模拟配置、场景列表和签名引用还原 |
| `ReleaseBuildRegressionChecks.Run` | 13 项，合成发布配置，未签出正式包 |
| `AdRegressionChecks.Run` | 11 项，广告开关、正式 ID 及回调守卫 |
| `GameplayChecks.Run` | 24 项，输入及保护时钟 |
| `EconomyChecks.RunAll` | 59 项，存档、经济、奖励和签到 |
| `UiStateChecks.Run` | 15 项，钱包与日期变化 |
| `AdCallbackChecks.Run` | 86 项，含新加的 17 项超时／恢复检查。覆盖先关后奖、同帧、重复、后台线程、失败、切页、广告交错、销毁、复活／翻倍／每日／皮肤和存档重读 |
| [verify-playmode.cs](../../tools/verify-playmode.cs) | 另计 19 项连续流程，最终帧 412 → 1441。教学、五种模拟广告顺序、前三局保护和第四局资格、暂停、金币、碰撞、复活、频控、结算及迟到奖励持久化均通过 |

编辑器 178 项，Play Mode 120 项。上述计数排除了重复运行。脚本入口见[工具说明](../../tools/README.md)。脚本有控制性输入、计时和碰撞，未模拟全部真实触摸，未重拍原 35 张截图。编辑器恢复停止状态和原自动推进设置。最终构建后 Console 实时为 0 错误、3 警告，历史流中仍保留首次 API 23 错误，复测无新增。仅关闭了本轮无未保存更改的批处理实例。

Unity 插件参考文件包括 `SKILL.md`、`unity-cli.md`、`unity-pipeline.md`、`projects-templates.md`、`integration-advanced.md`、`auth-license-cloud.md`、`playmode-verification-loop.md`、`diagnostics-maintenance.md`。项目 Pipeline 命令参考为 `scripts.md`、`editor-lifecycle-and-observability.md`、`runtime.md` 和 `build-and-compilation.md`。

## 3. Development 构建与静态复核

| 记录 | 实测 |
| --- | --- |
| 本机文件 | `Builds/Android/EdgeRush-0.1.0-dev-20261213.apk`，Git 忽略，未上传 |
| 构建 | `build_46cb8c22209f`，`Assets/Scenes/Main.unity`，Development + DetailedBuildReport，Succeeded，87,079 ms |
| 实际文件长度 | 37,322,367 bytes |
| SHA-256 | `F8D13BE13A4BBB966E46CF3690E5C15C36858AFDD24B889F1B2CFC9316E8BC4E` |
| 身份 | Edge Rush / `com.gizmobyte.edgerush` / 0.1.0 (1)，可调试，ARM64，min 26，target 与 compile 36 |
| 证书 | Android Debug，单签名，APK v2 验证通过。公钥证书 SHA-256 为 `E1EAD17F5CCEAD2A2EDE797217040F76C568472F5AC0FD979B2DD591E0EF3B32`，与 11 月旧 Debug 包一致 |
| 权限 | INTERNET，VIBRATE，包内 DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION |
| 16 KB 对齐 | build-tools 36.0.0 的 `zipalign -c -P 16 4` 返回 0。逐库读取 ELF64，6 个原生库的 22 个 LOAD 段均为 16384。未在 16 KB 设备运行 |
| 内容 | 89 个程序集，Pipeline 仅 `Unity.Pipeline.Attributes.dll`。IL2CPP 元数据有隐私页 URL、MockAdProvider、MockAdScreen、CloseThenReward、继续结算文案，未见 AdMobProvider 或两种 Editor 探针类型 |
| 警告 | 0 错误，3 条 UAC0009 指向 Ads.cs 中的 DEVELOPMENT_BUILD。14 条原 UAC1001 未再出现。后续换编译条件前须分别验证开发包保留 Mock、正式包排除 Mock |

先预检目标、场景和独立输出路径，临时切至 Debug 签名。构建结束在 finally 还原并回读自定义签名启用、别名存在、AAB 关闭、包名及最低 API，`ProjectSettings` 无差异。旧 `dev-ready.apk` 仍在且 SHA-256 与 [11 月记录](2026-11-16-android-dev-build.md)一致。两个 Debug 包沿用 versionCode 1，无法证明正式渠道的递增版本升级。

## 4. 设备验证从哪里继续

本次未检测到已连接的 Android／ADB 设备，BlueStacks 当时未运行。新版 APK 尚未安装。下一步可在原 Pie64 测试实例确认旧版最佳成绩和余额，再用同签名新版做保留数据的更新测试。若提示需要卸载、清数据或覆盖其他应用，先停止。以操作前实际数值为准，不能把 11 月的历史分数当作当前存档。

安装后先核对旧存档，测试普通结算、可选复活、翻倍、跳过与返回、签到后菜单余额、重启后金额。只测有 Development 标记的模拟广告。用日期、APK 指纹、测试环境和前后余额记录结果。正式签名切换、实体设备和真实 SDK 另验。

## 5. 发行和商业化的边界

- 公开[主页](https://wkeong00.github.io/EdgeRush/)、[隐私](https://wkeong00.github.io/EdgeRush/privacy.html)、[支持](https://wkeong00.github.io/EdgeRush/support.html)在桌面宽 1280 和 360×800 窄屏下复核。首屏和导航可读，抽查正文和导航无横向溢出，隐私与支持的联系链接正确。未发信。当前仅适用内部 Mock 说明，真实 SDK 确定后更新。
- [TapTap 公众页](https://taptap.io/app/34316465)本次显示 404。沿用现有游戏和商店草稿，不重复建条目。[Mintegral 回信与申请](../12-Mintegral资格核实与询问草稿.md)仅指明申请顺序，缺少 TapTap 独家投放、个人结算及技术方案确认。
- 后续按 [07](../07-TapTap国际版上线与广告盈利执行清单.md) 和 [11](../11-项目现状与跨电脑交接.md) 继续。候选 SDK、隐私、签名备份恢复、正式 APK、实体设备、真实截图、审核下载、有效广告收入和结算须单独验证。
