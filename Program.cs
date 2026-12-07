using System;
using System.Globalization;
using System.Threading;
using RoundaboutSim.Sim;
using RoundaboutSim.Tests;

namespace RoundaboutSim
{
    public static class Program
    {
        private static SimConfig cfg = new SimConfig();
        private static Simulation sim;

        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            // Argument ugvul command-line gorimoor; uguhgui bol undsen tseseer ajilluulna.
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
                    case "10": PedestrianMenu(); break;
                    case "0": return 0;
                    default: Console.WriteLine("Буруу сонголт."); break;
                }
            }
            return 0;
        }


        private static int RunCli(string[] args)
        {
            // Command-line songoltuudiig unshaad simulation, test esvel optimization ajilluulna.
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
                else if (a == "--green") { cfg.GreenTime = ClampGreen(ParseInt(next, cfg.GreenTime)); i++; }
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


        private static void PrintMenu()
        {
            Console.WriteLine();
            Console.WriteLine("      ТОЙРОГ УУЛЗВАР      ");
            Console.WriteLine("1. Тохиргоо (seed, магадлал, гэрлийн хугацаа, ухаалаг гэрэл, осол)");
            Console.WriteLine("2. Симуляц эхлүүлэх / үргэлжлүүлэх (дурын товчоор зогсооно)");
            Console.WriteLine("3. Нэг алхам хийх");
            Console.WriteLine("4. Дахин эхлүүлэх (ижил seed)");
            Console.WriteLine("5. Гараар машин нэмэх");
            Console.WriteLine("6. Осол: чиглэл хаах / нээх");
            Console.WriteLine("7. Статистик тайлан");
            Console.WriteLine("8. Хугацааны оновчлол (тохиргоо харьцуулах)");
            Console.WriteLine("9. Тест ажиллуулах");
            Console.WriteLine("10. Явган хүний гарцын товч дарах");
            Console.WriteLine("0. Гарах");
            Console.Write("Сонголт: ");
        }

        private static void ConfigMenu()
        {
            // Mashin oroh magadlal, gerliin hugatsaa, smart gorim, osliin magadlaliig tohiruulna.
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
            green = ClampGreen(green);
            minG = ClampGreen(minG);
            maxG = Math.Max(minG, ClampGreen(maxG));
            cfg.GreenTime = green; cfg.YellowTime = yellow; cfg.Smart = smart; cfg.MinGreen = minG; cfg.MaxGreen = maxG;
            cfg.AccidentProb = Clamp01(ReadDouble("Санамсаргүй осол гарах магадлал (алхам бүрт, 0 = байхгүй)", cfg.AccidentProb));

            sim.Light.Configure(green, yellow, smart, minG, maxG);
            if (cfg.Seed != oldSeed)
            {
                sim.Reset();
                Console.WriteLine("Seed өөрчлөгдсөн тул симуляц дахин эхэллээ.");
            }
            else Console.WriteLine("Тохиргоо хадгалагдлаа (гэрлийн хугацаа дараагийн фазаас).");
        }

        private static void RunInteractive()
        {
            // Simulation-iig songoson alhmuudaar ajilluulj, alham buriin tulviig delgetsend haruulna.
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

        private static void PedestrianMenu()
        {
            // Chiglelees songoj, yavgan zorchiigchdiin tovchnii huseltiig daraalald burtgene.
            Console.WriteLine("Явган хүний гарцын товч дарах чиглэлийг сонгоно уу:");
            for (int i = 0; i < Simulation.Arms; i++)
            {
                PedestrianCrossing crossing = sim.Crossings[i];
                string signal = crossing.IsWalkSignal
                    ? "ЯВЖ БОЛНО (" + crossing.Remaining + " алхам үлдсэн)"
                    : "ХҮЛЭЭНЭ";
                Console.WriteLine(i + ". " + Simulation.ArmNames[i] + " — " + signal
                    + ", хүлээж буй хүн: " + crossing.WaitingPeople);
            }

            int arm = ReadArm("Гарцын чиглэлийн дугаар");
            if (arm < 0 || arm >= Simulation.Arms) { Console.WriteLine("Чиглэлийн дугаар 0-3-ын хооронд байх ёстой."); return; }
            int people = ReadInt("Товч дарж хүлээх хүний тоо", 1);
            if (sim.PressCrosswalkButton(arm, people))
                Console.WriteLine(people + " явган зорчигчийн хүсэлтийг дараалалд бүртгэлээ. Машины гэрэл улаан болох үед явган хүний ногоон дохио асна.");
            else
                Console.WriteLine("Хүний тоо 1-ээс бага байна. Хүсэлтийг бүртгэсэнгүй.");
        }

        private static void AddCarMenu()
        {
            // Oroh bolon hureh chigleliig avaad simulation-d garaar neg mashin nemne.
            int arm = ReadArm("Ирэх чиглэл");
            int dest = ReadArm("Очих чиглэл");
            Console.WriteLine(sim.AddCar(arm, dest) ? "Машин нэмэгдлээ." : "Нэмэх боломжгүй (хаалттай чиглэл эсвэл эх = очих).");
        }

        private static void AccidentMenu()
        {
            // Chiglel haah/neeh uildliig songuulj, bolomjtoi chigleluudees negiig ni avna.
            Console.WriteLine("Чиглэлийн төлөв:");
            for (int i = 0; i < Simulation.Arms; i++)
                Console.WriteLine(i + ". " + Simulation.ArmNames[i] + " — " + (sim.Closed[i] ? "ХААЛТТАЙ" : "НЭЭЛТТЭЙ"));

            string action = ReadLine("[c] чиглэл хаах, [o] чиглэл нээх", "c").ToLowerInvariant();
            if (action != "c" && action != "o")
            {
                Console.WriteLine("Сонголт буруу байна.");
                return;
            }

            bool opening = action == "o";
            bool[] selectable = new bool[Simulation.Arms];
            bool hasSelectable = false;
            for (int i = 0; i < Simulation.Arms; i++)
            {
                selectable[i] = opening ? sim.Closed[i] : !sim.Closed[i];
                if (selectable[i]) hasSelectable = true;
            }

            if (!hasSelectable)
            {
                Console.WriteLine(opening ? "Нээх хаалттай чиглэл алга." : "Хаах нээлттэй чиглэл алга.");
                return;
            }

            if (!opening && sim.ClosedCount() >= 2)
            {
                Console.WriteLine("Хамгийн ихдээ 2 чиглэлийг зэрэг хааж болно.");
                return;
            }

            Console.WriteLine(opening ? "Нээх хаалттай чиглэлээс сонгоно уу:" : "Хаах нээлттэй чиглэлээс сонгоно уу:");
            for (int i = 0; i < Simulation.Arms; i++)
                if (selectable[i]) Console.WriteLine(i + ". " + Simulation.ArmNames[i]);

            int arm = ReadListedArm(selectable);
            if (arm < 0) return;

            if (opening)
            {
                sim.OpenArm(arm);
                Console.WriteLine(Simulation.ArmNames[arm] + " чиглэлийг нээлээ.");
                return;
            }

            int duration = ReadInt("Хаалттай байх хугацаа (алхам, 0 = гараар нээх хүртэл)", 20);
            bool closed = sim.CloseArm(arm, duration);
            Console.WriteLine(closed
                ? Simulation.ArmNames[arm] + " чиглэлийг хаалаа. Энэ чиглэлээр зорчихоор байсан машинууд нээлттэй өөр чиглэлээр явна."
                : "Чиглэлийг хааж чадсангүй.");
        }

        private static int ReadListedArm(bool[] selectable)
        {
            // Chigleliig sumtai tovchoor songono; terminal demjihgui bol dugaar oruulna.
            int[] choices = new int[selectable.Length];
            int choiceCount = 0;
            for (int i = 0; i < selectable.Length; i++)
                if (selectable[i]) choices[choiceCount++] = i;

            if (choiceCount == 0) return -1;

            if (Console.IsInputRedirected || Console.IsOutputRedirected)
                return ReadListedArmByNumber(choices, choiceCount);

            Console.WriteLine("↑/↓ суммаар сонгоно, Enter-ээр батална, Esc-ээр буцна.");
            int selected = 0;
            int menuTop = Console.CursorTop;

            while (true)
            {
                Console.SetCursorPosition(0, menuTop);
                for (int i = 0; i < choiceCount; i++)
                {
                    Console.Write("  ");
                    if (i == selected)
                    {
                        Console.BackgroundColor = ConsoleColor.DarkCyan;
                        Console.ForegroundColor = ConsoleColor.White;
                    }

                    Console.Write("[ " + Simulation.ArmNames[choices[i]] + " ]");

                    if (i == selected) Console.ResetColor();
                    int padding = Math.Max(0, Console.WindowWidth - Console.CursorLeft - 1);
                    Console.WriteLine(new string(' ', padding));
                }

                ConsoleKey key = Console.ReadKey(true).Key;
                if (key == ConsoleKey.UpArrow)
                    selected = (selected - 1 + choiceCount) % choiceCount;
                else if (key == ConsoleKey.DownArrow)
                    selected = (selected + 1) % choiceCount;
                else if (key == ConsoleKey.Enter)
                    return choices[selected];
                else if (key == ConsoleKey.Escape)
                    return -1;
            }
        }
        private static int ReadListedArmByNumber(int[] choices, int choiceCount)
        {
            while (true)
            {
                Console.Write("Жагсаалтаас чиглэлийн дугаарыг оруулна уу: ");
                string input = Console.ReadLine();
                if (input == null) return -1;

                int arm;
                if (int.TryParse(input, out arm))
                    for (int i = 0; i < choiceCount; i++)
                        if (choices[i] == arm) return arm;

                Console.WriteLine("Жагсаалтад байгаа дугаараас сонгоно уу.");
            }
        }

        private static void Render()
        {
            // Gerel, mashinii daraalal, toirog deerh mashin, yavganii dohionii tulviig haruulna.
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
            for (int a = 0; a < Simulation.Arms; a++)
            {
                PedestrianCrossing crossing = sim.Crossings[a];
                Console.WriteLine("  Явган хүний дохио: " + (crossing.IsWalkSignal ? "ногоон (" + crossing.Remaining + " алхам үлдсэн)" : "улаан") + "; хүлээж буй хүн: " + crossing.WaitingPeople);
            }
            Console.WriteLine(ring);
        }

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

        private static int ClampGreen(int seconds)
        {
            return Math.Max(1, Math.Min(SimConfig.MaxGreenLimit, seconds));
        }
    }
}
