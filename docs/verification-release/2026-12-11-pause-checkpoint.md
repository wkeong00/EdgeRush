# 2026-12-11 历史暂停断点

> **已于 2026-12-13 恢复并完成本轮检查。** main 的源码提交 `9a6a1f4` 已包含修订后的实现。请读[新记录](2026-12-13-release-hardening.md)和[最新交接](../11-项目现状与跨电脑交接.md)。下文仅还原 12 月 11 日当时状态，当前分支无需重放补丁。

日期：2026-12-11，Asia/Singapore。**用户明确要求暂停，约五小时后由用户通知继续。当前不要自动继续开发、测试、发信、发布或注册。**

## 已确认的正式进度

- 本轮开工基线为GitHub main `9926293a934484e49cf762b6aa9b9767a6dd171e`。该提交包含Mintegral原会话跟进成功的记录。
- TapTap游戏34316465／V-20261211仍未发布，部分商店草稿已保存；没有上传正式APK、送审或开放下载。
- Mintegral原询问及一次另获授权的跟进均已发送；本轮没有查询新回复或再发信，广告资格仍待。
- 正式SDK、正式签名APK、实体Android验收、备份恢复、商店真实截图、收入和到账仍未完成。

## 本轮代码断点

以下是**本地未提交、未编译／未运行验收的草稿**，不是完成声明。用户暂停时已停止代码子任务。

| 文件 | 已写入的草稿／尚需复核 |
| --- | --- |
| `Assets/Scripts/Systems/Ads.cs` | 将正常关闭与奖励资格分开；Show返回完成守卫并支持取消回调；允许先关后奖，错误／恢复取消封闭后续奖励；新增开发Mock CloseThenReward。必须完整审查生命周期、旧show与新show隔离、回调重复和销毁 |
| `Assets/Scripts/Core/GameApp.cs` | 复活待确认状态、上下文取消，结算翻倍与Daily迟到奖励的表现刷新草稿；须审查同步回调、取消与新局隔离，禁止结算后复活 |
| `Assets/Scripts/UI/GameScreens.cs` | 复活等待奖励页面及显式继续结算入口；实际按钮、系统返回、暂停／倒计时仍需测试 |
| `Assets/Editor/AdBuildValidation.cs` | 回调守卫断言改为允许正常关闭后的单次奖励，取消拒绝后续奖励；尚未执行；原广告平台发布阻断仍保留 |
| `Assets/Scripts/UI/UiRoot.cs` | 现有0.5秒刷新周期内检测日期变化，只刷新可见签到／任务；不依赖Ads存在；未运行验收 |
| `Assets/Scripts/UI/MetaScreens.cs` | 皮肤广告迟到奖励刷新当前车库，重复回调／提示幂等草稿；未运行验收 |
| `Assets/Editor/UiStateChecks.cs`及`.meta` | 已增加15项真实UI状态断言入口`UiStateChecks.Run()`；需要Play Mode、闲置Menu与`-edgeRushVerification`；尚未运行 |

**修正一项审查误报：**主菜单已有模态页Hide时的金币刷新，不能再称这是待修bug。现有钩子保留；新增0→50→返回菜单断言用于复核。跨午夜不刷新和先关后奖被丢弃是确认的问题。

广告子任务在新增完整`AdCallbackChecks.cs`之前被暂停；该文件当前不存在。恢复后须先检查实际文件，不假定测试已写完。现有`OptimizationVerification.cs`会枚举所有MockAdOutcome，却只把Success视作有奖励；新增CloseThenReward后须更新预期，且不要无意覆盖历史35张验收图。

## Unity环境断点

- 沿用用户此前允许更新CLI的授权，官方检查后从1.0.1更新到**1.3.0**，实际安装成功；Editor仍锁定**6000.6.7f1**，Pipeline仍1.0.0，没有升级项目包。
- CLI提示可配置Codex插件，但没有执行`unity setup codex`，已有插件继续沿用。
- `unity status`与等待30秒均无可达实例；`pipeline editors`显示工程在运行但服务不可达，不能据此声称已连上Editor。
- 使用CLI启动本工程隔离验证：`--editor-version 6000.6.7f1 --batchmode --args "-edgeRushVerification" --until-ready --timeout 55`。返回`OPEN_READY_TIMEOUT`、`lastSeen:noServer`，报告启动PID **20552**且仍运行；并提示 **Session expired，需unity auth login**。
- 用户暂停时没有进一步诊断、强杀、丢弃场景、重启、登录、接受条款或运行Play Mode／检查。恢复先核对该进程、实际Editor／日志及登录状态，避免重复启动；不能把本次超时当作编译通过或安全模式结论。
- `-edgeRushVerification`使GameApp使用忽略目录`Temp/VerificationSave`且关闭PlayerPrefs备份，避免验证改动正常玩家存档；但本次尚未进入验证。

## 跨电脑保存方式

实际源码草稿保留本机工作区，**没有直接提交到main的游戏代码**。为防仅clone GitHub丢失草稿，另保存[范围明确的WIP补丁](2026-12-11-release-hardening-wip.patch)，仅含上表六份已有文件和两份新增UI检查文件，排除旧06、签名helper、Recovery、密钥、凭据和私密附录。

原电脑已有这些修改，**不要重复应用补丁**。在另一台电脑，先确认工作区干净且源码仍匹配上述9926293基线；核对补丁内容后可用：

```powershell
git apply --check docs/verification-release/2026-12-11-release-hardening-wip.patch
git apply docs/verification-release/2026-12-11-release-hardening-wip.patch
```

若check不通过，停止并对比文件，不强制覆盖。补丁是未完成的续接材料，不是正式发布版本或运行证据。签名文件和完整私密附录仍须用户另行迁移。

## 用户恢复后依次做

1. 读本断点、07／11及git status，确认本机草稿或在新电脑安全恢复补丁；保留旧06、签名helper、Recovery差异。
2. 先审查广告草稿并补完真实AdManager／假Provider的异常顺序测试：奖励→关、关→奖、重复、失败／恢复／销毁、旧A回调不影响新B、复活取消／新局、翻倍／签到／皮肤持久化与UI。
3. 核对Unity启动超时和过期会话，恢复可用的隔离Editor；不改锁定版本、不自动接受新条款。
4. 运行Development、Editor和非Development离线编译；在实际Editor运行回调、经济及UI断言，进入一次隔离Play Mode确认帧推进及相关流程，记录Console与实际结果。失败则修复，不能沿用旧APK测试当新代码证据。
5. 代码加固通过后再提交源码与新验收记录到GitHub；继续广告资格、真实SDK及实体设备等外部依赖。当前不改成Play或无广告公开首发。
