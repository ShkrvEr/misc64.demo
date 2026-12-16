; При R1 = 5 программа перемножает 5 × 4 × 3 × 2 × 1. Результат 120 остаётся в R2 и записывается в Data по адресу 0. При R1 = 0 результат будет 1.

LDI R0, 0
LDI R1, 5	; Число для вычисления факториала
LDI R2, 1	; Произведение
LDI R3, 1

FACT_LOOP:
	JE R1, R0, FACT_DONE
	MUL R2, R2, R1
	SUB R1, R1, R3
	JMP FACT_LOOP

FACT_DONE:
	STORE R2, R0, 0
	HALT