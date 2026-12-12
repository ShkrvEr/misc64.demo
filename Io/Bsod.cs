namespace misc64.Io;
using System;

/// <summary>Диагностический экран, показываемый при HCF</summary>
public static class Bsod
{
	public static void Show(string details)
	{
		ConsoleColor oldBackground = Console.BackgroundColor;
		ConsoleColor oldForeground = Console.ForegroundColor;

		try
		{

			Console.BackgroundColor = ConsoleColor.DarkRed;
			Console.ForegroundColor = ConsoleColor.White;
			Console.Clear();

			Console.WriteLine("*** VM PANIC: HCF ***");
			Console.WriteLine();
			Console.WriteLine(details);
			Console.WriteLine();
			sound();
		}
		finally
		{
			Console.BackgroundColor = oldBackground;
			Console.ForegroundColor = oldForeground;
		}
	}

	private static void sound()
	{
		if (OperatingSystem.IsWindows())
		{
			Console.Beep(420, 200);
			Console.Beep(400, 200);
			Console.Beep(420, 200);
			Console.Beep(400, 200);
			Console.Beep(420, 200);
			Console.Beep(315, 200);
			Console.Beep(370, 200);
			Console.Beep(335, 200);
			Console.Beep(282, 600);
			Console.Beep(180, 200);
			Console.Beep(215, 200);
			Console.Beep(282, 200);
			Console.Beep(315, 600);
			Console.Beep(213, 200);
			Console.Beep(262, 200);
			Console.Beep(315, 200);
			Console.Beep(335, 600);
			Console.Beep(213, 200);
			Console.Beep(420, 200);
			Console.Beep(400, 200);
			Console.Beep(420, 200);
			Console.Beep(400, 200);
			Console.Beep(420, 200);
			Console.Beep(315, 200);
			Console.Beep(370, 200);
			Console.Beep(335, 200);
			Console.Beep(282, 600);
			Console.Beep(180, 200);
			Console.Beep(215, 200);
			Console.Beep(282, 200);
			Console.Beep(315, 600);
			Console.Beep(213, 200);
			Console.Beep(330, 200);
			Console.Beep(315, 200);
			Console.Beep(282, 600);
		}
	}
}

/// вдохновленно 
/// http://flanders.co.nz/2008/10/22/if-you-ever-wanted-to-play-fur-elise-in-the-console/
