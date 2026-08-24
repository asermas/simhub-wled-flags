# Changelog

All notable changes to this project are documented here.

## [1.0.0] - 2026-08-26
### Added
- SimHub plugin streaming yellow/blue/checkered flags and an RPM bar to WLED over DRGB UDP.
- Hostname support (`wled.local`) in addition to plain IPv4 addresses.
- `brightness` setting (0.0 - 1.0).
- `tools/wled-test.ps1`: standalone strip test that does not need SimHub.
- `build.ps1`: locates SimHub, compiles with csc and installs the DLL.
