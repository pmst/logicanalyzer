# sigrok-pico for the LogicAnalyzer board (Pico 2)

Alternative firmware that lets the LogicAnalyzer board with a **Raspberry Pi Pico 2** be used
directly from **PulseView / sigrok** (live capture), through the `raspberrypi-pico` driver.

It is [pico-coder/sigrok-pico](https://github.com/pico-coder/sigrok-pico) with one addition
(`dig24.patch`): a 24-channel digital mode that samples exactly the board's input pins, so that
CH1 is the first channel in PulseView.

To go back to the LogicAnalyzer software, flash the normal `BOARD_PICO_2` LogicAnalyzer firmware.

## Channel mapping

| Board        | GPIO         | PulseView   |
|--------------|--------------|-------------|
| CH1 … CH21   | GP2 … GP22   | D2 … D22    |
| CH22 … CH24  | GP26 … GP28  | D23 … D25   |

CHn shows as D(n+1); for CH1–CH21 the PulseView label equals the GPIO number.
GP0/GP1 (the LogicAnalyzer trigger pins) are not sampled. No analog channels.

## Build

Linux or WSL, with the tools listed at the top of `build.sh`:

```
./build.sh
```

The script downloads pico-sdk 2.1.1 and sigrok-pico at a pinned commit into `.work/`, applies the
patch and builds for `PICO_BOARD=pico2`. Output: `out/sigrok-pico_pico2_dig24.uf2`.

Build from source: the prebuilt Pico 2 UF2 files in the sigrok-pico repository (`pico2_*.uf2`,
release folder at the pinned commit) do not start on a Pico 2 (no USB, no LED), while the same
source built with this script works.

## Flash

Hold BOOTSEL while plugging the Pico 2 in and copy the `.uf2` to the `RP2350` drive. A running
sigrok-pico firmware can also be put back in BOOTSEL mode by opening its serial port at 1200 baud.

## PulseView

- Use a PulseView nightly build: the 0.4.2 release does not include the `raspberrypi-pico` driver.
- Select the `raspberrypi-pico` driver and the board's serial port.
- Enabled channels must be one contiguous block starting at D2 (driver limitation), otherwise the
  capture fails with "generic/unspecified error". Enable D2 up to the highest channel you need.
- Triggers are handled in software by the driver.
