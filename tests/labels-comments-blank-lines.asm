; comment must not use an instruction address

JMP TARGET ; jump over the next instruction
LDI R1, 77
TARGET:
LDI R1, 1
HALT
