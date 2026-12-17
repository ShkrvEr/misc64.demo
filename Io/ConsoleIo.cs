namespace misc64.Io;
using misc64.Core;
using misc64.Loader;
using misc64.Assembler;

/// <summary>Обработка консольного I/O</summary>
public sealed class ConsoleIo
{
	private string[] FilesAndPaths = new string[65_535];
	private string? SelectedFile = null;

	public void Shell(bool startInAsm)
	{
		dir(false);
		if (startInAsm)
		{
			asmInteractiveMode();
		}

		while (true)
		{
			Console.Write("M64> ");
			string? input = Console.ReadLine();
			if (input == null) break;
			input = input.Trim();
			if (input.Length == 0) continue;

			string[] parts = input.Split(' ', 2);
			string command = parts[0].ToLowerInvariant();
			string argument = parts.Length > 1 ? parts[1] : string.Empty;

			switch (command)
			{
				case "help":
					help();
					break;
				case "dir":
					dir();
					break;
				case "select":
					select(argument);
					break;
				case "newtape":
					newTape(argument);
					break;
				case "run":
					run("run");
					break;
				case "debug":
					run("debug");
					break;
				case "tests":
					try
					{
						new VmChecks().RunChecks();
					}
					catch (Exception error)
					{
						Console.WriteLine($"Ошибка проверки: {error.Message}");
					}
					break;
				case "interactive":
					asmInteractiveMode();
					break;
				case "clear":
					clear();
					break;
				case "exit":
					return;
				default:
					Console.WriteLine($"Неизвестная команда: {command}");
					break;
			}
		}
	}

	public void asmInteractiveMode()
	{
		Console.WriteLine("Интерактивный режим эмулятора. Введите 'bye' для выхода.");
		// Экземпляры CPU и Assembler
		Cpu cpu = new Cpu();
		misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
		cpu.Init();
		
		string snapshotPath = Path.Combine(AppContext.BaseDirectory, "vm-snapshot.txt");
		string[] history = new string[8];
		int historyCount = 0;
		// Список введённых инструкций
		List<uint> program = new List<uint>();
		// Начальная запись снимка (обнуление)
		WriteSnapshot(cpu, Array.Empty<uint>(), history, historyCount, string.Empty, snapshotPath);
		while (true)
		{
			Console.Write("ASM> ");
			string? input = Console.ReadLine();
			if (input == null || input.Trim().ToLowerInvariant() == "bye") return;
			try
			{
				string[] lines = new string[] { input };
				uint[] words = assembler.AssembleLines(lines);
				int address = cpu.PC;

				if (words.Length == 0) continue;

				DecodedInstruction instruction = Decoder.Decode(words[0]);
				if (instruction.Format == InstructionFormat.B ||
					instruction.Format == InstructionFormat.J ||
					instruction.Opcode == Opcode.Ret ||
					instruction.Opcode == Opcode.Call ||
					instruction.Opcode == Opcode.Halt ||
					instruction.Opcode == Opcode.Hcf)
				{
					Console.WriteLine("В интерактивном режиме нельзя вводить инструкции формата B и J, а также команды Ret, Call, Halt, Hcf.");
					continue;
				}
				else if (words.Length > 1)
				{
					Console.WriteLine("В интерактивном режиме можно вводить только одну инструкцию за раз.");
					continue;
				}
				else 
				{
					cpu.Memory.CodeWriteIn(address, words[0]);
					cpu.Step();
					program.Add(words[0]);
					AddHistory(history, ref historyCount, $"0x{address:X4} {FormatInstruction(instruction)}");
					WriteSnapshot(cpu, program.ToArray(), history, historyCount, string.Empty, snapshotPath);
				}
			}
			catch (CpuException error)
			{
				Console.WriteLine($"Ошибка CPU: {error.Message}");
			}
			catch (FormatException error)
			{
				Console.WriteLine($"Ошибка сборки: {error.Message}");
			}
		}
	}

	public void help()
	{
		Console.WriteLine("Доступные команды:");
		Console.WriteLine("\thelp - показать это сообщение");
		Console.WriteLine("\tdir - показать список файлов в текущей директории");
		Console.WriteLine("\tselect <номер> - выбрать исходник или открыть ленту");
		Console.WriteLine("\tnewtape <имя.m64t> - создать и открыть ленту в progs/");
		Console.WriteLine("\trun - автоматически запустить выбранный .asm");
		Console.WriteLine("\tdebug - запустить выбранный .asm по шагам");
		Console.WriteLine("\ttests - запустить встроенные тесты");
		Console.WriteLine("\tinteractive - интерактивный режим эмулятора");
		Console.WriteLine("\tclear - очистить экран");
		Console.WriteLine("\texit - выйти из шелла");
	}

	public void dir(bool show = true)
	{
		Array.Clear(FilesAndPaths);
		int count = 0;

		if ((Directory.Exists(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "tests")) == false) 
		 || (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "progs")) == false))
		{
			if (show) Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "tests"));
			if (show) Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "progs"));
			return;
		}

		if (show) Console.WriteLine("Список файлов в tests\\:");
		string[] files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "tests"));
		foreach (string file in files)
		{
			count++;
			FilesAndPaths[count] = file;
			if (show)
				Console.WriteLine($"{count}. {Path.GetFileName(file)}");
		}

		if (show) Console.WriteLine("\nСписок файлов в progs\\:");
		files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "progs"));
		foreach (string file in files)
		{
			count++;
			FilesAndPaths[count] = file;
			if (show)
				Console.WriteLine($"{count}. {Path.GetFileName(file)}");
		}
	}

	public void select(string argument)
	{
		if (!int.TryParse(argument, out int index) ||
			index <= 0 || index >= FilesAndPaths.Length || FilesAndPaths[index] == null)
		{
			Console.WriteLine("Неверный номер файла. Посмотри список командой dir.");
			return;
		}

		string path = FilesAndPaths[index];
		if (path.EndsWith(".m64t", StringComparison.OrdinalIgnoreCase))
		{
			if (!File.Exists(path))
			{
				Console.WriteLine("Не удалось найти выбранную ленту.");
				return;
			}

			TapeShell(path);
			return;
		}

		if (!path.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
		{
			Console.WriteLine("Выбери файл .asm или .m64t.");
			return;
		}

		SelectedFile = path;
		Console.WriteLine($"Выбран файл: {SelectedFile}");
	}

	private void newTape(string argument)
	{
		string fileName = argument.Trim().Trim('"');
		if (fileName != Path.GetFileName(fileName) ||
			!fileName.EndsWith(".m64t", StringComparison.OrdinalIgnoreCase))
		{
			Console.WriteLine("Укажи имя новой ленты, например newtape math.m64t.");
			return;
		}

		string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "progs", fileName);
		TapeShell(path, createNew: true);
		dir(false);
	}

	private static void TapeShell(string tapePath, bool createNew = false)
	{
		VirtualTape tape;
		try
		{
			tape = VirtualTape.OpenOrCreate(tapePath, createNew);
		}
		catch (Exception error)
		{
			Console.WriteLine($"Ошибка открытия ленты: {error.Message}");
			return;
		}

		string tapeName = Path.GetFileNameWithoutExtension(tapePath);
		Console.WriteLine($"Подключена {Path.GetFileName(tapePath)}, записей: {tape.RecordCount}");

		while (true)
		{
			Console.Write($"M64Tape_{tapeName}> ");
			string? input = Console.ReadLine();
			if (input == null)
				return;

			input = input.Trim();
			if (input.Length == 0)
				continue;

			string[] parts = input.Split(' ', 2);
			string command = parts[0].ToLowerInvariant();
			string argument = parts.Length > 1 ? parts[1].Trim().Trim('"') : "";

			try
			{
				switch (command)
				{
					case "dir":
						Console.WriteLine($"Записей: {tape.RecordCount}");
						for (int i = 0; i < tape.RecordCount; i++)
						{
							string mark = i == tape.Position ? "*" : " ";
							Console.WriteLine($"{mark} {i + 1}. {tape.GetRecordName(i)}");
						}
						break;

					case "next":
						if (tape.RecordCount == 0)
							Console.WriteLine("Лента пуста.");
						else if (tape.Position + 1 >= tape.RecordCount)
							Console.WriteLine("Это последняя запись.");
						else
						{
							tape.NextRecord();
							Console.WriteLine($"Текущая запись: {tape.Position + 1}. {tape.GetRecordName(tape.Position)}");
						}
						break;

					case "rewind":
						tape.Rewind();
						Console.WriteLine(tape.RecordCount == 0 ? "Лента пуста." : "Текущая запись: 1.");
						break;

					case "pack":
						if (!argument.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
						{
							Console.WriteLine("Укажи исходник, например pack progs/ops.asm.");
							break;
						}

						byte[] image = CreateTapeImage(argument, null, 0, out _, out _);
						string name = Path.GetFileName(argument);
						tape.AppendRecord(image, name);
						Console.WriteLine($"Добавлена запись {tape.RecordCount}: {name}");
						break;

					case "run":
					case "debug":
						if (tape.RecordCount == 0)
							Console.WriteLine("Лента пуста.");
						else
							RunTapeVm(tape, command);

						break;

					case "help":
						Console.WriteLine("\tdir - просмотр записей на ленте");
						Console.WriteLine("\tnext - перемотать ленту к следующей записи"); 
						Console.WriteLine("\trewind - отматать ленту к началу");
						Console.WriteLine("\tpack <путь.asm> - упаковать .asm на ленту (.asm => .m64t)"); 
						Console.WriteLine("\trun - загрузить запись на исполнение"); 
						Console.WriteLine("\tdebug - загрузить запись на исполнение (пошаговое исполнение)"); 
						Console.WriteLine("\teject - выйти из шелл режима управления лентой");
						break;

					case "eject":
						return;

					default:
						Console.WriteLine($"Неизвестная команда ленты: {command}");
						break;
				}
			}
			catch (Exception error)
			{
				Console.WriteLine($"Ошибка: {error.Message}");
			}
		}
	}

	private static byte[] CreateTapeImage(string sourcePath, string? dataFile, int dataAddress,
		out int codeLength, out int dataLength)
	{
		misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
		uint[] words = assembler.AssembleFile(Path.GetFullPath(sourcePath));
		byte[] code = new byte[words.Length * 4];

		for (int i = 0; i < words.Length; i++)
		{
			for (int b = 0; b < 4; b++)
				code[i * 4 + b] = (byte)(words[i] >> (8 * b));
		}

		byte[] data = Array.Empty<byte>();
		if (dataFile != null)
			data = File.ReadAllBytes(Path.GetFullPath(dataFile));

		codeLength = code.Length;
		dataLength = data.Length;
		return BinaryLoader.CreateImage(code, 0, dataAddress, data);
	}

	public static void PackTape(string sourcePath, string tapePath, string? dataFile, int dataAddress)
	{
		byte[] image = CreateTapeImage(sourcePath, dataFile, dataAddress,
			out int codeLength, out int dataLength);

		VirtualTape tape = VirtualTape.OpenOrCreate(tapePath);
		tape.Rewind();
		tape.WriteRecord(image, Path.GetFileName(sourcePath));
		Console.WriteLine($"Образ записан: {tapePath}, Code={codeLength} байт, Data={dataLength} байт по адресу {dataAddress}; {tape.Status}");
	}

	public void run(string caller)
	{
		if (SelectedFile == null)
		{
			Console.WriteLine("Сначала выбери .asm командой select <номер>.");
			return;
		}

		try
		{
			Cpu cpu = LoadProgram(SelectedFile, out uint[] program);
			RunProgram(cpu, program, caller);
		}
		catch (Exception error)
		{
			Console.WriteLine($"Ошибка запуска: {error.Message}");
		}
	}

	public static Cpu LoadProgram(string fileName, out uint[] machineCode)
	{
		Cpu cpu = new Cpu();
		cpu.Init();
		misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
		machineCode = assembler.AssembleFile(fileName);
		for (int i = 0; i < machineCode.Length; i++)
			cpu.Memory.CodeWriteIn(i * 4, machineCode[i]);
		return cpu;
	}

	// Метод для запуска эмулятора с загруженным образом
	public static void RunTapeVm(string tapePath, string? exportPath, int dataAddress, int dataLength, string callerProc)
	{
		VirtualTape tape = VirtualTape.OpenOrCreate(tapePath);
		tape.Rewind();
		RunTapeVm(tape, callerProc, exportPath, dataAddress, dataLength);
	}

	private static void RunTapeVm(VirtualTape tape, string callerProc, string? exportPath = null,
		int dataAddress = 0, int dataLength = 0)
	{
		Cpu cpu = new Cpu();
		cpu.Init();

		// Читаем запись с текущей позиции
		BinaryLoader loader = new BinaryLoader();
		ImageLoadResult result = loader.Load(tape.ReadRecord(), cpu.Memory);
		cpu.PC = result.EntryPoint;

		uint[] program = new uint[result.CodeLength / 4];
		for (int i = 0; i < program.Length; i++)
			program[i] = cpu.Memory.CodeReadOut(i * 4);

		Console.WriteLine($"Загружено с ленты: {tape.Status}; Code={result.CodeLength}, Data={result.DataLength}, EntryPoint={result.EntryPoint}");

		Action? afterRun = null;
		if (exportPath != null)
		{
			string outputPath = exportPath;
			afterRun = () =>
			{
				VirtualTape outputTape = VirtualTape.OpenOrCreate(outputPath);
				loader.ExportToTape(cpu.Memory, outputTape, true, result.CodeLength,
					dataLength > 0, dataAddress, dataLength, result.EntryPoint);
				Console.WriteLine($"Сохранено на ленту {outputPath}: Code={result.CodeLength}, Data={dataLength}; {outputTape.Status}");
			};
		}

		RunProgram(cpu, program, callerProc, afterRun);
	}

	private static void RunProgram(Cpu cpu, uint[] program, string mode, Action? afterRun = null)
	{
		if (mode == "run")
			RunImmediately(cpu, program, afterRun);
		else if (mode == "debug")
			RunStepByStep(cpu, program, afterRun);
	}

	public static void RunStepByStep(Cpu cpu, uint[] program, Action? afterRun)
	{
		string snapshotPath = Path.Combine(AppContext.BaseDirectory, "vm-snapshot.txt");
		string[] history = new string[8];
		int historyCount = 0;
		string lastError = "";

		WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);

		Console.WriteLine("VM запущена. В других окнах запусти режим --watch");

		while (cpu.State == VmState.Running)
		{
			Console.WriteLine($"PC = 0x{cpu.PC:X4}. Enter — следующий шаг, Q — остановить");
			if (Console.ReadKey(true).Key == ConsoleKey.Q)
				break;

			DecodedInstruction instruction = Decoder.Decode(cpu.Memory.CodeReadOut(cpu.PC));
			AddHistory(history, ref historyCount, $"0x{cpu.PC:X4} {FormatInstruction(instruction)}");

			try
			{
				cpu.Step();
			}
			catch (CpuException error)
			{
				lastError = error.Message;
			}

			WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);
		}

		WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);
		Console.WriteLine($"VM остановлена: {cpu.State}, PC = 0x{cpu.PC:X4}");
		if (cpu.State == VmState.Halted)
			afterRun?.Invoke();
		if (cpu.State == VmState.Panic)
			Bsod.Show($"{lastError}\nPC = 0x{cpu.PC:X4}");
	}

	public static void RunImmediately(Cpu cpu, uint[] program, Action? afterRun)
	{
		string snapshotPath = Path.Combine(AppContext.BaseDirectory, "vm-snapshot.txt");
		string[] history = new string[8];
		int historyCount = 0;
		string lastError = "";

		WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);

		Console.WriteLine("VM запущена. В других окнах запусти режим --watch");

		while (cpu.State == VmState.Running)
		{
			DecodedInstruction instruction = Decoder.Decode(cpu.Memory.CodeReadOut(cpu.PC));
			AddHistory(history, ref historyCount, $"0x{cpu.PC:X4} {FormatInstruction(instruction)}");

			try
			{
				cpu.Step();
				Thread.Sleep(250);	// Добавляем небольшую задержку для наглядности
			}
			catch (CpuException error)
			{
				lastError = error.Message;
				break; // Прерываем выполнение при ошибке CPU
			}

			WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);
		}

		WriteSnapshot(cpu, program, history, historyCount, lastError, snapshotPath);
		Console.WriteLine($"VM остановлена: {cpu.State}, PC = 0x{cpu.PC:X4}");
		if (cpu.State == VmState.Halted)
			afterRun?.Invoke();
		if (cpu.State == VmState.Panic)
			Bsod.Show($"{lastError}\nPC = 0x{cpu.PC:X4}");
	}

	static void WriteSnapshot(Cpu cpu, uint[] program, string[] history, int historyCount, string lastError, string snapshotPath)
	{
		string temporaryPath = snapshotPath + ".tmp";

		using (StreamWriter writer = new StreamWriter(temporaryPath, false))
		{
			writer.WriteLine("[registers]");
			writer.WriteLine($"State = {cpu.State}");
			writer.WriteLine($"PC = 0x{cpu.PC:X4}");
			for (int i = 0; i < cpu.Registers.Length; i++)
				writer.WriteLine($"R{i} = 0x{cpu.Registers[i]:X16} ({cpu.Registers[i]})");

			writer.WriteLine("[code]");
			for (int i = 0; i < program.Length; i++)
			{
				DecodedInstruction instruction = Decoder.Decode(program[i]);
				string marker = i * 4 == cpu.PC && cpu.State == VmState.Running ? ">" : " ";
				writer.WriteLine($"{marker} 0x{i * 4:X4} 0x{program[i]:X8} {FormatInstruction(instruction)}");
			}

			writer.WriteLine("[data]");
			for (int address = 0; address < 128; address += 8)
				writer.WriteLine($"0x{address:X4} = 0x{cpu.Memory.DataReadOut(address):X16}");

			writer.WriteLine("[history]");
			for (int i = 0; i < historyCount; i++)
				writer.WriteLine(history[i]);
			writer.WriteLine("[error]");
			writer.WriteLine(lastError);
		}

		File.Move(temporaryPath, snapshotPath, true);
	}

	static void AddHistory(string[] history, ref int historyCount, string entry)
	{
		if (historyCount == history.Length)
		{
			for (int i = 1; i < history.Length; i++)
				history[i - 1] = history[i];
			historyCount--;
		}
		history[historyCount] = entry;
		historyCount++;
	}

	static string FormatInstruction(DecodedInstruction instruction)
	{
		string op = instruction.Opcode.ToString().ToUpper();
		switch (instruction.Format)
		{
			case InstructionFormat.Simple:
				return op;
			case InstructionFormat.R:
				if (instruction.Opcode == Opcode.Mov || instruction.Opcode == Opcode.Not)
					return $"{op} R{instruction.Rd}, R{instruction.Rs1}";
				return $"{op} R{instruction.Rd}, R{instruction.Rs1}, R{instruction.Rs2}";
			case InstructionFormat.I:
				if (instruction.Opcode == Opcode.Ldi)
					return $"LDI R{instruction.Rd}, {instruction.Immediate}";
				return $"{op} R{instruction.Rd}, R{instruction.Rs1}, {instruction.Immediate}";
			case InstructionFormat.B:
				return $"{op} R{instruction.Rs1}, R{instruction.Rs2}, {instruction.Immediate}";
			case InstructionFormat.J:
				return $"{op} {instruction.Immediate}";
			default:
				return "unknown";
		}
	}

	public void clear()
	{
		Console.Clear();
	}
}