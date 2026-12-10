namespace misc64.Loader;

/// <summary>Простая виртуальная лента, которая хранит записи в одном файле</summary>
public class VirtualTape
{
	// Подпись файла виртуальной ленты
	private const string Signature = "M64T";
	private const int Version = 1;
	private string path;
	// Одна запись — это один массив байтов
	private List<byte[]> records = new List<byte[]>();
	// Номер записи, на которой сейчас стоит лента
	private int position;

	private VirtualTape(string filePath)
	{
		path = Path.GetFullPath(filePath);
	}

	public static VirtualTape OpenOrCreate(string filePath)
	{
		VirtualTape tape = new VirtualTape(filePath);
		string? folder = Path.GetDirectoryName(tape.path);
		if (folder != null)
			Directory.CreateDirectory(folder);

		// Если файл уже есть, загружаем записи. Если нет — создаём пустую ленту
		if (File.Exists(tape.path))
			tape.ReadFile();
		else
			tape.SaveFile();

		return tape;
	}

	public void Rewind()
	{
		// Возвращаемся к первой записи
		position = 0;
	}

	/// <summary>Текущая позиция и состояние ленты для интерфейса и диагностики.</summary>
	public string Status => records.Count == 0 ? "Пустая лента" :
		position == 0 ? $"Начало (0/{records.Count})" :
		position >= records.Count ? $"Конец ({position}/{records.Count})" :
		$"Запись {position + 1}/{records.Count}";

	public int RecordCount => records.Count;
	public int Position => position;

	public byte[] ReadRecord()
	{
		if (position < 0 || position >= records.Count)
			throw new EndOfStreamException("Нет записи в текущем положении ленты.");

		return records[position].ToArray();
	}

	public void WriteRecord(byte[] data)
	{
		if (position < 0 || position > records.Count)
			throw new IOException("Нельзя записать запись за концом ленты.");

		List<byte[]> previousRecords = records.ToList();
		int previousPosition = position;
		try
		{
			// Запись затирает старое содержимое с текущей позиции до конца ленты
			while (records.Count > position)
				records.RemoveAt(records.Count - 1);
			records.Add(data.ToArray());
			SaveFile();
		}
		catch
		{
			records = previousRecords;
			position = previousPosition;
			throw;
		}
	}

	public void NextRecord()
	{
		if (position >= records.Count)
			throw new EndOfStreamException("Достигнут конец ленты.");
		position++;
	}

	private void SaveFile()
	{
		string temporaryPath = path + ".tmp";
		try
		{
			using (BinaryWriter writer = new BinaryWriter(File.Create(temporaryPath)))
			{
				// В начале файла лежат подпись, версия и количество записей
				writer.Write(System.Text.Encoding.ASCII.GetBytes(Signature));
				writer.Write((ushort)Version);
				writer.Write((uint)records.Count);

				// Каждая запись начинается с её длины, за которой идут её байты
				for (int i = 0; i < records.Count; i++)
				{
					writer.Write((uint)records[i].Length);
					writer.Write(records[i]);
				}
			}
			File.Move(temporaryPath, path, true);
		}
		catch
		{
			if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
			throw;
		}
	}

	private void ReadFile()
	{
		using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
		{
			if (reader.BaseStream.Length < 10)
				throw new InvalidDataException("Файл ленты слишком короткий.");

			string signature = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));
			if (signature != Signature)
				throw new InvalidDataException("Это не файл виртуальной ленты M64T.");

			int version = reader.ReadUInt16();
			if (version != Version)
				throw new InvalidDataException("Версия виртуальной ленты не поддерживается.");

			uint recordCount = reader.ReadUInt32();
			if (recordCount > reader.BaseStream.Length / 4 || recordCount > int.MaxValue)
				throw new InvalidDataException("В заголовке указано невозможное число записей.");

			for (int i = 0; i < (int)recordCount; i++)
			{
				if (reader.BaseStream.Length - reader.BaseStream.Position < 4)
					throw new InvalidDataException("Файл оборван перед длиной записи.");

				uint recordLength = reader.ReadUInt32();
				if (recordLength > int.MaxValue || recordLength > reader.BaseStream.Length - reader.BaseStream.Position)
					throw new InvalidDataException("Запись на ленте оборвана.");

				records.Add(reader.ReadBytes((int)recordLength));
			}

			if (reader.BaseStream.Position != reader.BaseStream.Length)
				throw new InvalidDataException("В файле ленты остались лишние байты.");
		}
	}
}
