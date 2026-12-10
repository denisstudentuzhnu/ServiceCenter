using System;
using System.Globalization;
using System.Text;

namespace ServiceCenter
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Сховище заявок на ремонт ноутбуків на паралельних масивах
            const int Capacity = 100;
            int[] ids = new int[Capacity];
            string[] clients = new string[Capacity];
            string[] devices = new string[Capacity];
            string[] issues = new string[Capacity];
            DateTime[] accepted = new DateTime[Capacity];
            double[] costs = new double[Capacity];
            int[] statusIds = new int[Capacity];

            int count = 0;
            int nextId = 1;
            bool running = true;

            while (running)
            {
                ShowMenu(count, Capacity);
                string? choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowAllRequests(ids, clients, devices, issues, accepted, costs, statusIds, count);
                        Pause();
                        break;
                    case "2":
                        AddRequest(ids, clients, devices, issues, accepted, costs, statusIds, ref count, ref nextId);
                        Pause();
                        break;
                    case "3":
                        SeedTestData(ids, clients, devices, issues, accepted, costs, statusIds, ref count, ref nextId);
                        Pause();
                        break;
                    case "4": ShowAbout(); Pause(); break;
                    case "5": RunCostTable(); Pause(); break;
                    case "6": RunWorkloadTable(); Pause(); break;
                    case "7": ShowStatistics(costs, count); Pause(); break;
                    case "8":
                        RemoveRequestAt(
                            ids, clients, devices, issues, accepted, costs, statusIds,
                            ref count,
                            ReadInt("Номер рядка для видалення: ", 1, Capacity) - 1);
                        Pause();
                        break;
                    case "0": running = false; break;
                    default: ShowWrongChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню застосунку
        static void ShowMenu(int count, int capacity)
        {
            Console.WriteLine("=== Сервісний центр ===");
            Console.WriteLine("Заявок у сховищі: " + count + " з " + capacity);
            Console.WriteLine("1 — показати всі заявки");
            Console.WriteLine("2 — додати заявку");
            Console.WriteLine("3 — заповнити тестовими даними");
            Console.WriteLine("4 — довідка про застосунок");
            Console.WriteLine("5 — таблиця вартості ремонту");
            Console.WriteLine("6 — завантаження майстрів за тиждень");
            Console.WriteLine("7 — статистика вартості ремонтів");
            Console.WriteLine("8 — видалити заявку за позицією");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Додає нову заявку: спершу збирає й перевіряє всі поля, потім записує у паралельні масиви
        static void AddRequest(
            int[] ids,
            string[] clients,
            string[] devices,
            string[] issues,
            DateTime[] accepted,
            double[] costs,
            int[] statusIds,
            ref int count,
            ref int nextId)
        {
            if (count == ids.Length)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            string client = ReadText("ПІБ клієнта: ");
            string device = ReadText("Модель ноутбука: ");
            string issue = ReadText("Опис несправності: ");
            DateTime date = ReadDate("Дата прийому (дд.мм.рррр): ");
            double cost = ReadDouble("Вартість ремонту, грн: ", 0, 1000000);
            int status = ReadInt("Код статусу (1 — нова, 2 — в роботі, 3 — готова, 4 — видана): ", 1, 4);

            ids[count] = nextId;
            clients[count] = client;
            devices[count] = device;
            issues[count] = issue;
            accepted[count] = date;
            costs[count] = cost;
            statusIds[count] = status;

            count++;
            nextId++;

            Console.WriteLine($"Додано заявку №{ids[count - 1]}.");
        }

        // Повертає текстову назву статусу за числовим кодом
        static string GetStatusName(int statusId)
        {
            switch (statusId)
            {
                case 1: return "Нова";
                case 2: return "В роботі";
                case 3: return "Готова";
                case 4: return "Видана";
                default: return "Невідомо";
            }
        }

        // Рівень Б: рахує підсумкову величину теми (загальну вартість усіх ремонтів), нічого не виводить
        static double CalculateTotalRevenue(double[] costs, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            double total = 0;
            for (int i = 0; i < count; i++)
            {
                total += costs[i];
            }
            return total;
        }

        // Виводить усі наявні заявки таблицею з вирівнюванням стовпців та підсумковою величиною під нею
        static void ShowAllRequests(
            int[] ids,
            string[] clients,
            string[] devices,
            string[] issues,
            DateTime[] accepted,
            double[] costs,
            int[] statusIds,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            const int tableWidth = 102;
            Console.WriteLine("Журнал заявок на ремонт ноутбуків");
            Console.WriteLine(
                "{0,4}  {1,-19}{2,-18}{3,-22}{4,11}{5,15}{6,11}",
                "№", "Клієнт", "Ноутбук", "Несправність", "Дата", "Вартість, грн", "Статус");
            PrintLine(tableWidth);

            for (int i = 0; i < count; i++)
            {
                Console.WriteLine(
                    "{0,4}  {1,-19}{2,-18}{3,-22}{4,11:dd.MM.yyyy}{5,15:F2}{6,11}",
                    ids[i],
                    clients[i],
                    devices[i],
                    issues[i],
                    accepted[i],
                    costs[i],
                    GetStatusName(statusIds[i]));
            }

            PrintLine(tableWidth);
            double totalRevenue = CalculateTotalRevenue(costs, count);
            Console.WriteLine("Записів: " + count + ".");
            Console.WriteLine("Загальна вартість усіх ремонтів: {0:F2} грн", totalRevenue);
        }

        // Заповнює сховище 6 готовими тестовими заявками без ручного введення
        static void SeedTestData(
            int[] ids,
            string[] clients,
            string[] devices,
            string[] issues,
            DateTime[] accepted,
            double[] costs,
            int[] statusIds,
            ref int count,
            ref int nextId)
        {
            string[] sampleClients =
            {
                "Коваленко О. І.",
                "Мельник Т. В.",
                "Бондаренко С. М.",
                "Шевченко А. П.",
                "Ткаченко М. О.",
                "Кравчук В. Д."
            };
            string[] sampleDevices =
            {
                "Lenovo IdeaPad 5",
                "ASUS VivoBook 15",
                "HP Pavilion 15",
                "Acer Aspire 7",
                "Dell Inspiron 15",
                "Apple MacBook Air"
            };
            string[] sampleIssues =
            {
                "Заміна термопасти",
                "Ремонт живлення",
                "Заміна матриці екрана",
                "Чистка після залиття",
                "Встановлення SSD",
                "Заміна акумулятора"
            };
            DateTime[] sampleDates =
            {
                new DateTime(2026, 12, 1),
                new DateTime(2026, 12, 3),
                new DateTime(2026, 12, 5),
                new DateTime(2026, 12, 7),
                new DateTime(2026, 12, 8),
                new DateTime(2026, 12, 10)
            };
            double[] sampleCosts = { 850.0, 1450.0, 3600.0, 2200.0, 1100.0, 4200.0 };
            int[] sampleStatuses = { 4, 3, 2, 2, 3, 1 };

            int added = 0;
            for (int i = 0; i < sampleClients.Length; i++)
            {
                if (count == ids.Length)
                {
                    Console.WriteLine("Сховище заповнене, частину тестових записів не додано.");
                    break;
                }

                ids[count] = nextId;
                clients[count] = sampleClients[i];
                devices[count] = sampleDevices[i];
                issues[count] = sampleIssues[i];
                accepted[count] = sampleDates[i];
                costs[count] = sampleCosts[i];
                statusIds[count] = sampleStatuses[i];

                count++;
                nextId++;
                added++;
            }

            Console.WriteLine("Додано тестових заявок: " + added + ". Усього в сховищі: " + count + ".");
        }

        // Видаляє заявку за індексом, синхронно зсуваючи всі паралельні масиви вліво
        static void RemoveRequestAt(
            int[] ids,
            string[] clients,
            string[] devices,
            string[] issues,
            DateTime[] accepted,
            double[] costs,
            int[] statusIds,
            ref int count,
            int index)
        {
            if (index < 0 || index >= count)
            {
                Console.WriteLine("Запису з таким номером рядка немає.");
                return;
            }

            int removedId = ids[index];
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                clients[i] = clients[i + 1];
                devices[i] = devices[i + 1];
                issues[i] = issues[i + 1];
                accepted[i] = accepted[i + 1];
                costs[i] = costs[i + 1];
                statusIds[i] = statusIds[i + 1];
            }

            count--;
            ids[count] = 0;
            clients[count] = string.Empty;
            devices[count] = string.Empty;
            issues[count] = string.Empty;
            accepted[count] = DateTime.MinValue;
            costs[count] = 0;
            statusIds[count] = 0;

            Console.WriteLine($"Заявку №{removedId} видалено. Залишилось записів: {count}.");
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
            Console.WriteLine("  7. Код статусу       — int (1..4)");
            Console.WriteLine("Підсумкова величина: загальна вартість усіх ремонтів.");
        }

        static void FindMax(double[] values, int count, out double max, out int number)
        {
            if (count == 0)
            {
                max = 0;
                number = 0;
                return;
            }

            max = values[0];
            number = 1;
            for (int i = 1; i < count; i++)
            {
                if (values[i] > max)
                {
                    max = values[i];
                    number = i + 1;
                }
            }
        }

        static void Statistics(double[] values, int count, out double sum, out double average)
        {
            sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
            }

            average = count > 0 ? sum / count : 0;
        }

        static void ShowStatistics(double[] values, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Даних для статистики немає.");
                return;
            }

            Statistics(values, count, out double sum, out double average);
            FindMax(values, count, out double max, out int number);

            Console.WriteLine("Статистика вартості ремонтів");
            Console.WriteLine("Кількість заявок: " + count);
            Console.WriteLine("Загальна вартість: {0:F2} грн", sum);
            Console.WriteLine("Середня вартість: {0:F2} грн", average);
            Console.WriteLine("Найдорожчий ремонт: {0:F2} грн (позиція {1})", max, number);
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

        // Читає непорожній текстовий рядок
        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }
                Console.WriteLine("Помилка: поле не може бути порожнім.");
            }
        }

        // Читає дату у форматі дд.мм.рррр
        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (DateTime.TryParseExact(
                    input?.Trim(),
                    "dd.MM.yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime date))
                {
                    return date;
                }
                Console.WriteLine("Помилка: введіть дату у форматі дд.мм.рррр (наприклад, 10.12.2026).");
            }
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
    }
}
