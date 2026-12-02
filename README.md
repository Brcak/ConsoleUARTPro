# Console UART Pro

Python-free Windows C#/.NET console UART diagnostic utility.

## Download Setup.exe

**[Download the public Windows installer (EXE)](https://github.com/Brcak/ConsoleUARTPro/releases/latest/download/ConsoleUARTPro-Setup.exe)** — available once the public release workflow completes. No GitHub sign-in required for public releases.

[Public releases and SHA256 checksums](https://github.com/Brcak/ConsoleUARTPro/releases/latest)

### Backup download (GitHub Actions ZIP)

**[Download ConsoleUARTPro-Setup.exe (ZIP)](https://github.com/Brcak/ConsoleUARTPro/actions/runs/46932427379/artifacts/15634369279)**

1. Sign in to GitHub if prompted.
2. Extract the downloaded ZIP.
3. Run `ConsoleUARTPro-Setup.exe` on Windows x64.

[Latest verified successful installer build](https://github.com/Brcak/ConsoleUARTPro/actions/runs/46932427379) | [All installer builds](https://github.com/Brcak/ConsoleUARTPro/actions/workflows/windows-setup.yml) | [Releases](https://github.com/Brcak/ConsoleUARTPro/releases)

The linked artifact was built successfully on December 2, 2026 and expires March 2, 2027. For newer builds, use the installer workflow link and select a successful run. GitHub Actions artifacts are ZIP archives, not direct EXE release assets.

## Current features

- UART receive terminal, COM port selection and log import/export.
- Menu bar, toolbar, settings and About page.
- Optional startup and manual GitHub release checks; no silent installation.
- Windows installer and uninstall entry.

Console-specific diagnostic databases, optional hardware integrations and automatic installer downloads remain under development.

## Safety

Verify pinout and logic levels before connecting hardware. Use a protected receive-only adapter first. Generic text patterns are not proof of a failed component.

## Build

GitHub Actions builds the Windows application and NSIS installer from committed source. Windows runtime and physical UART operation still require testing.
