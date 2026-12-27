# Security

[简体中文](SECURITY.zh-CN.md)

Use the fork's [security tab](https://github.com/runchengxie/driftwall/security) for private reporting when available. Do not put secrets or vulnerability details in public issues. For upstream findings, see [Project Max's security policy](https://github.com/projectmax-org/driftwall/security/policy).

Driftwall runs as the signed-in user. API keys use Windows DPAPI. Treat settings, logs, image history and custom feed URLs as private. Lock screen sync exposes the chosen image before sign-in.

The built-in updater can download and run upstream releases. Automatic installation is enabled by default. Disable it to keep this fork and review the source before rebuilding. See [setup](docs/guide.md).
