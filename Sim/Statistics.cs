using RoundaboutSim.DataStructures;

namespace RoundaboutSim.Sim
{
    /// <summary>
    /// Нэмэлт №9: Статистик. Бүх тоолуурыг өөрийн HashTable дотор "төрөл:чиглэл" түлхүүрээр хадгална.
    /// Жишээ түлхүүр: "arrived:0", "passed:2", "waitSum:1", "od:0>2", "maxQ:3".
    /// </summary>
    public class Statistics
    {
        private readonly HashTable<int> table = new HashTable<int>();

        public void Add(string key, int delta = 1) { table.Put(key, table.GetOrDefault(key, 0) + delta); }
        public void Max(string key, int value) { if (value > table.GetOrDefault(key, 0)) table.Put(key, value); }
        public int Get(string key) { return table.GetOrDefault(key, 0); }

        public void OnArrival(int arm) { Add("arrived:" + arm); }

        public void OnEnter(Car c, int step)
        {
            // Mashin toirogt orson ued huleesen hugatsaag tootsoj, oroltyn medeellig hadgalna.
            int wait = step - c.ArrivalStep;
            Add("entered:" + c.Origin);
            Add("waitSum:" + c.Origin, wait);
            Max("maxWait:" + c.Origin, wait);
        }

        public void OnExit(Car c, int step)
        {
            // Mashin toirog duusgan garah ued yavsan alham bolon chigleliin statistikiig nemne.
            Add("passed:" + c.Origin);                       // ирсэн чиглэлээр нь нэвтэрсэн тоо
            Add("od:" + c.Origin + ">" + c.Dest);            // гарал-очих матриц
            Add("tripSum:" + c.Origin, step - c.EnterStep);  // тойрог дотор өнгөрүүлсэн хугацаа
        }

        public void OnQueueSample(int arm, int len)
        {
            Add("qSum:" + arm, len);
            Max("maxQ:" + arm, len);
        }
    }
}
