using System;

namespace RoundaboutSim.DataStructures
{
    /// <summary>
    /// Чиглэлтэй граф (зэргэлдээх матрицаар). Тойрог уулзварын зангилаа-холбоосыг
    /// төлөөлж, хамгийн богино замыг BFS-ээр олно. Хаагдсан (осолтой) зангилааг
    /// замаас хасаж чиглэл дахин тооцоолоход ашиглана.
    /// </summary>
    public class Graph
    {
        private readonly int n;
        private readonly bool[,] adj;
        private readonly bool[] blocked;

        public Graph(int nodeCount)
        {
            if (nodeCount < 1) throw new ArgumentException("Зангилааны тоо 1-ээс бага");
            n = nodeCount;
            adj = new bool[n, n];
            blocked = new bool[n];
        }

        public int NodeCount { get { return n; } }

        private void Check(int u)
        {
            if (u < 0 || u >= n) throw new ArgumentOutOfRangeException("node");
        }

        /// <summary>O(1)</summary>
        // u zanilaanaas v zanilaa ruu neg chigleltai holbolt uusgene.
        public void AddEdge(int u, int v) { Check(u); Check(v); adj[u, v] = true; }

        /// <summary>O(1). Байхгүй холбоос бол false.</summary>
        public bool RemoveEdge(int u, int v)
        {
            Check(u); Check(v);
            if (!adj[u, v]) return false;
            adj[u, v] = false;
            return true;
        }

        public bool HasEdge(int u, int v) { Check(u); Check(v); return adj[u, v]; }

        /// <summary>O(V)</summary>
        public int[] Neighbors(int u)
        {
            // Ene zanilaanaas shuud holbogdson zanilaany dugaaruudiig butsaana.
            Check(u);
            int c = 0;
            for (int v = 0; v < n; v++) if (adj[u, v]) c++;
            int[] r = new int[c];
            int k = 0;
            for (int v = 0; v < n; v++) if (adj[u, v]) r[k++] = v;
            return r;
        }

        public void SetBlocked(int node, bool value) { Check(node); blocked[node] = value; }
        public bool IsBlocked(int node) { Check(node); return blocked[node]; }

        /// <summary>
        /// O(V^2) BFS (матрицтай үед). Хаагдсан зангилаагаар дамжихгүй.
        /// Зам байхгүй бол null, эсрэг тохиолдолд src..dst зангилааны массив.
        /// </summary>
        public int[] ShortestPath(int src, int dst)
        {
            // BFS ashiglan haagdaagui zanilaanuudiig shalgaj, hamgiin bogino zamyg olno.
            Check(src); Check(dst);
            if (blocked[src] || blocked[dst]) return null;

            int[] prev = new int[n];
            bool[] seen = new bool[n];
            for (int i = 0; i < n; i++) prev[i] = -1;

            CircularQueue<int> q = new CircularQueue<int>(n);
            q.Enqueue(src);
            seen[src] = true;
            while (!q.IsEmpty)
            {
                int u = q.Dequeue();
                if (u == dst) break;
                for (int v = 0; v < n; v++)
                {
                    if (adj[u, v] && !seen[v] && !blocked[v])
                    {
                        seen[v] = true;
                        prev[v] = u;
                        q.Enqueue(v);
                    }
                }
            }
            if (!seen[dst]) return null;

            int len = 1;
            for (int x = dst; x != src; x = prev[x]) len++;
            int[] path = new int[len];
            int idx = len - 1;
            for (int x = dst; ; x = prev[x])
            {
                path[idx--] = x;
                if (x == src) break;
            }
            return path;
        }

        /// <summary>Хамгийн богино замын холбоосын тоо, зам байхгүй бол -1.</summary>
        public int Distance(int src, int dst)
        {
            // Hamgiin bogino zamyn alhamyn toog olno; zam baihgui bol -1 butsaana.
            int[] p = ShortestPath(src, dst);
            return p == null ? -1 : p.Length - 1;
        }
    }
}
