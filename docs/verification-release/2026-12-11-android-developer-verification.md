# Edge Rush：Android 开发者验证与包名注册查核

> 查核日期：2026-12-11（Asia/Singapore）。仅核对 Google 官方公开规则；未登录 Android Developer Console、注册／付费、上传 APK、验证身份或查询本项目的实际注册状态。未读取凭据／私钥，也未更改账号或工程。
>
> 对应 [07 的 I07](../07-TapTap国际版上线与广告盈利执行清单.md)：**公开规则研究完成，实际包名可注册性、签名关联及注册尚未完成**。本记录不能作为 I07 全部完成或应用已获准安装的证据。

## 1. 对当前马来西亚／TapTap.io 路线的结论

截至查核日，没有在官方现行范围中找到“2026-12-11 马来西亚用户从 TapTap 安装即因未注册而一律被阻断”的依据：首阶段针对四个国家及指定商店，**马来西亚和 TapTap 均不在该首阶段名单**。FAQ 也明确，未列入的商店及直接侧载尚不适用该首阶段要求。但这只是阶段性范围判断，不能写成 TapTap 永久豁免，也不保证实际设备安装成功。[官方总览](https://developer.android.com/developer-verification)、[FAQ（页面更新 2026-12-03）](https://developer.android.com/developer-verification/guides/faq?hl=en)

本项目继续保持已确认的马来西亚个人、`com.gizmobyte.edgerush`、TapTap.io-only 路线；**不用为了满足站外 Android 验证而先开 Google Play**。Google 提供独立的 Android Developer Console 站外路径。现有 AdMob、Unity 付款或 TapTap 身份状态不能证明这项 Google 验证已完成。[站外注册指南](https://developer.android.com/developer-verification/guides/android-developer-console)

## 2. 生效时间、地区和设备检查

| 时间／范围 | 官方现行说明 | 本项目含义 |
| --- | --- | --- |
| 2026-09-30 首阶段 | 巴西、印度尼西亚、新加坡、泰国；指定商店；经认证、Android 8／API 26 及以上设备 | 看用户设备所在地区和分发来源，不能仅按开发者是马来西亚人判断 |
| 首阶段商店 | Google Play、HONOR App Market、OPPO App Market、Galaxy Store、Palm Store、V-Appstore、GetApps | TapTap 不在名单中 |
| 2027-01 开始 | 全球扩展首先与 Google Play、Galaxy Store、Honor、Oppo、Xiaomi、Transsion、Vivo 七家合作 | 是逐步推出计划，不是“1 月 1 日全球同时切换” |
| 2027-03 前后准备 | 分发商指南称其他商店将于 2027 年 3 月适用，并列 **2027-03-01（Target readiness）**；示例通知要求此前完成 | 应按 3 月 1 日前完成准备安排；没有找到马来西亚／TapTap 专属的精确开启日 |

首阶段范围来源：[官方总览](https://developer.android.com/developer-verification)、[Google 帮助中心商店名单](https://support.google.com/android-developer-console/answer/16561738?hl=en)。2027 扩展是 **2026-11-19 的官方公告**，比早期仅写“2027 全球扩展”的说明更具体：[Expanding Android developer verification in 2027](https://developer.android.com/blog/posts/android-developer-verification-2027)、[分发商时间表](https://developer.android.com/developer-verification/guides/distributor-resources)。

FAQ 说明检查经 Google Play services 更新送达，站外首阶段针对手机／平板。ADB 开发安装仍可用于未注册应用；高级用户另有 advanced flow，但不能把 ADB 或模拟器安装通过当作普通玩家商店下载的验收。[官方 FAQ](https://developer.android.com/developer-verification/guides/faq?hl=en)

## 3. 个人 Full Distribution 与免费 Limited Distribution 检查

| 方案 | 官方条件 | 对 Edge Rush 的适用判断 |
| --- | --- | --- |
| Full Distribution／个人 | 支持广泛分发、应用和安装数量不限；个人法定姓名／地址、政府照片证件及地址证明，私人邮箱／电话 OTP；Android Developer Console 注册费 **$25** | 公开商业游戏／广告盈利目标应按此路线准备。个人不因使用 Gizmobyte 品牌就变成组织；D-U-N-S 和组织网站验证是组织的额外要求 |
| Limited Distribution | 免费、无需政府证件；最多 **50 台明确授权的设备**，通过链接／二维码和设备用户同意建立关系；Google 账号、两步验证、Google payments profile（姓名／地址）、联系邮箱仍需提供 | 面向学习、业余及无商业意图的小范围分享，不能直接用来替代本项目公开商业首发路线 |

Full 的身份文件因国家而异，官方页面列出的美国示例不能直接视为马来西亚完整清单；最终以个人账号的马来西亚提示为准。[Full Distribution 指南（更新 2026-08-18）](https://developer.android.com/developer-verification/guides/full-distribution)、[费用说明](https://support.google.com/android-developer-console/answer/16561738?hl=en)、[Limited Distribution 指南（更新 2026-12-01）](https://developer.android.com/developer-verification/guides/limited-distribution)

较早公告曾写 20 台；11 月 19 日官方已明确扩至 50 台，因此本次采用 50。不能因是个人／首轮测试者少，就推断商业游戏符合免费档。[官方扩容公告](https://developer.android.com/blog/posts/android-developer-verification-2027)

## 4. 包名、签名与可注册性检查

官方站外流程是在身份验证后，于 Packages 填包名、加入**应用签名证书的 SHA-256 指纹**；对已有包名，按控制台挑战把片段放入 APK 的 assets，以相应私钥签名 APK 并上传证明所有权，最终以控制台 **Registered** 状态及通知为证据。文档没有要求把 keystore 或密码上传。[Android Developer Console 包名注册指南](https://developer.android.com/developer-verification/guides/android-developer-console)

本项目后续应沿用已有 release keystore 的发布身份，不重新生成密钥，也不拿现有 Development APK 的 Debug 证书代替发布证书。本次未查实际可注册性：源码里使用 `com.gizmobyte.edgerush`、TapTap 表单可填或品牌名称独特，均不能证明 Google 注册库无占用。重复包名的资格还可能按已知签名与安装群体决定，遇到冲突需按官方流程处理，不能自动改名或声称已保留。[注册规则](https://developer.android.com/developer-verification/guides/android-developer-console)

## 5. 可直接执行的下一步与证据要求

1. 继续准备 TapTap 条目、正式候选 APK 和马来西亚实体设备验收；不能把本次规则研究写成已发布或所有设备可安装。
2. 单独准备 **Android Developer Console／个人 Full Distribution／$25** 的可核对办理项，说明这是站外 Android 验证而非 Google Play 上架。当前任务未执行注册、付款或身份资料提交；有明确授权后才进入对应官方流程。
3. 后续办理时核对马来西亚可接受证件、最终费用／支付方式，使用现有发布证书，确认包名及该签名的注册资格；按控制台挑战完成证明，记录 Registered 状态和查核日期，文档只留公开标识／完成状态。
4. 按官方 2027 扩展计划，在 2027-03-01 前完成准备；真正首发、扩大地区或升级前重新检查最新规则与实际 TapTap 提示，并用目标地区实体设备验证从商店新装及同签名升级。

**仍未解决的事实**：本项目是否已有 Android Developer Console、个人身份是否已核验、包名及发布签名是否可注册／已注册、TapTap 是否另有接入或提前要求、马来西亚用户设备的实际开启时间。部分入门页面仍使用较宽泛的“9 月起需注册”措辞；本记录依现行总览／FAQ 的首阶段限定，并结合 11 月 19 日公告和分发商指南，不据早期简述扩大为全球即时阻断。
