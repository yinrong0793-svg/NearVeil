# External Dependencies & Prerequisites

NearVeil has **zero third-party runtime or build dependencies**.

## System Requirements
- **OS**: Windows 10 (1903+) or Windows 11 (x64)
- **Hardware**: Built-in or USB Bluetooth 4.0+ (BLE) adapter (optional if using LAN Ping fallback)
- **Build Toolchain**: Built-in Windows `.NET Framework 4.x` (`csc.exe`) and Windows WinRT Metadata (`System32\WinMetadata\*.winmd`), both pre-installed on every standard Windows 10/11 system.

## Verification
Run `deps/bootstrap.ps1` on Windows to verify prerequisites and compile `dist/NearVeil.exe` from source.
