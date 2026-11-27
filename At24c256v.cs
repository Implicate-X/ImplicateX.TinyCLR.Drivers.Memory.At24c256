using System;
using System.Threading;
using GHIElectronics.TinyCLR.Devices.I2c;

namespace ImplicateX.TinyCLR.Drivers.Memory
{
	/// <summary>
	/// Provides access to an AT24C256C 32-KiB serial EEPROM over I²C.
	/// </summary>
	/// <remarks>
	/// The device uses a 16-bit memory address, writes in 64-byte pages, and supports I²C addresses from 0x50
	/// through 0x57. Write calls wait for the datasheet's maximum 5 ms write cycle after each page. Dispose this instance when it is no longer needed.
	/// </remarks>
	public sealed class At24c256v : IDisposable
	{
		public const int CapacityBytes = 32 * 1024;
		public const int DefaultAddress = 0x50;
		private const int PageSizeBytes = 64;
		private const int TransferChunkSize = 64;
		private const int WriteCycleTimeMilliseconds = 5;

		private readonly I2cDevice device;
		private bool disposed;

		/// <summary>
		/// Initializes a new instance of the <see cref="At24c256v"/> class.
		/// </summary>
		/// <param name="controller">The I2C controller used to communicate with the memory device.</param>
		/// <param name="address">The 7-bit I2C address of the memory device.</param>
		/// <param name="busSpeed">The I2C bus speed in hertz.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="controller"/> is <see langword="null"/>.</exception>
		/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="address"/> is outside the supported range of 0x50 through 0x57.</exception>
		public At24c256v( I2cController controller, int address = DefaultAddress, uint busSpeed = 100_000U )
		{
			if( controller == null )
			{
				throw new ArgumentNullException( nameof( controller ) );
			}

			if( address < 0x50 || address > 0x57 )
			{
				throw new ArgumentOutOfRangeException( nameof( address ), "The At24c256v supports I2C addresses 0x50 through 0x57." );
			}

			this.device = controller.GetDevice(
				new I2cConnectionSettings( address, I2cMode.Master, I2cAddressFormat.SevenBit, busSpeed ) );
		}
		
		/// <summary>
		/// Gets the 7-bit I2C address of the memory device.
		/// </summary>
		public int Address => this.device.ConnectionSettings.SlaveAddress;

		/// <summary>
		/// Reads data from the specified memory address into the buffer.
		/// </summary>
		/// <param name="memoryAddress">The memory address from which to read.</param>
		/// <param name="buffer">The buffer that receives the data.</param>
		/// <exception cref="ArgumentNullException">The buffer is null.</exception>
		public void Read( int memoryAddress, byte[] buffer )
		{
			if( buffer == null )
			{
				throw new ArgumentNullException( nameof( buffer ) );
			}

			this.Read( memoryAddress, buffer, 0, buffer.Length );
		}

		/// <summary>
		/// Reads bytes from memory into a buffer.
		/// </summary>
		/// <param name="memoryAddress">The starting memory address to read from.</param>
		/// <param name="buffer">The destination buffer.</param>
		/// <param name="offset">The zero-based index in <paramref name="buffer"/> at which to store the first byte.</param>
		/// <param name="count">The number of bytes to read.</param>
		public void Read( int memoryAddress, byte[] buffer, int offset, int count )
		{
			this.ThrowIfDisposed();
			this.ValidateBufferRange( buffer, offset, count );
			this.ValidateMemoryRange( memoryAddress, count );

			var addressBuffer = new byte[ 2 ];
			var bytesRead = 0;

			while( bytesRead < count )
			{
				int chunkSize = Math.Min( TransferChunkSize, count - bytesRead );
				this.SetMemoryAddress( addressBuffer, memoryAddress + bytesRead );
				this.device.WriteRead( addressBuffer, 0, addressBuffer.Length, buffer, offset + bytesRead, chunkSize );
				bytesRead += chunkSize;
			}
		}

		/// <summary>
		/// Writes the contents of a byte array to memory.
		/// </summary>
		/// <param name="memoryAddress">The memory address at which to begin writing.</param>
		/// <param name="buffer">The byte array containing the data to write.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="buffer"/> is <see langword="null"/>.</exception>
		public void Write( int memoryAddress, byte[] buffer )
		{
			if( buffer == null )
			{
				throw new ArgumentNullException( nameof( buffer ) );
			}

			this.Write( memoryAddress, buffer, 0, buffer.Length );
		}

		/// <summary>
		/// Writes a range of bytes to memory, splitting transfers at 64-byte page boundaries.
		/// </summary>
		/// <param name="memoryAddress">The starting memory address to write to.</param>
		/// <param name="buffer">The byte array containing the data to write.</param>
		/// <param name="offset">The zero-based index in <paramref name="buffer"/> at which to begin reading.</param>
		/// <param name="count">The number of bytes to write.</param>
		public void Write( int memoryAddress, byte[] buffer, int offset, int count )
		{
			this.ThrowIfDisposed();
			this.ValidateBufferRange( buffer, offset, count );
			this.ValidateMemoryRange( memoryAddress, count );

			int bytesWritten = 0;

			while( bytesWritten < count )
			{
				int currentAddress = memoryAddress + bytesWritten;
				int bytesUntilPageBoundary = PageSizeBytes - ( currentAddress % PageSizeBytes );
				int chunkSize = Math.Min( bytesUntilPageBoundary, count - bytesWritten );
				var writeBuffer = new byte[ chunkSize + 2 ];

				this.SetMemoryAddress( writeBuffer, currentAddress );
				Array.Copy( buffer, offset + bytesWritten, writeBuffer, 2, chunkSize );

				this.device.Write( writeBuffer );
				Thread.Sleep( WriteCycleTimeMilliseconds );

				bytesWritten += chunkSize;
			}
		}

		/// <summary>
		/// Writes the memory address to the first two bytes of the buffer in big-endian order.
		/// </summary>
		/// <param name="buffer">The buffer that receives the address; must contain at least two bytes.</param>
		/// <param name="memoryAddress">The memory address to write.</param>
		private void SetMemoryAddress( byte[] buffer, int memoryAddress )
		{
			buffer[ 0 ] = (byte)( memoryAddress >> 8 );
			buffer[ 1 ] = (byte)memoryAddress;
		}

		/// <summary>
		/// Validates that the specified offset and count define a valid range within a byte buffer.
		/// </summary>
		/// <param name="buffer">The byte buffer to validate.</param>
		/// <param name="offset">The zero-based offset in the buffer.</param>
		/// <param name="count">The number of bytes in the range.</param>
		/// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
		/// <exception cref="ArgumentOutOfRangeException"><paramref name="offset"/> or <paramref name="count"/> is negative, or the range extends beyond the buffer.</exception>
		private void ValidateBufferRange( byte[] buffer, int offset, int count )
		{
			if( buffer == null )
			{
				throw new ArgumentNullException( nameof( buffer ) );
			}

			if( offset < 0 || count < 0 || offset > buffer.Length - count )
			{
				throw new ArgumentOutOfRangeException( nameof( offset ), "The buffer offset and count must specify a valid range." );
			}
		}

		/// <summary>
		/// Validates that the requested memory range fits within the 256-Kbit memory.
		/// </summary>
		/// <param name="memoryAddress">The starting memory address.</param>
		/// <param name="count">The number of bytes requested.</param>
		/// <exception cref="ArgumentOutOfRangeException">Thrown when the starting address or requested byte range falls outside the memory capacity.</exception>
		private void ValidateMemoryRange( int memoryAddress, int count )
		{
			if( memoryAddress < 0 || memoryAddress > CapacityBytes || count > CapacityBytes - memoryAddress )
			{
				throw new ArgumentOutOfRangeException( nameof( memoryAddress ), "The requested range must fit within the 256-Kbit memory." );
			}
		}

		/// <summary>
		/// Throws when the memory device has been disposed.
		/// </summary>
		/// <exception cref="ObjectDisposedException">Thrown when the memory device has already been disposed.</exception>
		private void ThrowIfDisposed()
		{
			if( this.disposed )
			{
				throw new ObjectDisposedException( nameof( At24c256v ) );
			}
		}

		/// <summary>
		/// Releases the resources used by the device.
		/// </summary>
		/// <remarks>Subsequent calls have no effect.</remarks>
		public void Dispose()
		{
			if( this.disposed )
			{
				return;
			}

			this.device.Dispose();
			this.disposed = true;
		}
	}
}
