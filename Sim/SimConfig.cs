namespace RoundaboutSim.Sim
{
    /// <summary>Симуляцын тохиргоо. Нэг seed + нэг тохиргоо = үргэлж ижил үр дүн.</summary>
    public class SimConfig
    {
        public int Seed = 42;
        public double[] P = new double[] { 0.3, 0.3, 0.3, 0.3 };   // чиглэл бүрийн ирэх магадлал
        public int GreenTime = 20;
        public int YellowTime = 3;
        public bool Smart = false;      // Нэмэлт №1: ухаалаг гэрлэн дохио
        public int MinGreen = 8;
        public int MaxGreen = 40;
        public double AccidentProb = 0; // Нэмэлт №7: алхам бүрт осол гарах магадлал
        public int AccidentMin = 15;
        public int AccidentMax = 30;

        public SimConfig Clone()
        {
            SimConfig c = (SimConfig)MemberwiseClone();
            c.P = new double[] { P[0], P[1], P[2], P[3] };
            return c;
        }
    }
}
