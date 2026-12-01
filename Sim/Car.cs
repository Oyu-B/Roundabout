namespace RoundaboutSim.Sim
{
    /// <summary>Автомашин. Origin/Dest = 0..3 (Хойд, Баруун, Урд, Зүүн).</summary>
    public class Car
    {
        public int Id;
        public int Origin;
        public int Dest;
        public int ArrivalStep;
        public int EnterStep = -1;
        public bool Rerouted;

        public Car(int id, int origin, int dest, int arrivalStep)
        {
            Id = id;
            Origin = origin;
            Dest = dest;
            ArrivalStep = arrivalStep;
        }
    }
}
