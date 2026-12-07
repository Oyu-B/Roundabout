using System;

namespace RoundaboutSim.Sim
{
    public enum LightState { Red, Yellow, Green }

    /// <summary>
    /// Тойргийн орц дахь гэрлэн дохио (тойргийн орцыг тохируулдаг "metered" систем).
    /// Хоёр бүлэг: 0 = Хойд+Урд (чиглэл 0,2), 1 = Баруун+Зүүн (чиглэл 1,3).
    /// Идэвхтэй бүлэг: ногоон -> шар, дараа нь бусад бүлэг ногоон болно (нөгөө бүлэг улаан).
    /// Нэмэлт №1 (ухаалаг): ногоон хугацаа = MinGreen + (бүлгийн дарааллын нийт урт), [Min, Max]-аар хязгаарлана.
    /// </summary>
    public class TrafficLight
    {
        public int GreenGroup { get; private set; }
        public bool IsYellow { get; private set; }
        public int Remaining { get; private set; }
        public int GreenTime { get; private set; }
        public int YellowTime { get; private set; }
        public bool Smart { get; private set; }
        public int MinGreen { get; private set; }
        public int MaxGreen { get; private set; }

        public TrafficLight(int green, int yellow, bool smart, int minGreen, int maxGreen)
        {
            Configure(green, yellow, smart, minGreen, maxGreen);
            GreenGroup = 0;
            IsYellow = false;
            // +1: эхний алхамд Tick() нэг хасдаг тул ногоон яг GreenTime алхам үргэлжилнэ.
            Remaining = (smart ? minGreen : green) + 1;
        }

        /// <summary>Хугацааг ажиллаж байх явцад өөрчилнэ (дараагийн фазаас хүчинтэй).</summary>
        public void Configure(int green, int yellow, bool smart, int minGreen, int maxGreen)
        {
            // Hugatsaany utgiig hyazgaart ni shalgaad, dohionii shine tohirgoog hadgalna.
            if (green < 1 || green > SimConfig.MaxGreenLimit || yellow < 1 ||
                minGreen < 1 || maxGreen < minGreen || maxGreen > SimConfig.MaxGreenLimit)
                throw new ArgumentException("Гэрлийн хугацаа буруу");
            GreenTime = green;
            YellowTime = yellow;
            Smart = smart;
            MinGreen = minGreen;
            MaxGreen = maxGreen;
        }

        public LightState StateOf(int arm)
        {
            // Odoo ene orts ulaan, shar esvel nogoon gerliin ali tuluvtei baigaag butsaana.
            if (arm % 2 != GreenGroup) return LightState.Red;
            return IsYellow ? LightState.Yellow : LightState.Green;
        }

        public bool CanEnter(int arm)
        {
            // Mashin zuvhun uuriin buleg nogoon, shar bish ued orj bolno.
            return arm % 2 == GreenGroup && !IsYellow;
        }

        public int ComputeGreen(int group, int[] queueLen, bool[] armOpen)
        {
            // Smart gorimd daraalalyn urtaar nogoonii hugatsaag tootsoj, MaxGreen-eer hyazgaarlana.
            if (!Smart) return GreenTime;
            int q = 0;
            if (armOpen[group]) q += queueLen[group];
            if (armOpen[group + 2]) q += queueLen[group + 2];
            int g = MinGreen + q;
            if (g > MaxGreen) g = MaxGreen;
            return g;
        }

        /// <summary>Симуляцын алхам 2: үлдсэн хугацааг 1-ээр хасна, дуусвал дараагийн төлөвт шилжинэ.</summary>
        public void Tick(int[] queueLen, bool[] armOpen)
        {
            // Neg alham unguruulj, nogoon -> shar -> daraagiin bulegiin nogoon tulviig solino.
            int g = GreenGroup;
            // Идэвхтэй бүлгийн хоёр чиглэл хоёулаа хаагдсан бол ногоон хугацааг дуусгана (нэмэлт №7)
            if (!IsYellow && !armOpen[g] && !armOpen[g + 2] && (armOpen[1 - g] || armOpen[3 - g]))
                Remaining = 1;

            Remaining--;
            if (Remaining > 0) return;

            if (!IsYellow)
            {
                IsYellow = true;
                Remaining = YellowTime;
            }
            else
            {
                int next = 1 - GreenGroup;
                if (armOpen[next] || armOpen[next + 2]) GreenGroup = next;
                IsYellow = false;
                Remaining = ComputeGreen(GreenGroup, queueLen, armOpen);
            }
        }
    }
}
