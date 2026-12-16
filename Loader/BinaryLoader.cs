using misc64.Core;

namespace misc64.Loader;

/// <summary>Упаковывает Code/Data в образ M64P и загружает его в память</summary>
public class BinaryLoader
{
	// Подпись образа, по ней отличаем M64P от другого файла
	private const string Signature = "M64P";
	private const int Version = 1;
	// Подпись, версия, точка входа и размеры/адреса секций
	private const int HeaderSize = 22;

	public static byte[] CreateImage(byte[] code, int entryPoint, int dataAddress, byte[] data)
	{
		CheckSections(code.Length, entryPoint, dataAddress, data.Length);

		using (MemoryStream stream = new MemoryStream())
		using (BinaryWriter writer = new BinaryWriter(stream))
		{
			// Заголовок образа идёт первым
			writer.Write(System.Text.Encoding.ASCII.GetBytes(Signature));
			writer.Write((ushort)Version);
			writer.Write((uint)entryPoint);
			writer.Write((uint)code.Length);
			writer.Write((uint)dataAddress);
			writer.Write((uint)data.Length);

			// После заголовка подряд записываем сначала Code, потом Data
			writer.Write(code);
			writer.Write(data);
			return stream.ToArray();
		}
	}

	/// <summary>Загружает образ M64P в память, проверяя подпись, версию и размеры секций</summary>
	/// <param name="image">Массив байтов с образом M64P</param>
	/// <param name="memory">Память виртуальной машины, куда будут скопированы секции Code и Data</param>
	/// <returns>Результат загрузки с точкой входа и размерами секций</returns>
	public ImageLoadResult Load(byte[] image, Memory memory)
	{
		// Проход 1: читаем заголовок и проверяем образ, пока память не меняем
		if (image.Length < HeaderSize)
			throw new InvalidDataException("Образ слишком короткий: не хватает заголовка.");

		string signature = System.Text.Encoding.ASCII.GetString(image, 0, 4);
		if (signature != Signature)
			throw new InvalidDataException("Неверная сигнатура образа M64P.");

		int version = ReadUInt16(image, 4);
		if (version != Version)
			throw new InvalidDataException("Версия образа не поддерживается.");

		uint entryValue = ReadUInt32(image, 6);
		uint codeLengthValue = ReadUInt32(image, 10);
		uint dataAddressValue = ReadUInt32(image, 14);
		uint dataLengthValue = ReadUInt32(image, 18);
		if (entryValue > int.MaxValue || codeLengthValue > int.MaxValue ||
			dataAddressValue > int.MaxValue || dataLengthValue > int.MaxValue)
			throw new InvalidDataException("Адрес или размер в заголовке слишком велик.");

		int entryPoint = (int)entryValue;
		int codeLength = (int)codeLengthValue;
		int dataAddress = (int)dataAddressValue;
		int dataLength = (int)dataLengthValue;

		CheckSections(codeLength, entryPoint, dataAddress, dataLength,
			memory.Code.Length, memory.Data.Length);
		int expectedLength = HeaderSize + codeLength + dataLength;
		if (image.Length != expectedLength)
			throw new InvalidDataException("Размер образа не совпадает с размерами Code и Data в заголовке.");

		// Проход 2: переписываем секции в отдельные массивы
		int codeStart = HeaderSize;
		int dataStart = codeStart + codeLength;
		byte[] code = new byte[codeLength];
		byte[] data = new byte[dataLength];
		Array.Copy(image, codeStart, code, 0, codeLength);
		Array.Copy(image, dataStart, data, 0, dataLength);

		// Все проверки прошли: очищаем старую память и кладём туда новые байты
		Array.Clear(memory.Code);
		Array.Clear(memory.Data);
		Array.Copy(code, 0, memory.Code, 0, code.Length);
		Array.Copy(data, 0, memory.Data, dataAddress, data.Length);

		return new ImageLoadResult(entryPoint, codeLength, dataAddress, dataLength);
	}

	public ImageLoadResult LoadFromTape(VirtualTape tape, Memory memory)
	{
		// Образ лежит в первой записи ленты
		tape.Rewind();
		return Load(tape.ReadRecord(), memory);
	}

	public ImageLoadResult ExportToTape(Memory memory, VirtualTape tape, bool includeCode, int codeLength,
		bool includeData, int dataAddress, int dataLength, int entryPoint = 0)
	{
		if (!includeCode && !includeData)
			throw new ArgumentException("Нужно выбрать Code или Data.");

		byte[] code = new byte[0];
		byte[] data = new byte[0];
		if (includeCode)
		{
			if (codeLength <= 0)
				throw new ArgumentOutOfRangeException(nameof(codeLength), "Длина Code должна быть больше нуля.");
			CheckRange(memory.Code.Length, 0, codeLength, "Code");
			code = new byte[codeLength];
			Array.Copy(memory.Code, 0, code, 0, codeLength);
		}
		if (includeData)
		{
			if (dataLength <= 0)
				throw new ArgumentOutOfRangeException(nameof(dataLength), "Длина Data должна быть больше нуля.");
			CheckRange(memory.Data.Length, dataAddress, dataLength, "Data");
			data = new byte[dataLength];
			Array.Copy(memory.Data, dataAddress, data, 0, dataLength);
		}
		else
		{
			dataAddress = 0;
		}

		byte[] image = CreateImage(code, entryPoint, dataAddress, data);
		tape.Rewind();
		tape.WriteRecord(image);
		return new ImageLoadResult(entryPoint, code.Length, dataAddress, data.Length);
	}

	// Складываем два байта little-endian в одно число
	private static int ReadUInt16(byte[] bytes, int address)
	{
		return bytes[address] | (bytes[address + 1] << 8);
	}

	// Складываем четыре байта little-endian в одно число
	private static uint ReadUInt32(byte[] bytes, int address)
	{
		uint value = 0;
		for (int i = 0; i < 4; i++)
			value = value | ((uint)bytes[address + i] << (8 * i));
		return value;
	}

	/// Проверяет, что секции Code/Data помещаются в память и EntryPoint указывает на команду внутри Code
	private static void CheckSections(int codeLength, int entryPoint, int dataAddress, int dataLength,
		int codeSize = 65_536, int dataSize = 65_536)
	{
		CheckRange(codeSize, 0, codeLength, "Code");
		CheckRange(dataSize, dataAddress, dataLength, "Data");
		if (codeLength % 4 != 0)
			throw new InvalidDataException("Длина Code должна делиться на 4.");
		if (entryPoint < 0 || entryPoint % 4 != 0 ||
			(codeLength == 0 && entryPoint != 0) ||
			(codeLength > 0 && entryPoint > codeLength - 4))
			throw new InvalidDataException("EntryPoint указывает за пределы Code или не выровнен на 4.");
	}

	private static void CheckRange(int memorySize, int address, int length, string name)
	{
		if (address < 0 || length < 0 || address > memorySize - length)
			throw new InvalidDataException($"Область {name} не помещается в память.");
	}
}

public struct ImageLoadResult
{
	public int EntryPoint;
	public int CodeLength;
	public int DataAddress;
	public int DataLength;

	public ImageLoadResult(int entryPoint, int codeLength, int dataAddress, int dataLength)
	{
		EntryPoint = entryPoint;
		CodeLength = codeLength;
		DataAddress = dataAddress;
		DataLength = dataLength;
	}
}