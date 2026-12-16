; При R1 = 10 программа записывает в Data числа от F(0) до F(10) по адресам 0, 8, 16, …, 80. После HALT в R2 будет 55.

LDI R0, 0
LDI R1, 10	; Номер последнего числа
LDI R2, 0	; Текущее число
LDI R3, 1	; Следующее число
LDI R4, 1
LDI R6, 0	; Адрес записи в Data
LDI R7, 8	; Размер одного числа в байтах

FIB_LOOP:
	STORE R2, R6, 0
	JE R1, R0, FIB_DONE

	; Сдвигаем пару чисел на один шаг
	ADD R5, R2, R3
	MOV R2, R3
	MOV R3, R5

	SUB R1, R1, R4
	ADD R6, R6, R7
	JMP FIB_LOOP

FIB_DONE:
	HALT