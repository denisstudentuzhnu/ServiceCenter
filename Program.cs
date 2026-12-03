using System;


namespace Practice05
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Завдання 1: DailyRevenueReport ===");
            TestTask1();


            Console.WriteLine("\n=== Завдання 2: ShiftDutySchedule ===");
            TestTask2();


            Console.WriteLine("\n=== Завдання 3: RemoveZeroDays ===");
            TestTask3();


            Console.WriteLine("\n=== Завдання 4: ClassroomLoad ===");
            TestTask4();


            Console.WriteLine("\n=== Завдання 5: CinemaHall ===");
            TestTask5();
        }


        #region Завдання 1 (Рівень А)
        /// <summary>
        /// Звіт про щоденний виторг кіоску за 14 днів.
        /// </summary>
        static void DailyRevenueReport(double[] revenue)
        {
            if (revenue == null || revenue.Length == 0)
            {
                Console.WriteLine("Даних немає");
                return;
            }


            double sum = 0;
            for (int i = 0; i < revenue.Length; i++)
            {
                sum += revenue[i];
            }


            double average = sum / revenue.Length;


            int countAboveAverage = 0;
            int maxIndex = 0;
            double maxRevenue = revenue[0];


            for (int i = 0; i < revenue.Length; i++)
            {
                if (revenue[i] > average)
                {
                    countAboveAverage++;
                }


                if (revenue[i] > maxRevenue)
                {
                    maxRevenue = revenue[i];
                    maxIndex = i;
                }
            }


            Console.WriteLine($"Загальний виторг: {sum:F2}");
            Console.WriteLine($"Середній денний виторг: {average:F2}");
            Console.WriteLine($"Кількість днів із виторгом вище середнього: {countAboveAverage}");
            Console.WriteLine($"День з найбільшим виторгом: День {maxIndex + 1} ({maxRevenue:F2})");
        }


        static void TestTask1()
        {
            Console.WriteLine("--- Тест 1.1: Звичайні дані ---");
            double[] data1 = { 100, 150, 120, 200, 90, 110, 300, 250, 180, 130, 140, 210, 160, 170 };
            DailyRevenueReport(data1);


            Console.WriteLine("\n--- Тест 1.2: Граничний (порожній масив) ---");
            double[] data2 = new double[0];
            DailyRevenueReport(data2);


            Console.WriteLine("\n--- Тест 1.3: Граничний (усі елементи однакові) ---");
            double[] data3 = { 100, 100, 100, 100 };
            DailyRevenueReport(data3);
        }
        #endregion


        #region Завдання 2 (Рівень А)
        /// <summary>
        /// Циклічний зсув графіку чергувань вправо на k позицій.
        /// </summary>
        static string[] ShiftDutySchedule(string[] duty, int k)
        {
            if (duty == null || duty.Length == 0) return new string[0];


            int n = duty.Length;
            string[] shifted = new string[n];


            // Обробка k, що перевищує довжину масиву або від'ємне
            k = k % n;
            if (k < 0) k += n;


            for (int i = 0; i < n; i++)
            {
                shifted[(i + k) % n] = duty[i];
            }


            return shifted;
        }


        static void TestTask2()
        {
            string[] week = { "Іванов", "Петров", "Сидоров", "Коваленко", "Бондаренко", "Ткаченко", "Шевченко" };


            Console.WriteLine("Початковий графік: " + string.Join(", ", week));


            int k = 9; // 9 % 7 = 2
            string[] shifted = ShiftDutySchedule(week, k);


            Console.WriteLine($"Графік після зсуву вправо на {k} позицій:");
            Console.WriteLine("Новий графік:      " + string.Join(", ", shifted));
        }
        #endregion


        #region Завдання 3 (Рівень А)
        /// <summary>
        /// Видалення нульових днів зі збереженням порядку решти.
        /// Повертає кількість значущих елементів (count).
        /// </summary>
        static int RemoveZeroDays(int[] sales)
        {
            if (sales == null) return 0;


            int count = 0;
            for (int i = 0; i < sales.Length; i++)
            {
                if (sales[i] != 0)
                {
                    sales[count] = sales[i];
                    count++;
                }
            }


            return count;
        }


        static void TestTask3()
        {
            Console.WriteLine("--- Тест 3.1: Масив із нулями ---");
            int[] sales1 = { 10, 0, 5, 0, 0, 12, 8, 0, 15 };
            Console.WriteLine("До:    " + string.Join(", ", sales1));
            int count1 = RemoveZeroDays(sales1);
            Console.Write("Після: ");
            for (int i = 0; i < count1; i++) Console.Write(sales1[i] + " ");
            Console.WriteLine($"\nНовий count: {count1}");


            Console.WriteLine("\n--- Тест 3.2: Граничний (усі нулі) ---");
            int[] sales2 = { 0, 0, 0, 0 };
            int count2 = RemoveZeroDays(sales2);
            Console.WriteLine($"Новий count: {count2} (елементів для виводу немає)");
        }
        #endregion


        #region Завдання 4 (Рівень А)
        /// <summary>
        /// Аналіз завантаження 6 аудиторій на 5 робочих днів.
        /// </summary>
        static void ClassroomLoad(int[,] load)
        {
            int rooms = load.GetLength(0);
            int days = load.GetLength(1);


            int freeCells = 0;
            int maxLoad = -1;
            int maxRoomIndex = 0;


            // 1. Сума по кожній аудиторії (по рядках)
            for (int i = 0; i < rooms; i++)
            {
                int roomSum = 0;
                for (int j = 0; j < days; j++)
                {
                    roomSum += load[i, j];
                    if (load[i, j] == 0) freeCells++;
                }
                Console.WriteLine($"Аудиторія {i + 1}: сумарно {roomSum} пар");


                if (roomSum > maxLoad)
                {
                    maxLoad = roomSum;
                    maxRoomIndex = i;
                }
            }


            // 2. Сума по кожному дню (по стовпцях: зовнішній цикл j, внутрішній i)
            Console.WriteLine("--- Завантаження по днях тижня ---");
            for (int j = 0; j < days; j++)
            {
                int daySum = 0;
                for (int i = 0; i < rooms; i++)
                {
                    daySum += load[i, j];
                }
                Console.WriteLine($"День {j + 1}: {daySum} пар");
            }


            Console.WriteLine($"Кількість вільних комірок (0): {freeCells}");
            Console.WriteLine($"Аудиторія з найбільшим завантаженням: №{maxRoomIndex + 1} ({maxLoad} пар)");
        }


        static void TestTask4()
        {
            int[,] load = {
                { 2, 3, 0, 1, 4 },
                { 0, 0, 1, 2, 0 },
                { 4, 4, 3, 2, 3 },
                { 1, 2, 2, 1, 1 },
                { 3, 1, 0, 0, 2 },
                { 0, 1, 1, 0, 0 }
            };


            ClassroomLoad(load);
        }
        #endregion


        #region Завдання 5 (Рівень Б)
        /// <summary>
        /// Аналіз і пошук місць у кінозалі.
        /// </summary>
        static void CinemaHall(int[,] hall, int wanted)
        {
            int rows = hall.GetLength(0);
            int cols = hall.GetLength(1);


            Console.WriteLine("\n--- Схема зали ( . - вільно, # - продано ) ---");
            for (int i = 0; i < rows; i++)
            {
                Console.Write($"Ряд {i + 1,2}: ");
                for (int j = 0; j < cols; j++)
                {
                    Console.Write(hall[i, j] == 0 ? ". " : "# ");
                }
                Console.WriteLine();
            }


            // Перевірка окремих випадків (wanted <= 0 або wanted > кількість місць у ряді)
            if (wanted <= 0)
            {
                Console.WriteLine($"\n[Помилка] Некоректний запит wanted = {wanted}. Потрібно > 0.");
                return;
            }


            if (wanted > cols)
            {
                Console.WriteLine($"\n[Помилка] Запит ({wanted} місць) перевищує довжину ряду ({cols} місць).");
                return;
            }


            int totalFree = 0;
            int maxFreeInRow = -1;
            int bestRowForMaxFree = -1;


            for (int i = 0; i < rows; i++)
            {
                int currentFreeInRow = 0;
                for (int j = 0; j < cols; j++)
                {
                    if (hall[i, j] == 0)
                    {
                        totalFree++;
                        currentFreeInRow++;
                    }
                }


                if (currentFreeInRow > maxFreeInRow)
                {
                    maxFreeInRow = currentFreeInRow;
                    bestRowForMaxFree = i;
                }
            }


            Console.WriteLine($"\nЗагальна кількість вільних місць: {totalFree}");
            if (totalFree == 0)
            {
                Console.WriteLine("Зала повністю заповнена!");
            }
            else
            {
                Console.WriteLine($"Ряд із найбільшою кількістю вільних місць: Ряд {bestRowForMaxFree + 1} ({maxFreeInRow} місць)");
            }


            // Пошук wanted вільних місць поспіль
            bool foundSequence = false;


            for (int i = 0; i < rows; i++)
            {
                int consecutiveFree = 0;
                for (int j = 0; j < cols; j++)
                {
                    if (hall[i, j] == 0)
                    {
                        consecutiveFree++;
                        if (consecutiveFree == wanted)
                        {
                            int startSeat = j - wanted + 2; // +1 для 1-нумерації, +1 компенсує зміщення
                            Console.WriteLine($"[Знайдено!] {wanted} місць поспіль у ряду {i + 1}, починаючи з місця №{startSeat}");
                            foundSequence = true;
                            break; // Знайдено першу підходящу серію
                        }
                    }
                    else
                    {
                        consecutiveFree = 0; // Переривання серії при зустрічі зайнятого місця
                    }
                }
                if (foundSequence) break;
            }


            if (!foundSequence && totalFree > 0)
            {
                Console.WriteLine($"Місць поруч ({wanted} поспіль) немає.");
            }
        }


        static void TestTask5()
        {
            Console.WriteLine("=================== 5.1: Звичайний зал ===================");
            int[,] hall1 = {
                { 1, 1, 0, 0, 1 },
                { 1, 0, 0, 0, 0 },
                { 0, 1, 1, 0, 1 }
            };
            CinemaHall(hall1, 3);


            Console.WriteLine("\n=================== 5.2: Зал без розв'язку ===================");
            int[,] hall2 = {
                { 1, 0, 1, 0, 1 },
                { 0, 1, 0, 1, 0 }
            };
            CinemaHall(hall2, 2);


            Console.WriteLine("\n=================== 5.3: Повністю заповнений зал ===================");
            int[,] hall3 = {
                { 1, 1, 1 },
                { 1, 1, 1 }
            };
            CinemaHall(hall3, 1);
        }
        #endregion
    }
}