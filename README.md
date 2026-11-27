# ImplicateX.TinyCLR.Drivers.Memory.At24c256

TinyCLR driver for the Microchip AT24C256C 256-Kbit (32-KiB) I2C serial EEPROM.

## Requirements

- .NET and TinyCLR OS 3.0.3.1000

## Usage

Create one driver instance per device address. The AT24C256C supports 7-bit addresses from `0x50` to `0x57`:

```csharp
using GHIElectronics.TinyCLR.Devices.I2c;
using ImplicateX.TinyCLR.Drivers.Memory;

I2cController controller = I2cController.GetDefault();
using var eeprom = new At24c256v( controller, 0x56 );

byte[] data = new byte[] { 0x12, 0x34, 0x56 };
eeprom.Write( 0x0000, data );
var readBack = new byte[ data.Length ];
eeprom.Read( 0x0000, readBack );
```

`Read` and `Write` also accept buffer offset/count arguments. Writes are split at 64-byte page boundaries to avoid the EEPROM's page-wrap behavior, and each page write waits for the maximum 5 ms write cycle. Requests outside the 32-KiB address range are rejected. Disposing an instance releases its I2C device; the controller remains available for other EEPROM instances.

The `App` project contains a hardware smoke test that saves and restores four bytes while checking write/read-back behavior across a page boundary.

## TinyCLR OS

Designed for embedded development using .NET and TinyCLR OS 3.0.3.1000.