using System;
using RoundaboutSim.DataStructures;

namespace RoundaboutSim.Sim
{
    /// <summary>
    /// Тойрог уулзварын алхмат симуляц (1 алхам = 1 секунд).
    ///
    /// Загвар:
    ///  - 4 орц (0=Хойд, 1=Баруун, 2=Урд, 3=Зүүн), орц бүр өөрийн CircularQueue-тэй.
    ///  - Тойрог = 4 нүдтэй массив (Ring[i] = i-р орцын өмнөх тойргийн хэсэг).
    ///    Машин алхам бүрт 1 нүд урагш (i -> i+1, цагийн зүүний эсрэг) явна.
    ///  - Граф: зангилаа 0..3 = орц, 4..7 = тойргийн хэсэг. Зам = орц->тойрог->...->тойрог->орц.
    ///  - Тойрог доторх машин давуу эрхтэй: орцоос зөвхөн тухайн нүд чөлөөтэй үед орно.
    ///
    /// Алхам бүрт: (0) осол шинэчлэх, (1) машин ирэх, (2) гэрэл Tick, (3) тойрог хөдлөх + орц нээх, (4) статистик.
    /// </summary>
    public class Simulation
    {
        public const int Arms = 4;
        public static readonly string[] ArmNames = { "Хойд", "Баруун", "Урд", "Зүүн" };

        public SimConfig Config { get; private set; }
        public int Step { get; private set; }
        public CircularQueue<Car>[] Queues { get; private set; }
        public Car[] Ring { get; private set; }
        public TrafficLight Light { get; private set; }
        public Graph Topology { get; private set; }
        public Statistics Stats { get; private set; }
        public bool[] Closed { get; private set; }
        public PedestrianCrossing[] Crossings { get; private set; }

        private int[] closedLeft;       // >0: үлдсэн алхам, -1: гараар хаасан (OpenArm хүртэл)
        private Random arrivalRnd;      // зөвхөн машин ирэлтэд (seed-ээр давтагдана)
        private Random accidentRnd;     // осолд тусдаа RNG - ирэлтийн дарааллыг эвддэггүй
        private int nextId;

        public Simulation(SimConfig config)
        {
            Config = config;
            Reset();
        }

        /// <summary>Симуляцыг эхнээс нь (ижил seed-ээр) дахин эхлүүлнэ.</summary>
        public void Reset()
        {
            // Simulation-iin alham, daraalal, mashin, osol, random uusegchiig anhnaas ni uusgene.
            Step = 0;
            nextId = 1;
            Queues = new CircularQueue<Car>[Arms];
            for (int i = 0; i < Arms; i++) Queues[i] = new CircularQueue<Car>(16);
            Ring = new Car[Arms];
            Closed = new bool[Arms];
            Crossings = new PedestrianCrossing[Arms];
            for (int i = 0; i < Arms; i++) Crossings[i] = new PedestrianCrossing();
            closedLeft = new int[Arms];
            Stats = new Statistics();
            arrivalRnd = new Random(Config.Seed);
            accidentRnd = new Random(Config.Seed + 7919);
            BuildTopology();
            Light = new TrafficLight(Config.GreenTime, Config.YellowTime, Config.Smart, Config.MinGreen, Config.MaxGreen);
        }

        private void BuildTopology()
        {
            // Orts bolon toirognii hesguudiig graph-iin zanilaa bolgoj, yvah zamaar ni holbono.
            Topology = new Graph(2 * Arms);
            for (int i = 0; i < Arms; i++)
            {
                Topology.AddEdge(i, Arms + i);                     // орц -> тойрог
                Topology.AddEdge(Arms + i, i);                     // тойрог -> гарц
                Topology.AddEdge(Arms + i, Arms + (i + 1) % Arms); // тойргийн дагуу
            }
        }

        // ---------------------------------------------------------------- Алхам

        public void RunSteps(int n)
        {
            for (int i = 0; i < n; i++) StepOnce();
        }

        public void StepOnce()
        {
            // Neg alhamd mashinii irj ireh, osol, gerel, yavgan garts, hudulguun, statistic-iig shinechilne.
            Step++; // Simulation neg hugatsaany alham uragshilna.
            UpdateAccidents();                                   // (0) нэмэлт №7

            for (int d = 0; d < Arms; d++)                       // (1) машин ирэх
            {
                if (arrivalRnd.NextDouble() < Config.P[d])
                {
                    int dest = (d + 1 + arrivalRnd.Next(Arms - 1)) % Arms; // өөрөөсөө бусад 3-аас
                    if (!Closed[d]) EnqueueCar(new Car(nextId++, d, dest, Step));
                }
            }

            bool pedestriansAreCrossing = false;
            // Yavgan hun gartsaar nevtreh ued mashinii gerliin hugatsaag tur zogsoono.
            for (int a = 0; a < Arms; a++)
                pedestriansAreCrossing |= Crossings[a].IsWalkSignal;
            if (!pedestriansAreCrossing)
                Light.Tick(QueueLengths(), OpenArms()); // Yavgan garts ajillahgui ued gerliin tsikliig urgeljluulne.

            for (int a = 0; a < Arms; a++)
                Crossings[a].Tick(Light.StateOf(a) == LightState.Red);              // (2) гэрэл

            MoveRing();                                          // (3) тойрог хөдлөх, гарах
            AdmitCars();                                         //     ногоон орцоос орох

            for (int a = 0; a < Arms; a++)                       // (4) статистик
                Stats.OnQueueSample(a, Queues[a].Count);
        }

        private void EnqueueCar(Car c)
        {
            // Hureh chiglel haagdsan bol neelttei zam haij, mashiniig ortsnii FIFO daraalald nemne.
            if (Closed[c.Dest]) Reroute(c, c.Origin);
            Queues[c.Origin].Enqueue(c);
            Stats.OnArrival(c.Origin);
        }

        /// <summary>Тойрогт байгаа бүх машин 1 нүд урагш; очих гарцдаа хүрсэн нь гарна.</summary>
        private void MoveRing()
        {
            // Mashin buriig toirog deer neg hesgeer uragshluulna; hureh gazart irsniig gargana.
            Car[] next = new Car[Arms];
            for (int i = 0; i < Arms; i++)
            {
                Car c = Ring[i];
                if (c == null) continue;
                if (c.Dest == i && Crossings[i].IsWalkSignal) next[i] = c;
                else if (c.Dest == i) Stats.OnExit(c, Step);
                else next[(i + 1) % Arms] = c;
            }
            Ring = next;
        }

        /// <summary>Ногоон гэрэлтэй, хаагдаагүй орц бүрээс секундэд 1 машин, нүд чөлөөтэй бол.</summary>
        private void AdmitCars()
        {
            // Nogoon gereltei, sul orts bol daraalalyn ehnii mashiniig toirogt oruulna.
            for (int a = 0; a < Arms; a++)
            {
                if (Closed[a] || Crossings[a].IsWalkSignal || !Light.CanEnter(a) || Queues[a].IsEmpty || Ring[a] != null) continue;
                Car c = Queues[a].Dequeue();
                c.EnterStep = Step;
                Stats.OnEnter(c, Step);
                if (Closed[c.Dest]) Reroute(c, a);
                Ring[a] = c;
            }
        }

        // ------------------------------------------- Нэмэлт №7: осол + граф дахин чиглүүлэлт

        public int ClosedCount()
        {
            int k = 0;
            for (int i = 0; i < Arms; i++) if (Closed[i]) k++;
            return k;
        }

        /// <summary>duration &lt;= 0 бол OpenArm дуудах хүртэл хаалттай. Хамгийн ихдээ 2 чиглэл хаагдана.</summary>
        public bool CloseArm(int arm, int duration)
        {
            // Chigleliig haaj graph deer blocked bolgood, uur zamaar yavah mashinuudiig shinechillne.
            if (arm < 0 || arm >= Arms || Closed[arm] || ClosedCount() >= 2) return false;
            Closed[arm] = true;
            closedLeft[arm] = duration > 0 ? duration : -1;
            Topology.SetBlocked(arm, true);
            Stats.Add("accidents");
            RerouteAll();
            return true;
        }

        public void OpenArm(int arm)
        {
            // Haasan chigleliig neegeed graph-iin yvah zamd butsaaj oruulna.
            if (arm < 0 || arm >= Arms || !Closed[arm]) return;
            Closed[arm] = false;
            closedLeft[arm] = 0;
            Topology.SetBlocked(arm, false);
        }

        private void UpdateAccidents()
        {
            // Osliin hugatsaag tootsoj duusaad, tohiruulsan magadlaltai shine osol uusgene.
            for (int a = 0; a < Arms; a++)
            {
                if (Closed[a] && closedLeft[a] > 0)
                {
                    closedLeft[a]--;
                    if (closedLeft[a] == 0) OpenArm(a);
                }
            }
            if (Config.AccidentProb > 0 && accidentRnd.NextDouble() < Config.AccidentProb)
            {
                int arm = accidentRnd.Next(Arms);
                int span = Config.AccidentMax - Config.AccidentMin + 1;
                CloseArm(arm, Config.AccidentMin + accidentRnd.Next(span < 1 ? 1 : span));
            }
        }

        /// <summary>
        /// Очих чиглэл нь хаагдсан машиныг графаар хамгийн ойрын нээлттэй гарц руу чиглүүлнэ.
        /// slot = машин одоо байгаа тойргийн нүд (дарааллын машинд = эх орц).
        /// </summary>
        private void Reroute(Car c, int slot)
        {
            // BFS graph ashiglan haagdsan hureh gazriig orloh hamgiin oir neelttei chigleliig olno.
            int best = -1;
            int bestDist = int.MaxValue;
            for (int a = 0; a < Arms; a++)
            {
                if (a == c.Origin) continue;
                int d = Topology.Distance(Arms + slot, a); // хаагдсан гарц -> -1
                if (d >= 0 && d < bestDist) { best = a; bestDist = d; }
            }
            if (best >= 0 && best != c.Dest)
            {
                c.Dest = best;
                c.Rerouted = true;
                Stats.Add("reroutes");
            }
        }

        private void RerouteAll()
        {
            // Toirog bolon ortsnii daraalald baigaa, haagdsan chiglel ruu yavah mashinuudiig shalgana.
            for (int i = 0; i < Arms; i++)
                if (Ring[i] != null && Closed[Ring[i].Dest]) Reroute(Ring[i], i);
            for (int a = 0; a < Arms; a++)
                for (int k = 0; k < Queues[a].Count; k++)
                {
                    Car c = Queues[a].GetAt(k);
                    if (Closed[c.Dest]) Reroute(c, a);
                }
        }

        // ------------------------------------------------------------ Туслах / харах

        /// <summary>Гараар машин нэмэх (шаардлага 2). Хаалттай чиглэл эсвэл буруу очих чиглэл бол false.</summary>
        public bool AddCar(int arm, int dest)
        {
            // Chigleliin utgiig shalgaad mashiniig simulation-d garaar nemne.
            if (arm < 0 || arm >= Arms || dest < 0 || dest >= Arms || arm == dest || Closed[arm]) return false;
            EnqueueCar(new Car(nextId++, arm, dest, Step));
            return true;
        }

        public bool PressCrosswalkButton(int arm, int people)
        {
            // Zuv chigleliin yavgan gartsnii huseltiig daraalald burtgene.
            if (arm < 0 || arm >= Arms) return false;
            return Crossings[arm].PressButton(people);
        }

        public int[] QueueLengths()
        {
            int[] r = new int[Arms];
            for (int i = 0; i < Arms; i++) r[i] = Queues[i].Count;
            return r;
        }

        public bool[] OpenArms()
        {
            bool[] r = new bool[Arms];
            for (int i = 0; i < Arms; i++) r[i] = !Closed[i];
            return r;
        }

        public int Passed(int arm) { return Stats.Get("passed:" + arm); }
        public int Arrived(int arm) { return Stats.Get("arrived:" + arm); }

        public int OnRingCount()
        {
            int k = 0;
            for (int i = 0; i < Arms; i++) if (Ring[i] != null) k++;
            return k;
        }

        /// <summary>Дараалалд хүлээж буй машинуудын одоогийн хүлээлтийн нийлбэр (секунд).</summary>
        public int QueuedWait(int arm)
        {
            int sum = 0;
            for (int k = 0; k < Queues[arm].Count; k++) sum += Step - Queues[arm].GetAt(k).ArrivalStep;
            return sum;
        }

        /// <summary>Нэг машины дундаж хүлээлт (орсон + одоо хүлээж буй), секундээр.</summary>
        public double AverageDelay()
        {
            long arrived = 0, wait = 0;
            for (int a = 0; a < Arms; a++)
            {
                arrived += Arrived(a);
                wait += Stats.Get("waitSum:" + a) + QueuedWait(a);
            }
            return arrived == 0 ? 0.0 : (double)wait / arrived;
        }

        public int TotalPassed()
        {
            int s = 0;
            for (int a = 0; a < Arms; a++) s += Passed(a);
            return s;
        }
    }
}
