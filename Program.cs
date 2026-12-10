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

            // Сховище вартостей ремонтів: масив на 100 місць і лічильник зайнятих
            const int capacity = 100;
            double[] costs = new double[capacity];
            int count = 0;
            bool running = true;

            while (running)
            {
                ShowMenu(count, capacity);
                string? choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAbout(); Pause(); break;
                    case "2": RunCostTable(); Pause(); break;
                    case "3": RunWorkloadTable(); Pause(); break;
                    // Введення збираємо тут, у Main, і передаємо в методи параметрами
                    case "4": AddValue(costs, ref count, ReadDouble("Вартість ремонту, грн: ", 0, 1000000)); Pause(); break;
                    case "5": PrintValues(costs, count); Pause(); break;
                    case "6": ShowStatistics(costs, count); Pause(); break;
                    case "7": RemoveAt(costs, ref count, ReadInt("Номер для видалення: ", 1, capacity) - 1); Pause(); break;
                    case "8": ShowPassingDemo(); Pause(); break;
                    case "0": running = false; break;
                    default: ShowWrongChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить меню; кількість зайнятих місць приходить параметром
        static void ShowMenu(int count, int capacity)
        {
            Console.WriteLine("=== Сервісний центр ===");
            Console.WriteLine("Записів у сховищі: " + count + " з " + capacity);
            Console.WriteLine("1 — довідка про застосунок");
            Console.WriteLine("2 — таблиця вартості ремонту");
            Console.WriteLine("3 — завантаження майстрів за тиждень");
            Console.WriteLine("4 — додати вартість ремонту");
            Console.WriteLine("5 — показати вартості ремонтів");
            Console.WriteLine("6 — показати статистику");
            Console.WriteLine("7 — видалити за номером");
            Console.WriteLine("8 — дослід: значиме і посилальне");
            Console.WriteLine("0 — вихід");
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
            Console.WriteLine("  7. Статус заявки     — string");
            Console.WriteLine("Підсумкова величина: загальна вартість усіх ремонтів.");
        }

        // Додає вартість у перший вільний елемент масиву.
        // count іде з ref: метод збільшує лічильник, і ця зміна має лишитися в Main.
        // Масив без ref: він посилальний, тому його елементи й так змінюються назовні.
        static void AddValue(double[] values, ref int count, double newValue)
        {
            if (count == values.Length)
            {
                Console.WriteLine("Місця більше немає.");
                return;
            }

            values[count] = newValue;
            count++;
            Console.WriteLine("Вартість додано. Записів: " + count);
        }

        // Виводить перші count елементів таблицею з номерами.
        // З клавіатури нічого не читає: усе приходить параметрами.
        static void PrintValues(double[] values, int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Список порожній.");
                return;
            }

            Console.WriteLine("Вартість ремонтів");
            Console.WriteLine("{0,5}{1,16}", "№", "Вартість, грн");
            PrintLine(21);

            for (int i = 0; i < count; i++)
            {
                Console.WriteLine("{0,5}{1,16:F2}", i + 1, values[i]);
            }

            PrintLine(21);
            Console.WriteLine("Записів: " + count);
        }

        // Шукає найбільше значення та його номер у таблиці (нумерація з 1).
        // Обидва результати віддаються через out. Для порожнього набору: max = 0, number = 0.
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

        // Рахує суму та середнє. Перевірка count > 0 захищає від ділення на нуль.
        static void Statistics(double[] values, int count, out double sum, out double average)
        {
            sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += values[i];
            }

            average = count > 0 ? sum / count : 0;
        }

        // Збирає результати двох методів вище й виводить їх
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
            Console.WriteLine("Найдорожчий ремонт: {0:F2} грн (номер {1})", max, number);
        }

        // Видаляє елемент за індексом (номер у таблиці мінус 1), зсуваючи решту вліво.
        // count іде з ref, бо метод зменшує лічильник. Неправильний індекс — вихід без змін.
        static void RemoveAt(double[] values, ref int count, int index)
        {
            if (index < 0 || index >= count)
            {
                Console.WriteLine("Запису з таким номером немає.");
                return;
            }

            for (int i = index; i < count - 1; i++)
            {
                values[i] = values[i + 1];
            }

            count--;
            values[count] = 0; // звільнену комірку обнуляємо
            Console.WriteLine("Запис видалено. Записів: " + count);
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