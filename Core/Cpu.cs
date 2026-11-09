namespace misc64.Core;

/// <summary>Состояние CPU и цикл выполнения виртуальной машины.</summary>
public sealed class Cpu
{
	public ulong[] Registers = new ulong[16];   			// нумерованный список регистров, см. спецификацию
	public int PC;                            			// Program Counter
	public VmState State = VmState.Running;     		// Состояние виртуальной машины: Running, Halted, Error
	public Memory Memory = new Memory();				// Инициализация экземляра класса Memory. Память процессора разделена на область команд и область данных, каждая по 64КБ

	
	// TODO: реализовать Step/Run и семантику ISA.
	public void Init()
	{
		PC = 0;
		State = VmState.Running;
		for (int i = 0; i < Registers.Length; i++)
			Registers[i] = 0;
		Memory.CodeWriteIn(PC, Encoder.EncodeSimple(Opcode.Halt));
	}
	public void Step()
	{
		var Command = Decoder.Decode(Memory.CodeReadOut(PC));		// Декодирование команды из памяти команд
		
		switch (Command.Opcode)
		{
			case Opcode.Nop:
				break;
			case Opcode.Halt:
				State = VmState.Halted;
				return;
			case Opcode.Hcf:
				State = VmState.Panic;
				return;
			default:
				throw new CpuException(CpuError.InvalidInstruction, $"Неизвестная команда {Command.Opcode}.");
		}
		
		PC += 4;													// Инкремент PC на 4, так как каждая команда занимает 4 байта
	}
	
}
