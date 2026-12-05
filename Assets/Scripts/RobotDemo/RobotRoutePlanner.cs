using System.Collections.Generic;
using FutureCommunity.Robots;
using FutureCommunity.Traffic;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>一处人行横道：机器人只能在这里过街。</summary>
    public class RobotCrossing
    {
        public Rect area;
        public TrafficAxis axis;
    }

    /// <summary>
    /// 运行时路径规划：把场景包围盒投影成 1 m 网格，建筑、树、灯杆、站台立柱、
    /// 水面都标记为障碍并膨胀机器人半径，再用 A* 找路。
    /// 找不到路时返回 null，由调用方回退，不会让机器人卡在半路。
    /// </summary>
    public class RobotRoutePlanner : MonoBehaviour
    {
        [Header("网格")]
        public float cellSize = 1f;
        public float inflation = 0.55f;
        public Vector3 areaCenter = new Vector3(25f, 0f, 45f);
        public Vector2 areaSize = new Vector2(250f, 290f);

        private bool _ready;
        private int _width;
        private int _height;
        private bool[] _blocked;
        private Vector3 _origin;

        public readonly List<RobotCrossing> Crossings = new List<RobotCrossing>();

        private readonly List<Vector3> _scratch = new List<Vector3>();

        public Vector3[] GetRoute(Vector3 from, Vector3 to)
        {
            EnsureGrid();

            int start = NearestFree(ToIndex(from));
            int goal = NearestFree(ToIndex(to));
            if (start < 0 || goal < 0)
            {
                return null;
            }

            List<int> cells = FindPath(start, goal);
            if (cells == null || cells.Count == 0)
            {
                return null;
            }

            _scratch.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                _scratch.Add(IndexToWorld(cells[i]));
            }

            List<Vector3> simplified = Simplify(_scratch);

            // 首尾用机器人/站点的真实位置，避免最后 1 m 偏差。
            simplified[0] = new Vector3(from.x, 0.34f, from.z);
            simplified[simplified.Count - 1] = new Vector3(to.x, 0.34f, to.z);
            return simplified.ToArray();
        }

        /// <summary>调试用：判断世界坐标所在网格是否被障碍占据。</summary>
        public bool IsBlocked(Vector3 world)
        {
            EnsureGrid();
            int index = ToIndex(world);
            return index < 0 || _blocked[index];
        }

        /// <summary>修改网格参数后强制重建。</summary>
        public void Rebuild()
        {
            _ready = false;
        }

        // ------------------------------------------------------------------
        // 网格
        // ------------------------------------------------------------------

        private void EnsureGrid()
        {
            if (_ready)
            {
                return;
            }

            _origin = areaCenter - new Vector3(areaSize.x * 0.5f, 0f, areaSize.y * 0.5f);
            _width = Mathf.CeilToInt(areaSize.x / cellSize);
            _height = Mathf.CeilToInt(areaSize.y / cellSize);
            _blocked = new bool[_width * _height];

            var crossingRects = new List<Rect>();
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                string name = renderer.name;
                Bounds bounds = renderer.bounds;

                if (name.Contains("Zebra") || name.Contains("Crosswalk"))
                {
                    crossingRects.Add(ToRect(bounds));
                    continue;
                }

                bool water = name.Contains("Water");
                bool road = renderer.sharedMaterial != null &&
                            renderer.sharedMaterial.name.Contains("Asphalt") &&
                            IsBlockedRoad(name);

                if (!water && !road)
                {
                    if (bounds.max.y < 0.45f || bounds.min.y > 1.2f)
                    {
                        continue;
                    }

                    if (IsIgnoredSurface(name))
                    {
                        continue;
                    }

                    if (renderer.GetComponentInParent<DeliveryRobotController>() != null)
                    {
                        continue;
                    }
                }

                MarkObstacle(bounds, water || road ? 0f : inflation);
            }

            BuildCrossings(crossingRects);

            // 站台周围留出 2.5 m 出车口，避免站台被道路/构件包住出不去。
            var robots = Object.FindObjectsByType<DeliveryRobotController>(FindObjectsSortMode.None);
            for (int i = 0; i < robots.Length; i++)
            {
                CarveCircle(robots[i].transform.position, 2.5f);
            }

            _ready = true;
        }

        /// <summary>主干道才禁止机器人进入；园区内部车道（Drive_/Access/Service/Campus）允许通行。</summary>
        private static bool IsBlockedRoad(string name)
        {
            if (name.Contains("Drive_") || name.Contains("Access") || name.Contains("Service") ||
                name.Contains("Campus"))
            {
                return false;
            }

            return name.Contains("Asphalt") || name.Contains("Road_") ||
                   name.Contains("Street_") || name.Contains("BikeLane") || name.Contains("MainRoad");
        }

        private void CarveCircle(Vector3 center, float radius)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - radius - _origin.x) / cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((center.x + radius - _origin.x) / cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((center.z - radius - _origin.z) / cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((center.z + radius - _origin.z) / cellSize), 0, _height - 1);

            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float cx = _origin.x + (x + 0.5f) * cellSize;
                    float cz = _origin.z + (z + 0.5f) * cellSize;
                    if ((cx - center.x) * (cx - center.x) + (cz - center.z) * (cz - center.z) > radius * radius)
                    {
                        continue;
                    }

                    _blocked[z * _width + x] = false;
                }
            }
        }

        private static Rect ToRect(Bounds bounds)
        {
            return new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z);
        }

        private static Rect Expand(Rect rect, float amount)
        {
            return new Rect(rect.xMin - amount, rect.yMin - amount,
                rect.width + amount * 2f, rect.height + amount * 2f);
        }

        private static Rect Union(Rect a, Rect b)
        {
            float xMin = Mathf.Min(a.xMin, b.xMin);
            float yMin = Mathf.Min(a.yMin, b.yMin);
            float xMax = Mathf.Max(a.xMax, b.xMax);
            float yMax = Mathf.Max(a.yMax, b.yMax);
            return new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        /// <summary>把一串斑马线小条合并成一整条人行横道，并把它从道路障碍里重新挖通。</summary>
        private void BuildCrossings(List<Rect> raw)
        {
            Crossings.Clear();

            var merged = MergeRects(raw);
            for (int i = 0; i < merged.Count; i++)
            {
                Rect rect = merged[i];
                if (rect.width < 1.5f || rect.height < 1.5f)
                {
                    continue;
                }

                var crossing = new RobotCrossing
                {
                    area = rect,
                    axis = rect.width >= rect.height ? TrafficAxis.NorthSouth : TrafficAxis.EastWest
                };

                Crossings.Add(crossing);
                CarveRect(rect);
            }
        }

        private static List<Rect> MergeRects(List<Rect> raw)
        {
            var list = new List<Rect>(raw);
            bool merged = true;

            while (merged)
            {
                merged = false;

                for (int i = 0; i < list.Count && !merged; i++)
                {
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        if (!Expand(list[i], 0.8f).Overlaps(list[j]))
                        {
                            continue;
                        }

                        list[i] = Union(list[i], list[j]);
                        list.RemoveAt(j);
                        merged = true;
                        break;
                    }
                }
            }

            return list;
        }

        private void CarveRect(Rect rect)
        {
            Rect area = Expand(rect, 0.3f);

            int x0 = Mathf.Clamp(Mathf.FloorToInt((area.xMin - _origin.x) / cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((area.xMax - _origin.x) / cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((area.yMin - _origin.z) / cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((area.yMax - _origin.z) / cellSize), 0, _height - 1);

            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float cx = _origin.x + (x + 0.5f) * cellSize;
                    float cz = _origin.z + (z + 0.5f) * cellSize;
                    if (cx < area.xMin || cx > area.xMax || cz < area.yMin || cz > area.yMax)
                    {
                        continue;
                    }

                    _blocked[z * _width + x] = false;
                }
            }
        }

        private static bool IsIgnoredSurface(string name)
        {
            return name.Contains("Asphalt") || name.Contains("Sidewalk") || name.Contains("Plaza") ||
                   name.Contains("Ground") || name.Contains("Marking") || name.Contains("LaneDash") ||
                   name.Contains("Crosswalk") || name.Contains("Zebra") || name.Contains("Line") ||
                   name.Contains("Walk") || name.Contains("Paving") || name.Contains("Grass") ||
                   name.Contains("Sport") || name.Contains("Track") || name.Contains("Court") ||
                   name.Contains("Terrain");
        }

        private void MarkObstacle(Bounds bounds, float expand)
        {
            float minX = bounds.min.x - expand;
            float maxX = bounds.max.x + expand;
            float minZ = bounds.min.z - expand;
            float maxZ = bounds.max.z + expand;

            int x0 = Mathf.Clamp(Mathf.FloorToInt((minX - _origin.x) / cellSize), 0, _width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((maxX - _origin.x) / cellSize), 0, _width - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((minZ - _origin.z) / cellSize), 0, _height - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((maxZ - _origin.z) / cellSize), 0, _height - 1);

            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    // 只标记“格心”落在膨胀矩形内的格子，避免向外多扩一整格。
                    float cx = _origin.x + (x + 0.5f) * cellSize;
                    float cz = _origin.z + (z + 0.5f) * cellSize;
                    if (cx < minX || cx > maxX || cz < minZ || cz > maxZ)
                    {
                        continue;
                    }

                    _blocked[z * _width + x] = true;
                }
            }
        }

        private int ToIndex(Vector3 world)
        {
            int x = Mathf.FloorToInt((world.x - _origin.x) / cellSize);
            int z = Mathf.FloorToInt((world.z - _origin.z) / cellSize);
            if (x < 0 || x >= _width || z < 0 || z >= _height)
            {
                return -1;
            }

            return z * _width + x;
        }

        private Vector3 IndexToWorld(int index)
        {
            int x = index % _width;
            int z = index / _width;
            return new Vector3(_origin.x + (x + 0.5f) * cellSize, 0.34f, _origin.z + (z + 0.5f) * cellSize);
        }

        private int NearestFree(int index)
        {
            if (index >= 0 && !_blocked[index])
            {
                return index;
            }

            int cx = index >= 0 ? index % _width : Mathf.FloorToInt((_width - 1) * 0.5f);
            int cz = index >= 0 ? index / _width : Mathf.FloorToInt((_height - 1) * 0.5f);

            for (int radius = 1; radius <= 10; radius++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dz) != radius)
                        {
                            continue;
                        }

                        int x = cx + dx;
                        int z = cz + dz;
                        if (x < 0 || x >= _width || z < 0 || z >= _height)
                        {
                            continue;
                        }

                        int candidate = z * _width + x;
                        if (!_blocked[candidate])
                        {
                            return candidate;
                        }
                    }
                }
            }

            return -1;
        }

        // ------------------------------------------------------------------
        // A*
        // ------------------------------------------------------------------

        private List<int> FindPath(int start, int goal)
        {
            int count = _width * _height;
            float[] g = new float[count];
            int[] came = new int[count];
            bool[] closed = new bool[count];

            for (int i = 0; i < count; i++)
            {
                g[i] = float.MaxValue;
                came[i] = -1;
            }

            var heap = new MinHeap();
            g[start] = 0f;
            heap.Push(start, Heuristic(start, goal));

            int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

            while (heap.Count > 0)
            {
                int current = heap.Pop();
                if (current == goal)
                {
                    break;
                }

                if (closed[current])
                {
                    continue;
                }

                closed[current] = true;

                int cx = current % _width;
                int cz = current / _width;

                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + dx[d];
                    int nz = cz + dz[d];
                    if (nx < 0 || nx >= _width || nz < 0 || nz >= _height)
                    {
                        continue;
                    }

                    int neighbor = nz * _width + nx;
                    if (_blocked[neighbor] || closed[neighbor])
                    {
                        continue;
                    }

                    bool diagonal = d >= 4;
                    if (diagonal)
                    {
                        // 不允许贴着障碍斜切。
                        if (_blocked[cz * _width + nx] || _blocked[nz * _width + cx])
                        {
                            continue;
                        }
                    }

                    float cost = diagonal ? 1.4142f : 1f;
                    float candidate = g[current] + cost;
                    if (candidate >= g[neighbor] - 0.0001f)
                    {
                        continue;
                    }

                    g[neighbor] = candidate;
                    came[neighbor] = current;
                    heap.Push(neighbor, candidate + Heuristic(neighbor, goal));
                }
            }

            if (goal != start && came[goal] < 0)
            {
                return null;
            }

            var path = new List<int>();
            int node = goal;
            while (node >= 0)
            {
                path.Add(node);
                if (node == start)
                {
                    break;
                }

                node = came[node];
            }

            path.Reverse();
            return path;
        }

        private float Heuristic(int a, int b)
        {
            int ax = a % _width, az = a / _width;
            int bx = b % _width, bz = b / _width;
            float dx = Mathf.Abs(ax - bx);
            float dz = Mathf.Abs(az - bz);
            return (dx + dz) + (1.4142f - 2f) * Mathf.Min(dx, dz);
        }

        // ------------------------------------------------------------------
        // 路径简化
        // ------------------------------------------------------------------

        private List<Vector3> Simplify(List<Vector3> raw)
        {
            var result = new List<Vector3>();
            int i = 0;

            while (i < raw.Count - 1)
            {
                int j = raw.Count - 1;
                while (j > i + 1 && !LineClear(raw[i], raw[j]))
                {
                    j--;
                }

                result.Add(raw[i]);
                i = j;
            }

            result.Add(raw[raw.Count - 1]);
            return result;
        }

        private bool LineClear(Vector3 a, Vector3 b)
        {
            float distance = Vector3.Distance(a, b);
            int steps = Mathf.CeilToInt(distance / (cellSize * 0.4f));

            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                Vector3 point = Vector3.Lerp(a, b, t);
                int index = ToIndex(point);
                if (index >= 0 && _blocked[index])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>二叉最小堆，避免每次线性扫描开放列表。</summary>
        private class MinHeap
        {
            private readonly List<int> _items = new List<int>();
            private readonly List<float> _priority = new List<float>();

            public int Count => _items.Count;

            public void Push(int item, float priority)
            {
                _items.Add(item);
                _priority.Add(priority);

                int index = _items.Count - 1;
                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (_priority[parent] <= _priority[index])
                    {
                        break;
                    }

                    Swap(parent, index);
                    index = parent;
                }
            }

            public int Pop()
            {
                int result = _items[0];
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _priority[0] = _priority[last];
                _items.RemoveAt(last);
                _priority.RemoveAt(last);

                int index = 0;
                int count = _items.Count;
                while (true)
                {
                    int left = index * 2 + 1;
                    int right = left + 1;
                    int smallest = index;

                    if (left < count && _priority[left] < _priority[smallest])
                    {
                        smallest = left;
                    }

                    if (right < count && _priority[right] < _priority[smallest])
                    {
                        smallest = right;
                    }

                    if (smallest == index)
                    {
                        break;
                    }

                    Swap(index, smallest);
                    index = smallest;
                }

                return result;
            }

            private void Swap(int a, int b)
            {
                int item = _items[a];
                _items[a] = _items[b];
                _items[b] = item;

                float priority = _priority[a];
                _priority[a] = _priority[b];
                _priority[b] = priority;
            }
        }
    }
}
