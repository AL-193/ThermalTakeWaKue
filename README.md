# ThermalTakeWaKue

**Open-source driver for the segment LCD on Thermaltake LA series water blocks — for Windows and Linux.**

[![Build](https://github.com/AL-193/ThermalTakeWaKue/actions/workflows/build.yml/badge.svg)](https://github.com/AL-193/ThermalTakeWaKue/actions/workflows/build.yml)
&nbsp;🇩🇪 [Deutsche Version](README.de.md)

Thermaltake's LA series AIO water coolers carry a small segment LCD on the pump block that shows
the CPU temperature, CPU usage and fan speed. It only works while software on the PC keeps feeding
it values over USB. The official tool, *TT SEGMENT LCD LA SERIES*, is Windows-only, closed source
and starts a full GUI just to push a few numbers.

`ttlcd` is a small, lightweight replacement:

- 🖥️ **Windows and Linux** — one self-contained executable per platform, no runtime to install
- ⚙️ **Runs in the background** — as a Windows service or systemd service, starting at boot
- 🌡️ **Real sensor values** — CPU temperature, CPU usage and fan speed, updated twice a second
- 🔧 **Settings without admin rights** — switch the display between CPU and GPU, choose the fan
  header, °C/°F and update interval (settings window or `ttlcd configure`)
- 🔌 **Hot-plug aware** — reconnects when the USB device comes back
- 📖 **Documented protocol** — see [docs/PROTOCOL.md](docs/PROTOCOL.md)

> **Status:** early development. The display protocol is fully implemented and verified on real
> hardware (Windows 11, Intel Core i9-14900KF, ASUS ROG Maximus Z790 Formula, RTX 3090).
> The protocol also carries GPU, pump, RAM and clock values; the LA series LCD does not show them.
> The Linux sensor backend is implemented but still needs testing on real machines — reports welcome!

## Supported hardware

| Device | USB ID | Status |
|--------|--------|--------|
| Thermaltake LA series water block with segment LCD | `5131:2007` | ✅ works — shows CPU temperature, CPU usage and fan speed |

Do you have a different Thermaltake LCD? Run `ttlcd list` and open an issue with the output of
`lsusb` (Linux) or the device ID from Device Manager (Windows).

## Installation

Download the latest build for your platform from the
[Actions](https://github.com/AL-193/ThermalTakeWaKue/actions) / Releases page, or [build it yourself](#building).

> ⚠️ Close the original *TT SEGMENT LCD LA SERIES* software (and remove it from autostart) —
> two programs writing to the display at once will fight over it.

### Windows

Reading CPU temperatures and mainboard fan headers needs the **[PawnIO](https://pawnio.eu/)**
kernel driver (freeware, signed; used by [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor);
it replaces the old WinRing0 driver that Windows Defender now blocks) and elevated rights.
The recommended setup is a **Windows service**: it runs as SYSTEM and starts at boot, so you only
need administrator rights once, for the installation. GPU values, CPU usage and RAM also work
without PawnIO.

1. Install PawnIO from <https://pawnio.eu/> or with `winget install --id namazso.PawnIO`.
2. Copy ttlcd to a permanent folder that only administrators can change, e.g. `C:\Program Files\ttlcd`
   (the service runs from there).
3. In an **administrator** terminal:
   ```powershell
   cd "C:\Program Files\ttlcd"
   .\ttlcd.exe list               # optional: shows all sensors and what the LCD will display
   .\ttlcd.exe install-service    # creates config, registers and starts the service
   ```

> ⚠️ **Keep PawnIO installed.** Without it the LCD loses the CPU temperature and the fan speed
> (CPU usage keeps working), and the service log says `PawnIO driver not found`. Other tools such as
> OpenRGB use PawnIO too, so it can look like a leftover when you clean up unused programs.

The service keeps its config in `C:\ProgramData\ttlcd\config.json` (run `Restart-Service ttlcd`
after editing) and logs to `C:\ProgramData\ttlcd\ttlcd.log`. Remove it with
`.\ttlcd.exe uninstall-service`. While the service runs, don't start a second `ttlcd run`.

> ℹ️ **Smart App Control:** builds are **not code-signed yet**, so Windows 11 with
> *Smart App Control* blocks `ttlcd.exe`. Use the framework-dependent build `ttlcd-portable`
> instead, which runs through Microsoft's signed `dotnet` host: install the
> [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) and replace `.\ttlcd.exe`
> with `dotnet ttlcd.dll` in the commands above — the service is then registered the same way.
> Do **not** turn Smart App Control off for this — it cannot be turned back on without
> reinstalling Windows.

### Linux

Sensors come from the kernel's `hwmon` interface (`coretemp`/`k10temp`, Super I/O chips such as
`nct6775` or `it87`, `amdgpu`, …) and NVML for NVIDIA GPUs. Make sure the right kernel modules
are loaded (`sensors-detect` from lm-sensors helps).

```bash
sudo install -m 755 ttlcd /usr/local/bin/ttlcd
# optional: allow access to the LCD without root
sudo cp packaging/linux/99-ttlcd.rules /etc/udev/rules.d/
sudo udevadm control --reload && sudo udevadm trigger

ttlcd list
```

Run it as a systemd service (as root, so CPU power via RAPL is available):

```bash
sudo ttlcd init-config --config /etc/ttlcd/config.json
sudo cp packaging/linux/ttlcd.service /etc/systemd/system/
sudo systemctl enable --now ttlcd
```

## Settings

While ttlcd runs (e.g. as a service), its settings can be changed **without administrator
rights** — changes are validated, saved and applied immediately:

- **`ttlcd-settings`** — a small window (Windows and Linux): CPU or GPU on the display, which fan,
  °C/°F, update interval, plus a live preview of what the LCD shows.
- **`ttlcd configure`** — the same as a console menu (arrow keys + Enter).

| | |
|---|---|
| Display: CPU / GPU | The LA series LCD has fixed CPU temperature and usage fields. In GPU mode they show the graphics card instead (the printed labels stay "CPU"). |
| Fan | Any fan header the system reports, with its current speed. |

Both talk to ttlcd over a local named pipe (a Unix socket on Linux). On Windows only users logged
in at the PC can connect; network access is denied.

> ℹ️ With Windows *Smart App Control* on, the unsigned settings window is blocked until releases
> are code-signed. Use `ttlcd configure` there in the meantime.

## Usage

```
ttlcd [command] [--config <path>]

  run           Keep the LCD updated with sensor values (default)
  configure     Change the settings of the running ttlcd (menu, no admin needed)
  list          Show all sensors and which one each LCD field uses
  init-config   Write a config file with the current sensor choices
  demo          Show fixed test values on the LCD
  off           Switch the LCD off

Windows (as administrator):
  install-service     Run ttlcd as a Windows service that starts at boot
  uninstall-service   Remove the service
```

## Configuration

Without a config file, `ttlcd` picks sensible sensors automatically (CPU package temperature,
fastest core clock, first spinning fan, a fan header named "pump"/"AIO" for the pump, …).
To choose yourself, run `ttlcd init-config`, then edit the file. Sensor IDs come from `ttlcd list`.

Default location: `%APPDATA%\ttlcd\config.json` (Windows), `~/.config/ttlcd/config.json` (Linux).
The Windows service uses `C:\ProgramData\ttlcd\config.json`, the systemd unit `/etc/ttlcd/config.json`.

```jsonc
{
  "TemperatureUnit": "Celsius",      // or "Fahrenheit"
  "SensorIntervalMs": 1000,          // how often sensors are read
  "SendIntervalMs": 250,             // how often the LCD is updated
  "Sensors": {
    "CpuTemperature": "/intelcpu/0/temperature/26",
    "FanSpeed": "/lpc/nct6798d/0/fan/1",
    "PumpSpeed": "/lpc/nct6798d/0/fan/5",
    "GpuTemperature": "none"         // switch a field off: not read, sent as 0
    // fields left out are chosen automatically
  }
}
```

Only hardware that hosts one of the chosen sensors is read. The LA series LCD shows just CPU
temperature, CPU usage and fan speed, so setting the `Gpu*` fields to `"none"` skips the GPU and
allows a shorter `SensorIntervalMs` (e.g. `500`). The service log lists the sensor chosen for each field.

Fields: `CpuTemperature`, `CpuUsage`, `CpuPower`, `CpuClock`, `CpuVoltage`, `GpuTemperature`,
`GpuUsage`, `GpuPower`, `GpuClock`, `FanSpeed`, `PumpSpeed`, `RamUsage`.

## Troubleshooting

Look at the log first: `C:\ProgramData\ttlcd\ttlcd.log` (Windows service) or `journalctl -u ttlcd` (Linux).

| Symptom | Likely cause and fix |
|---|---|
| CPU temperature and fan show 0; the log says `PawnIO driver not found` | PawnIO was uninstalled. Reinstall it (`winget install --id namazso.PawnIO` in an administrator terminal), then `Restart-Service ttlcd` so the sensors are detected again. |
| The log says `Not running as administrator` | CPU temperature and mainboard fans need elevated rights. Run ttlcd as a service (it runs as SYSTEM) or from an administrator terminal. |
| The log says `configured sensor not found` | A sensor chosen in the config no longer exists, e.g. because a driver is missing or hardware changed. Pick another one in the settings or edit `config.json`. |
| The display flickers or jumps between values | A second program is writing to the LCD: another `ttlcd`, or the original Thermaltake software. Only one program may talk to the LCD. |
| The display stays dark; the log says `Waiting for LCD` | The USB device is not found. Check the cable and that no other program has it open. |

## Building

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test
dotnet publish src/TtLcd -c Release -r win-x64   -p:PublishSingleFile=true --self-contained
dotnet publish src/TtLcd -c Release -r linux-x64 -p:PublishSingleFile=true --self-contained
```

### Project layout

```
src/TtLcd/            ttlcd – the driver (CLI and service)
  Protocol/   LcdPacket – encodes the 64-byte HID reports (pure, unit-tested)
  Device/     LcdDevice – finds and writes to the USB HID device (HidSharp)
  Sensors/    LhmSensorSource (Windows, LibreHardwareMonitor)
              LinuxSensorSource (hwmon, /proc, RAPL) + NvmlGpuReader (NVIDIA)
  LcdService  main loop: sensors on their own thread, packet every 250 ms, live settings
  ConfigServer  named pipe for the settings app / `ttlcd configure`
  LcdWorker / WindowsService   service hosting (Windows service, systemd) and install commands
src/TtLcd.Core/       shared by driver and settings app: AppConfig, SensorSelector,
                      ConfigRules, IPC protocol + client
src/TtLcd.Settings/   ttlcd-settings – settings window (Avalonia)
tests/TtLcd.Tests/
docs/PROTOCOL.md
packaging/    udev rule + systemd unit (Linux)
```

## Roadmap

- [x] Restore the LCD functionality of the original software (CLI)
- [x] Run as a Windows service / systemd service, starting at boot
- [x] Settings window (`ttlcd-settings`) and console menu (`ttlcd configure`)
- [ ] Tray icon for the settings window (after code signing, so it also runs with Smart App Control)
- [ ] Code-signed Windows releases (e.g. via SignPath Foundation for open-source projects)
- [ ] Release builds and packages (winget, AUR, .deb)
- [ ] Support for further Thermaltake LCD models

## Contributing

Contributions are very welcome — bug reports, tests on other hardware, Linux feedback, code.
See [CONTRIBUTING.md](CONTRIBUTING.md).

## Authors

- **[@AL-193](https://github.com/AL-193)** — idea, hardware, testing, maintainer
- **Claude** (Anthropic) — co-author: protocol analysis, architecture and implementation

## License

[GNU General Public License v3.0](LICENSE). Uses
[LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (MPL-2.0)
and [HidSharp](https://www.zer7.com/software/hidsharp) (Apache-2.0).

## Disclaimer

This is an independent community project. It is not affiliated with, endorsed by or supported by
Thermaltake Technology Co., Ltd. "Thermaltake" is a trademark of its respective owner.
The USB protocol was analysed solely to achieve interoperability; no code of the original
software is included. Use at your own risk.
