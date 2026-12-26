# Well Launcher

<p align="center">
  <img src="docs/assets/banner.en.png" width="480" alt="WellLauncher">
</p>

<p align="center">
  <a href="LICENSE.en"><img src="https://img.shields.io/badge/license-WAL--1.0-green?style=flat-square" alt="License WAL-1.0"></a>
</p>

[简体中文](README.md) · English

Well Launcher is a launcher project by 上海瓦维科技有限公司.

It lets you install, update, launch, and uninstall local Windows applications in one place and manage multiple versions of each application.

To let users install and update your software through Well Launcher, use [Well Packer](https://github.com/Wellway-Open/WellPacker) to create a compatible ZIP package.

## Features

- **Software library** — Search installed applications by name, see installation counts and running status, and open an installation folder or the launcher's storage folder.
- **ZIP installation** — Select or drop a ZIP package with `manifest.json` at its root. Importing the same package again selects the existing installation.
- **Package checks** — Check the Windows version, processor architecture, and launcher version, review required dependencies, and verify the file list, unpacked size, and SHA-256 hashes.
- **Version management** — Install versions side by side and see both the default and highest installed versions. Change the default or launch another version just once.
- **Version details** — View the publisher, version, build number, release stage, release notes, installation time, entry point, system requirements, and license.
- **In-place updates** — Update only the selected installation. Keep existing files and folders protected by the manifest, along with local files absent from the new package.
- **Per-version removal** — Uninstall individual versions. Removing the default makes the highest remaining version the new default.
- **Process controls** — Start or stop an application and prevent duplicate launches. When closing the launcher, confirm whether to stop all applications it started during the session.
- **Exit and Quick Stop protection** — In Launcher Settings, you can independently require a random four-digit code for exiting the launcher and for Quick Stop. Both are off by default. Quick Stop stops all applications started during this session and leaves the launcher open.
- **Automatic and quick launch** — Start selected applications when Well Launcher opens or launch a group of applications with one click.
- **Launch arguments** — Customize arguments per application or leave them blank to use the selected version's package arguments.
- **Output and retry** — Optionally capture standard output and errors from the latest run, or enable one automatic retry after a nonzero exit.
- **Local storage and recovery** — If saving the records fails during an installation, update, or removal, the launcher attempts to reverse the directory changes.

## Data folder

Keep `WellLauncher.exe` in a writable folder. The launcher stores its settings (`settings.json`), installation records and per-app launch options (`software.json`), and installed applications (`packages\`) alongside the executable. Close the launcher and move the entire folder to keep these files together.

Open the storage folder and look in `logs` for daily `yyyy-MM-dd.log` files. They record launcher sessions, button clicks, verification outcomes, package operations and process events, including the application name, version, PID and exit code. Verification codes, text input, launch arguments and process output are excluded. You can delete old logs manually.

When upgrading from an older version, close the launcher and copy these files and folders from `%LOCALAPPDATA%\WellLauncher` alongside the executable if you want to keep your data. Avoid overwriting existing files. The new version does not read the old folder automatically.

## License

The [Well Attribution License 1.0 (WAL-1.0)](LICENSE.en) allows you to use, copy, modify, compile and distribute the software free of charge under its terms. Commercial use, closed-source distribution and integration into commercial products are permitted without publishing source code.

Under the free license, retain the original copyright notice and full license text and include both with distributions. The original software, modified versions, derivative works and integrated products must prominently display the following exact attribution where users can see it, including for personal and internal use.

> Powered by 上海瓦维科技有限公司

Before removing, replacing, hiding or modifying attribution, obtain written commercial authorization from 上海瓦维科技有限公司 and pay the agreed fees. The [Chinese license](LICENSE) prevails in case of ambiguity or inconsistency with the [English license](LICENSE.en).

Copyright (c) 2026 上海瓦维科技有限公司
