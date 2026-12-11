using misc64.Core;
using misc64.Loader;
using misc64.Io;

int testPassCounter = 0;

try
{
	// Шелл режим
	if (args.Length >= 1 && args[0] == "--shell")
	{
		ConsoleIo consoleIo = new ConsoleIo();
		consoleIo.Shell();
		return;
	}

	// Отдельное окно только читает снимок
	if (args.Length >= 2 && args[0] == "--watch")
	{
		WatchPanel(args[1].ToLower());
		return;
	}

	// Это окно выполняет программу по шагам
	if (args.Length >= 2 && args[0] == "--run")
	{
		RunVm(args[1]);
		return;
	}
	if ((args.Length == 3 || args.Length == 5) && args[0] == "--tape-pack")
	{
		PackTape(args[1], args[2], args.Length == 5 ? args[3] : null,
			args.Length == 5 ? int.Parse(args[4]) : 0);
		return;
	}
	if ((args.Length == 2 || args.Length == 5) && args[0] == "--tape-run")
	{
		RunTapeVm(args[1], args.Length == 5 ? args[2] : null,
			args.Length == 5 ? int.Parse(args[3]) : 0,
			args.Length == 5 ? int.Parse(args[4]) : 0);
		return;
	}

	// Если аргументов нет, запускаем проверки CPU и ассемблера
	RunChecks();
}
catch (Exception ex) when (ex is FormatException or ArgumentException or IOException)
{
	Console.ForegroundColor = ConsoleColor.Red;
	Console.Error.WriteLine($"Ошибка: {ex.Message}");
	Console.ResetColor();
	Environment.Exit(1);
}

static void RunVm(string sourceFile)
{
	Cpu cpu = LoadProgram(Path.GetFullPath(sourceFile), out uint[] program);
	RunInteractive(cpu, program, null);
}

static void RunTapeVm(string tapePath, string? exportPath, int dataAddress, int dataLength)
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
	RunInteractive(cpu, program, exportPath == null ? null : () =>
	{
		VirtualTape output = VirtualTape.OpenOrCreate(exportPath);
		new BinaryLoader().ExportToTape(cpu.Memory, output, true, result.CodeLength,
			dataLength > 0, dataAddress, dataLength, result.EntryPoint);
		Console.WriteLine($"Сохранено на ленту {exportPath}: Code={result.CodeLength}, Data={dataLength}; {output.Status}");
	});
}

static void RunInteractive(Cpu cpu, uint[] program, Action? afterRun)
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
}

static void PackTape(string sourcePath, string tapePath, string? dataFile, int dataAddress)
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

static void WatchPanel(string panelName)
{
	string sectionName = "[" + panelName + "]";
	if (panelName != "registers" && panelName != "code" && panelName != "data" && panelName != "history")
	{
		Console.WriteLine("Окно должно быть registers, code, data или history");
		return;
	}

	string snapshotPath = Path.Combine(AppContext.BaseDirectory, "vm-snapshot.txt");
	while (true)
	{
		Console.Clear();
		Console.WriteLine("Окно VM: " + panelName);
		Console.WriteLine("Для выхода нажми Ctrl+C\n");

		try
		{
			string[] lines = File.ReadAllLines(snapshotPath);
			bool showLines = false;
			foreach (string line in lines)
			{
				if (line.StartsWith("["))
				{
					showLines = line == sectionName;
					continue;
				}
				if (showLines)
					Console.WriteLine(line);
			}
		}
		catch (IOException)
		{
			Console.WriteLine("Жду запуска VM в управляющем окне");
		}

		Thread.Sleep(250);
	}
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

void RunChecks()
{
	Cpu opsCpu = RunProgram(TestFile("ops.asm"));
	Check("MOV", opsCpu.Registers[3], 10);
	Check("ADD", opsCpu.Registers[4], 13);
	Check("SUB", opsCpu.Registers[5], 7);
	Check("MUL", opsCpu.Registers[6], 30);
	Check("AND", opsCpu.Registers[7], 2);
	Check("OR", opsCpu.Registers[8], 11);
	Check("XOR", opsCpu.Registers[9], 9);
	Check("NOT", opsCpu.Registers[10], ~10UL);
	Check("SHL", opsCpu.Registers[11], 80);
	Check("SHR", opsCpu.Registers[12], 1);
	Check("STORE + LOAD", opsCpu.Registers[13], 30);
	Check("Данные в памяти", opsCpu.Memory.DataReadOut(100), 30);
	Check("HALT", (ulong)opsCpu.State, (ulong)VmState.Halted);

	Cpu branchesCpu = RunProgram(TestFile("branches.asm"));
	Check("Переходы пропустили команды", branchesCpu.Registers[3], 0);
	Check("Переходы дошли до HALT", (ulong)branchesCpu.State, (ulong)VmState.Halted);

	Cpu callCpu = RunProgram(TestFile("call.asm"));
	Check("CALL / RET", callCpu.Registers[2], 14);
	Check("CALL / RET дошли до HALT", (ulong)callCpu.State, (ulong)VmState.Halted);

	Cpu hcfCpu = LoadProgram(TestFile("hcf.asm"), out _);
	try
	{
		hcfCpu.Step();
		throw new Exception("HCF должен вызвать ошибку");
	}
	catch (CpuException error)
	{
		Check("HCF перевёл CPU в Panic", (ulong)hcfCpu.State, (ulong)VmState.Panic);
		Check("HCF вернул нужную ошибку", (ulong)error.Kind, (ulong)CpuError.HaltAndCatchFire);
		testPassCounter++;
	}
	
	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("duplicate-label.asm"));
		throw new Exception("Ассемблер должен был отклонить повторную метку");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: Дубликат метки отклонён: {error.Message}");
		testPassCounter++;
	}

	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("unknown-command.asm"));
		throw new Exception("Ассемблер должен был отклонить неизвестную команду");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: Неизвестная команда отклонена: {error.Message}");
		testPassCounter++;
	}

	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("immediate-out-of-range.asm"));
		throw new Exception("Ассемблер должен был отклонить значение Immediate вне диапазона");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: Значение Immediate вне диапазона отклонено: {error.Message}");
		testPassCounter++;
	}

	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("wrong-arguments.asm"));
		throw new Exception("Ассемблер должен был отклонить неверное количество аргументов");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: Неверное количество аргументов отклонено: {error.Message}");
		testPassCounter++;
	}

	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("unknown-label.asm"));
		throw new Exception("Ассемблер должен был отклонить неизвестную метку");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: Неизвестная метка отклонена: {error.Message}");
		testPassCounter++;
	}

	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile("jump-number-overflow.asm"));
		throw new Exception("Ассемблер должен был отклонить слишком большое смещение");
	}
	catch (FormatException error)
	{
		if (!error.Message.Contains("Слишком большое число"))
			throw new Exception($"Получена не та ошибка: {error.Message}");

		Console.WriteLine($"PASS: Переполнение смещения отклонено как число: {error.Message}");
		testPassCounter++;
	}

	CheckNumberProgram("number-formats.asm", 42);
	CheckNumberProgram("number-formats-negative.asm", unchecked((ulong)-3L));
	CheckNumberProgram("number-formats-hex.asm", 42);
	CheckNumberProgram("number-formats-binary.asm", 42);
	CheckNumberProgram("number-formats-jump-hex.asm", 1);
	CheckAssemblySuccess("immediate-min.asm");
	CheckAssemblySuccess("immediate-max.asm");
	CheckAssemblySuccess("branch-min.asm");
	CheckAssemblySuccess("branch-max.asm");
	CheckAssemblySuccess("jump-min.asm");
	CheckAssemblySuccess("jump-max.asm");
	Cpu labelLayoutCpu = RunProgram(TestFile("labels-comments-blank-lines.asm"));
	Check("Пустые строки и комментарии не сдвигают метку", labelLayoutCpu.Registers[1], 1);

	CheckAssemblyError("number-empty-hex.asm", "Пустое hex число");
	CheckAssemblyError("number-overflow.asm", "Слишком большое число");
	CheckAssemblyError("immediate-below-min.asm", "LDI ниже нижней границы");
	CheckAssemblyError("immediate-above-max.asm", "LDI выше верхней границы");
	CheckAssemblyError("branch-below-min.asm", "B-смещение ниже нижней границы");
	CheckAssemblyError("branch-above-max.asm", "B-смещение выше верхней границы");
	CheckAssemblyError("jump-below-min.asm", "J-смещение ниже нижней границы");
	CheckAssemblyError("jump-above-max.asm", "J-смещение выше верхней границы");
	CheckAssemblyError("invalid-register.asm", "Регистр за пределами R0-R15");
	CheckAssemblyError("simple-has-operand.asm", "Лишний операнд у HALT");
	CheckAssemblyError("unknown-binary.asm", "Неизвестный символ в двоичном числе");
	CheckTooManyLabels();
	RunTapeChecks();
	Console.WriteLine("Все проверки завершены. Всего проверок: " + testPassCounter);
}

void RunTapeChecks()
{
	string root = Path.Combine(Path.GetTempPath(), "misc64-tape-check-" + Guid.NewGuid().ToString("N"));
	Directory.CreateDirectory(root);
	try
	{
		string tapePath = Path.Combine(root, "demo.m64t");
		uint[] words =
		{
			Encoder.EncodeI(Opcode.Ldi, 4, 0, 100),
			Encoder.EncodeI(Opcode.Load, 5, 4, 0),
			Encoder.EncodeI(Opcode.Ldi, 1, 0, 100),
			Encoder.EncodeI(Opcode.Ldi, 2, 0, 1234),
			Encoder.EncodeI(Opcode.Store, 2, 1, 0),
			Encoder.EncodeI(Opcode.Load, 3, 1, 0),
			Encoder.EncodeSimple(Opcode.Halt)
		};
		byte[] code = WordsToBytes(words);
		byte[] initialData = { 7, 0, 0, 0, 0, 0, 0, 0 };
		byte[] image = BinaryLoader.CreateImage(code, 0, 100, initialData);
		VirtualTape tape = VirtualTape.OpenOrCreate(tapePath);
		tape.WriteRecord(image);
		Check("Запись на ленту сохранила одну запись", (ulong)tape.RecordCount, 1);
		tape.Rewind();
		Check("Лента показывает первую запись", (ulong)tape.RecordCount, 1);
		Cpu cpu = new Cpu();
		cpu.Init();
		ImageLoadResult loaded = new BinaryLoader().LoadFromTape(tape, cpu.Memory);
		cpu.PC = loaded.EntryPoint;
		Check("Начальные данные образа", cpu.Memory.DataReadOut(100), 7);
		while (cpu.State == VmState.Running)
			cpu.Step();
		Check("Лента: загрузка и выполнение", cpu.Registers[3], 1234);
		Check("Лента: чтение начальной Data", cpu.Registers[5], 7);
		Check("Лента: рабочая Data после STORE", cpu.Memory.DataReadOut(100), 1234);
		Check("Лента: программа дошла до HALT", (ulong)cpu.State, (ulong)VmState.Halted);

		VirtualTape dumpTape = VirtualTape.OpenOrCreate(Path.Combine(root, "dump.m64t"));
		new BinaryLoader().ExportToTape(cpu.Memory, dumpTape, true, loaded.CodeLength, true, 100, 8, loaded.EntryPoint);
		Cpu restored = new Cpu();
		restored.Init();
		ImageLoadResult restoredImage = new BinaryLoader().LoadFromTape(dumpTape, restored.Memory);
		restored.PC = restoredImage.EntryPoint;
		Check("Повторная загрузка Code", (ulong)restored.Memory.CodeReadOut(20), (ulong)cpu.Memory.CodeReadOut(20));
		Check("Повторная загрузка Data", restored.Memory.DataReadOut(100), cpu.Memory.DataReadOut(100));

		Memory unchanged = new Memory();
		unchanged.Code[0] = 0xA5;
		try { new BinaryLoader().Load(new byte[8], unchanged); throw new Exception("Обрезанный M64P принят"); }
		catch (InvalidDataException) { Check("Обрезанный M64P отклонён без изменения Code", unchanged.Code[0], 0xA5); }
		try { new BinaryLoader().ExportToTape(cpu.Memory, dumpTape, false, 0, true, -1, 8); throw new Exception("Отрицательный диапазон выгрузки принят"); }
		catch (InvalidDataException) { Check("Отрицательный диапазон Data отклонён", 1, 1); }
		try { new BinaryLoader().ExportToTape(cpu.Memory, dumpTape, false, 0, true, 65_530, 8); throw new Exception("Диапазон за границей памяти принят"); }
		catch (InvalidDataException) { Check("Диапазон Data за границей отклонён", 1, 1); }
		try { new BinaryLoader().ExportToTape(cpu.Memory, dumpTape, true, 0, false, 0, 0); throw new Exception("Нулевая длина Code принята"); }
		catch (ArgumentOutOfRangeException) { Check("Нулевая длина выгрузки Code отклонена", 1, 1); }
		byte[] badLength = image.ToArray(); SetUInt32(badLength, 10, 65_540);
		CheckInvalidImage(badLength, "Секция Code больше памяти отклонена");
		byte[] badData = image.ToArray(); SetUInt32(badData, 14, 65_530); SetUInt32(badData, 18, 8);
		CheckInvalidImage(badData, "Секция Data за границей отклонена");
		byte[] badAlignment = image.ToArray(); SetUInt32(badAlignment, 6, 2);
		CheckInvalidImage(badAlignment, "Невыровненный EntryPoint отклонён");
		byte[] badEntry = image.ToArray(); SetUInt32(badEntry, 6, (uint)code.Length);
		CheckInvalidImage(badEntry, "EntryPoint вне Code отклонён");
		byte[] extraBytes = image.Concat(new byte[] { 0 }).ToArray();
		CheckInvalidImage(extraBytes, "Лишние байты в M64P отклонены");
		try { new BinaryLoader().LoadFromTape(VirtualTape.OpenOrCreate(Path.Combine(root, "empty.m64t")), new Memory()); throw new Exception("Пустая лента принята"); }
		catch (EndOfStreamException) { Check("Пустая лента отклонена", 1, 1); }
		string corruptTape = Path.Combine(root, "corrupt.m64t"); File.WriteAllBytes(corruptTape, new byte[] { 1, 2, 3 });
		try { VirtualTape.OpenOrCreate(corruptTape); throw new Exception("Повреждённая лента принята"); }
		catch (InvalidDataException) { Check("Повреждённый M64T отклонён", 1, 1); }
		tape.Rewind();
		tape.ReadRecord();
		tape.NextRecord();
		try { tape.NextRecord(); throw new Exception("Переход за концом ленты принят"); }
		catch (EndOfStreamException) { Check("Переход за концом ленты отклонён", 1, 1); }
	}
	finally { Directory.Delete(root, true); }
}

void CheckInvalidImage(byte[] bytes, string name)
{
	Memory memory = new Memory();
	memory.Code[0] = 0xA5;
	try { new BinaryLoader().Load(bytes, memory); throw new Exception(name); }
	catch (InvalidDataException) { Check(name + " без частичной загрузки", memory.Code[0], 0xA5); }
}

static void SetUInt32(byte[] bytes, int offset, uint value)
{
	for (int i = 0; i < 4; i++) bytes[offset + i] = (byte)(value >> (8 * i));
}

static byte[] WordsToBytes(uint[] words)
{
	byte[] bytes = new byte[words.Length * 4];
	for (int i = 0; i < words.Length; i++)
		for (int b = 0; b < 4; b++)
			bytes[i * 4 + b] = (byte)(words[i] >> (8 * b));
	return bytes;
}

void CheckAssemblySuccess(string fileName)
{
	new misc64.Assembler.Assembler().AssembleFile(TestFile(fileName));
	Console.WriteLine($"PASS: Ассемблер принял {fileName}");
}

void CheckTooManyLabels()
{
	string fileName = Path.Combine(Path.GetTempPath(), "misc64-too-many-labels.asm");
	string[] lines = new string[101];
	for (int i = 0; i < lines.Length; i++)
		lines[i] = $"LABEL{i}:";
	File.WriteAllLines(fileName, lines);

	CheckAssemblyError(fileName, "Превышен лимит меток");
	testPassCounter++;
	File.Delete(fileName);
}

void CheckNumberProgram(string fileName, ulong expected)
{
	Cpu cpu = RunProgram(TestFile(fileName));
	Check(fileName, cpu.Registers[1], expected);
}

void CheckAssemblyError(string fileName, string checkName)
{
	try
	{
		new misc64.Assembler.Assembler().AssembleFile(TestFile(fileName));
		throw new Exception($"Ассемблер должен был отклонить {checkName}");
	}
	catch (FormatException error)
	{
		Console.WriteLine($"PASS: {checkName} отклонено: {error.Message}");
		testPassCounter++;
	}
}

static string TestFile(string fileName)
{
	return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "tests", fileName));
}

static Cpu RunProgram(string fileName)
{
	Cpu cpu = LoadProgram(fileName, out _);
	while (cpu.State == VmState.Running)
		cpu.Step();
	return cpu;
}

static Cpu LoadProgram(string fileName, out uint[] machineCode)
{
	Cpu cpu = new Cpu();
	cpu.Init();
	misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
	machineCode = assembler.AssembleFile(fileName);
	for (int i = 0; i < machineCode.Length; i++)
		cpu.Memory.CodeWriteIn(i * 4, machineCode[i]);
	return cpu;
}

void Check(string name, ulong actual, ulong expected)
{
	if (actual != expected)
		throw new Exception($"{name}: ожидалось {expected}, получено {actual}");
	Console.WriteLine($"PASS: {name} = {actual}");
	testPassCounter++;
}
