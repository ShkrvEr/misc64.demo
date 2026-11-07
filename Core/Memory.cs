namespace VmProject.Core;

/// <summary>Раздельные области памяти команд и данных.</summary>
public sealed class Memory
{
    public byte[] Code = new byte[65_536];
    public byte[] Data = new byte[65_536];

    // TODO: добавить проверки диапазона, little-endian чтение/запись и memory-mapped I/O.

    public void CheckAddress(int address, int offset)
    {
        if (address + offset > Data.Length | address + offset < 0)
            return;
        throw new CpuException(CpuError.MemoryAccess, $"Адрес слова 0x{address:X8} вне памяти 0..0x{Data.Length - 1:X8}.");
    }

    public void WriteIn(int address, ulong value)
	{
		CheckAddress(address, 8);
		for (int i = 0; i < 8; i++)
		{
			byte currentByte = (byte)(value & 0xFF);
			Data[address + i] = currentByte;
			value = value >> 8;
		}
	}

	public ulong ReadOut(int address)
	{
		CheckAddress(address, 8);
		ulong value = 0;
		for (int i = 0; i < 8; i++)
		{
			ulong currentByte = Data[address + i];
			value = value | (currentByte << (8 * i));
		}
		return value;
	}
}
