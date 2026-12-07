using System;

namespace RoundaboutSim.DataStructures
{
    /// <summary>
    /// Хувилбар E: Circular array (цикл массив) дээр хэрэгжүүлсэн Queue.
    /// Зөвхөн энгийн массив (T[]) ашиглана - бэлэн сан ашиглаагүй.
    /// head = эхний элементийн индекс, (head + count) % length = дараагийн чөлөөт нүд.
    /// </summary>
    public class CircularQueue<T>
    {
        private T[] items;
        private int head;
        private int count;
        private readonly bool autoGrow;

        public CircularQueue(int capacity = 8, bool autoGrow = true)
        {
            if (capacity < 1) throw new ArgumentException("Багтаамж 1-ээс бага байж болохгүй");
            items = new T[capacity];
            this.autoGrow = autoGrow;
        }

        public int Count { get { return count; } }
        public int Capacity { get { return items.Length; } }
        public bool IsEmpty { get { return count == 0; } }
        public bool IsFull { get { return count == items.Length; } }

        /// <summary>O(1) (амортизацитай). Дүүрсэн бол 2 дахин өсгөнө, autoGrow=false бол алдаа.</summary>
        public void Enqueue(T item)
        {
            // Shine elementiig daraalalyn ard nemne; bagtaamj duursen bol massiviig usgunu.
            if (count == items.Length)
            {
                if (!autoGrow) throw new InvalidOperationException("Дараалал дүүрсэн");
                Grow();
            }
            items[(head + count) % items.Length] = item;
            count++;
        }

        /// <summary>O(1). Хоосон бол InvalidOperationException.</summary>
        public T Dequeue()
        {
            // Hamgiin turuund orson elementiig avaad ehleliin indexiig uragshluulna.
            if (count == 0) throw new InvalidOperationException("Дараалал хоосон");
            T value = items[head];
            items[head] = default(T);
            head = (head + 1) % items.Length;
            count--;
            return value;
        }

        public bool TryDequeue(out T item)
        {
            if (count == 0) { item = default(T); return false; }
            item = Dequeue();
            return true;
        }

        /// <summary>O(1). Хасахгүйгээр эхний элементийг харна.</summary>
        public T Peek()
        {
            if (count == 0) throw new InvalidOperationException("Дараалал хоосон");
            return items[head];
        }

        /// <summary>O(1). index = 0 нь дарааллын толгой.</summary>
        public T GetAt(int index)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException("index");
            return items[(head + index) % items.Length];
        }

        /// <summary>O(n). Олдохгүй бол -1.</summary>
        public int IndexOf(T item)
        {
            for (int i = 0; i < count; i++)
                if (object.Equals(items[(head + i) % items.Length], item)) return i;
            return -1;
        }

        public bool Contains(T item) { return IndexOf(item) >= 0; }

        /// <summary>O(n)</summary>
        public void Clear()
        {
            for (int i = 0; i < count; i++) items[(head + i) % items.Length] = default(T);
            head = 0;
            count = 0;
        }

        private void Grow()
        {
            // Huuchin elementuudiig FIFO daraalal aldagduulahgui tom massiv ruu huulna.
            T[] bigger = new T[items.Length * 2];
            for (int i = 0; i < count; i++) bigger[i] = items[(head + i) % items.Length];
            items = bigger;
            head = 0;
        }
    }
}
