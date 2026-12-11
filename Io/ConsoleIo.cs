namespace misc64.Io;
using misc64.Core;
using misc64.Loader;

/// <summary>Обработка консольного I/O</summary>
public sealed class ConsoleIo
{
    public void Shell()
	{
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
                case "exit":
                    return;
                default:
                    Console.WriteLine($"Неизвестная команда: {command}");
                    break;
            }
        }
	}
}
