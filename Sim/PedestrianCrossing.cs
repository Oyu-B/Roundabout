using RoundaboutSim.DataStructures;

namespace RoundaboutSim.Sim
{
    /// <summary>
    /// Neg chigleliin yavgan garcyg zagvarlana.
    /// Tovch darahad huseltuudiig daraalald oruulj, mashinii gerel ulaan ued yavgan nogoon asna.
    /// Neg buleg yavgan zorchiigch simulation-ii 5 alhamd garcaar nevterne.
    /// </summary>
    public class PedestrianCrossing
    {
        // Yavganii nogoon dohio simulation-ii 5 alham urgeljilne.
        public const int WalkDuration = 5;

        // Tovch darsan huseltiig irsen daraallaar ni hadgalna.
        private readonly CircularQueue<int> requests = new CircularQueue<int>();
        private int crossingGroupSize;

        public bool IsWalkSignal { get; private set; }
        public int Remaining { get; private set; }
        public int WaitingGroups { get { return requests.Count; } }
        public int WaitingPeople { get; private set; }
        public int TotalCrossed { get; private set; }

        public bool PressButton(int people)
        {
            // Huni too buruu bol huseltiig avahgui; zuv bol daraalald nemne.
            if (people < 1) return false;
            requests.Enqueue(people); // Huseltiig FIFO daraalald nemne.
            WaitingPeople += people; // Huleej bui hunii niit toog shinechilne.
            return true;
        }

        public void Tick(bool vehicleSignalIsRed)
        {
            // Gartsaar yavj bui bulegiin hugatsaag toolood, duusmagts nevtersen hund nemne.
            if (IsWalkSignal)
            {
                Remaining--;
                if (Remaining <= 0)
                {
                    IsWalkSignal = false;
                    Remaining = 0;
                    TotalCrossed += crossingGroupSize; // Gartsaar garsan humuusiig niit dund nemne.
                    crossingGroupSize = 0;
                }
                return;
            }

            // Mashinii gerel ulaan bish esvel huselt baihgui bol yavgan nogoon asahgui.
            if (!vehicleSignalIsRed || requests.IsEmpty) return;

            crossingGroupSize = requests.Dequeue(); // Hamgiin turuund huselt ugsen bulegiig eeljind avna.
            WaitingPeople -= crossingGroupSize;
            Remaining = WalkDuration;
            IsWalkSignal = true;
        }
    }
}
