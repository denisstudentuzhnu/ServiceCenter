using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ServiceCenter
{
    internal class Program
    {
        // Місткість сховища: скільки комірок виділено. Це число не змінюється
        const int Capacity = 100;

        // Ширина таблиці заявок у символах (сума ширин стовпців у PrintTableHeader)
        const int TableWidth = 103;

        // Скільки символів поле МОЖНА ввести (ліміт введення) і скільки з них показує таблиця (ширина стовпця).
        // Довше за стовпець — обрізається в Fit із «…», у сховищі значення лишається повним
        const int ClientMax = 40;
        const int ModelMax = 30;
        const int FaultMax = 60;
        // Вид текстового поля — від нього залежить, які символи дозволені
        const int NameField = 1;    // ПІБ клієнта, назва статусу
        const int ModelField = 2;   // модель ноутбука
        const int FaultField = 3;   // опис несправності
        const int LoginField = 4;   // логін користувача

        const int ClientWidth = 22;
        const int ModelWidth = 16;
        const int FaultWidth = 20;

        // Паралельні масиви: одна заявка лежить під одним індексом у всіх сімох
        static int[] ids = new int[Capacity];              // номер заявки
        static string[] clients = new string[Capacity];    // ПІБ клієнта
        static string[] models = new string[Capacity];     // модель ноутбука
        static string[] faults = new string[Capacity];     // опис несправності
        static DateTime[] accepted = new DateTime[Capacity]; // дата прийому
        static double[] costs = new double[Capacity];      // вартість ремонту
        static int[] statuses = new int[Capacity];         // код статусу (1-4)

        static int count = 0;   // скільки комірок зайнято
        static int nextId = 1;  // який номер отримає наступна заявка

        // Довідник статусів — друга сутність. Будується так само, як і головна, тільки менший
        const int CatCapacity = 20;
        const int CatNameMax = 16;   // довша назва розтягнула б стовпець таблиці

        static int[] catIds = new int[CatCapacity];          // код позиції
        static string[] catNames = new string[CatCapacity];  // назва статусу
        static bool[] catActive = new bool[CatCapacity];     // чи можна обирати для нових заявок

        static int catCount = 0;
        static int nextCatId = 1;

        // Третя сутність — користувач. Масиви й лічильник — як у довідника.
        // Пароль не зберігається: у hashes лежить лише число, пораховане з нього
        const int UserCapacity = 20;
        const int LoginMax = 20;
        const int PasswordMin = 4;
        const string RoleUser = "користувач";
        const string RoleAdmin = "адміністратор";

        // Перший адміністратор, якого програма створює сама, коли сховище користувачів порожнє
        const string FirstAdminLogin = "admin";
        const string FirstAdminPassword = "admin1234";

        static int[] userIds = new int[UserCapacity];          // код користувача
        static string[] logins = new string[UserCapacity];     // логін
        static int[] hashes = new int[UserCapacity];           // відбиток пароля
        static string[] fullNames = new string[UserCapacity];  // прізвище та ім'я
        static string[] roles = new string[UserCapacity];      // роль
        static bool[] userActive = new bool[UserCapacity];     // чи може користувач входити

        static int userCount = 0;
        static int nextUserId = 1;

        // Файли даних: по одному на сутність. Лежать у папці програми (зазвичай bin\Debug\net8.0), а не поруч із кодом
        const string RecordsFile = "records.txt";
        const string CategoriesFile = "categories.txt";
        const string UsersFile = "users.txt";

        // CSV для обміну з Excel та іншими програмами. Роздільник винесено в константу, а не розсипано по коду:
        // українські Excel і LibreOffice інколи чекають «;», і тоді міняється лише ця константа.
        // Роздільник має бути одним символом: розбір рядка порівнює саме з першим символом
        const string Separator = ",";
        const string CsvFile = "records.csv";

        // Індекс користувача, що увійшов, у масивах користувачів; -1 — ніхто не увійшов
        static int currentUser = -1;

        // Ознака «є незбережені зміни»: її ставлять усі методи, що правлять дані, а скидає збереження або завантаження
        static bool unsaved = false;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            PrintDataPaths();
            LoadAll();
            EnsureAdmin();
            bool running = true;

            while (running)
            {
                // До входу не доступна жодна дія меню: спершу стартове меню входу й реєстрації
                if (currentUser == -1)
                {
                    running = AuthMenu();
                }
                else
                {
                    RunMenuStep();
                }
            }

            if (unsaved)
            {
                AskSaveOnExit();
            }

            Console.WriteLine("До побачення.");
        }

        // При виході, якщо після останнього збереження щось змінювалося, питаємо, чи зберегти
        static void AskSaveOnExit()
        {
            Console.Write("Є незбережені зміни. Зберегти перед виходом? (так/ні): ");
            string? answer = Console.ReadLine();

            if (answer != null && answer.Trim().ToLower() == "так")
            {
                if (!SaveAll())
                {
                    Console.WriteLine("Не всі файли збережено: зміни можуть бути втрачені.");
                }
            }
            else
            {
                Console.WriteLine("Зміни не збережено.");
            }
        }

        // Один крок головного меню для користувача, що увійшов
        static void RunMenuStep()
        {
            ShowMenu(count, Capacity);
            string? choice = Console.ReadLine();
            Console.WriteLine();

            // Пункт, якого роль не бачить, не виконується, навіть якщо номер ввели навмання
            if (!IsMenuItemAllowed(choice))
            {
                ShowWrongChoice();
                Pause();
                return;
            }

            switch (choice)
            {
                case "1": PrintRequests(); Pause(); break;
                case "2": AddRequest(); Pause(); break;
                case "3": SearchMenu(); Pause(); break;
                case "4": EditRequest(); Pause(); break;
                case "5": DeleteRequest(); Pause(); break;
                case "6": ShowPivot(); Pause(); break;
                case "7": FillSampleData(); Pause(); break;
                case "8": ShowAbout(); Pause(); break;
                case "9": RunCostTable(); Pause(); break;
                case "10": RunWorkloadTable(); Pause(); break;
                case "11": ShowPassingDemo(); Pause(); break;
                case "12": CategoryMenu(); Console.Clear(); break;
                case "13": ShowSummary(); Pause(); break;
                case "14": ShowCodeExperiment(); Pause(); break;
                case "15": ShowUsers(); Pause(); break;
                case "16": ChangePassword(); Pause(); break;
                case "17": ShowHashDemo(); Pause(); break;
                case "18": SaveAll(); Pause(); break;
                case "19": LoadFromMenu(); Pause(); break;
                case "20": ExportCsv(); Pause(); break;
                case "21": ImportCsv(); Pause(); break;
                case "0": Logout(); Pause(); break;
                default: ShowWrongChoice(); Pause(); break;
            }
        }

        // Пункт меню виводиться лише тоді, коли поточна роль має до нього доступ
        static void MenuLine(string number, string text)
        {
            if (IsMenuItemAllowed(number))
            {
                Console.WriteLine(number + " — " + text);
            }
        }

        static void ShowMenu(int count, int capacity)
        {
            Console.WriteLine("=== Сервісний центр ===");
            Console.WriteLine("Користувач: " + logins[currentUser] + " (" + roles[currentUser] + ")");
            Console.WriteLine("Заявок у сховищі: " + count + " з " + capacity);
            MenuLine("1", "показати всі заявки");
            MenuLine("2", "додати заявку");
            MenuLine("3", "знайти заявки");
            MenuLine("4", "змінити заявку");
            MenuLine("5", "видалити заявку");
            MenuLine("6", "зведена таблиця");
            MenuLine("7", "заповнити тестовими даними");
            MenuLine("8", "довідка про застосунок");
            MenuLine("9", "таблиця вартості ремонту");
            MenuLine("10", "завантаження майстрів за тиждень");
            MenuLine("11", "дослід: значиме і посилальне");
            MenuLine("12", "довідник статусів");
            MenuLine("13", "підсумки за заявками");
            MenuLine("14", "дослід: коди символів і байти");
            MenuLine("15", "користувачі системи");
            MenuLine("16", "змінити пароль");
            MenuLine("17", "дослід: відбитки паролів");
            MenuLine("18", "зберегти дані у файли");
            MenuLine("19", "завантажити дані з файлів");
            MenuLine("20", "експорт заявок у CSV");
            MenuLine("21", "імпорт заявок з CSV");
            Console.WriteLine("0 — вийти з облікового запису");
            Console.Write("Ваш вибір: ");
        }

        static void ShowWrongChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
        }

        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Підганяє значення під рівно width символів: коротке доповнює пробілами, довге обрізає
        // й ставить «…» (один символ). Ширина в форматі {0,-20} — лише мінімум, сама вона довге не обріже.
        // Перевірка Length <= width обов'язкова: Substring із більшою довжиною кидає виняток
        static string Fit(string value, int width)
        {
            if (value.Length <= width)
            {
                return value.PadRight(width);
            }
            return value.Substring(0, width - 1) + "…";   // width - 1 лишає місце для «…»
        }

        static void PrintLine(int width)
        {
            Console.WriteLine(new string('-', width));
        }

        static void ShowAbout()
        {
            Console.WriteLine("Тема: облік заявок на ремонт ноутбуків.");
            Console.WriteLine("Головна сутність: заявка на ремонт.");
            Console.WriteLine("Поля запису (7):");
            Console.WriteLine("  1. Номер заявки      — int (призначає програма)");
            Console.WriteLine("  2. ПІБ клієнта       — string");
            Console.WriteLine("  3. Модель ноутбука   — string");
            Console.WriteLine("  4. Опис несправності — string");
            Console.WriteLine("  5. Дата прийому      — DateTime");
            Console.WriteLine("  6. Вартість ремонту  — double");
            Console.WriteLine("  7. Статус заявки     — int (код позиції з довідника статусів)");
            Console.WriteLine("Підсумкова величина: загальна вартість усіх ремонтів.");
            Console.WriteLine("Друга сутність: довідник статусів (код, назва, чи активний). Позиція не видаляється, а вимикається.");
            Console.WriteLine("Третя сутність: користувач (код, логін, відбиток пароля, прізвище та ім'я, роль, чи активний).");
            Console.WriteLine("Вхід: пароль не зберігається, лише відбиток; роль при реєстрації завжди «користувач»; перший адміністратор створюється сам.");
            Console.WriteLine("Ролі: користувач бачить перегляд, пошук, зведену таблицю й підсумки; адміністратор — усе, і методи змін самі перевіряють роль.");
            Console.WriteLine("Файли: records.txt, categories.txt, users.txt (UTF-8, поля через «;», дата дд.мм.рррр, число з крапкою) у папці програми.");
            Console.WriteLine("Дані завантажуються при запуску; пункт 18 зберігає, 19 завантажує (довідник, користувачі, заявки); при виході питається про незбережені зміни.");
            Console.WriteLine("CSV: пункт 20 вивантажує заявки в records.csv (роздільник «" + Separator + "», заголовок, дата дд.мм.рррр, вартість з крапкою, значення з роздільником у лапках);");
            Console.WriteLine("     пункт 21 (адміністратор) читає CSV: додає до наявних або замінює сховище, звітує про відкинуті рядки.");
            Console.WriteLine("Дії над заявками (CRUD): додати, показати, знайти, змінити, видалити.");
            Console.WriteLine("Пошук: за частиною ПІБ клієнта (без урахування регістру й зайвих пробілів), за діапазоном вартості,");
            Console.WriteLine("       за будь-яким текстовим полем (з указанням поля збігу, режими «будь-де» і «з початку»).");
            Console.WriteLine("Введення: текст нормалізується (Normalize) і перевіряється за змістом; у таблиці довгі значення обрізає Fit.");
            Console.WriteLine("Підсумки: кількість, загальна, найбільша, найменша й середня вартість.");
            Console.WriteLine("Зведена таблиця: статуси × місяці, режими «кількість» і «сума вартості», підсумки по краях.");
        }

        // Єдине місце, де записуються всі сім масивів, щоб індекси не розсинхронізувалися.
        // Місце у сховищі перевіряє той, хто викликає цей метод.
        static void StoreRequest(string client, string model, string fault, DateTime date, double cost, int status)
        {
            ids[count] = nextId;
            clients[count] = client;
            models[count] = model;
            faults[count] = fault;
            accepted[count] = date;
            costs[count] = cost;
            statuses[count] = status;
            count++;   // збільшуємо лише після того, як усе записано
            nextId++;
            unsaved = true;
        }

        // Додає заявку з клавіатури: номер призначає програма, а не користувач
        static void AddRequest()
        {
            if (!RequireAdmin())
            {
                return;
            }

            // Перевірка на заповненість стоїть ДО запитань і запису
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            // Без активних статусів заявку нікуди віднести
            if (CountActiveCategories() == 0)
            {
                Console.WriteLine("У довіднику немає активних статусів. Спершу додайте статус (пункт 12).");
                return;
            }

            // Спершу збираємо всі поля в локальні змінні,
            // щоб при обриві введення не лишився напівзаповнений запис
            string client = ReadText("ПІБ клієнта: ", 2, ClientMax, NameField);
            string model = ReadText("Модель ноутбука: ", 2, ModelMax, ModelField);
            string fault = ReadText("Опис несправності: ", 2, FaultMax, FaultField);
            DateTime date = ReadDate("Дата прийому (дд.мм.рррр): ");
            double cost = ReadDouble("Вартість ремонту, грн: ", 0, 100000);
            int status = ReadActiveCategory("Код статусу зі списку: ");

            StoreRequest(client, model, fault, date, cost, status);
            Console.WriteLine("Додано заявку №" + ids[count - 1] + ".");   // count уже збільшено
        }

        // Текст шапки таблиці заявок
        static string HeaderText()
        {
            return string.Format("{0,4} {1} {2} {3} {4,-11}{5,9} {6}",
                "№", Fit("ПІБ клієнта", ClientWidth), Fit("Модель", ModelWidth), Fit("Несправність", FaultWidth),
                "Дата", "Вартість", "Статус");
        }

        // Текст одного рядка таблиці: заявка з індексом i. Окремий метод, щоб до рядка можна було дописати
        // ще й колонку (як у пошуку за всіма полями)
        static string RowText(int i)
        {
            string date = accepted[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            return string.Format("{0,4} {1} {2} {3} {4,-11}{5,9:F2} {6}",
                ids[i], Fit(clients[i], ClientWidth), Fit(models[i], ModelWidth), Fit(faults[i], FaultWidth),
                date, costs[i], CategoryName(statuses[i]));
        }

        // Шапка таблиці заявок (разом із лінією під нею)
        static void PrintTableHeader()
        {
            Console.WriteLine(HeaderText());
            PrintLine(TableWidth);
        }

        // Один рядок таблиці: заявка з індексом i
        static void PrintRow(int i)
        {
            Console.WriteLine(RowText(i));
        }

        // Виводить усі заявки таблицею. Перебираємо до count, а не до Length
        static void PrintRequests()
        {
            if (count == 0)
            {
                Console.WriteLine("Заявок поки немає.");
                return;
            }

            PrintTableHeader();

            for (int i = 0; i < count; i++)
            {
                PrintRow(i);
            }

            PrintLine(TableWidth);
            Console.WriteLine("Записів: " + count + ".");
            Console.WriteLine("Загальна вартість усіх ремонтів: {0:F2} грн", TotalCost(costs, count));
        }

        // Підсумкова величина теми: сума вартостей перших count заявок.
        // Нічого не виводить; для порожнього сховища повертає 0
        static double TotalCost(double[] values, int count)
        {
            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
            }
            return sum;
        }

        // Заповнює довідник (якщо він порожній) і сховище готовими даними без запитань.
        // Записує через StoreCategory і StoreRequest, тож масиви лишаються узгодженими
        static void FillSampleData()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (catCount == 0)
            {
                string[] sampleCategories = { "Прийнято", "У роботі", "Готово", "Видано", "Чекає запчастин", "Скасовано" };
                for (int i = 0; i < sampleCategories.Length; i++)
                {
                    StoreCategory(sampleCategories[i]);
                }
                Console.WriteLine("Заповнено довідник статусів: " + catCount + ".");
            }

            // Перші шість — як у попередніх роботах, решта розкидана по місяцях, щоб таблиця мала що показувати
            string[] sampleClients =
            {
                "Коваленко О. П.", "Мельник І. А.", "Шевчук А. І.", "Бондар М. С.", "Ткаченко В. І.", "Кравчук О. М.",
                "Гриценко Л. В.", "Петренко Н. Д.", "Лисенко Р. О.", "Мороз С. К.", "Поліщук Д. А.", "Руденко І. В.",
                "Іваненко П. П."
            };
            string[] sampleModels =
            {
                "Lenovo IdeaPad 3", "ASUS VivoBook 15", "HP Pavilion 14", "Acer Aspire 5", "Dell Inspiron 15", "MacBook Air M1",
                "Lenovo ThinkPad", "Acer Nitro 5", "HP ProBook 450", "ASUS TUF F15", "Dell Latitude 14", "MacBook Pro 13",
                "Samsung Book3"
            };
            string[] sampleFaults =
            {
                "Не вмикається", "Заміна матриці", "Перегрів, шум кулера", "Не заряджається", "Заміна SSD", "Залито рідиною",
                "Заміна батареї", "Чистка від пилу", "Не працює Wi-Fi", "Розбито екран", "Заміна клавіатури", "Заміна роз'єму",
                "Не вмикається"
            };
            DateTime[] sampleDates =
            {
                new DateTime(2026, 11, 3), new DateTime(2026, 11, 10), new DateTime(2026, 11, 18),
                new DateTime(2026, 11, 25), new DateTime(2026, 12, 2), new DateTime(2026, 12, 9),
                new DateTime(2026, 1, 14), new DateTime(2026, 2, 20), new DateTime(2026, 3, 11),
                new DateTime(2026, 5, 6), new DateTime(2026, 9, 15), new DateTime(2026, 12, 12),
                new DateTime(2025, 12, 5)
            };
            double[] sampleCosts = { 850, 3200, 650, 1400, 2750.5, 4800, 1900, 500, 700, 3600, 1250, 2100, 1500 };
            int[] sampleStatuses = { 4, 4, 3, 2, 2, 1, 4, 4, 4, 6, 4, 5, 4 };

            int added = 0;
            int skipped = 0;
            for (int i = 0; i < sampleClients.Length; i++)
            {
                if (count == Capacity)
                {
                    Console.WriteLine("Сховище заповнене, решту не додано.");
                    break;
                }

                // Код статусу має існувати в довіднику, інакше заявка лишилася б без назви
                if (CategoryIndex(sampleStatuses[i]) == -1)
                {
                    skipped++;
                    continue;
                }

                StoreRequest(sampleClients[i], sampleModels[i], sampleFaults[i],
                    sampleDates[i], sampleCosts[i], sampleStatuses[i]);
                added++;
            }

            Console.WriteLine("Додано тестових заявок: " + added + ".");
            if (skipped > 0)
            {
                Console.WriteLine("Пропущено заявок з невідомим статусом: " + skipped + ".");
            }
        }

        // ---------- Довідник статусів ----------

        // Підменю довідника: працює, поки користувач не обере «назад»
        static void CategoryMenu()
        {
            if (!RequireAdmin())
            {
                return;
            }

            bool back = false;
            while (!back)
            {
                Console.WriteLine("Довідник статусів (позицій: " + catCount + " з " + CatCapacity + ")");
                Console.WriteLine("1 — показати довідник");
                Console.WriteLine("2 — додати статус");
                Console.WriteLine("3 — вимкнути статус");
                Console.WriteLine("0 — назад");
                int choice = ReadInt("Ваш вибір: ", 0, 3);
                Console.WriteLine();

                switch (choice)
                {
                    case 1: PrintCategories(); break;
                    case 2: AddCategory(); break;
                    case 3: DisableCategory(); break;
                    case 0: back = true; break;
                }

                Console.WriteLine();
            }
        }

        // Єдине місце, де записуються три масиви довідника, щоб індекси не розсинхронізувалися.
        // Місце й унікальність назви перевіряє той, хто викликає цей метод
        static void StoreCategory(string name)
        {
            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;   // збільшуємо лише після того, як усе записано
            nextCatId++;
            unsaved = true;
        }

        // Додає статус: назва не порожня, не довша за CatNameMax і унікальна без урахування регістру
        static void AddCategory()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadText("Назва статусу: ", 2, CatNameMax, NameField);

            for (int i = 0; i < catCount; i++)
            {
                if (string.Equals(catNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий статус уже є: «" + catNames[i] + "».");
                    return;
                }
            }

            StoreCategory(name);
            Console.WriteLine("Додано статус «" + name + "», код " + catIds[catCount - 1] + ".");   // catCount уже збільшено
        }

        // Виводить усі позиції довідника, у тому числі вимкнені
        static void PrintCategories()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            Console.WriteLine("{0,4} {1,-17}{2}", "Код", "Назва", "Стан");
            PrintLine(32);

            for (int i = 0; i < catCount; i++)
            {
                string state = catActive[i] ? "активний" : "вимкнений";
                Console.WriteLine("{0,4} {1,-17}{2}", catIds[i], catNames[i], state);
            }

            PrintLine(32);
            Console.WriteLine("Позицій: " + catCount + ".");
        }

        // Лінійний пошук позиції довідника за кодом. Повертає індекс або -1, якщо такого коду немає
        static int CategoryIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // Вимикає позицію, а не видаляє її: старі заявки посилаються на цей код
        // і мають лишитися з назвою, а нові заявки цей статус уже не отримають
        static void DisableCategory()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній, вимикати нічого.");
                return;
            }

            PrintCategories();
            int id = ReadInt("Код статусу, який вимкнути: ", 1, int.MaxValue);
            int index = CategoryIndex(id);
            if (index == -1)
            {
                Console.WriteLine("Статусу з кодом " + id + " немає.");
                return;
            }

            if (!catActive[index])
            {
                Console.WriteLine("Статус «" + catNames[index] + "» уже вимкнений.");
                return;
            }

            catActive[index] = false;
            unsaved = true;
            Console.WriteLine("Статус «" + catNames[index] + "» вимкнено. Старі заявки його зберігають, нові його не отримають.");
        }

        // Назва статусу за кодом. Для коду, якого немає в довіднику, повертає «(невідома)» замість падіння
        static string CategoryName(int id)
        {
            int index = CategoryIndex(id);
            if (index == -1)
            {
                return "(невідома)";
            }
            return catNames[index];
        }

        // Скільки в довіднику позицій, які ще можна обирати для нових заявок
        static int CountActiveCategories()
        {
            int active = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    active++;
                }
            }
            return active;
        }

        // Показує перелік лише активних позицій
        static void PrintActiveCategories()
        {
            Console.WriteLine("Доступні статуси:");
            if (CountActiveCategories() == 0)
            {
                Console.WriteLine("  (активних немає)");
                return;
            }

            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    Console.WriteLine("  " + catIds[i] + " — " + catNames[i]);
                }
            }
        }

        // Перевіряє введений код: така позиція існує й не вимкнена.
        // При помилці сама виводить повідомлення й повертає false
        static bool IsSelectableCategory(int id)
        {
            int index = CategoryIndex(id);
            if (index == -1)
            {
                Console.WriteLine("Помилка: статусу з кодом " + id + " немає в довіднику.");
                return false;
            }

            if (!catActive[index])
            {
                Console.WriteLine("Помилка: статус «" + catNames[index] + "» вимкнений.");
                return false;
            }

            return true;
        }

        // Показує активні статуси й питає код, поки він не буде правильним
        static int ReadActiveCategory(string prompt)
        {
            PrintActiveCategories();

            while (true)
            {
                int id = ReadInt(prompt, 1, int.MaxValue);
                if (IsSelectableCategory(id))
                {
                    return id;
                }
            }
        }

        // Те саме для зміни запису: порожній Enter лишає поточний статус,
        // навіть якщо його вже вимкнено, бо запис не зобов'язаний його змінювати
        static int ReadCategoryKeep(string label, int current)
        {
            PrintActiveCategories();

            while (true)
            {
                Console.Write(label + " [" + CategoryName(current) + "]: ");
                string? text = Console.ReadLine();

                if (text == null || text.Trim() == "")
                {
                    return current;
                }

                if (!int.TryParse(text, out int id))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    continue;
                }

                if (IsSelectableCategory(id))
                {
                    return id;
                }
            }
        }

        // ---------- Пошук ----------

        // Підменю пошуку: обираємо, за яким полем шукати
        static void SearchMenu()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, шукати ніде.");
                return;
            }

            Console.WriteLine("Пошук заявок");
            Console.WriteLine("1 — за частиною ПІБ клієнта");
            Console.WriteLine("2 — за діапазоном вартості");
            Console.WriteLine("3 — за будь-яким текстовим полем");
            int kind = ReadInt("Що шукаємо: ", 1, 3);
            Console.WriteLine();

            if (kind == 1)
            {
                SearchByClient();
            }
            else if (kind == 2)
            {
                SearchByCostRange();
            }
            else
            {
                SearchAnywhere();
            }
        }

        // Показує підказку й читає рядок; для null (кінець введення) повертає порожній рядок
        static string ReadLineSafe(string prompt)
        {
            Console.Write(prompt);
            string? text = Console.ReadLine();
            if (text == null)
            {
                return "";
            }
            return text;
        }

        // Лінійний пошук за входженням підрядка в ПІБ без урахування регістру й зайвих пробілів.
        // Запит нормалізується так само, як і збережені значення, інакше « Коваль » нічого б не знайшов.
        // Збігів може бути кілька, тому метод нічого не повертає, а виводить усі й їх кількість
        static void SearchByClient()
        {
            string query = Normalize(ReadLineSafe("Частина ПІБ: "));
            Console.WriteLine();

            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати: запит порожній.");
                return;
            }

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                // IndexOf повертає позицію підрядка або -1; OrdinalIgnoreCase не створює копій рядків
                if (clients[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();   // шапка лише перед першим збігом
                    }
                    PrintRow(i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("За запитом «" + query + "» нічого не знайдено.");
                return;
            }

            PrintLine(TableWidth);
            Console.WriteLine("Знайдено записів: " + found + ".");
        }

        // Чи збігається значення із запитом. mode 1 — запит де завгодно в значенні (IndexOf),
        // mode 2 — лише з його початку (StartsWith). Регістр не враховується в обох режимах
        static bool TextMatches(string value, string query, int mode)
        {
            if (mode == 1)
            {
                return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
        }

        // Перелік полів заявки i, де знайшовся запит, через кому. Порожній рядок — збігів немає.
        // Статус шукаємо за назвою з довідника, бо саме її бачить користувач
        static string MatchedFields(int i, string query, int mode)
        {
            string fields = "";

            if (TextMatches(clients[i], query, mode))
            {
                fields = fields + "ПІБ";
            }

            if (TextMatches(models[i], query, mode))
            {
                if (fields.Length > 0)
                {
                    fields = fields + ", ";
                }
                fields = fields + "Модель";
            }

            if (TextMatches(faults[i], query, mode))
            {
                if (fields.Length > 0)
                {
                    fields = fields + ", ";
                }
                fields = fields + "Несправність";
            }

            if (TextMatches(CategoryName(statuses[i]), query, mode))
            {
                if (fields.Length > 0)
                {
                    fields = fields + ", ";
                }
                fields = fields + "Статус";
            }

            return fields;
        }

        // Один запит у всіх текстових полях запису: показує заявки, де знайшлося хоч десь,
        // і поруч — у яких саме полях. Режим: 1 — будь-де в значенні, 2 — лише з початку значення
        static void SearchAnywhere()
        {
            string query = Normalize(ReadLineSafe("Запит: "));
            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати: запит порожній.");
                return;
            }

            Console.WriteLine("Де шукати в значенні");
            Console.WriteLine("1 — будь-де");
            Console.WriteLine("2 — лише з початку");
            int mode = ReadInt("Режим: ", 1, 2);
            Console.WriteLine();

            string modeName = mode == 1 ? "будь-де в значенні" : "з початку значення";
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                string fields = MatchedFields(i, query, mode);
                if (fields.Length == 0)
                {
                    continue;
                }

                if (found == 0)
                {
                    // PadRight(TableWidth): статус у кінці рядка різної довжини, а стовпець збігу має стояти рівно
                    Console.WriteLine(HeaderText().PadRight(TableWidth) + "  Збіг у полі");
                    PrintLine(TableWidth + 14);
                }
                Console.WriteLine(RowText(i).PadRight(TableWidth) + "  " + fields);
                found++;
            }

            if (found == 0)
            {
                Console.WriteLine("За запитом «" + query + "» (" + modeName + ") нічого не знайдено.");
                return;
            }

            PrintLine(TableWidth + 14);
            Console.WriteLine("Знайдено записів: " + found + " (" + modeName + ").");
        }

        // Пошук за діапазоном вартості: обидві межі входять у діапазон
        static void SearchByCostRange()
        {
            double lower = ReadDouble("Вартість від, грн: ", 0, 100000);
            double upper = ReadDouble("Вартість до, грн: ", 0, 100000);
            Console.WriteLine();

            // Без цієї перевірки пошук мовчки нічого б не знайшов
            if (lower > upper)
            {
                Console.WriteLine("Помилка: нижня межа ({0:F2}) більша за верхню ({1:F2}). Пошук не виконано.", lower, upper);
                return;
            }

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (costs[i] >= lower && costs[i] <= upper)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintRow(i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Заявок із вартістю від {0:F2} до {1:F2} грн немає.", lower, upper);
                return;
            }

            PrintLine(TableWidth);
            Console.WriteLine("Знайдено записів: " + found + ".");
        }

        // Лінійний пошук за номером заявки. Повертає індекс або -1, якщо такої заявки немає.
        // Повертаємо саме індекс: за ним можна дістати будь-яке поле з будь-якого масиву
        static int FindIndexById(int[] requestIds, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (requestIds[i] == id)
                {
                    return i;   // знайшли — виходимо одразу
                }
            }
            return -1;   // дійшли до кінця, нічого немає
        }

        // ---------- Зміна запису ----------

        // Змінює заявку за номером. У підказці в квадратних дужках стоїть поточне значення,
        // порожній Enter лишає поле як було. Номер заявки не редагується.
        static void EditRequest()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, змінювати нічого.");
                return;
            }

            int id = ReadInt("Номер заявки: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine("Заявки №" + id + " немає.");
                return;
            }

            Console.WriteLine("Зміна заявки №" + id + ". Порожній Enter лишає поле без змін.");

            // Як і при додаванні, спершу збираємо нові значення в локальні змінні
            string client = ReadTextKeep("ПІБ клієнта", clients[index], 2, ClientMax, NameField);
            string model = ReadTextKeep("Модель ноутбука", models[index], 2, ModelMax, ModelField);
            string fault = ReadTextKeep("Опис несправності", faults[index], 2, FaultMax, FaultField);
            DateTime date = ReadDateKeep("Дата прийому", accepted[index]);
            double cost = ReadDoubleKeep("Вартість ремонту, грн", costs[index], 0, 100000);
            int status = ReadCategoryKeep("Статус", statuses[index]);

            clients[index] = client;
            models[index] = model;
            faults[index] = fault;
            accepted[index] = date;
            costs[index] = cost;
            statuses[index] = status;
            unsaved = true;

            Console.WriteLine();
            Console.WriteLine("Заявку №" + id + " змінено:");
            PrintTableHeader();
            PrintRow(index);
            PrintLine(TableWidth);
        }

        // Текст: порожній ввід повертає поточне значення, інакше — нормалізація й та сама перевірка, що при додаванні
        static string ReadTextKeep(string label, string current, int minLength, int maxLength, int kind)
        {
            while (true)
            {
                Console.Write(label + " [" + current + "]: ");
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    return current;
                }

                string problem = CheckText(text, minLength, maxLength, kind);
                if (problem.Length > 0)
                {
                    Console.WriteLine("Помилка: " + problem);
                    continue;
                }

                return text;
            }
        }

        // Дата: порожній ввід повертає поточну дату
        static DateTime ReadDateKeep(string label, DateTime current)
        {
            while (true)
            {
                Console.Write(label + " [" + current.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + "]: ");
                string? text = Console.ReadLine();

                if (text == null || text.Trim() == "")
                {
                    return current;
                }

                if (IsValidDate(text.Trim(), out DateTime date))
                {
                    return date;
                }
            }
        }

        // Дійсне число: порожній ввід повертає поточне значення
        static double ReadDoubleKeep(string label, double current, double min, double max)
        {
            while (true)
            {
                Console.Write(label + " [" + current.ToString("F2") + "]: ");
                string? text = Console.ReadLine();

                if (text == null || text.Trim() == "")
                {
                    return current;
                }

                if (!TryParseDouble(text, out double value))
                {
                    Console.WriteLine("Помилка: введіть число.");
                    continue;
                }

                if (!(value >= min && value <= max))
                {
                    Console.WriteLine("Помилка: значення має бути від " + min + " до " + max + ".");
                    continue;
                }

                return value;
            }
        }

        // Ціле число: порожній ввід повертає поточне значення
        static int ReadIntKeep(string label, int current, int min, int max)
        {
            while (true)
            {
                Console.Write(label + " [" + current + "]: ");
                string? text = Console.ReadLine();

                if (text == null || text.Trim() == "")
                {
                    return current;
                }

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    continue;
                }

                if (value < min || value > max)
                {
                    Console.WriteLine("Помилка: значення має бути від " + min + " до " + max + ".");
                    continue;
                }

                return value;
            }
        }

        // ---------- Видалення зі зсувом ----------

        // Видаляє заявку за номером. Перевірки йдуть одна за одною, і кожна виходить з методу одразу:
        // порожнє сховище, неіснуючий номер, відмова від підтвердження
        static void DeleteRequest()
        {
            if (!RequireAdmin())
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, видаляти нічого.");
                return;
            }

            int id = ReadInt("Номер заявки: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine("Заявки №" + id + " немає.");
                return;
            }

            Console.Write("Видалити заявку №" + id + " (" + clients[index] + ")? (так/ні): ");
            string? answer = Console.ReadLine();
            if (answer == null || answer.Trim().ToLower() != "так")
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // Усе, що стоїть після видаленого, зсуваємо на одну позицію вліво.
            // Цикл іде до count - 1, бо на останньому витку береться i + 1.
            // Зсуваємо ВСІ сім паралельних масивів в одному циклі
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                clients[i] = clients[i + 1];
                models[i] = models[i + 1];
                faults[i] = faults[i + 1];
                accepted[i] = accepted[i + 1];
                costs[i] = costs[i + 1];
                statuses[i] = statuses[i + 1];
            }
            unsaved = true;
            count--;   // остання комірка тепер поза count і буде перезаписана наступним додаванням

            // nextId не зменшуємо: номер видаленої заявки більше ніколи не повториться
            Console.WriteLine("Заявку №" + id + " видалено. Лишилося записів: " + count + ".");
        }

        // ---------- Зведена таблиця ----------

        // Назви місяців для шапки: індекс 0 — січень
        static string[] monthNames = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер", "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

        // Будує сітку «позиція довідника × місяць». Один метод для обох режимів:
        // mode 1 — у комірці кількість заявок, mode 2 — сума вартості.
        // year — рік прийому, 0 означає «усі роки». Нічого не виводить, тільки рахує й повертає сітку.
        // Сітка double, бо суми вартості дробові; кількості в ній теж лежать як цілі числа
        static double[,] BuildGrid(int mode, int year)
        {
            double[,] grid = new double[catCount, 12];   // новий масив уже заповнений нулями

            for (int k = 0; k < count; k++)
            {
                if (year != 0 && accepted[k].Year != year)
                {
                    continue;   // заявка іншого року в цю таблицю не потрапляє
                }

                int row = CategoryIndex(statuses[k]);   // позиція статусу в довіднику
                int col = accepted[k].Month - 1;        // місяць 1..12 → індекс 0..11

                // Код неіснуючого статусу дав би row = -1 і обвалив би програму
                if (row >= 0)
                {
                    if (mode == 1)
                    {
                        grid[row, col] += 1;
                    }
                    else
                    {
                        grid[row, col] += costs[k];
                    }
                }
            }

            return grid;
        }

        // Контрольна величина за самими записами, повз довідник і сітку:
        // кількість або сума вартості заявок за рік (0 — усі роки).
        // Якщо вона не збігається із загальним підсумком таблиці, якісь заявки не потрапили в сітку
        static double RecordsTotal(int mode, int year)
        {
            double total = 0;

            for (int k = 0; k < count; k++)
            {
                if (year != 0 && accepted[k].Year != year)
                {
                    continue;
                }

                if (mode == 1)
                {
                    total += 1;
                }
                else
                {
                    total += costs[k];
                }
            }

            return total;
        }

        // Виводить сітку з підсумками по краях: стовпець «Разом» праворуч,
        // рядок «Разом» знизу й загальний підсумок у куті, а під нею дві перевірки.
        // У комірках числа округлені до цілих (для сум — до цілих гривень), у перевірках — точні
        static void PrintPivot(double[,] grid, int mode, int year)
        {
            int rows = grid.GetLength(0);   // не grid.Length: це кількість усіх комірок
            int cols = grid.GetLength(1);
            int width = 17 + 7 * cols + 9;

            double[] colTotals = new double[cols];   // накопичується через усю таблицю
            double grandTotal = 0;

            string what = mode == 1 ? "кількість заявок" : "сума вартості, грн (комірки округлено до цілих)";
            string period = year == 0 ? "усі роки" : year + " рік";
            Console.WriteLine("Зведена таблиця «статус × місяць прийому»: " + what + ", " + period);

            Console.Write("{0,-17}", "Статус");
            for (int j = 0; j < cols; j++)
            {
                Console.Write("{0,7}", monthNames[j]);
            }
            Console.WriteLine("{0,9}", "Разом");
            PrintLine(width);

            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0;   // оголошено всередині зовнішнього циклу: свій для кожного рядка
                Console.Write("{0,-17}", catNames[i]);

                for (int j = 0; j < cols; j++)
                {
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                    Console.Write("{0,7:F0}", Math.Round(grid[i, j], MidpointRounding.AwayFromZero));
                }

                Console.WriteLine("{0,9:F0}", Math.Round(rowTotal, MidpointRounding.AwayFromZero));   // після внутрішнього циклу
                grandTotal += rowTotal;
            }

            PrintLine(width);
            Console.Write("{0,-17}", "Разом");
            double colSum = 0;
            for (int j = 0; j < cols; j++)
            {
                colSum += colTotals[j];
                Console.Write("{0,7:F0}", Math.Round(colTotals[j], MidpointRounding.AwayFromZero));
            }
            Console.WriteLine("{0,9:F0}", Math.Round(grandTotal, MidpointRounding.AwayFromZero));

            // Перевірка 1: сума підсумків рядків має дорівнювати сумі підсумків стовпців.
            // Перевірка 2: підсумок таблиці має дорівнювати величині, порахованій прямо за записами.
            // Дробові суми порівнюємо з допуском, а не через ==
            string fmt = mode == 1 ? "F0" : "F2";
            double expected = RecordsTotal(mode, year);

            Console.WriteLine();
            Console.Write("Перевірка 1: сума підсумків рядків = " + grandTotal.ToString(fmt)
                + ", сума підсумків стовпців = " + colSum.ToString(fmt));
            if (Math.Abs(grandTotal - colSum) < 0.005)
            {
                Console.WriteLine(" — збіглися.");
            }
            else
            {
                Console.WriteLine(" — НЕ ЗБІГЛИСЯ, помилка в обході.");
            }

            Console.Write("Перевірка 2: підсумок таблиці = " + grandTotal.ToString(fmt)
                + ", за записами = " + expected.ToString(fmt));
            if (Math.Abs(grandTotal - expected) < 0.005)
            {
                Console.WriteLine(" — збіглися.");
            }
            else
            {
                Console.WriteLine(" — не збіглися: є заявки з невідомим статусом.");
            }
        }

        // Пункт меню 6: перевіряє, чи є з чого будувати, питає режим і рік та показує таблицю
        static void ShowPivot()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній, зведену таблицю будувати нема з чого.");
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Заявок поки немає, зведена таблиця порожня.");
                return;
            }

            Console.WriteLine("Що показувати в комірках");
            Console.WriteLine("1 — кількість заявок");
            Console.WriteLine("2 — сума вартості, грн");
            int mode = ReadInt("Ваш вибір: ", 1, 2);
            int year = ReadInt("Рік прийому (0 — усі роки): ", 0, 2100);
            Console.WriteLine();

            // Місяць без року змішав би різні роки в одному стовпці,
            // тому за потреби таблицю будуємо лише для одного року
            if (RecordsTotal(1, year) == 0)
            {
                Console.WriteLine("За " + year + " рік заявок немає.");
                return;
            }

            double[,] grid = BuildGrid(mode, year);
            PrintPivot(grid, mode, year);
        }

        // ---------- Підсумки ----------

        // Усі підсумки за ОДИН прохід масиву. Кожна величина віддається через out,
        // виводом займається викликальний метод.
        // Номери заявок беруться з масиву requestIds, щоб показати справжній номер, а не позицію.
        // Для порожнього сховища всі результати нульові, до values[0] метод не звертається
        static void CalculateSummary(int[] requestIds, double[] values, int count,
            out int records, out double sum, out double average,
            out double max, out int maxId, out double min, out int minId)
        {
            if (count == 0)
            {
                records = 0;
                sum = 0;
                average = 0;
                max = 0;
                maxId = 0;
                min = 0;
                minId = 0;
                return;
            }

            // Максимум і мінімум починаємо з першого елемента, а не з нуля
            records = 1;
            sum = values[0];
            max = values[0];
            maxId = requestIds[0];
            min = values[0];
            minId = requestIds[0];

            for (int i = 1; i < count; i++)
            {
                records++;
                sum += values[i];

                if (values[i] > max)
                {
                    max = values[i];
                    maxId = requestIds[i];
                }

                if (values[i] < min)
                {
                    min = values[i];
                    minId = requestIds[i];
                }
            }

            average = sum / records;   // records >= 1, ділення на нуль неможливе
        }

        // Викликає підрахунок і виводить результати
        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Даних для підсумків немає: сховище порожнє.");
                return;
            }

            CalculateSummary(ids, costs, count,
                out int records, out double sum, out double average,
                out double max, out int maxId, out double min, out int minId);

            Console.WriteLine("Підсумки за заявками");
            Console.WriteLine("Кількість заявок: " + records);
            Console.WriteLine("Загальна вартість усіх ремонтів: {0:F2} грн", sum);
            Console.WriteLine("Найдорожчий ремонт: {0:F2} грн (заявка №{1})", max, maxId);
            Console.WriteLine("Найдешевший ремонт: {0:F2} грн (заявка №{1})", min, minId);
            Console.WriteLine("Середня вартість ремонту: {0:F2} грн", average);
        }

        // Пробує змінити int-параметр. Це копія, тому в Main нічого не зміниться
        static void IncreaseInt(int price)
        {
            price = price + 100;
        }

        // Змінює елемент масиву. Масив посилальний, тому зміна буде видна ззовні
        static void IncreaseFirstElement(double[] costs)
        {
            costs[0] = costs[0] + 100;
        }

        // Дослід: виводить значення до і після виклику обох методів
        static void ShowPassingDemo()
        {
            if (!RequireAdmin())
            {
                return;
            }

            int diagnostics = 150;
            double[] repairCosts = { 1200, 850, 2300 };

            Console.WriteLine("1) Значиме (int) передається копією");
            Console.WriteLine("До виклику:    diagnostics = " + diagnostics);
            IncreaseInt(diagnostics);
            Console.WriteLine("Після виклику: diagnostics = " + diagnostics);

            Console.WriteLine();
            Console.WriteLine("2) Масив передається посиланням");
            Console.WriteLine("До виклику:    repairCosts[0] = " + repairCosts[0]);
            IncreaseFirstElement(repairCosts);
            Console.WriteLine("Після виклику: repairCosts[0] = " + repairCosts[0]);
        }

        // ---------- Файли даних ----------

        // Повний шлях до файлу даних. Path.Combine сам ставить правильний роздільник.
        // Без цього File.WriteAllText("data.txt", ...) пише у «робочу папку» програми, яку студенти шукають поруч із кодом
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        // Показує, куди підуть дані, щоб файл не доводилося шукати
        static void PrintDataPaths()
        {
            Console.WriteLine("Папка даних: " + AppContext.BaseDirectory);
            Console.WriteLine("  " + PathTo(RecordsFile));
            Console.WriteLine("  " + PathTo(CategoriesFile));
            Console.WriteLine("  " + PathTo(UsersFile));
            Console.WriteLine();
        }

        // Читає всі рядки файлу даних. Повертає null, якщо файлу немає або його не вдалося прочитати:
        // тоді викликальний метод нічого не змінює. Відсутній файл при першому запуску — не помилка
        static string[]? ReadDataLines(string fileName)
        {
            string path = PathTo(fileName);

            if (!File.Exists(path))
            {
                Console.WriteLine("Файл " + fileName + " не знайдено, цю частину даних не змінено.");
                return null;
            }

            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося прочитати " + fileName + ": " + e.Message);
                return null;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine("Немає доступу до " + fileName + ": " + e.Message);
                return null;
            }
        }

        // Записує масив рядків у файл, затираючи попередній вміст. Повертає true, якщо вдалося.
        // Файл може бути відкритий в іншій програмі, а папка — лише для читання: про це кажемо й живемо далі
        static bool WriteDataLines(string fileName, string[] lines, string what)
        {
            try
            {
                File.WriteAllLines(PathTo(fileName), lines, Encoding.UTF8);
                Console.WriteLine("Збережено " + what + ": " + lines.Length + ".");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося зберегти " + fileName + ": " + e.Message);
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine("Немає доступу до " + fileName + ": " + e.Message);
                return false;
            }
        }

        // Один запис — один рядок: номер;ПІБ;модель;несправність;дата;вартість;код статусу.
        // Дата з явним форматом, дробове з InvariantCulture, інакше українська локаль напише «1250,50»,
        // і кома розірве рядок на зайве поле
        static string RecordToLine(int i)
        {
            return ids[i] + ";" + clients[i] + ";" + models[i] + ";" + faults[i] + ";"
                + accepted[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + ";"
                + costs[i].ToString(CultureInfo.InvariantCulture) + ";"
                + statuses[i];
        }

        // Масив lines має розмір count, а не Capacity, інакше у файл потрапила б сотня порожніх рядків
        static bool SaveRecords()
        {
            string[] lines = new string[count];

            for (int i = 0; i < count; i++)
            {
                lines[i] = RecordToLine(i);
            }

            return WriteDataLines(RecordsFile, lines, "заявок");
        }

        // Завантажує заявки. Битий рядок пропускається й рахується, решта читається далі.
        // count = 0 перед циклом: інакше завантаження додало б записи до наявних і подвоїло їх
        static void LoadRecords()
        {
            string[]? lines = ReadDataLines(RecordsFile);
            if (lines == null)
            {
                return;
            }

            count = 0;
            int bad = 0;
            int maxId = 0;
            bool full = false;

            for (int i = 0; i < lines.Length; i++)
            {
                // Останній рядок файлу майже завжди порожній: це не запис і не помилка
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                // У файлі записів більше, ніж уміщає масив
                if (count == Capacity)
                {
                    full = true;
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 7)
                {
                    bad++;   // без цієї перевірки неповний рядок обвалив би програму на parts[6]
                    continue;
                }

                if (!int.TryParse(parts[0], out int id) || id < 1 || FindIndexById(ids, count, id) != -1)
                {
                    bad++;
                    continue;
                }

                string client = Normalize(parts[1]);
                string model = Normalize(parts[2]);
                string fault = Normalize(parts[3]);
                if (CheckText(client, 2, ClientMax, NameField).Length > 0
                    || CheckText(model, 2, ModelMax, ModelField).Length > 0
                    || CheckText(fault, 2, FaultMax, FaultField).Length > 0)
                {
                    bad++;
                    continue;
                }

                if (!DateTime.TryParseExact(parts[4], "dd.MM.yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime date))
                {
                    bad++;
                    continue;
                }

                if (!double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double cost)
                    || !(cost >= 0 && cost <= 100000))
                {
                    bad++;
                    continue;
                }

                // Довідник уже завантажено, тому код статусу є з чим звіряти
                if (!int.TryParse(parts[6], out int status) || CategoryIndex(status) == -1)
                {
                    bad++;
                    continue;
                }

                ids[count] = id;
                clients[count] = client;
                models[count] = model;
                faults[count] = fault;
                accepted[count] = date;
                costs[count] = cost;
                statuses[count] = status;
                count++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            // Наступний номер — після найбільшого завантаженого, щоб номери не повторювалися
            nextId = maxId + 1;

            Console.WriteLine("Завантажено заявок: " + count + ".");
            if (bad > 0)
            {
                Console.WriteLine("Пропущено пошкоджених рядків: " + bad + ".");
            }
            if (full)
            {
                Console.WriteLine("Сховище заповнене, решту рядків файлу не завантажено.");
            }
        }

        // Розбір прапорця «1» / «0» зі стовпця «активний»
        static bool TryParseFlag(string text, out bool value)
        {
            value = false;
            if (text == "1")
            {
                value = true;
                return true;
            }
            return text == "0";
        }

        // Довідник: код;назва;активний (1 або 0)
        static bool SaveCategories()
        {
            string[] lines = new string[catCount];

            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + (catActive[i] ? "1" : "0");
            }

            return WriteDataLines(CategoriesFile, lines, "позицій довідника");
        }

        static void LoadCategories()
        {
            string[]? lines = ReadDataLines(CategoriesFile);
            if (lines == null)
            {
                return;
            }

            catCount = 0;
            int bad = 0;
            int maxId = 0;
            bool full = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                if (catCount == CatCapacity)
                {
                    full = true;
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3)
                {
                    bad++;
                    continue;
                }

                if (!int.TryParse(parts[0], out int id) || id < 1 || CategoryIndex(id) != -1)
                {
                    bad++;
                    continue;
                }

                string name = Normalize(parts[1]);
                if (CheckText(name, 2, CatNameMax, NameField).Length > 0)
                {
                    bad++;
                    continue;
                }

                if (!TryParseFlag(parts[2], out bool active))
                {
                    bad++;
                    continue;
                }

                catIds[catCount] = id;
                catNames[catCount] = name;
                catActive[catCount] = active;
                catCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextCatId = maxId + 1;

            Console.WriteLine("Завантажено позицій довідника: " + catCount + ".");
            if (bad > 0)
            {
                Console.WriteLine("Пропущено пошкоджених рядків довідника: " + bad + ".");
            }
            if (full)
            {
                Console.WriteLine("Довідник заповнений, решту рядків файлу не завантажено.");
            }
        }

        // Користувачі: код;логін;відбиток;прізвище та ім'я;роль;активний (1 або 0).
        // Лише відбиток пароля, самого пароля у файлі немає
        static bool SaveUsers()
        {
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i].ToString(CultureInfo.InvariantCulture) + ";"
                    + fullNames[i] + ";" + roles[i] + ";" + (userActive[i] ? "1" : "0");
            }

            return WriteDataLines(UsersFile, lines, "користувачів");
        }

        // Індекс користувача за логіном без урахування регістру або -1
        static int FindUserByLogin(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        static void LoadUsers()
        {
            string[]? lines = ReadDataLines(UsersFile);
            if (lines == null)
            {
                return;
            }

            userCount = 0;
            int bad = 0;
            int maxId = 0;
            bool full = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                if (userCount == UserCapacity)
                {
                    full = true;
                    break;
                }

                string[] parts = lines[i].Split(';');
                if (parts.Length != 6)
                {
                    bad++;
                    continue;
                }

                if (!int.TryParse(parts[0], out int id) || id < 1)
                {
                    bad++;
                    continue;
                }

                string login = Normalize(parts[1]);
                string fullName = Normalize(parts[3]);
                if (CheckText(login, 3, LoginMax, LoginField).Length > 0
                    || CheckText(fullName, 2, ClientMax, NameField).Length > 0
                    || FindUserByLogin(login) != -1)
                {
                    bad++;
                    continue;
                }

                if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hash))
                {
                    bad++;
                    continue;
                }

                // Роль — лише одна з двох відомих: вписана у файл вручну «бог» не пройде
                string role = parts[4].Trim();
                if (role != RoleUser && role != RoleAdmin)
                {
                    bad++;
                    continue;
                }

                if (!TryParseFlag(parts[5], out bool active))
                {
                    bad++;
                    continue;
                }

                userIds[userCount] = id;
                logins[userCount] = login;
                hashes[userCount] = hash;
                fullNames[userCount] = fullName;
                roles[userCount] = role;
                userActive[userCount] = active;
                userCount++;

                if (id > maxId)
                {
                    maxId = id;
                }
            }

            nextUserId = maxId + 1;

            Console.WriteLine("Завантажено користувачів: " + userCount + ".");
            if (bad > 0)
            {
                Console.WriteLine("Пропущено пошкоджених рядків користувачів: " + bad + ".");
            }
            if (full)
            {
                Console.WriteLine("Сховище користувачів заповнене, решту рядків файлу не завантажено.");
            }
        }

        // Зберігає всі три сутності. Усі три спроби роблять навіть тоді, коли одна не вдалася
        static bool SaveAll()
        {
            bool ok = SaveCategories();
            ok = SaveUsers() && ok;
            ok = SaveRecords() && ok;

            // Ознаку скидаємо лише тоді, коли записалися всі три файли
            if (ok)
            {
                unsaved = false;
            }
            return ok;
        }

        // Завантажує всі три сутності в порядку залежностей: довідник, потім користувачі, потім заявки.
        // Заявки посилаються на коди статусів, тож без довідника їх не було б з чим звіряти.
        // Після завантаження користувачів індекс того, хто увійшов, міг змінитися, тому шукаємо його за логіном
        static void LoadAll()
        {
            string who = currentUser == -1 ? "" : logins[currentUser];

            LoadCategories();
            LoadUsers();
            LoadRecords();
            unsaved = false;   // у пам'яті те саме, що у файлах
            EnsureAdmin();   // якщо у файлі користувачів не лишилося жодного, адміністратора буде створено знову

            if (currentUser != -1)
            {
                currentUser = FindUserByLogin(who);
                if (currentUser == -1)
                {
                    Console.WriteLine("Вашого облікового запису у файлі немає: виконано вихід.");
                }
            }
        }

        // ---------- Обмін даними: CSV ----------

        // Значення для CSV: якщо всередині є роздільник, лапки або перенесення рядка, його беруть у лапки.
        // Порядок важливий: спершу подвоюємо наявні лапки, і лише потім огортаємо все в лапки.
        // Навпаки — подвоїлися б і ті лапки, що ми щойно додали навколо значення
        static string Escape(string? value)
        {
            if (value == null)
            {
                return "";
            }

            bool needQuotes = value.Contains(Separator)
                || value.Contains("\"")
                || value.Contains("\n")
                || value.Contains("\r");

            if (!needQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // Перший рядок файлу: назви стовпців, за якими Excel підписує колонки
        static string CsvHeader()
        {
            return string.Join(Separator,
                "Номер", "Клієнт", "Модель", "Несправність", "Дата", "Вартість", "Статус");
        }

        // Один запис — один рядок. Текстові поля проходять через Escape; число й дата — у явних форматах.
        // Дата — "dd.MM.yyyy", вартість — "F2" з InvariantCulture: українська локаль написала б «1850,00»,
        // а кома при комі-роздільнику розірвала б рядок на зайве поле
        static string CsvLine(int i)
        {
            return string.Join(Separator,
                ids[i].ToString(CultureInfo.InvariantCulture),
                Escape(clients[i]),
                Escape(models[i]),
                Escape(faults[i]),
                accepted[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                costs[i].ToString("F2", CultureInfo.InvariantCulture),
                statuses[i].ToString(CultureInfo.InvariantCulture));
        }

        // Питає, куди писати або звідки читати. Порожній ввід — records.csv у папці програми;
        // ім'я без папки теж шукаємо в папці програми; повний шлях беремо як є.
        // Лапки по краях прибираємо: Windows додає їх, коли шлях копіюють як шлях
        static string ReadCsvPath(string prompt)
        {
            Console.Write(prompt);
            string text = (Console.ReadLine() ?? "").Trim().Trim('"');

            if (text.Length == 0)
            {
                return PathTo(CsvFile);
            }

            if (Path.IsPathRooted(text))
            {
                return text;
            }

            return PathTo(text);
        }

        // Пункт меню 20: вивантажує всі заявки у CSV-файл (за замовчуванням records.csv поруч з іншими файлами даних)
        static void ExportCsv()
        {
            string path = ReadCsvPath("Файл для експорту (Enter — " + CsvFile + " у папці програми): ");

            // count + 1: один рядок під заголовок
            string[] lines = new string[count + 1];
            lines[0] = CsvHeader();

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = CsvLine(i);
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);   // UTF-8 з BOM: так Excel не зіпсує кирилицю
                Console.WriteLine("Вивантажено записів: " + count);
                Console.WriteLine("Файл: " + path);
            }
            // Кожна ситуація має свою гілку й своє зрозуміле повідомлення. Порядок важливий:
            // DirectoryNotFoundException успадковує IOException, тому конкретна гілка стоїть ПЕРЕД загальною
            // (інакше компілятор не пропустить: загальна перехопила б усе). catch (Exception) немає навмисно
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папки не існує: " + Path.GetDirectoryName(path));
                Console.WriteLine("Створіть її або вкажіть інший шлях.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис: " + path);
                Console.WriteLine("Файл лише для читання, або шлях вказує на папку, або папка захищена від запису.");
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося записати файл: " + e.Message);
                Console.WriteLine("Найімовірніше, він відкритий в Excel або іншій програмі. Закрийте його й повторіть.");
            }
            catch (ArgumentException)
            {
                Console.WriteLine("Недопустимий шлях: " + path);
            }
            catch (NotSupportedException)
            {
                Console.WriteLine("Недопустимий формат шляху: " + path);
            }
        }

        // Скільки полів у рядку заявки: номер, клієнт, модель, несправність, дата, вартість, статус
        const int CsvFields = 7;
        // Розмір буфера розбору рядка: поля понад це число лише рахуються, у масив не пишуться
        const int CsvBuffer = 16;
        // Скільки відкинутих рядків запам'ятовуємо для звіту (решта лише рахується)
        const int RejectMax = 100;

        // Розбиває рядок CSV на поля з урахуванням лапок: роздільник усередині лапок — частина значення,
        // а подвоєні лапки всередині дають одну лапку. Повертає кількість полів або -1, якщо лапки не закрито.
        // Звичайний Split(',') тут не годиться: «"Перегрів, шум кулера"» він розірвав би надвоє.
        // Поля пишуться в fields, але не далі за його розмір; рахуються всі, тож довгий рядок не вийде за межі масиву
        static int SplitCsvLine(string line, string[] fields)
        {
            int found = 0;
            string current = "";
            bool inQuotes = false;
            bool fieldStart = true;   // лапка відкриває значення лише на його початку: у «15" екран» вона звичайний символ

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current += '"';   // дві лапки підряд — одна лапка у значенні
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current += c;
                    }
                }
                else if (c == '"' && fieldStart)
                {
                    inQuotes = true;
                    fieldStart = false;
                }
                else if (c == Separator[0])
                {
                    if (found < fields.Length)
                    {
                        fields[found] = current;
                    }
                    found++;
                    current = "";
                    fieldStart = true;
                }
                else
                {
                    current += c;
                    fieldStart = false;
                }
            }

            if (inQuotes)
            {
                return -1;
            }

            if (found < fields.Length)
            {
                fields[found] = current;
            }
            found++;
            return found;
        }

        // Перевіряє одне поле за одним і перетворює їх на типи. Повертає false і причину, якщо щось не так.
        // Усі числа й дата — через TryParse: битий рядок у чужому файлі очікуваний, винятки для цього надто дорогі.
        // Правила ті самі, що при введенні з клавіатури (CheckText, дата, діапазон вартості)
        static bool TryParseCsvRow(string[] f, out int id, out string client, out string model, out string fault,
            out DateTime date, out double cost, out int status, out string reason)
        {
            id = 0;
            client = "";
            model = "";
            fault = "";
            date = DateTime.MinValue;
            cost = 0;
            status = 0;
            reason = "";

            string idText = f[0].Trim();
            if (!int.TryParse(idText, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            {
                reason = "номер «" + idText + "» не є числом";
                return false;
            }
            if (id < 1)
            {
                reason = "номер " + id + " має бути додатним";
                return false;
            }

            client = Normalize(f[1]);
            string problem = CheckText(client, 2, ClientMax, NameField);
            if (problem.Length > 0)
            {
                reason = "клієнт «" + client + "»: " + problem;
                return false;
            }

            model = Normalize(f[2]);
            problem = CheckText(model, 2, ModelMax, ModelField);
            if (problem.Length > 0)
            {
                reason = "модель «" + model + "»: " + problem;
                return false;
            }

            fault = Normalize(f[3]);
            problem = CheckText(fault, 2, FaultMax, FaultField);
            if (problem.Length > 0)
            {
                reason = "несправність «" + fault + "»: " + problem;
                return false;
            }

            string dateText = f[4].Trim();
            if (!DateTime.TryParseExact(dateText, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out date))
            {
                reason = "дата «" + dateText + "» не існує або не у форматі дд.мм.рррр";
                return false;
            }
            if (date > DateTime.Today)
            {
                reason = "дата «" + dateText + "» у майбутньому";
                return false;
            }
            if (date.Year < 2000)
            {
                reason = "дата «" + dateText + "» надто давня";
                return false;
            }

            string costText = f[5].Trim();
            if (!double.TryParse(costText, NumberStyles.Float, CultureInfo.InvariantCulture, out cost))
            {
                reason = "вартість «" + costText + "» не є числом (дробове пишуть через крапку)";
                return false;
            }
            if (!(cost >= 0 && cost <= 100000))   // у такій формі NaN теж не проходить
            {
                reason = "вартість «" + costText + "» поза діапазоном 0–100000";
                return false;
            }

            string statusText = f[6].Trim();
            if (!int.TryParse(statusText, NumberStyles.Integer, CultureInfo.InvariantCulture, out status))
            {
                reason = "статус «" + statusText + "» не є числом";
                return false;
            }
            if (CategoryIndex(status) == -1)
            {
                reason = "статусу з кодом " + status + " немає в довіднику";
                return false;
            }

            return true;
        }

        // Читає всі рядки файлу. Повертає null, якщо файл прочитати не вдалося: тоді вже виведено причину.
        // Чужий файл може бути відсутнім, лежати в неіснуючій папці, бути закритим для читання
        // або заблокованим іншою програмою — у кожного випадку своя гілка
        static string[]? ReadCsvLines(string path)
        {
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Файл не знайдено: " + path);
                Console.WriteLine("Перевірте ім'я або спершу виконайте експорт (пункт 20).");
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папки не існує: " + Path.GetDirectoryName(path));
                Console.WriteLine("Перевірте шлях до файлу.");
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання: " + path);
                Console.WriteLine("Можливо, шлях вказує на папку, а не на файл, або доступ закрито.");
                return null;
            }
            catch (IOException e)
            {
                Console.WriteLine("Не вдалося прочитати файл: " + e.Message);
                Console.WriteLine("Найімовірніше, він відкритий в Excel або іншій програмі. Закрийте його й повторіть.");
                return null;
            }
            catch (ArgumentException)
            {
                Console.WriteLine("Недопустимий шлях: " + path);
                return null;
            }
            catch (NotSupportedException)
            {
                Console.WriteLine("Недопустимий формат шляху: " + path);
                return null;
            }
        }

        // Режими імпорту: додати до наявних записів або замінити ними все сховище
        const int ImportAppend = 1;
        const int ImportReplace = 2;

        // Користувач обирає режим до початку імпорту. 0 — скасувати
        static int ReadImportMode()
        {
            Console.WriteLine("Що зробити з прочитаними записами?");
            Console.WriteLine("1 — додати до наявних (заявки дістануть нові номери)");
            Console.WriteLine("2 — замінити ними все сховище (номери беруться з файлу)");
            Console.WriteLine("0 — скасувати");
            return ReadInt("Ваш вибір: ", 0, 2);
        }

        // Пункт меню 21: читає CSV і додає прийняті рядки до наявних записів або замінює ними все сховище.
        // Файл може прийти звідки завгодно, тому битий рядок не обвалює програму, а потрапляє у звіт.
        // Спершу все розбирається в окремі масиви, і лише потім змінюється сховище: так заміна не знищить
        // наявні дані, якщо у файлі не знайшлося жодного коректного запису
        static void ImportCsv()
        {
            if (!RequireAdmin())
            {
                return;
            }

            int mode = ReadImportMode();
            if (mode == 0)
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            if (mode == ImportReplace && count > 0)
            {
                Console.Write("У сховищі " + count + " заявок, їх буде видалено. Продовжити? (так/ні): ");
                string? answer = Console.ReadLine();
                if (answer == null || answer.Trim().ToLower() != "так")
                {
                    Console.WriteLine("Скасовано.");
                    return;
                }
            }

            string path = ReadCsvPath("Файл для імпорту (Enter — " + CsvFile + " у папці програми): ");
            string[]? lines = ReadCsvLines(path);
            if (lines == null)
            {
                return;   // причину вже показано, дані не змінено
            }

            // Скільки заявок узагалі можна прийняти: при заміні — все сховище, при додаванні — вільні комірки
            int room = mode == ImportReplace ? Capacity : Capacity - count;

            // Прийняті рядки чекають в окремих масивах, доки не стане ясно, що робити зі сховищем
            int[] newIds = new int[Capacity];
            string[] newClients = new string[Capacity];
            string[] newModels = new string[Capacity];
            string[] newFaults = new string[Capacity];
            DateTime[] newDates = new DateTime[Capacity];
            double[] newCosts = new double[Capacity];
            int[] newStatuses = new int[Capacity];

            string[] fields = new string[CsvBuffer];
            int[] rejectedLines = new int[RejectMax];
            string[] rejectedReasons = new string[RejectMax];
            int read = 0;       // скільки рядків із даними прочитано (заголовок і порожні не рахуються)
            int taken = 0;      // скільки прийнято
            int rejected = 0;   // скільки відкинуто через помилки
            int overflow = 0;   // скільки коректних рядків не вмістилося у сховище
            int firstOverflowLine = 0;
            bool firstRow = true;
            bool headerSkipped = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;   // порожній рядок — не запис і не помилка
                }

                int n = SplitCsvLine(lines[i], fields);

                // Заголовок: перший непорожній рядок, у якого перше поле не є числом
                if (firstRow)
                {
                    firstRow = false;
                    if (n >= 1 && !int.TryParse(fields[0].Trim(), out _))
                    {
                        headerSkipped = true;
                        continue;
                    }
                }

                read++;
                string reason = "";
                int id = 0;
                string client = "";
                string model = "";
                string fault = "";
                DateTime date = DateTime.MinValue;
                double cost = 0;
                int status = 0;

                if (n == -1)
                {
                    reason = "незакриті лапки";
                }
                else if (n != CsvFields)
                {
                    reason = "полів " + n + " замість " + CsvFields;   // без цієї перевірки fields[6] міг би бути порожнім
                }
                else if (TryParseCsvRow(fields, out id, out client, out model, out fault,
                    out date, out cost, out status, out reason))
                {
                    if (mode == ImportReplace && FindIndexById(newIds, taken, id) != -1)
                    {
                        // При заміні номери беруться з файлу, тож двох однакових бути не може
                        reason = "номер " + id + " повторюється у файлі";
                    }
                    else if (taken == room)
                    {
                        // Рядок коректний, але місця немає: не помилка даних, а переповнення, тому рахуємо окремо
                        overflow++;
                        if (firstOverflowLine == 0)
                        {
                            firstOverflowLine = i + 1;
                        }
                        continue;
                    }
                    else
                    {
                        newIds[taken] = id;
                        newClients[taken] = client;
                        newModels[taken] = model;
                        newFaults[taken] = fault;
                        newDates[taken] = date;
                        newCosts[taken] = cost;
                        newStatuses[taken] = status;
                        taken++;
                        continue;
                    }
                }

                if (rejected < RejectMax)
                {
                    rejectedLines[rejected] = i + 1;   // номер рядка у файлі, як його бачить людина
                    rejectedReasons[rejected] = reason;
                }
                rejected++;
            }

            PrintImportReport(path, headerSkipped, read, taken, rejected, rejectedLines, rejectedReasons,
                overflow, firstOverflowLine);

            if (mode == ImportAppend)
            {
                for (int k = 0; k < taken; k++)
                {
                    StoreRequest(newClients[k], newModels[k], newFaults[k], newDates[k], newCosts[k], newStatuses[k]);
                }

                if (taken > 0)
                {
                    Console.WriteLine("Додано заявок: " + taken + " (номери з " + ids[count - taken] + " по " + ids[count - 1] + ").");
                }
                else
                {
                    Console.WriteLine("Нічого не додано.");
                }
                return;
            }

            // Заміна: порожній результат не повинен стерти наявні дані
            if (taken == 0)
            {
                Console.WriteLine("У файлі немає жодного коректного запису: сховище не змінено.");
                return;
            }

            count = 0;
            int maxId = 0;
            for (int k = 0; k < taken; k++)
            {
                ids[count] = newIds[k];
                clients[count] = newClients[k];
                models[count] = newModels[k];
                faults[count] = newFaults[k];
                accepted[count] = newDates[k];
                costs[count] = newCosts[k];
                statuses[count] = newStatuses[k];
                count++;

                if (newIds[k] > maxId)
                {
                    maxId = newIds[k];
                }
            }

            nextId = maxId + 1;   // наступний номер — після найбільшого, щоб номери не повторювалися
            unsaved = true;
            Console.WriteLine("Сховище замінено: тепер у ньому заявок: " + count + ".");
        }

        // Звіт про імпорт: мовчазний пропуск — найгірший варіант, дані зникли, а користувач упевнений, що все гаразд
        static void PrintImportReport(string path, bool headerSkipped, int read, int taken, int rejected,
            int[] rejectedLines, string[] rejectedReasons, int overflow, int firstOverflowLine)
        {
            Console.WriteLine("Файл: " + path);
            Console.WriteLine(headerSkipped ? "Заголовок пропущено." : "Заголовка у файлі немає.");
            Console.WriteLine("Прочитано рядків: " + read);
            Console.WriteLine("Прийнято: " + taken);
            Console.WriteLine("Відкинуто: " + rejected);

            int shown = rejected < RejectMax ? rejected : RejectMax;
            for (int i = 0; i < shown; i++)
            {
                Console.WriteLine("  рядок " + rejectedLines[i] + ": " + rejectedReasons[i]);
            }
            if (rejected > shown)
            {
                Console.WriteLine("  …і ще " + (rejected - shown) + " відкинутих рядків.");
            }

            if (overflow > 0)
            {
                Console.WriteLine("Не вмістилося у сховище (на " + Capacity + " заявок): " + overflow
                    + ", починаючи з рядка " + firstOverflowLine
                    + (taken > 0 ? ". Завантажено стільки, скільки влізло." : ". Вільного місця немає."));
            }
        }

        // ---------- Користувачі ----------

        // Відбиток пароля: число, пораховане з кодів символів. Множення на 31 перед додаванням
        // робить результат залежним від порядку літер: «абв» і «вба» дають різні відбитки.
        // Переповнення int тут нормальне: за замовчуванням C# просто відкидає зайві біти.
        // Це навчальний варіант, а не захист: справжні системи беруть повільні функції із сіллю
        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }
            return hash;
        }

        // Вводить пароль, не показуючи його: замість літер на екрані зірочки.
        // ReadKey(true) читає клавішу й не друкує її. «\b \b» — крок назад, пробіл поверх зірочки, ще крок назад
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                // Стрілки, Esc, F-клавіші мають KeyChar = '\0': у пароль вони потрапити не повинні
                if (char.IsControl(key.KeyChar))
                {
                    continue;
                }

                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Єдине місце, де записуються шість масивів користувача, щоб індекси не розсинхронізувалися.
        // Місце й унікальність логіна перевіряє той, хто викликає цей метод
        static void StoreUser(string login, int hash, string fullName, string role)
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;
            userCount++;   // збільшуємо лише після того, як усе записано
            nextUserId++;
            unsaved = true;
        }

        // Перший адміністратор з'являється сам, лише коли користувачів ще немає.
        // Інакше в порожній програмі ніхто не зміг би увійти
        static void EnsureAdmin()
        {
            if (userCount > 0)
            {
                return;
            }

            StoreUser(FirstAdminLogin, PasswordHash(FirstAdminPassword), "Адміністратор системи", RoleAdmin);
        }

        // Реєстрація: логін унікальний без урахування регістру, пароль не коротший за PasswordMin,
        // роль завжди «користувач»: якби її питали, перший же охочий зробив би себе адміністратором.
        // Усе збираємо в локальні змінні й записуємо наприкінці, щоб не лишити напівзаповнений запис
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadText("Логін: ", 3, LoginMax, LoginField);

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            string password = ReadPassword("Пароль: ");
            if (password.Length < PasswordMin)
            {
                Console.WriteLine("Пароль закороткий: потрібно щонайменше " + PasswordMin + " символи.");
                return false;
            }

            string fullName = ReadText("Прізвище та ім'я: ", 2, ClientMax, NameField);

            StoreUser(login, PasswordHash(password), fullName, RoleUser);
            Console.WriteLine("Користувача " + login + " створено. Тепер можна увійти.");
            return true;
        }

        // Вхід: повертає індекс користувача або -1. Повідомлення одне на обидва випадки
        // (немає такого логіна, неправильний пароль, вимкнений обліковий запис),
        // інакше стороння людина дізналася б, які логіни існують.
        // Пароль питаємо завжди, навіть якщо логін порожній: поведінка однакова для всіх
        static int Login()
        {
            string login = Normalize(ReadLineSafe("Логін: "));
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase)
                    && hashes[i] == hash
                    && userActive[i])
                {
                    return i;
                }
            }

            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Стартове меню до входу. Повертає false, коли треба завершити програму
        static bool AuthMenu()
        {
            Console.WriteLine("=== Сервісний центр: вхід ===");
            Console.WriteLine("1 — увійти");
            Console.WriteLine("2 — зареєструватися");
            Console.WriteLine("0 — вихід з програми");
            int choice = ReadInt("Ваш вибір: ", 0, 2);
            Console.WriteLine();

            if (choice == 0)
            {
                return false;
            }

            if (choice == 1)
            {
                int index = Login();
                if (index != -1)
                {
                    currentUser = index;
                    Console.WriteLine("Вітаємо, " + fullNames[index] + " (" + roles[index] + ").");
                }
            }
            else
            {
                Register();
            }

            Pause();
            return true;
        }

        static bool IsAdmin()
        {
            return currentUser >= 0 && roles[currentUser] == RoleAdmin;
        }

        // Захист самої дії, а не лише меню: сховати пункт — не те саме, що заборонити.
        // Кожен метод, який змінює дані чи показує службове, питає це першим рядком і сам відмовляє
        static bool RequireAdmin()
        {
            if (IsAdmin())
            {
                return true;
            }

            Console.WriteLine("Недостатньо прав: цю дію може виконати лише адміністратор.");
            return false;
        }

        // Які пункти головного меню доступні поточній ролі. Адміністратору — усі;
        // користувачу — перегляд, пошук, зведена таблиця, підсумки, довідка й досліди
        static bool IsMenuItemAllowed(string? item)
        {
            if (currentUser == -1 || item == null)
            {
                return false;
            }

            if (IsAdmin())
            {
                return true;
            }

            switch (item)
            {
                case "0":
                case "1":
                case "3":
                case "6":
                case "8":
                case "13":
                case "14":
                case "16":
                case "17":
                case "18":
                case "20":   // експорт лише читає дані, тож доступний і користувачу
                    return true;
                default:
                    return false;
            }
        }

        // Перелік користувачів (без відбитків паролів) — лише для адміністратора
        static void ShowUsers()
        {
            if (!RequireAdmin())
            {
                return;
            }

            Console.WriteLine("{0,4} {1,-20} {2,-24} {3,-14} {4}", "Код", "Логін", "Прізвище та ім'я", "Роль", "Стан");
            PrintLine(72);

            for (int i = 0; i < userCount; i++)
            {
                string state = userActive[i] ? "активний" : "вимкнений";
                Console.WriteLine("{0,4} {1} {2} {3} {4}",
                    userIds[i], Fit(logins[i], 20), Fit(fullNames[i], 24), Fit(roles[i], 14), state);
            }

            PrintLine(72);
            Console.WriteLine("Користувачів: " + userCount + " з " + UserCapacity + ".");
        }

        // Зміна пароля того, хто увійшов: поточний пароль перевіряється за відбитком,
        // новий вводиться двічі, щоб помилка в невидимому введенні не залишила без доступу.
        // Нічого не змінюється, доки не пройдено всі перевірки
        static void ChangePassword()
        {
            if (currentUser == -1)
            {
                Console.WriteLine("Спершу увійдіть.");
                return;
            }

            string current = ReadPassword("Поточний пароль: ");
            if (PasswordHash(current) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний. Пароль не змінено.");
                return;
            }

            string first = ReadPassword("Новий пароль: ");
            if (first.Length < PasswordMin)
            {
                Console.WriteLine("Пароль закороткий: потрібно щонайменше " + PasswordMin + " символи. Пароль не змінено.");
                return;
            }

            string second = ReadPassword("Новий пароль ще раз: ");
            if (first != second)
            {
                Console.WriteLine("Паролі не збіглися. Пароль не змінено.");
                return;
            }

            if (PasswordHash(first) == hashes[currentUser])
            {
                Console.WriteLine("Новий пароль збігається з поточним. Пароль не змінено.");
                return;
            }

            hashes[currentUser] = PasswordHash(first);
            unsaved = true;
            Console.WriteLine("Пароль змінено.");
        }

        // Наївний «відбиток» — проста сума кодів символів. Потрібен лише для порівняння з PasswordHash
        static int CodeSum(string password)
        {
            int sum = 0;
            for (int i = 0; i < password.Length; i++)
            {
                sum += (int)password[i];
            }
            return sum;
        }

        // Дослід: відбитки чотирьох паролів поруч із сумою кодів
        static void ShowHashDemo()
        {
            string[] samples = { "qwerty", "Parol2026", "ytrewq", "qwerty" };
            string[] notes = { "еталон", "інший пароль", "ті самі символи, інший порядок", "той самий пароль удруге" };

            Console.WriteLine("{0,-12}{1,14}{2,12}  {3}", "Пароль", "Відбиток", "Сума кодів", "Примітка");
            PrintLine(74);

            for (int i = 0; i < samples.Length; i++)
            {
                Console.WriteLine("{0,-12}{1,14}{2,12}  {3}", samples[i], PasswordHash(samples[i]), CodeSum(samples[i]), notes[i]);
            }

            PrintLine(74);
            Console.WriteLine("Рядки 1 і 4 (однаковий пароль): відбитки "
                + (PasswordHash(samples[0]) == PasswordHash(samples[3]) ? "збіглися" : "різні"));
            Console.WriteLine("Рядки 1 і 2 (різні паролі): відбитки "
                + (PasswordHash(samples[0]) == PasswordHash(samples[1]) ? "збіглися" : "різні"));
            Console.WriteLine("Рядки 1 і 3 (переставлені символи): відбитки "
                + (PasswordHash(samples[0]) == PasswordHash(samples[2]) ? "збіглися" : "різні")
                + ", суми кодів " + (CodeSum(samples[0]) == CodeSum(samples[2]) ? "збіглися" : "різні"));
        }

        // Пункт меню 19: завантаження замінює дані в пам'яті, тому доступне лише адміністратору
        static void LoadFromMenu()
        {
            if (!RequireAdmin())
            {
                return;
            }

            // Завантаження замінює дані в пам'яті: незбережені зміни зникли б без попередження
            if (unsaved)
            {
                Console.Write("Є незбережені зміни, завантаження їх затре. Продовжити? (так/ні): ");
                string? answer = Console.ReadLine();
                if (answer == null || answer.Trim().ToLower() != "так")
                {
                    Console.WriteLine("Скасовано.");
                    return;
                }
            }

            LoadAll();
        }

        // Вихід з облікового запису: після нього знову доступне лише стартове меню
        static void Logout()
        {
            currentUser = -1;
            Console.WriteLine("Ви вийшли з облікового запису.");
        }

        // ---------- Коди символів ----------

        // Вигляд символу в таблиці: пробіл і керівні символи показуємо словом, бо самі вони на екрані не видно
        static string ShowChar(string symbol)
        {
            if (symbol == " ")
            {
                return "(пробіл)";
            }

            if (symbol.Length == 1 && char.IsControl(symbol[0]))
            {
                return "(керівний)";
            }

            return symbol;
        }

        // Для кожного символу рядка виводить код Unicode, скільки байтів він займає в UTF-8 і самі байти,
        // а внизу — підсумковий розмір у символах і в байтах.
        // Емодзі в C# — це дві одиниці char (сурогатна пара), тому перебираємо рядок вручну:
        // якщо взяти value[i] окремо, половина емодзі дасть безглуздий код і зайві байти
        static void PrintCodeTable(string text)
        {
            if (text.Length == 0)
            {
                Console.WriteLine("Рядок порожній, досліджувати нічого.");
                return;
            }

            Console.WriteLine("{0,-12}{1,10}{2,10}{3,8}  {4}", "Символ", "Код", "Hex", "Байтів", "Байти UTF-8");
            PrintLine(56);

            int symbols = 0;
            int bytes = 0;
            int i = 0;
            while (i < text.Length)
            {
                // Сурогатна пара: старша половина, за нею молодша — разом вони один символ
                int length = 1;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    length = 2;
                }

                string symbol = text.Substring(i, length);
                int code = length == 2 ? char.ConvertToUtf32(text, i) : (int)text[i];
                byte[] encoded = Encoding.UTF8.GetBytes(symbol);

                Console.WriteLine("{0,-12}{1,10}{2,10}{3,8}  {4}",
                    ShowChar(symbol), code, "U+" + code.ToString("X4"), encoded.Length, BitConverter.ToString(encoded));

                symbols++;
                bytes += encoded.Length;
                i += length;
            }

            PrintLine(56);
            Console.WriteLine("Символів (кодових позицій): " + symbols);
            Console.WriteLine("text.Length (одиниць char): " + text.Length);
            Console.WriteLine("Байтів у UTF-8: " + bytes + " (перевірка GetByteCount: " + Encoding.UTF8.GetByteCount(text) + ")");
        }

        // Пункт меню 14: читає рядок без нормалізації (пробіли теж символи) і виводить таблицю кодів
        static void ShowCodeExperiment()
        {
            string text = ReadLineSafe("Рядок для дослідження: ");
            Console.WriteLine();
            PrintCodeTable(text);
        }

        static double CalculateWorkCost(double hours, double rate)
        {
            return hours * rate;
        }

        static double CalculateTotalCost(double workCost, double diagnostics, double vatFactor)
        {
            return diagnostics + workCost * vatFactor;
        }

        static void RunCostTable()
        {
            if (!RequireAdmin())
            {
                return;
            }

            double start = ReadDouble("Початок проміжку, год: ", 0.1, 24);
            double end = ReadDouble("Кінець проміжку, год: ", start, 24);
            double step = ReadDouble("Крок, год: ", 0.05, 5);

            Console.WriteLine();
            PrintCostTable(start, end, step);
        }

        static void PrintCostTable(double start, double end, double step)
        {
            const double rate = 220.0;
            const double diagnostics = 150.0;
            const double vat = 1.2;

            Console.WriteLine("Вартість ремонту залежно від тривалості роботи");
            Console.WriteLine("{0,8}{1,14}{2,14}", "Години", "Робота, грн", "Разом, грн");
            PrintLine(36);

            for (double h = start; h <= end + 1e-9; h += step)
            {
                double work = CalculateWorkCost(h, rate);
                double total = CalculateTotalCost(work, diagnostics, vat);
                Console.WriteLine("{0,8:F2}{1,14:F2}{2,14:F2}", h, work, total);
            }
        }

        static int CalculateWorkload(int master, int day)
        {
            return (master * 3 + day * 5) % 6 + 2;
        }

        static void RunWorkloadTable()
        {
            if (!RequireAdmin())
            {
                return;
            }

            int rows = ReadInt("Кількість майстрів: ", 1, 20);
            int cols = ReadInt("Кількість днів: ", 1, 7);

            Console.WriteLine();
            PrintWorkloadTable(rows, cols);
        }

        static void PrintWorkloadTable(int rows, int cols)
        {
            string[] days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };
            int[] colSums = new int[cols];
            int grandTotal = 0;
            int width = 12 + 8 * (cols + 1);

            Console.WriteLine("Завантаження майстрів (годин на день)");
            Console.Write("{0,-12}", "Майстер");
            for (int col = 0; col < cols; col++)
            {
                Console.Write("{0,8}", days[col]);
            }
            Console.WriteLine("{0,8}", "Разом");
            PrintLine(width);

            for (int row = 1; row <= rows; row++)
            {
                int rowSum = 0;
                Console.Write("{0,-12}", "Майстер " + row);

                for (int col = 1; col <= cols; col++)
                {
                    int hours = CalculateWorkload(row, col);
                    rowSum += hours;
                    colSums[col - 1] += hours;
                    Console.Write("{0,8}", hours);
                }

                grandTotal += rowSum;
                Console.WriteLine("{0,8}", rowSum);
            }

            PrintLine(width);
            Console.Write("{0,-12}", "Разом");
            for (int col = 0; col < cols; col++)
            {
                Console.Write("{0,8}", colSums[col]);
            }
            Console.WriteLine("{0,8}", grandTotal);
        }

        static bool TryParseDouble(string? text, out double value)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            {
                return true;
            }
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? text = Console.ReadLine();

                if (!TryParseDouble(text, out double value))
                {
                    Console.WriteLine("Помилка: введіть число.");
                    continue;
                }

                if (!(value >= min && value <= max))
                {
                    Console.WriteLine("Помилка: значення має бути від " + min + " до " + max + ".");
                    continue;
                }

                return value;
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string? text = Console.ReadLine();

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    continue;
                }

                if (value < min || value > max)
                {
                    Console.WriteLine("Помилка: значення має бути від " + min + " до " + max + ".");
                    continue;
                }

                return value;
            }
        }

        // Приводить введений текст до ладу: прибирає пробіли по краях і стискає подвійні всередині.
        // string незмінний, тому Trim і Replace повертають НОВИЙ рядок — результат треба присвоїти.
        // Для null повертає порожній рядок, щоб далі не було звернень до null
        static string Normalize(string? input)
        {
            if (input == null)
            {
                return "";
            }

            string result = input.Replace('\t', ' ').Trim();
            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");   // за один прохід «а␣␣␣б» стає «а␣␣б», тому цикл
            }
            return result;
        }

        // Скільки літер у рядку. Цифри, пробіли й розділові знаки не рахуються
        static int CountLetters(string value)
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsLetter(value[i]))
                {
                    letters++;
                }
            }
            return letters;
        }

        // Апостроф буває прямий ' і типографський ’ — обидва дозволені
        static bool IsApostrophe(char c)
        {
            return c == '\'' || c == '\u2019';
        }

        // ПІБ або назва: літери, пробіли, дефіси, апострофи й крапка (для ініціалів «Коваленко О. П.»),
        // щонайменше дві літери. Апостроф і дефіс дозволені окремо, бо «Пилип'юк» і «Петренко-Коваль» — справжні прізвища.
        // c — це char, тому порівнюємо з одинарними лапками: c == '-', а не c == "-"
        static bool LooksLikeName(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetter(c) && c != ' ' && c != '-' && c != '.' && !IsApostrophe(c))
                {
                    return false;
                }
            }

            return CountLetters(value) >= 2;
        }

        // Модель ноутбука: літери, цифри, пробіли, дефіс, крапка, апостроф, «+» і «/»; хоч одна літера.
        // Цифри тут потрібні: «Lenovo IdeaPad 3», «MacBook Air M1»
        static bool LooksLikeModel(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '.' && c != '+' && c != '/' && !IsApostrophe(c))
                {
                    return false;
                }
            }

            return CountLetters(value) >= 1;
        }

        // Логін: літери, цифри та знаки _ - . без пробілів; хоч одна літера, щоб «123» не був логіном
        static bool LooksLikeLogin(string value)
        {
            if (value.Length < 3)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != '.')
                {
                    return false;
                }
            }

            return CountLetters(value) >= 1;
        }

        // Опис несправності вільний (коми, дужки, цифри), але без службових символів і «;» і щонайменше з двома літерами
        static bool LooksLikeFault(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                // «;» заборонено: це роздільник полів у файлі, і він розірвав би рядок запису
                if (char.IsControl(value[i]) || value[i] == ';')
                {
                    return false;
                }
            }

            return CountLetters(value) >= 2;
        }

        // Перевіряє вже нормалізований текст за змістом. Повертає текст помилки або порожній рядок, якщо все гаразд
        static string CheckText(string value, int minLength, int maxLength, int kind)
        {
            if (value.Length == 0)
            {
                return "поле не може бути порожнім.";
            }

            if (value.Length < minLength)
            {
                return "потрібно щонайменше " + minLength + " символи.";
            }

            if (value.Length > maxLength)
            {
                return "не довше " + maxLength + " символів.";
            }

            if (kind == NameField && !LooksLikeName(value))
            {
                return "лише літери, пробіли, дефіси, апострофи й крапки (для ініціалів), щонайменше дві літери.";
            }

            if (kind == ModelField && !LooksLikeModel(value))
            {
                return "літери, цифри, пробіли та знаки - . + / ', хоч одна літера.";
            }

            if (kind == FaultField && !LooksLikeFault(value))
            {
                return "без службових символів і знака «;», щонайменше дві літери.";
            }

            if (kind == LoginField && !LooksLikeLogin(value))
            {
                return "літери, цифри та знаки _ - . без пробілів, хоч одна літера.";
            }

            return "";
        }

        // Читає рядок, нормалізує його й перевіряє за змістом, поки не буде правильним
        static string ReadText(string prompt, int minLength, int maxLength, int kind)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                string problem = CheckText(text, minLength, maxLength, kind);
                if (problem.Length > 0)
                {
                    Console.WriteLine("Помилка: " + problem);
                    continue;
                }

                return text;
            }
        }

        // Перевіряє текст як дату дд.мм.рррр: формат, не з майбутнього, не раніше 2000 року.
        // При помилці сама виводить повідомлення й повертає false. Спільна для додавання і зміни
        static bool IsValidDate(string? text, out DateTime date)
        {
            if (!DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out date))
            {
                Console.WriteLine("Помилка: введіть дату у форматі дд.мм.рррр.");
                return false;
            }

            if (date > DateTime.Today)
            {
                Console.WriteLine("Помилка: дата не може бути в майбутньому.");
                return false;
            }

            if (date.Year < 2000)
            {
                Console.WriteLine("Помилка: дата надто давня.");
                return false;
            }

            return true;
        }

        // Читає дату у форматі дд.мм.рррр. Дата не може бути в майбутньому
        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? text = Console.ReadLine();

                if (IsValidDate(text, out DateTime date))
                {
                    return date;
                }
            }
        }
    }
}
