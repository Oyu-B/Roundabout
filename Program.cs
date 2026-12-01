using System;
using System.Globalization;
using System.Threading;
using RoundaboutSim.Sim;
using RoundaboutSim.Tests;

namespace RoundaboutSim
{
    /// <summary>
    /// DSA221 төсөл - Хувилбар E: Тойрог уулзварын симуляц (Console).
    /// Интерактив: dotnet run
    /// Тест:       dotnet run -- --test
    /// Багц:       dotnet run -- --run --seed 42 --steps 100 --p 0.3
    /// Оновчлол:   dotnet run -- --optimize --seed 42 --steps 500
    /// </summary>
    public static class Program
    {
        private static SimConfig cfg = new SimConfig();
        private static Simulation sim;

        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Length > 0) return RunCli(args);

            sim = new Simulation(cfg);
            while (true)
            {
                PrintMenu();
                string choice = Console.ReadLine();
                if (choice == null) break;
                switch (choice.Trim())
                {
                    case "1": ConfigMenu(); break;
                    case "2": RunInteractive(); break;
                    case "3": sim.StepOnce(); Render(); break;
                    case "4": sim.Reset(); Console.WriteLine("Симуляц дахин эхэллээ (seed " + cfg.Seed + ")."); break;
                    case "5": AddCarMenu(); break;
                    case "6": AccidentMenu(); break;
                    case "7": Report.Print(sim); break;
                    case "8": Optimizer.Run(cfg, ReadInt("Алхмын тоо", 500), true); break;
                    case "9": TestRunner.RunAll(); break;
                    case "0": return 0;
                    default: Console.WriteLine("Буруу сонголт."); break;
                }
            }
            return 0;
        }

        // ------------------------------------------------------------------ CLI

        private static int RunCli(string[] args)
        {
            int steps = 100;
            bool run = false, optimize = false, test = false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string next = i + 1 < args.Length ? args[i + 1] : "";
                if (a == "--test") test = true;
                else if (a == "--run") run = true;
                else if (a == "--optimize") optimize = true;
                else if (a == "--smart") cfg.Smart = true;
                else if (a == "--seed") { cfg.Seed = ParseInt(next, cfg.Seed); i++; }
                else if (a == "--steps") { steps = ParseInt(next, steps); i++; }
                else if (a == "--green") { cfg.GreenTime = ParseInt(next, cfg.GreenTime); i++; }
                else if (a == "--yellow") { cfg.YellowTime = ParseInt(next, cfg.YellowTime); i++; }
                else if (a == "--accident") { cfg.AccidentProb = ParseDouble(next, 0); i++; }
                else if (a == "--p")
                {
                    double p = ParseDouble(next, 0.3);
                    cfg.P = new double[] { p, p, p, p };
                    i++;
                }
            }
            if (test) return TestRunner.RunAll() == 0 ? 0 : 1;
            if (optimize) { Optimizer.Run(cfg, steps, true); return 0; }
            if (run)
            {
                sim = new Simulation(cfg);
                sim.RunSteps(steps);
                Report.Print(sim);
                return 0;
            }
            Console.WriteLine("Хэрэглээ: --test | --run | --optimize  [--seed N] [--steps N] [--p 0.3] [--green N] [--yellow N] [--smart] [--accident p]");
            return 0;
        }

        // ------------------------------------------------------------------ Цэс

        private static void PrintMenu()
        {
            Console.WriteLine();
            Console.WriteLine("===== ТОЙРОГ УУЛЗВАР (алхам " + sim.Step + ") =====");
            Console.WriteLine("1. Тохиргоо (seed, магадлал, гэрлийн хугацаа, ухаалаг гэрэл, осол)");
            Console.WriteLine("2. Симуляц эхлүүлэх / үргэлжлүүлэх (дурын товчоор зогсооно)");
            Console.WriteLine("3. Нэг алхам хийх");
            Console.WriteLine("4. Дахин эхлүүлэх (ижил seed)");
            Console.WriteLine("5. Гараар машин нэмэх");
            Console.WriteLine("6. Осол: чиглэл хаах / нээх");
            Console.WriteLine("7. Статистик тайлан");
            Console.WriteLine("8. Хугацааны оновчлол (тохиргоо харьцуулах)");
            Console.WriteLine("9. Тест ажиллуулах");
            Console.WriteLine("0. Гарах");
            Console.Write("Сонголт: ");
        }

        private static void ConfigMenu()
        {
            int oldSeed = cfg.Seed;
            cfg.Seed = ReadInt("Seed", cfg.Seed);
            string pAll = ReadLine("Бүх чиглэлийн ирэх магадлал 0..1 (хоосон = чиглэл тус бүрээр)", "");
            if (pAll.Length > 0)
            {
                double p = Clamp01(ParseDouble(pAll, 0.3));
                cfg.P = new double[] { p, p, p, p };
            }
            else
            {
                for (int i = 0; i < 4; i++)
                    cfg.P[i] = Clamp01(ReadDouble("  " + Simulation.ArmNames[i] + " магадлал", cfg.P[i]));
            }
            int green = Math.Max(1, ReadInt("Ногоон хугацаа (сек)", cfg.GreenTime));
            int yellow = Math.Max(1, ReadInt("Шар хугацаа (сек)", cfg.YellowTime));
            string smartText = ReadLine("Ухаалаг гэрэл? (y/n)", cfg.Smart ? "y" : "n");
            bool smart = smartText.ToLower() == "y";
            int minG = cfg.MinGreen, maxG = cfg.MaxGreen;
            if (smart)
            {
                minG = Math.Max(1, ReadInt("  Хамгийн бага ногоон", cfg.MinGreen));
                maxG = Math.Max(minG, ReadInt("  Хамгийн их ногоон", cfg.MaxGreen));
            }
            cfg.GreenTime = green; cfg.YellowTime = yellow; cfg.Smart = smart; cfg.MinGreen = minG; cfg.MaxGreen = maxG;
            cfg.AccidentProb = Clamp01(ReadDouble("Санамсаргүй осол гарах магадлал (алхам бүрт, 0 = байхгүй)", cfg.AccidentProb));

            sim.Light.Configure(green, yellow, smart, minG, maxG);   // гэрлийн хугацаа шууд хүчинтэй
            if (cfg.Seed != oldSeed)
            {
                sim.Reset();
                Console.WriteLine("Seed өөрчлөгдсөн тул симуляц дахин эхэллээ.");
            }
            else Console.WriteLine("Тохиргоо хадгалагдлаа (гэрлийн хугацаа дараагийн фазаас).");
        }

        private static void RunInteractive()
        {
            int steps = ReadInt("Хэдэн алхам ажиллуулах", 100);
            int delay = ReadInt("Алхам бүрийн саатал (мс, 0 = саатуулахгүй)", 300);
            if (delay > 0) Console.WriteLine("Зогсоох: дурын товч дарна уу.");
            for (int i = 0; i < steps; i++)
            {
                sim.StepOnce();
                if (delay > 0)
                {
                    Render();
                    Thread.Sleep(delay);
                    if (KeyPressed()) { Console.WriteLine("-- Зогслоо (2-оор үргэлжлүүлнэ) --"); return; }
                }
            }
            if (delay == 0) Render();
            Report.Print(sim);
        }

        private static void AddCarMenu()
        {
            int arm = ReadArm("Ирэх чиглэл");
            int dest = ReadArm("Очих чиглэл");
            Console.WriteLine(sim.AddCar(arm, dest) ? "Машин нэмэгдлээ." : "Нэмэх боломжгүй (хаалттай чиглэл эсвэл эх = очих).");
        }

        private static void AccidentMenu()
        {
            Console.Write("Хаагдсан чиглэл: ");
            bool any = false;
            for (int i = 0; i < 4; i++) if (sim.Closed[i]) { Console.Write(Simulation.ArmNames[i] + " "); any = true; }
            Console.WriteLine(any ? "" : "байхгүй");
            string c = ReadLine("[c] хаах, [o] нээх", "c").ToLower();
            int arm = ReadArm("Чиглэл");
            if (c == "o") { sim.OpenArm(arm); Console.WriteLine("Нээгдлээ."); }
            else
            {
                int dur = ReadInt("Үргэлжлэх хугацаа (алхам, 0 = гараар нээх хүртэл)", 20);
                Console.WriteLine(sim.CloseArm(arm, dur) ? "Осол: чиглэл хаагдлаа, машинууд дахин чиглэгдэв." : "Хаах боломжгүй (аль хэдийн хаалттай эсвэл 2 чиглэл хаагдсан).");
            }
        }

        // ------------------------------------------------------------------ Дүрслэл

        private static void Render()
        {
            Console.WriteLine();
            string group = sim.Light.GreenGroup == 0 ? "Хойд-Урд" : "Баруун-Зүүн";
            Console.WriteLine("=== Алхам " + sim.Step + " | Идэвхтэй: " + group + (sim.Light.IsYellow ? " ШАР" : " НОГООН")
                + " (үлдсэн " + sim.Light.Remaining + "с)" + (sim.Light.Smart ? " [ухаалаг]" : "") + " ===");
            Console.WriteLine("Чиглэл   | Гэрэл  | Дараалал | Нэвтэрсэн | Төлөв");
            for (int a = 0; a < 4; a++)
            {
                LightState s = sim.Light.StateOf(a);
                string light = s == LightState.Green ? "НОГООН" : (s == LightState.Yellow ? "ШАР" : "УЛАА");
                Console.WriteLine(Simulation.ArmNames[a].PadRight(8) + " | " + light.PadRight(6) + " | "
                    + sim.Queues[a].Count.ToString().PadLeft(8) + " | " + sim.Passed(a).ToString().PadLeft(9)
                    + " | " + (sim.Closed[a] ? "ОСОЛ (хаалттай)" : "нээлттэй"));
            }
            string ring = "Тойрог (цагийн зүүний эсрэг): ";
            for (int i = 0; i < 4; i++)
            {
                Car c = sim.Ring[i];
                ring += "[" + Simulation.ArmNames[i].Substring(0, 1) + ":" + (c == null ? "." : "#" + c.Id + ">" + Simulation.ArmNames[c.Dest].Substring(0, 1)) + "] ";
            }
            Console.WriteLine(ring);
        }

        // ------------------------------------------------------------------ Оролтын туслахууд

        private static bool KeyPressed()
        {
            try
            {
                if (Console.KeyAvailable) { Console.ReadKey(true); return true; }
            }
            catch (InvalidOperationException) { }   // оролт redirect хийгдсэн үед
            return false;
        }

        private static string ReadLine(string prompt, string def)
        {
            Console.Write(prompt + (def.Length > 0 ? " [" + def + "]" : "") + ": ");
            string s = Console.ReadLine();
            if (s == null || s.Trim().Length == 0) return def;
            return s.Trim();
        }

        private static int ReadInt(string prompt, int def) { return ParseInt(ReadLine(prompt, def.ToString()), def); }

        private static double ReadDouble(string prompt, double def)
        {
            return ParseDouble(ReadLine(prompt, def.ToString(CultureInfo.InvariantCulture)), def);
        }

        private static int ReadArm(string prompt)
        {
            Console.WriteLine("  0=Хойд 1=Баруун 2=Урд 3=Зүүн");
            return ReadInt(prompt, 0);
        }

        private static int ParseInt(string s, int def)
        {
            int v;
            return int.TryParse(s, out v) ? v : def;
        }

        private static double ParseDouble(string s, double def)
        {
            double v;
            return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        private static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
    }
}
