using System;
using RoundaboutSim.DataStructures;

namespace RoundaboutSim.Sim
{
    /// <summary>
    /// Нэмэлт №5: Хугацааны оновчлол. Нэг seed-ээр өөр өөр гэрлийн тохиргоог туршиж,
    /// дундаж хүлээлтээр харьцуулна. Үр дүнг HashTable (нэр -> дундаж хүлээлт) дотор хадгалж,
    /// нэрсийн массивыг өөрийн insertion sort-оор эрэмбэлнэ.
    /// </summary>
    public static class Optimizer
    {
        public static string Run(SimConfig baseCfg, int steps, bool print)
        {
            int[] greens = { 10, 15, 20, 25, 30, 40 };
            int total = greens.Length + 2;
            string[] names = new string[total];
            HashTable<double> delays = new HashTable<double>();
            HashTable<int> passed = new HashTable<int>();

            for (int i = 0; i < total; i++)
            {
                SimConfig cfg = baseCfg.Clone();
                string name;
                if (i < greens.Length)
                {
                    cfg.Smart = false;
                    cfg.GreenTime = greens[i];
                    name = "Тогтмол " + greens[i] + "с";
                }
                else if (i == greens.Length)
                {
                    cfg.Smart = true; cfg.MinGreen = 5; cfg.MaxGreen = 30;
                    name = "Ухаалаг 5..30с";
                }
                else
                {
                    cfg.Smart = true; cfg.MinGreen = 8; cfg.MaxGreen = 40;
                    name = "Ухаалаг 8..40с";
                }
                Simulation sim = new Simulation(cfg);
                sim.RunSteps(steps);
                names[i] = name;
                delays.Put(name, sim.AverageDelay());
                passed.Put(name, sim.TotalPassed());
            }

            // Insertion sort: дундаж хүлээлт өсөхөөр
            for (int i = 1; i < total; i++)
            {
                string key = names[i];
                double v = delays.Get(key);
                int j = i - 1;
                while (j >= 0 && delays.Get(names[j]) > v) { names[j + 1] = names[j]; j--; }
                names[j + 1] = key;
            }

            if (print)
            {
                Console.WriteLine();
                Console.WriteLine("==== Хугацааны оновчлол (seed " + baseCfg.Seed + ", " + steps + " алхам) ====");
                Console.WriteLine("Эрэмбэ | Тохиргоо          | Дундаж хүлээлт (сек) | Нэвтэрсэн");
                for (int i = 0; i < total; i++)
                    Console.WriteLine((i + 1).ToString().PadLeft(6) + " | " + names[i].PadRight(17) + " | "
                        + delays.Get(names[i]).ToString("F2").PadLeft(20) + " | " + passed.Get(names[i]).ToString().PadLeft(9));
                Console.WriteLine("Хамгийн сайн тохиргоо: " + names[0]);
            }
            return names[0];
        }
    }
}
