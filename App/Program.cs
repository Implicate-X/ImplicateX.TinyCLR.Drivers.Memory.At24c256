using System;
using System.Diagnostics;
using GHIElectronics.TinyCLR.Pins;
using GHIElectronics.TinyCLR.Devices.I2c;
using ImplicateX.TinyCLR.Drivers.Memory;

internal class Program
{
	private static void Main()
	{
		I2cController i2cController = I2cController.FromName( FEZFeather.I2cBus.I2c1 );

		using var eeprom = new At24c256v( i2cController, 0x54 );
		VerifyDevice( eeprom );

		byte[] buffer = new byte[ 4 ];

		eeprom.Write( 0x1000, new byte[] { 0xDE, 0xAD, 0xBE, 0xEF } );
		eeprom.Read( 0x1000, buffer );

		Debug.WriteLine( $"Read back from AT24C256 at 0x{eeprom.Address:X2}: {BitConverter.ToString( buffer )}" );

	}

	private static void VerifyDevice( At24c256v eeprom )
	{
		const int testLength = 4;
		const int testAddress = At24c256v.CapacityBytes - 64 - 2;

		var originalData = new byte[ testLength ];
		var testData = new byte[] { 0x55, 0xAA, (byte)eeprom.Address, 0xA5 };
		var readData = new byte[ testLength ];

		eeprom.Read( testAddress, originalData );

		try
		{
			eeprom.Write( testAddress, testData );
			eeprom.Read( testAddress, readData );

			for( int index = 0; index < testLength; index++ )
			{
				if( readData[ index ] != testData[ index ] )
				{
					throw new InvalidOperationException( $"EEPROM read-back failed at address 0x{eeprom.Address:X2}, offset {index}." );
				}
			}

			Debug.WriteLine( $"AT24C256 at 0x{eeprom.Address:X2} passed the page-boundary read/write test." );
		}
		finally
		{
			eeprom.Write( testAddress, originalData );
		}
	}
}
