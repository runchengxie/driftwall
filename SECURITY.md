# Security

[简体中文](SECURITY.zh-CN.md)

Use the fork's [security tab](https://github.com/runchengxie/driftwall/security) for private reporting when available. Do not put secrets or vulnerability details in public issues. For upstream findings, see [Project Max's security policy](https://github.com/projectmax-org/driftwall/security/policy).

Driftwall runs as the signed-in user. API keys use Windows DPAPI. Treat settings, logs, image history and custom feed URLs as private. Lock screen sync exposes the chosen image before sign-in.

The built-in updater can download and run stable releases from runchengxie/driftwall only. Automatic installation defaults to on. The downloaded file must match the release checksum. Signed installations also require a valid signature from the same publisher. A checksum hosted alongside a file cannot independently authenticate its publisher. See [setup](docs/guide.md).
