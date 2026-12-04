# Управление кредитными картами (WPF + SQL Server)

Курсовой проект: WPF-приложение на C# (.NET 8) с подключением к SQL Server через ADO.NET.
Внутри — учёт карт, добавление/изменение/удаление, поиск, пополнение и списание с автоматическим
пересчётом баланса и историей операций.

## Что где лежит

```
CreditCardsApp/
├── CreditCardsApp.sln          ← открывать в Visual Studio
├── CreditCardsApp.csproj
├── App.xaml                    ← цвета, шрифты, стили кнопок/таблиц/вкладок
├── App.xaml.cs
├── MainWindow.xaml             ← внешний вид главного окна
├── MainWindow.xaml.cs          ← логика окна (кнопки, проверки)
├── Models/
│   ├── Card.cs                 ← модель карты
│   └── Operation.cs            ← модель операции
├── Data/
│   └── Db.cs                   ← СТРОКА ПОДКЛЮЧЕНИЯ и все SQL-запросы
├── Database/
│   └── setup.sql               ← скрипт создания базы и таблиц
└── README.md
```

## Требования

- Visual Studio 2022/2026 с workload «Разработка классических приложений .NET»;
- SQL Server (любой: Express, Developer, сервер колледжа);
- SQL Server Management Studio (SSMS) — только чтобы один раз выполнить скрипт.

## Шаг 1. Создать базу в SSMS

1. Откройте SSMS и подключитесь к своему серверу.
2. `File → Open → File...` → выберите `Database/setup.sql`.
3. Нажмите `Execute` (F5).

Скрипт создаст базу `CreditCardsDb`, таблицы `Cards` и `Operations` и добавит 4 тестовые карты.

> Важно: SSMS — это только инструмент для работы с базой. Приложение подключается к базе
> само, из кода, через строку подключения. В SSMS ничего «привязывать» не нужно.

## Шаг 2. Указать строку подключения

Откройте `Data/Db.cs` и найдите строку:

```csharp
public const string ConnectionString =
    @"Server=.\SQLEXPRESS;Database=CreditCardsDb;Trusted_Connection=True;TrustServerCertificate=True;";
```

Замените `Server=.\SQLEXPRESS` на имя вашего сервера — ровно такое, как в окне входа в SSMS
(поле «Имя сервера»). Примеры:

```csharp
// локальный SQL Server Express
@"Server=.\SQLEXPRESS;Database=CreditCardsDb;Trusted_Connection=True;TrustServerCertificate=True;"

// локальный обычный SQL Server
@"Server=localhost;Database=CreditCardsDb;Trusted_Connection=True;TrustServerCertificate=True;"

// удалённый сервер, вход по логину и паролю (SQL Server Authentication)
@"Server=192.168.1.10,1433;Database=CreditCardsDb;User Id=sa;Password=ВашПароль;TrustServerCertificate=True;"
```

Имя сервера можно узнать в SSMS запросом:

```sql
SELECT @@SERVERNAME;
```

## Шаг 3. Запустить приложение

1. Откройте `CreditCardsApp.sln` в Visual Studio.
2. Дождитесь восстановления NuGet-пакетов (нужен пакет `Microsoft.Data.SqlClient`).
3. Нажмите `F5`.

Если всё настроено верно, в правом верхнем углу появится зелёная точка и надпись
«База данных: CreditCardsDb», а в таблице — тестовые карты.

## Как это работает

- `MainWindow.xaml` — интерфейс: две вкладки («Карты» и «Операции»), таблицы, форма.
- `MainWindow.xaml.cs` — обработчики кнопок: проверка введённых данных, вызов методов `Db`.
- `Data/Db.cs` — открывает `SqlConnection`, выполняет параметризованные запросы
  (`SELECT`, `INSERT`, `UPDATE`, `DELETE`) и возвращает готовые объекты `Card`/`Operation`.
- `Database/setup.sql` — структура базы: таблицы, ключи, ограничения, тестовые данные.

Операция «Списание» выполняется в транзакции: сначала проверяется баланс и статус карты,
потом одновременно обновляется баланс и добавляется запись в историю. Если денег не хватает
или карта заблокирована — изменения отменяются, пользователь видит сообщение.

## Частые ошибки

| Ошибка | Что делать |
|---|---|
| `A network-related or instance-specific error...` | Неверное имя сервера в строке подключения или SQL Server не запущен. Проверьте имя из SSMS и службу `SQL Server (MSSQLSERVER/SQLEXPRESS)`. |
| `Login failed for user ...` | В SSMS вы входите по логину/паролю, а в приложении стоит `Trusted_Connection=True`. Замените на `User Id=...;Password=...`. |
| `Cannot open database "CreditCardsDb"` | Не выполнен `Database/setup.sql` (или выполнен на другом сервере). |
| `The certificate chain was issued by an authority that is not trusted` | Оставьте `TrustServerCertificate=True` в строке подключения. |
| `Invalid object name 'dbo.Cards'` | Скрипт выполнен не в той базе. Убедитесь, что в SSMS выбрана `CreditCardsDb`. |
