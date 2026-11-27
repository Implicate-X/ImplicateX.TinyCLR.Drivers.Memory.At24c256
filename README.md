# ImplicateX.TinyCLR.Drivers.Memory.At24c256

TinyCLR driver for the Microchip AT24C256C 256-Kbit (32-KiB) I2C serial EEPROM.

## Requirements

- .NET and TinyCLR OS 3.0.3.1000

## Usage

Create one driver instance per device address. The AT24C256C supports 7-bit addresses from `0x50` to `0x57`:

```csharp
using GHIElectronics.TinyCLR.Devices.I2c;
using ImplicateX.TinyCLR.Drivers.Memory;

var i2cController = I2cController.FromName( FEZFeather.I2cBus.I2c1 );

using var eeprom = new At24c256v( i2cController, 0x54 );
VerifyDevice( eeprom );

byte[] buffer = new byte[ 4 ];

eeprom.Write( 0x1000, new byte[] { 0xDE, 0xAD, 0xBE, 0xEF } );
eeprom.Read( 0x1000, buffer );

Debug.WriteLine( $"Read back from AT24C256 at 0x{eeprom.Address:X2}: {BitConverter.ToString( buffer )}" );

```

`Read` and `Write` also accept buffer offset/count arguments. Writes are split at 64-byte page boundaries to avoid the EEPROM's page-wrap behavior, and each page write waits for the maximum 5 ms write cycle. Requests outside the 32-KiB address range are rejected. Disposing an instance releases its I2C device; the controller remains available for other EEPROM instances.

The `App` project contains a hardware smoke test that saves and restores four bytes while checking write/read-back behavior across a page boundary.

## TinyCLR OS

Designed for embedded development using .NET and TinyCLR OS 3.0.3.1000.