using System.Text;

namespace misc64.Loader;

public class VirtualTape
{
	private const string Signature = "M64T";
	private const int FirstVersion = 1;
	private const int CurrentVersion = 2;
	private static readonly Encoding NameEncoding = new UTF8Encoding(false, true);

	private sealed record TapeRecord(string Name, byte[] Data);

	private readonly string path;
	private List<TapeRecord> records = new List<TapeRecord>();
	private int position;

	private VirtualTape(string filePath)
	{
		path = Path.GetFullPath(filePath);
	}

	public static VirtualTape OpenOrCreate(string filePath, bool createNew = false)
	{
		VirtualTape tape = new VirtualTape(filePath);
		string? folder = Path.GetDirectoryName(tape.path);
		if (folder != null)
			Directory.CreateDirectory(folder);

		if (!createNew && File.Exists(tape.path))
			tape.ReadFile();
		else
			tape.SaveFile(false);

		return tape;
	}

	public void Rewind()
	{
		position = 0;
	}

	public string Status => records.Count == 0 ? "Пустая лента" :
		position == 0 ? $"Начало (0/{records.Count})" :
		position >= records.Count ? $"Конец ({position}/{records.Count})" :
		$"Запись {position + 1}/{records.Count}";

	public int RecordCount => records.Count;
	public int Position => position;

	public string GetRecordName(int index)
	{
		string name = records[index].Name;
		if (name.Length == 0)
			return $"Запись {index + 1}";

		return name;
	}

	public byte[] ReadRecord()
	{
		if (position < 0 || position >= records.Count)
			throw new EndOfStreamException("Нет записи в текущем положении ленты.");

		return (byte[])records[position].Data.Clone();
	}

	public void WriteRecord(byte[] data, string name = "")
	{
		if (position < 0 || position > records.Count)
			throw new IOException("Нельзя записать запись за концом ленты.");
		if (NameEncoding.GetByteCount(name) > ushort.MaxValue)
			throw new ArgumentException("Слишком длинное имя записи.", nameof(name));

		List<TapeRecord> previousRecords = new List<TapeRecord>(records);
		try
		{
			// Запись заменяет содержимое с текущей позиции до конца ленты
			while (records.Count > position)
				records.RemoveAt(records.Count - 1);

			byte[] copy = (byte[])data.Clone();
			records.Add(new TapeRecord(name, copy));
			SaveFile();
		}
		catch
		{
			records = previousRecords;
			throw;
		}
	}

	public void AppendRecord(byte[] data, string name)
	{
		int previousPosition = position;
		position = records.Count;
		try
		{
			WriteRecord(data, name);
		}
		finally
		{
			position = previousPosition;
		}
	}

	public void NextRecord()
	{
		if (position >= records.Count)
			throw new EndOfStreamException("Достигнут конец ленты.");

		position++;
	}

	private void SaveFile(bool overwrite = true)
	{
		string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			using (BinaryWriter writer = new BinaryWriter(File.Create(temporaryPath)))
			{
				writer.Write(Encoding.ASCII.GetBytes(Signature));
				writer.Write((ushort)CurrentVersion);
				writer.Write((uint)records.Count);

				foreach (TapeRecord record in records)
				{
					// В заголовке хранится длина имени в байтах UTF-8
					byte[] nameBytes = NameEncoding.GetBytes(record.Name);
					writer.Write((ushort)nameBytes.Length);
					writer.Write(nameBytes);
					writer.Write((uint)record.Data.Length);
					writer.Write(record.Data);
				}
			}

			File.Move(temporaryPath, path, overwrite);
		}
		catch
		{
			if (File.Exists(temporaryPath))
				File.Delete(temporaryPath);

			throw;
		}
	}

	private void ReadFile()
	{
		using (BinaryReader reader = new BinaryReader(File.OpenRead(path)))
		{
			Stream stream = reader.BaseStream;
			if (stream.Length < 10)
				throw new InvalidDataException("Файл ленты слишком короткий.");

			string signature = Encoding.ASCII.GetString(reader.ReadBytes(4));
			if (signature != Signature)
				throw new InvalidDataException("Это не файл виртуальной ленты M64T.");

			int version = reader.ReadUInt16();
			if (version != FirstVersion && version != CurrentVersion)
				throw new InvalidDataException("Версия виртуальной ленты не поддерживается.");

			uint recordCount = reader.ReadUInt32();
			int minimumRecordSize = 4;
			if (version == CurrentVersion)
				minimumRecordSize = 6;

			if (recordCount > (stream.Length - stream.Position) / minimumRecordSize ||
				recordCount > int.MaxValue)
			{
				throw new InvalidDataException("В заголовке указано невозможное число записей.");
			}

			for (int i = 0; i < (int)recordCount; i++)
			{
				string name = "";
				if (version == CurrentVersion)
				{
					if (stream.Length - stream.Position < 2)
						throw new InvalidDataException("Файл оборван перед длиной имени.");

					int nameLength = reader.ReadUInt16();
					if (nameLength > stream.Length - stream.Position)
						throw new InvalidDataException("Имя записи оборвано.");

					name = NameEncoding.GetString(reader.ReadBytes(nameLength));
				}

				if (stream.Length - stream.Position < 4)
					throw new InvalidDataException("Файл оборван перед длиной записи.");

				uint recordLength = reader.ReadUInt32();
				if (recordLength > int.MaxValue || recordLength > stream.Length - stream.Position)
					throw new InvalidDataException("Запись на ленте оборвана.");

				byte[] data = reader.ReadBytes((int)recordLength);
				records.Add(new TapeRecord(name, data));
			}

			if (stream.Position != stream.Length)
				throw new InvalidDataException("В файле ленты остались лишние байты.");
		}
	}
}