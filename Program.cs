using misc64.Core;
using misc64.Loader;
using misc64.Io;

try
{
	destroyOldSnapshot();

	// Шелл режим
	if (args.Length >= 1 && args[0] == "--shell")
	{
		ConsoleIo consoleIo = new ConsoleIo();
		bool startInAsm = args.Length >= 2 && args[1] == "--interactive";
		consoleIo.Shell(startInAsm);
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
		ConsoleIo.PackTape(args[1], args[2], args.Length == 5 ? args[3] : null,
			args.Length == 5 ? int.Parse(args[4]) : 0);
		return;
	}
	if ((args.Length == 2 || args.Length == 5) && args[0] == "--tape-run")
	{
		ConsoleIo.RunTapeVm(args[1], args.Length == 5 ? args[2] : null,
			args.Length == 5 ? int.Parse(args[3]) : 0,
			args.Length == 5 ? int.Parse(args[4]) : 0,
			"debug");
		return;
	}

	// Если аргументов нет, запускаем проверки CPU и ассемблера
	new VmChecks().RunChecks();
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
	Cpu cpu = ConsoleIo.LoadProgram(Path.GetFullPath(sourceFile), out uint[] program);
	ConsoleIo.RunStepByStep(cpu, program, null);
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

static void destroyOldSnapshot()
{
	string snapshotPath = Path.Combine(AppContext.BaseDirectory, "vm-snapshot.txt");
	File.WriteAllText(snapshotPath, string.Empty);
}