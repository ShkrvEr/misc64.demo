# misc64

Учебная 64-битная регистровая виртуальная машина с собственным ассемблером.

## Быстрый запуск

```powershell
dotnet build
dotnet run
dotnet run -- --run .\tests\sum.asm
dotnet run -- --tape-pack .\tests\sum.asm .\sum-demo.m64t
dotnet run -- --tape-run .\sum-demo.m64t
dotnet run -- --tape-run .\tests\storage-demo.m64t
```

`dotnet run` запускает встроенные проверки CPU, ассемблера и ленты. Режим `--run` загружает указанный asm-файл и выполняет его пошагово: Enter — следующий шаг, Q — выйти.

Панели состояния запускаются в отдельных терминалах после старта VM:

```powershell
dotnet run --no-build -- --watch registers
dotnet run --no-build -- --watch code
dotnet run --no-build -- --watch data
dotnet run --no-build -- --watch history
```

## Структура

- `Core/` — ISA, память, кодировщик, декодер и CPU
- `Assembler/` — двухпроходный ассемблер
- `Loader/` — формат M64P и файловая модель ленты M64T
- `Io/` — заготовки периферии и экран паники
- `tests/` — примеры asm и файлы для проверок ошибок
- `SPECIFICATION.md` — подробное описание текущей VM
- `doc/` — отдельные инструкции по архитектуре, ассемблеру, сборке и устройствам

Образ M64P можно упаковать в виртуальную ленту M64T через `--tape-pack`, а затем выполнить через `--tape-run`. После `HALT` можно выгрузить Code и выбранный диапазон Data на другую ленту.
