using misc64.Core;
/*
// Simple: команда без операндов
uint simpleWord = Encoder.EncodeSimple(Opcode.Hcf);
DecodedInstruction simple = Decoder.Decode(simpleWord);

Console.WriteLine("=== Simple ===");
Console.WriteLine($"Word: 0x{simpleWord:X8}");
Console.WriteLine($"Opcode: {simple.Opcode}");
Console.WriteLine($"Immediate: {simple.Immediate}");

// R: команда с регистрами
uint rWord = Encoder.EncodeR(Opcode.Add, rd: 1, rs1: 2, rs2: 3);
DecodedInstruction r = Decoder.Decode(rWord);

Console.WriteLine("\n=== R ===");
Console.WriteLine($"Word: 0x{rWord:X8}");
Console.WriteLine($"Opcode: {r.Opcode}");
Console.WriteLine($"Rd: R{r.Rd}, Rs1: R{r.Rs1}, Rs2: R{r.Rs2}");

// I: регистры и immediate
uint iWord = Encoder.EncodeI(Opcode.Ldi, rd: 1, rs1: 0, immediate: -42);
DecodedInstruction i = Decoder.Decode(iWord);

Console.WriteLine("\n=== I ===");
Console.WriteLine($"Word: 0x{iWord:X8}");
Console.WriteLine($"Opcode: {i.Opcode}");
Console.WriteLine($"Rd: R{i.Rd}, Rs1: R{i.Rs1}, Immediate: {i.Immediate}");

// B: условный переход, сравнивающий два регистра
uint bWord = Encoder.EncodeB(Opcode.Je, rs1: 1, rs2: 2, wordOffset: -3);
DecodedInstruction b = Decoder.Decode(bWord);

Console.WriteLine("\n=== B ===");
Console.WriteLine($"Word: 0x{bWord:X8}");
Console.WriteLine($"Opcode: {b.Opcode}");
Console.WriteLine($"Rs1: R{b.Rs1}, Rs2: R{b.Rs2}, Offset: {b.Immediate}");

// J: безусловный переход или вызов
uint jWord = Encoder.EncodeJ(Opcode.Call, wordOffset: 5);
DecodedInstruction j = Decoder.Decode(jWord);

Console.WriteLine("\n=== J ===");
Console.WriteLine($"Word: 0x{jWord:X8}");
Console.WriteLine($"Opcode: {j.Opcode}");
Console.WriteLine($"Offset: {j.Immediate}");

// Border: проверка границ LDI (-8192..8191)
uint borderWord = Encoder.EncodeI(Opcode.Ldi, rd: 0, rs1: 0, immediate: -8195);
DecodedInstruction border = Decoder.Decode(borderWord);

Console.WriteLine("\n=== Ldi ===");
Console.WriteLine($"Word: 0x{borderWord:X8}");
Console.WriteLine($"Opcode: {border.Opcode}");
Console.WriteLine($"Offset: {border.Immediate}");


// memoryInstance: проверка записи в память
Memory memoryInstance = new Memory(); 
memoryInstance.DataWriteIn(address: 1, value:1);
Console.WriteLine("\n=== Memory DATA ===");
Console.WriteLine($"Memory In:  Address:1; Value:1");
Console.WriteLine($"Memory Out: Address:1; Value:{memoryInstance.DataReadOut(address: 1)}");

memoryInstance.CodeWriteIn(address: 1, value:1);
Console.WriteLine("\n=== Memory CODE ===");
Console.WriteLine($"Memory In:  Address:1; Value:1");
Console.WriteLine($"Memory Out: Address:1; Value:{memoryInstance.CodeReadOut(address: 1)}");
*/




/*
LDI R1, 3
LDI R2, 4
ADD R3, R1, R2
HALT
*/

/*
Cpu cpu = new Cpu();

cpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, rd: 1, rs1: 0, immediate: 3));
cpu.Memory.CodeWriteIn(4, Encoder.EncodeI(Opcode.Ldi, rd: 2, rs1: 0, immediate: 4));
cpu.Memory.CodeWriteIn(8, Encoder.EncodeR(Opcode.Add, rd: 3, rs1: 1, rs2: 2));
cpu.Memory.CodeWriteIn(12, Encoder.EncodeSimple(Opcode.Halt));

Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R3 = {cpu.Registers[3]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R3 = {cpu.Registers[3]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R3 = {cpu.Registers[3]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"ADD: R3 = {cpu.Registers[3]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"После HALT: State = {cpu.State}, PC = {cpu.PC}");
*/


/*
LDI R1, 100       ; R1 хранит адрес в Data
LDI R2, 1234      ; R2 хранит значение
STORE R2, [R1]    ; записать R2 в Data по адресу из R1
LOAD R3, [R1]     ; прочитать из Data по адресу из R1 в R3
HALT
*/
/*Cpu cpu = new Cpu();

cpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, rd: 1, rs1: 0, immediate: 100));
cpu.Memory.CodeWriteIn(4, Encoder.EncodeI(Opcode.Ldi, rd: 2, rs1: 0, immediate: 1234));
cpu.Memory.CodeWriteIn(8, Encoder.EncodeI(Opcode.Store, rd: 2, rs1: 1, immediate: 0));
cpu.Memory.CodeWriteIn(12, Encoder.EncodeI(Opcode.Load, rd: 3, rs1: 1, immediate: 0));
cpu.Memory.CodeWriteIn(16, Encoder.EncodeSimple(Opcode.Halt));

Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"STORE: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LOAD: R3 = {cpu.Registers[3]}, PC = {cpu.PC}");*/
/*Cpu cpu = new Cpu();
cpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, rd: 1, rs1: 0, immediate: 5));
cpu.Memory.CodeWriteIn(4, Encoder.EncodeI(Opcode.Ldi, rd: 2, rs1: 0, immediate: 6));
cpu.Memory.CodeWriteIn(8, Encoder.EncodeB(Opcode.Je, rs1: 1, rs2: 2, wordOffset: 1));
cpu.Memory.CodeWriteIn(12, Encoder.EncodeI(Opcode.Ldi, rd: 3, rs1: 0, immediate: 99));
cpu.Memory.CodeWriteIn(16, Encoder.EncodeSimple(Opcode.Halt));

Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
Console.WriteLine($"LDI: R1 = {cpu.Registers[1]}, PC = {cpu.PC}");
Console.WriteLine($"LDI: R2 = {cpu.Registers[2]}, PC = {cpu.PC}");
cpu.Step();
cpu.Step();
Console.WriteLine($"После HALT: R3 = {cpu.Registers[3]}, State = {cpu.State}, PC = {cpu.PC}");*/






/* Первые тесты (todo: написать ассемблер)*/
/*
// Проверяем арифметику, логику, память и NOP.
Cpu cpu = new Cpu();

cpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, 1, 0, 10)); // R1 = 10
cpu.Memory.CodeWriteIn(4, Encoder.EncodeI(Opcode.Ldi, 2, 0, 3));  // R2 = 3
cpu.Memory.CodeWriteIn(8, Encoder.EncodeSimple(Opcode.Nop));
cpu.Memory.CodeWriteIn(12, Encoder.EncodeR(Opcode.Mov, 3, 1));     // R3 = R1
cpu.Memory.CodeWriteIn(16, Encoder.EncodeR(Opcode.Add, 4, 1, 2));  // R4 = 13
cpu.Memory.CodeWriteIn(20, Encoder.EncodeR(Opcode.Sub, 5, 1, 2));  // R5 = 7
cpu.Memory.CodeWriteIn(24, Encoder.EncodeR(Opcode.Mul, 6, 1, 2));  // R6 = 30
cpu.Memory.CodeWriteIn(28, Encoder.EncodeR(Opcode.And, 7, 1, 2)); // R7 = 2
cpu.Memory.CodeWriteIn(32, Encoder.EncodeR(Opcode.Or, 8, 1, 2));  // R8 = 11
cpu.Memory.CodeWriteIn(36, Encoder.EncodeR(Opcode.Xor, 9, 1, 2)); // R9 = 9
cpu.Memory.CodeWriteIn(40, Encoder.EncodeR(Opcode.Not, 10, 1));   // R10 = ~10
cpu.Memory.CodeWriteIn(44, Encoder.EncodeR(Opcode.Shl, 11, 1, 2)); // R11 = 80
cpu.Memory.CodeWriteIn(48, Encoder.EncodeR(Opcode.Shr, 12, 1, 2)); // R12 = 1

// Записываем R6 в Data[100], затем читаем обратно в R13.
cpu.Memory.CodeWriteIn(52, Encoder.EncodeI(Opcode.Ldi, 14, 0, 100)); // R14 = адрес 100
cpu.Memory.CodeWriteIn(56, Encoder.EncodeI(Opcode.Store, 6, 14, 0)); // Data[100] = R6
cpu.Memory.CodeWriteIn(60, Encoder.EncodeI(Opcode.Load, 13, 14, 0)); // R13 = Data[100]
cpu.Memory.CodeWriteIn(64, Encoder.EncodeSimple(Opcode.Halt));

while (cpu.State == VmState.Running)
{
	cpu.Step();
}

Check("MOV", cpu.Registers[3], 10);
Check("ADD", cpu.Registers[4], 13);
Check("SUB", cpu.Registers[5], 7);
Check("MUL", cpu.Registers[6], 30);
Check("AND", cpu.Registers[7], 2);
Check("OR", cpu.Registers[8], 11);
Check("XOR", cpu.Registers[9], 9);
Check("NOT", cpu.Registers[10], ~10UL);
Check("SHL", cpu.Registers[11], 80);
Check("SHR", cpu.Registers[12], 1);
Check("STORE + LOAD", cpu.Registers[13], 30);
Check("HALT", (ulong)cpu.State, (ulong)VmState.Halted);

// Проверяем JE, JNE, JLT, JGT и JMP.
// У каждого перехода смещение 1 пропускает одну команду.
Cpu branchCpu = new Cpu();

branchCpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, 1, 0, 5));  // R1 = 5
branchCpu.Memory.CodeWriteIn(4, Encoder.EncodeI(Opcode.Ldi, 2, 0, 5));  // R2 = 5
branchCpu.Memory.CodeWriteIn(8, Encoder.EncodeB(Opcode.Je, 1, 2, 1));  // перейти на 16
branchCpu.Memory.CodeWriteIn(12, Encoder.EncodeI(Opcode.Ldi, 3, 0, 99)); // пропускается

branchCpu.Memory.CodeWriteIn(16, Encoder.EncodeI(Opcode.Ldi, 4, 0, 1)); // R4 = 1
branchCpu.Memory.CodeWriteIn(20, Encoder.EncodeB(Opcode.Jne, 1, 4, 1)); // перейти на 28
branchCpu.Memory.CodeWriteIn(24, Encoder.EncodeI(Opcode.Ldi, 3, 0, 88)); // пропускается

branchCpu.Memory.CodeWriteIn(28, Encoder.EncodeI(Opcode.Ldi, 5, 0, -1)); // R5 = -1
branchCpu.Memory.CodeWriteIn(32, Encoder.EncodeB(Opcode.Jlt, 5, 4, 1));  // -1 < 1, перейти на 40
branchCpu.Memory.CodeWriteIn(36, Encoder.EncodeI(Opcode.Ldi, 3, 0, 77));  // пропускается

branchCpu.Memory.CodeWriteIn(40, Encoder.EncodeI(Opcode.Ldi, 6, 0, 8));  // R6 = 8
branchCpu.Memory.CodeWriteIn(44, Encoder.EncodeB(Opcode.Jgt, 6, 1, 1)); // 8 > 5, перейти на 52
branchCpu.Memory.CodeWriteIn(48, Encoder.EncodeI(Opcode.Ldi, 3, 0, 66)); // пропускается

branchCpu.Memory.CodeWriteIn(52, Encoder.EncodeJ(Opcode.Jmp, 1));        // перейти на 60
branchCpu.Memory.CodeWriteIn(56, Encoder.EncodeI(Opcode.Ldi, 3, 0, 55)); // пропускается
branchCpu.Memory.CodeWriteIn(60, Encoder.EncodeSimple(Opcode.Halt));

while (branchCpu.State == VmState.Running)
{
	branchCpu.Step();
}

Check("Условные переходы и JMP пропустили команды", branchCpu.Registers[3], 0);
Check("Переходы дошли до HALT", (ulong)branchCpu.State, (ulong)VmState.Halted);

// Проверяем CALL и RET.
// CALL из адреса 4 переходит на 16; RET возвращает на адрес 8.
Cpu callCpu = new Cpu();

callCpu.Memory.CodeWriteIn(0, Encoder.EncodeI(Opcode.Ldi, 1, 0, 7));    // R1 = 7
callCpu.Memory.CodeWriteIn(4, Encoder.EncodeJ(Opcode.Call, 2));         // вызов адреса 16
callCpu.Memory.CodeWriteIn(8, Encoder.EncodeSimple(Opcode.Halt));       // адрес возврата
callCpu.Memory.CodeWriteIn(12, Encoder.EncodeSimple(Opcode.Nop));       // не должен выполниться
callCpu.Memory.CodeWriteIn(16, Encoder.EncodeR(Opcode.Add, 2, 1, 1));  // R2 = R1 + R1
callCpu.Memory.CodeWriteIn(20, Encoder.EncodeSimple(Opcode.Ret));       // возврат на адрес 8

while (callCpu.State == VmState.Running)
{
	callCpu.Step();
}

Check("CALL / RET", callCpu.Registers[2], 14);
Check("CALL / RET дошли до HALT", (ulong)callCpu.State, (ulong)VmState.Halted);

// Проверяем HCF отдельно, потому что он должен вызвать CpuException.
Cpu hcfCpu = new Cpu();
hcfCpu.Memory.CodeWriteIn(0, Encoder.EncodeSimple(Opcode.Hcf));

try
{
	hcfCpu.Step();
	Console.WriteLine("FAIL: HCF не вызвал ошибку");
}
catch (CpuException error)
{
	Check("HCF перевёл CPU в Panic", (ulong)hcfCpu.State, (ulong)VmState.Panic);
	Check("HCF выдал нужную ошибку", (ulong)error.Kind, (ulong)CpuError.HaltAndCatchFire);
}

Console.WriteLine("\nПроверки завершены.");

static void Check(string name, ulong actual, ulong expected)
{
	if (actual != expected)
		throw new Exception($"{name}: ожидалось {expected}, получено {actual}");

	Console.WriteLine($"PASS: {name} = {actual}");
}
*/

/*Cpu cpu = new Cpu();
cpu.Init();
misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();

uint[] program = assembler.AssembleFile(
	@"C:\Desktop\misc64.demo\tests\sum.asm");

for (int i = 0; i < program.Length; i++) cpu.Memory.CodeWriteIn(i * 4, program[i]);
while (cpu.State == VmState.Running) cpu.Step();

Console.WriteLine($"R2 = {cpu.Registers[2]}");
Console.WriteLine($"State = {cpu.State}, PC = {cpu.PC}");*/








Cpu opsCpu = RunProgram(@"..\..\..\tests\ops.asm");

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

Cpu branchesCpu = RunProgram(@"..\..\..\tests\branches.asm");
Check("Переходы пропустили команды", branchesCpu.Registers[3], 0);
Check("Условные переходы и JMP дошли до HALT",
	(ulong)branchesCpu.State,
	(ulong)VmState.Halted);

Cpu callCpu = RunProgram(@"..\..\..\tests\call.asm");
Check("CALL / RET", callCpu.Registers[2], 14);
Check("CALL / RET дошли до HALT",
	(ulong)callCpu.State,
	(ulong)VmState.Halted);

// HCF проверяем отдельно: эта команда должна выбросить CpuException.
Cpu hcfCpu = LoadProgram(@"..\..\..\tests\hcf.asm");

try
{
	hcfCpu.Step();
	Console.WriteLine("FAIL: HCF не остановил CPU");
}
catch (CpuException error)
{
	Check("HCF перевёл CPU в Panic",
		(ulong)hcfCpu.State,
		(ulong)VmState.Panic);

	Check("HCF вернул нужную ошибку",
		(ulong)error.Kind,
		(ulong)CpuError.HaltAndCatchFire);
}

// Проверяем, что ассемблер сообщает об ошибках в исходном тексте.
CheckFormatError("Неизвестная команда", @"..\..\..\tests\unknown-command.asm");
CheckFormatError("Неверное количество аргументов", @"..\..\..\tests\wrong-arguments.asm");
CheckFormatError("Неизвестная метка", @"..\..\..\tests\unknown-label.asm");
CheckRangeError("Immediate вне диапазона", @"..\..\..\tests\immediate-out-of-range.asm");
Console.WriteLine("\nВсе проверки завершены.");

static void CheckFormatError(string name, string fileName)
{
	try
	{
		misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
		assembler.AssembleFile(fileName);
		throw new Exception($"{name}: ожидалась ошибка формата, но её не было.");
	}
	catch (FormatException)
	{
		Console.WriteLine($"PASS: {name}");
	}
}

static void CheckRangeError(string name, string fileName)
{
	try
	{
		misc64.Assembler.Assembler assembler = new misc64.Assembler.Assembler();
		assembler.AssembleFile(fileName);
		throw new Exception($"{name}: ожидалась ошибка диапазона, но её не было.");
	}
	catch (ArgumentOutOfRangeException)
	{
		Console.WriteLine($"PASS: {name}");
	}
}
static Cpu RunProgram(string fileName)
{
	Cpu cpu = LoadProgram(fileName);

	while (cpu.State == VmState.Running)
		cpu.Step();

	return cpu;
}

static Cpu LoadProgram(string fileName)
{
	Cpu cpu = new Cpu();
	cpu.Init();

	misc64.Assembler.Assembler assembler =
		new misc64.Assembler.Assembler();

	uint[] machineCode = assembler.AssembleFile(fileName);

	for (int i = 0; i < machineCode.Length; i++)
		cpu.Memory.CodeWriteIn(i * 4, machineCode[i]);

	return cpu;
}

static void Check(string name, ulong actual, ulong expected)
{
	if (actual != expected)
		throw new Exception($"{name}: ожидалось {expected}, получено {actual}");

	Console.WriteLine($"PASS: {name} = {actual}");
}
