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
				case "pack":
					pack();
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
		Console.WriteLine("\tselect <номер> - выбрать файл для загрузки");
		Console.WriteLine("\tpack - упаковать выбранный файл в формат .m64t (.asm => .m64t)");
		Console.WriteLine("\trun - запустить выбранный файл в эмуляторе (.asm / .m64t)");
		Console.WriteLine("\ttests - запустить встроенные тесты");
		Console.WriteLine("\tinteractive - войти в интерактивный режим эмулятора");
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
		if (int.TryParse(argument, out int index) && index > 0 && index < FilesAndPaths.Length && FilesAndPaths[index] != null)
		{
			SelectedFile = FilesAndPaths[index];
			Console.WriteLine($"Выбран файл: {SelectedFile}");
		}
		else
			Console.WriteLine("Неверный индекс файла. Используйте команду 'dir' для просмотра доступных файлов.");
	}

	public void pack()
	{
		if (SelectedFile == null)
		{
			Console.WriteLine("Сначала выберите файл с помощью команды 'select <номер>'.");
			return;
		}

		if (!SelectedFile.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
		{
			Console.WriteLine("Файл не в формате .asm. Выберите другой файл.");
			return;
		}

		string outputFile = Path.ChangeExtension(SelectedFile, ".m64t");
		try
		{
			PackTape(SelectedFile, outputFile, null, 0);
			Console.WriteLine($"Файл упакован в: {outputFile}");
		}
		catch (Exception ex)
		{
			Console.WriteLine($"Ошибка при упаковке файла: {ex.Message}");
		}
	}

	// Метод для упаковки файла в формат .m64t
	public static void PackTape(string sourcePath, string tapePath, string? dataFile, int dataAddress)
	{
		uint[] words = new misc64.Assembler.Assembler().AssembleFile(Path.GetFullPath(sourcePath));
		byte[] code = new byte[words.Length * 4];
		for (int i = 0; i < words.Length; i++)
			for (int b = 0; b < 4; b++)
				code[i * 4 + b] = (byte)(words[i] >> (8 * b));
		byte[] data = dataFile == null ? Array.Empty<byte>() : File.ReadAllBytes(Path.GetFullPath(dataFile));
		byte[] image = BinaryLoader.CreateImage(code, 0, dataAddress, data);
		VirtualTape tape = VirtualTape.OpenOrCreate(tapePath);
		tape.Rewind();
		tape.WriteRecord(image);
		Console.WriteLine($"Образ записан: {tapePath}, Code={code.Length} байт, Data={data.Length} байт по адресу {dataAddress}; {tape.Status}");
	}

	public void run(string caller)
	{
		if (SelectedFile == null)
		{
			Console.WriteLine("Сначала выберите файл с помощью команды 'select <номер>'.");
			return;
		}

		if (!SelectedFile.EndsWith(".m64t", StringComparison.OrdinalIgnoreCase) && !SelectedFile.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
		{
			Console.WriteLine("Файл не в формате .m64t или .asm. Выберите другой файл.");
			return;
		}

		string tapePath = SelectedFile;

		if (SelectedFile.EndsWith(".asm", StringComparison.OrdinalIgnoreCase))
		{
			tapePath = Path.ChangeExtension(SelectedFile, ".m64t");
			PackTape(SelectedFile, tapePath, null, 0);
		}

		RunTapeVm(tapePath, null, 0, 0, caller);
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
		Cpu cpu = new Cpu();
		cpu.Init();
		VirtualTape tape = VirtualTape.OpenOrCreate(tapePath);
		ImageLoadResult result = new BinaryLoader().LoadFromTape(tape, cpu.Memory);
		cpu.PC = result.EntryPoint;
		uint[] program = new uint[result.CodeLength / 4];
		for (int i = 0; i < program.Length; i++)
			program[i] = cpu.Memory.CodeReadOut(i * 4);
		Console.WriteLine($"Загружено с ленты: {tape.Status}; Code={result.CodeLength}, Data={result.DataLength}, EntryPoint={result.EntryPoint}");

		if (callerProc == "run")
		{
			RunImmediately(cpu, program, exportPath == null ? null : () =>
			{
				VirtualTape output = VirtualTape.OpenOrCreate(exportPath);
				new BinaryLoader().ExportToTape(cpu.Memory, output, true, result.CodeLength,
					dataLength > 0, dataAddress, dataLength, result.EntryPoint);
				Console.WriteLine($"Сохранено на ленту {exportPath}: Code={result.CodeLength}, Data={dataLength}; {output.Status}");
			});
			return;
		}
		else if (callerProc == "debug")
		{
			RunStepByStep(cpu, program, exportPath == null ? null : () =>
			{
				VirtualTape output = VirtualTape.OpenOrCreate(exportPath);
				new BinaryLoader().ExportToTape(cpu.Memory, output, true, result.CodeLength,
					dataLength > 0, dataAddress, dataLength, result.EntryPoint);
				Console.WriteLine($"Сохранено на ленту {exportPath}: Code={result.CodeLength}, Data={dataLength}; {output.Status}");
			});
		}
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