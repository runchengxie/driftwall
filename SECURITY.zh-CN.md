# 安全说明

[English](SECURITY.md)

如已开放私下报告，请使用本仓库的[安全页面](https://github.com/runchengxie/driftwall/security)。请勿在公开问题中披露密钥或漏洞细节。上游问题参见 [Project Max 安全政策](https://github.com/projectmax-org/driftwall/security/policy)。

程序以登录用户身份运行。API 密钥使用 Windows DPAPI 保护。请妥善保管设置、日志、图片历史和自定义订阅地址。锁屏同步可能在登录前展示选中的图片。

内置更新器能下载并运行上游版本，默认开启自动安装。要保留本版，请关闭自动安装，重新构建前检查源码。参阅[配置说明](docs/guide.zh-CN.md)。
