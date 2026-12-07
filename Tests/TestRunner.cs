using System;
using RoundaboutSim.DataStructures;
using RoundaboutSim.Sim;

namespace RoundaboutSim.Tests
{
    /// <summary>Гадны сангүй (xUnit/NUnit ашиглаагүй) энгийн тестийн ажиллуулагч. Ажиллуулах: dotnet run -- --test</summary>
    public static class TestRunner
    {
        private static int passed;
        private static int failed;

        private static void Check(string name, bool condition)
        {
            if (condition) { passed++; Console.WriteLine("  [OK]   " + name); }
            else { failed++; Console.WriteLine("  [FAIL] " + name); }
        }

        private static void Throws<T>(string name, Action action) where T : Exception
        {
            try { action(); }
            catch (Exception e) { Check(name, e is T); return; }
            Check(name + " (алдаа шидээгүй)", false);
        }

        public static int RunAll()
        {
            passed = 0; failed = 0;
            Console.WriteLine("--- CircularQueue ---"); QueueTests();
            Console.WriteLine("--- Graph ---"); GraphTests();
            Console.WriteLine("--- HashTable ---"); HashTableTests();
            Console.WriteLine("--- Симуляц / нэмэлтүүд ---"); SimulationTests();
            Console.WriteLine();
            Console.WriteLine("Нийт: " + (passed + failed) + ", амжилттай: " + passed + ", алдаатай: " + failed);
            return failed;
        }

        // ------------------------------------------------------------ CircularQueue
        private static void QueueTests()
        {
            CircularQueue<int> q = new CircularQueue<int>(4);
            q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
            Check("Q1 FIFO дараалал", q.Dequeue() == 1 && q.Dequeue() == 2 && q.Dequeue() == 3);

            CircularQueue<int> empty = new CircularQueue<int>(2);
            Throws<InvalidOperationException>("Q2 хоосон дарааллаас Dequeue -> алдаа (хязгаар)", delegate { empty.Dequeue(); });
            Throws<InvalidOperationException>("Q2b хоосон дарааллын Peek -> алдаа", delegate { empty.Peek(); });
            int dummy;
            Check("Q2c TryDequeue хоосон -> false", !empty.TryDequeue(out dummy));

            CircularQueue<int> w = new CircularQueue<int>(4, false);
            for (int i = 1; i <= 4; i++) w.Enqueue(i);
            w.Dequeue(); w.Dequeue();
            w.Enqueue(5); w.Enqueue(6);   // массивын төгсгөлөөс эхэнд "эргэнэ"
            Check("Q3 wrap-around: тоо 4, дараалал 3,4,5,6",
                w.Count == 4 && w.Dequeue() == 3 && w.Dequeue() == 4 && w.Dequeue() == 5 && w.Dequeue() == 6);

            CircularQueue<int> full = new CircularQueue<int>(2, false);
            full.Enqueue(1); full.Enqueue(2);
            Check("Q4 IsFull = true", full.IsFull);
            Throws<InvalidOperationException>("Q4b дүүрсэн массивт Enqueue -> алдаа (хязгаар)", delegate { full.Enqueue(3); });

            CircularQueue<int> g = new CircularQueue<int>(2);
            for (int i = 0; i < 100; i++) g.Enqueue(i);
            bool ordered = g.Capacity >= 100;
            for (int i = 0; i < 100; i++) if (g.Dequeue() != i) ordered = false;
            Check("Q5 автоматаар өргөжиж дараалал алдагдаагүй", ordered);

            CircularQueue<int> s = new CircularQueue<int>(4);
            s.Enqueue(10); s.Enqueue(20); s.Enqueue(30);
            Check("Q6 IndexOf байгаа = 1, байхгүй = -1", s.IndexOf(20) == 1 && s.IndexOf(99) == -1);
            Check("Q6b Contains / GetAt", s.Contains(30) && s.GetAt(0) == 10);
            Throws<ArgumentOutOfRangeException>("Q6c GetAt хүрээнээс гадуур -> алдаа", delegate { s.GetAt(3); });

            s.Clear();
            s.Enqueue(7);
            Check("Q7 Clear хийсний дараа дахин ашиглах", s.Count == 1 && s.Peek() == 7);
        }

        // ------------------------------------------------------------ Graph
        private static void GraphTests()
        {
            Graph g = new Graph(5);
            g.AddEdge(0, 1);
            Check("G1 AddEdge чиглэлтэй: 0->1 байна, 1->0 байхгүй", g.HasEdge(0, 1) && !g.HasEdge(1, 0));
            g.AddEdge(0, 1);
            Check("G2 давхардсан холбоос нэмэхэд Neighbors 1", g.Neighbors(0).Length == 1);
            Check("G3 байхгүй холбоос устгахад false", !g.RemoveEdge(3, 4));
            Check("G3b байгаа холбоос устгахад true, дараа нь байхгүй", g.RemoveEdge(0, 1) && !g.HasEdge(0, 1));
            Throws<ArgumentOutOfRangeException>("G4 буруу зангилаа -> алдаа", delegate { g.AddEdge(0, 9); });

            Graph chain = new Graph(4);
            chain.AddEdge(0, 1); chain.AddEdge(1, 2); chain.AddEdge(2, 3);
            int[] p = chain.ShortestPath(0, 3);
            Check("G5 шугаман замын урт 4 зангилаа", p != null && p.Length == 4 && p[0] == 0 && p[3] == 3);
            Check("G5b src == dst бол зам урт 1", chain.ShortestPath(2, 2).Length == 1);
            Check("G6 зам байхгүй (эсрэг чиглэл) -> null, Distance -1", chain.ShortestPath(3, 0) == null && chain.Distance(3, 0) == -1);

            Graph two = new Graph(4);           // 0->1->3 (богино), 0->2->3 (мөн урт 2)
            two.AddEdge(0, 1); two.AddEdge(1, 3); two.AddEdge(0, 2); two.AddEdge(2, 3);
            two.SetBlocked(1, true);
            int[] alt = two.ShortestPath(0, 3);
            Check("G7 хаагдсан зангилааг тойрч өөр замаар явна", alt != null && alt.Length == 3 && alt[1] == 2);
            two.SetBlocked(2, true);
            Check("G7b бүх зам хаагдвал null", two.ShortestPath(0, 3) == null);
            two.SetBlocked(2, false); two.SetBlocked(3, true);
            Check("G7c очих зангилаа хаагдсан бол null", two.ShortestPath(0, 3) == null);

            Simulation sim = new Simulation(new SimConfig());
            Check("G8 тойргийн граф: Хойд->Урд зам 4 холбоос", sim.Topology.Distance(0, 2) == 4);
            Check("G8b Урд->Хойд мөн 4 (нэг чиглэлтэй тойрог)", sim.Topology.Distance(2, 0) == 4);
        }

        // ------------------------------------------------------------ HashTable
        private static void HashTableTests()
        {
            HashTable<int> h = new HashTable<int>();
            h.Put("a", 1); h.Put("b", 2);
            Check("H1 Put/Get", h.Get("a") == 1 && h.Get("b") == 2 && h.Count == 2);

            h.Put("a", 100);
            Check("H2 давхардсан түлхүүр утгыг шинэчилнэ, Count өөрчлөгдөхгүй", h.Get("a") == 100 && h.Count == 2);

            int v;
            Check("H3 байхгүй түлхүүр TryGet -> false", !h.TryGet("zzz", out v));
            Throws<System.Collections.Generic.KeyNotFoundException>("H3b байхгүй түлхүүр Get -> алдаа", delegate { h.Get("zzz"); });
            Check("H3c GetOrDefault", h.GetOrDefault("zzz", -5) == -5);

            Check("H4 Remove байгаа = true, дараа нь ContainsKey = false", h.Remove("a") && !h.ContainsKey("a") && h.Count == 1);
            Check("H4b Remove байхгүй = false", !h.Remove("a"));

            HashTable<int> coll = new HashTable<int>(1, false);   // бүгд нэг хувин -> давхцал
            for (int i = 0; i < 20; i++) coll.Put("k" + i, i);
            bool all = true;
            for (int i = 0; i < 20; i++) if (coll.Get("k" + i) != i) all = false;
            Check("H5 давхцалтай (нэг гинж) 20 түлхүүр зөв олдоно", all);
            Check("H5b гинжний дундаас устгах", coll.Remove("k10") && !coll.ContainsKey("k10") && coll.Get("k9") == 9 && coll.Get("k11") == 11);

            HashTable<int> big = new HashTable<int>(2);
            for (int i = 0; i < 1000; i++) big.Put("key" + i, i * 2);
            bool ok = big.Count == 1000;
            for (int i = 0; i < 1000; i++) if (big.Get("key" + i) != i * 2) ok = false;
            Check("H6 resize: 1000 түлхүүр бүгд олдоно", ok);

            Throws<ArgumentNullException>("H7 null түлхүүр -> алдаа", delegate { h.Put(null, 1); });
            Check("H8 Keys() урт = Count", big.Keys().Length == big.Count);
        }

        // ------------------------------------------------------------ Симуляц / нэмэлтүүд
        private static SimConfig Cfg(int seed, double p)
        {
            SimConfig c = new SimConfig();
            c.Seed = seed;
            c.P = new double[] { p, p, p, p };
            return c;
        }

        private static void SimulationTests()
        {
            Simulation a = new Simulation(Cfg(42, 0.3));
            Simulation b = new Simulation(Cfg(42, 0.3));
            a.RunSteps(100); b.RunSteps(100);
            bool same = true;
            for (int i = 0; i < 4; i++)
                if (a.Arrived(i) != b.Arrived(i) || a.Passed(i) != b.Passed(i) || a.Queues[i].Count != b.Queues[i].Count
                    || a.Stats.Get("waitSum:" + i) != b.Stats.Get("waitSum:" + i)) same = false;
            Check("S1 нэг seed -> яг ижил үр дүн", same);
            a.Reset(); a.RunSteps(100);
            Check("S1b Reset хийж дахин ажиллуулахад ижил", a.TotalPassed() == b.TotalPassed() && a.AverageDelay() == b.AverageDelay());

            Simulation c = new Simulation(Cfg(7, 0.3));
            c.RunSteps(100);
            int arrA = 0, arrC = 0;
            for (int i = 0; i < 4; i++) { arrA += b.Arrived(i); arrC += c.Arrived(i); }
            Check("S2 өөр seed -> өөр ирэлт", arrA != arrC);

            Simulation cons = new Simulation(Cfg(5, 0.4));
            cons.RunSteps(300);
            int arrived = 0, queued = 0;
            for (int i = 0; i < 4; i++) { arrived += cons.Arrived(i); queued += cons.Queues[i].Count; }
            Check("S3 машин алдагдаагүй: ирсэн = нэвтэрсэн + дараалалд + тойрогт",
                arrived == cons.TotalPassed() + queued + cons.OnRingCount());

            SimConfig lc = Cfg(1, 0.0); lc.GreenTime = 5; lc.YellowTime = 2;
            Simulation ls = new Simulation(lc);
            bool seq = true;
            for (int t = 1; t <= 8; t++)
            {
                ls.StepOnce();
                if (t <= 5 && !(ls.Light.GreenGroup == 0 && !ls.Light.IsYellow)) seq = false;
                if ((t == 6 || t == 7) && !(ls.Light.GreenGroup == 0 && ls.Light.IsYellow)) seq = false;
                if (t == 8 && !(ls.Light.GreenGroup == 1 && !ls.Light.IsYellow)) seq = false;
            }
            Check("S4 гэрэл: ногоон 5 -> шар 2 -> нөгөө бүлэг ногоон", seq);

            Simulation red = new Simulation(lc.Clone());
            red.AddCar(1, 3);   // Баруун орц, эхний ногоон Хойд-Урд бүлэгт
            red.RunSteps(5);
            Check("S5 улаан гэрэлтэй орцоос машин орохгүй", red.Queues[1].Count == 1 && red.Stats.Get("entered:1") == 0);

            Simulation acc = new Simulation(Cfg(3, 1.0));
            acc.AddCar(0, 2);
            Car target = acc.Queues[0].Peek();
            Check("S6 ослын чиглэл хаах: CloseArm амжилттай", acc.CloseArm(2, 0));
            Check("S6b очих чиглэл хаагдахад машин дахин чиглэгдэнэ", target.Dest != 2 && target.Rerouted);
            acc.RunSteps(20);
            Check("S6c хаагдсан орцонд шинэ машин орохгүй", acc.Queues[2].Count == 0);
            Check("S6d хамгийн ихдээ 2 чиглэл хаагдана", acc.CloseArm(1, 0) && !acc.CloseArm(3, 0));

            PedestrianCrossing crossing = new PedestrianCrossing();
            Check("P1 Буруу тооны хүнтэй гарцын хүсэлт авахгүй", !crossing.PressButton(0));
            Check("P2 Товч дарахад хүмүүс дараалалд бүртгэгдэнэ",
                crossing.PressButton(3) && crossing.WaitingGroups == 1 && crossing.WaitingPeople == 3);
            crossing.Tick(false);
            Check("P3 Машины гэрэл ногоон үед явган хүний дохио асахгүй", !crossing.IsWalkSignal);
            crossing.Tick(true);
            Check("P4 Машины гэрэл улаан болоход явган хүний ногоон дохио асна",
                crossing.IsWalkSignal && crossing.Remaining == PedestrianCrossing.WalkDuration && crossing.WaitingPeople == 0);
            crossing.Tick(true); crossing.Tick(true); crossing.Tick(true); crossing.Tick(true); crossing.Tick(true);
            Check("P5 Таван алхмын дараа бүлэг гарцыг дуусгаж бүртгэнэ",
                !crossing.IsWalkSignal && crossing.TotalCrossed == 3 && crossing.Remaining == 0);

            Simulation walkSim = new Simulation(Cfg(9, 0.0));
            walkSim.AddCar(0, 1);
            walkSim.PressCrosswalkButton(1, 2);
            walkSim.StepOnce();
            walkSim.StepOnce();
            Check("P6 Явган хүний ногоон асахад автомашины дохио улаан хэвээр байна",
                walkSim.Crossings[1].IsWalkSignal && walkSim.Light.StateOf(1) == LightState.Red);
            Check("P7 Явган хүн гарц дээр байхад машин нэвтрэх цэг дээр хүлээнэ",
                walkSim.Ring[1] != null && walkSim.Ring[1].Dest == 1);

            TrafficLight smart = new TrafficLight(20, 3, true, 8, 40);
            bool[] open = { true, true, true, true };
            Check("S7 ухаалаг гэрэл: дараалалгүй -> MinGreen", smart.ComputeGreen(0, new int[] { 0, 0, 0, 0 }, open) == 8);
            Check("S7b урт дараалал -> MaxGreen-ээр хязгаарлана", smart.ComputeGreen(0, new int[] { 50, 0, 50, 0 }, open) == 40);
            Check("S7c дундаж дараалал -> 8 + 6", smart.ComputeGreen(0, new int[] { 4, 0, 2, 0 }, open) == 14);

            Simulation opt1 = new Simulation(Cfg(42, 0.3));
            string best = Optimizer.Run(Cfg(42, 0.3), 300, false);
            Check("S8 оновчлол хамгийн сайн тохиргоог буцаана", best != null && best.Length > 0 && opt1 != null);
        }
    }
}
