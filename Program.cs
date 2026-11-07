using VmProject.Core;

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
/*uint borderWord = Encoder.EncodeI(Opcode.Ldi, rd: 0, rs1: 0, immediate: -8195);
DecodedInstruction border = Decoder.Decode(borderWord);

Console.WriteLine("\n=== Ldi ===");
Console.WriteLine($"Word: 0x{borderWord:X8}");
Console.WriteLine($"Opcode: {border.Opcode}");
Console.WriteLine($"Offset: {border.Immediate}");
*/

// memoryInstance: проверка записи в память
Memory memoryInstance = new Memory(); 
memoryInstance.WriteIn(address: 1, value:1);
Console.WriteLine("\n=== Memory ===");
Console.WriteLine($"Memory In:  Address:1; Value:1");
Console.WriteLine($"Memory Out: Address:1; Value:{memoryInstance.ReadOut(address: 1)}");




