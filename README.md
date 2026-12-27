# WiNGaT

Компактный архиватор для Windows на C# (.NET 8, WinForms).

## Возможности
- Упаковка и распаковка ZIP
- Шифрование паролем (ZipCrypto через SharpZipLib)
- Выбор степени сжатия (None / Fast / Optimal / Maximum)
- Тёмная тема
- Генератор паролей (криптостойкий, `RandomNumberGenerator`)
- Отмена операции, прогресс-бар

## Системные требования
- Windows 10/11 x64
- .NET не требуется (self-contained single-file `.exe`)

## Скачать
Смотри [Releases](../../releases) — там лежит `WiNGaT.exe`.

## Сборка из исходников
```bash
dotnet publish src/WiNGaT/WiNGaT.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
