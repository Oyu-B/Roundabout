using System;

namespace RoundaboutSim.DataStructures
{
    /// <summary>
    /// Хэш хүснэгт (түлхүүр = string, утга = TValue). Давхцлыг гинжээр (chaining) шийднэ.
    /// Ачааллын коэффициент 0.75-аас хэтрэхэд хүснэгтийг 2 дахин өсгөж дахин хэшлэнэ.
    /// Хэш функц: djb2 (өөрөө бичсэн). Dictionary/HashSet ашиглаагүй.
    /// </summary>
    public class HashTable<TValue>
    {
        private class Node
        {
            public string Key;
            public TValue Value;
            public Node Next;
        }

        private Node[] buckets;
        private int count;
        private readonly bool allowResize;
        private const double MaxLoad = 0.75;

        public HashTable(int capacity = 16, bool allowResize = true)
        {
            if (capacity < 1) throw new ArgumentException("Багтаамж 1-ээс бага");
            buckets = new Node[capacity];
            this.allowResize = allowResize;
        }

        public int Count { get { return count; } }

        private static int Hash(string key, int size)
        {
            unchecked
            {
                uint h = 5381;
                for (int i = 0; i < key.Length; i++) h = h * 33 + (uint)key[i];
                return (int)(h % (uint)size);
            }
        }

        /// <summary>O(1) дундаж, O(n) хамгийн муу. Байгаа түлхүүрийн утгыг шинэчилнэ.</summary>
        public void Put(string key, TValue value)
        {
            // Tuluuriig hash-aar bucket ruu huvaarilaad, davhtsliig chaining-eer shiidne.
            if (key == null) throw new ArgumentNullException("key");
            int idx = Hash(key, buckets.Length);
            for (Node cur = buckets[idx]; cur != null; cur = cur.Next)
            {
                if (cur.Key == key) { cur.Value = value; return; }
            }
            Node node = new Node();
            node.Key = key;
            node.Value = value;
            node.Next = buckets[idx];
            buckets[idx] = node;
            count++;
            if (allowResize && (double)count / buckets.Length > MaxLoad) Resize();
        }

        /// <summary>O(1) дундаж</summary>
        public bool TryGet(string key, out TValue value)
        {
            // Tuhain bucket-iig haij, key oldvol utga bolon true butsaana.
            if (key == null) throw new ArgumentNullException("key");
            for (Node cur = buckets[Hash(key, buckets.Length)]; cur != null; cur = cur.Next)
            {
                if (cur.Key == key) { value = cur.Value; return true; }
            }
            value = default(TValue);
            return false;
        }

        public TValue Get(string key)
        {
            TValue v;
            if (!TryGet(key, out v)) throw new System.Collections.Generic.KeyNotFoundException(key);
            return v;
        }

        public TValue GetOrDefault(string key, TValue fallback)
        {
            TValue v;
            return TryGet(key, out v) ? v : fallback;
        }

        public bool ContainsKey(string key)
        {
            TValue v;
            return TryGet(key, out v);
        }

        /// <summary>O(1) дундаж. Байхгүй түлхүүр бол false.</summary>
        public bool Remove(string key)
        {
            // Key oldvol chaining dahi holboosiig salgaad husnegteesee ustgana.
            if (key == null) throw new ArgumentNullException("key");
            int idx = Hash(key, buckets.Length);
            Node prev = null;
            for (Node cur = buckets[idx]; cur != null; prev = cur, cur = cur.Next)
            {
                if (cur.Key == key)
                {
                    if (prev == null) buckets[idx] = cur.Next; else prev.Next = cur.Next;
                    count--;
                    return true;
                }
            }
            return false;
        }

        /// <summary>O(n + m). Бүх түлхүүрийг массиваар буцаана.</summary>
        public string[] Keys()
        {
            string[] result = new string[count];
            int k = 0;
            for (int i = 0; i < buckets.Length; i++)
                for (Node cur = buckets[i]; cur != null; cur = cur.Next) result[k++] = cur.Key;
            return result;
        }

        private void Resize()
        {
            // Bagtaamj duureh ued bucket-iin toog nemj, buh key-value hosyg dahin bairluulna.
            Node[] old = buckets;
            buckets = new Node[old.Length * 2];
            for (int i = 0; i < old.Length; i++)
            {
                Node cur = old[i];
                while (cur != null)
                {
                    Node next = cur.Next;
                    int idx = Hash(cur.Key, buckets.Length);
                    cur.Next = buckets[idx];
                    buckets[idx] = cur;
                    cur = next;
                }
            }
        }
    }
}
