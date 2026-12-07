using System;

namespace RoundaboutSim.Sim
{
    /// <summary>Нэмэлт №9: статистик, тайлан (HashTable-аас уншина).</summary>
    public static class Report
    {
        public static void Print(Simulation sim)
        {
            // Chiglel bur deer irsen, garsan, huleej bui mashin bolon yavganii medeelliig negtgen haruulna.
            Statistics st = sim.Stats;
            Console.WriteLine();
            Console.WriteLine("======== ТАЙЛАН (алхам " + sim.Step + ", seed " + sim.Config.Seed + ") ========");
            Console.WriteLine("Чиглэл   | Ирсэн | Нэвтэрсэн | Хүлээж буй | Дундаж хүлээлт | Max хүлээлт | Дундаж дараалал | Max дараалал");
            int busiestDelay = 0, busiestQ = 0;
            int bestDelayVal = -1, bestQVal = -1;
            for (int a = 0; a < Simulation.Arms; a++)
            {
                int arrived = sim.Arrived(a);
                int totalDelay = st.Get("waitSum:" + a) + sim.QueuedWait(a);
                double avgWait = arrived == 0 ? 0 : (double)totalDelay / arrived;
                double avgQ = sim.Step == 0 ? 0 : (double)st.Get("qSum:" + a) / sim.Step;
                int maxQ = st.Get("maxQ:" + a);
                Console.WriteLine(Simulation.ArmNames[a].PadRight(8) + " | "
                    + arrived.ToString().PadLeft(5) + " | "
                    + sim.Passed(a).ToString().PadLeft(9) + " | "
                    + sim.Queues[a].Count.ToString().PadLeft(10) + " | "
                    + avgWait.ToString("F2").PadLeft(14) + " | "
                    + st.Get("maxWait:" + a).ToString().PadLeft(11) + " | "
                    + avgQ.ToString("F2").PadLeft(15) + " | "
                    + maxQ.ToString().PadLeft(12));
                if (totalDelay > bestDelayVal) { bestDelayVal = totalDelay; busiestDelay = a; }
                if (maxQ > bestQVal) { bestQVal = maxQ; busiestQ = a; }
            }
            Console.WriteLine("Нийт нэвтэрсэн: " + sim.TotalPassed() + ", тойрог дотор: " + sim.OnRingCount()
                + ", дундаж хүлээлт: " + sim.AverageDelay().ToString("F2") + " сек");
            Console.WriteLine("Хамгийн ачаалалтай чиглэл (нийт саатлаар): " + Simulation.ArmNames[busiestDelay]
                + "; (дарааллын оргилоор): " + Simulation.ArmNames[busiestQ]);
            Console.WriteLine("Осол: " + st.Get("accidents") + ", дахин чиглүүлсэн машин: " + st.Get("reroutes"));

            Console.WriteLine("Гарал -> очих матриц (нэвтэрсэн машин):");
            Console.WriteLine("Явган хүний гарцын мэдээлэл:");
            for (int a = 0; a < Simulation.Arms; a++)
            {
                PedestrianCrossing crossing = sim.Crossings[a];
                Console.WriteLine("  " + Simulation.ArmNames[a] + ": "
                    + (crossing.IsWalkSignal ? "ногоон дохио ассан" : "явган хүний дохио улаан")
                    + ", дараалалд хүлээж буй хүн " + crossing.WaitingPeople
                    + ", хүлээж буй бүлэг " + crossing.WaitingGroups
                    + ", гарцаар нэвтэрсэн хүн " + crossing.TotalCrossed);
            }

            Console.Write("          ");
            for (int d = 0; d < Simulation.Arms; d++) Console.Write(Simulation.ArmNames[d].PadLeft(8));
            Console.WriteLine();
            for (int o = 0; o < Simulation.Arms; o++)
            {
                Console.Write(Simulation.ArmNames[o].PadRight(10));
                for (int d = 0; d < Simulation.Arms; d++)
                    Console.Write(st.Get("od:" + o + ">" + d).ToString().PadLeft(8));
                Console.WriteLine();
            }
        }
    }
}
