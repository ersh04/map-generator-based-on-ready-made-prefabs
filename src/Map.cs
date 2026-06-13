using System.Numerics;
using System.Globalization;
using System.Linq;

public class Map
{
    private Dictionary<Vector3, MapPrefabElement> _rooms;

    public Map(Dictionary<Vector3, MapPrefabElement> rooms)
    {
        _rooms = rooms;
    }

    public void Export(string outputPath)
    {
        ConvertToObj(_rooms, outputPath);
    }

    // Rotates a vector around the Y axis (up) by the given angle in degrees.
    public static Vector3 RotateY(Vector3 v, float angleDeg)
    {
        if (angleDeg % 360f == 0f)
            return v;

        double rad = angleDeg * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);

        return new Vector3(
            (float)(v.X * cos + v.Z * sin),
            v.Y,
            (float)(-v.X * sin + v.Z * cos));
    }
    
    /// <summary>
    /// Converts the map's rooms into a single OBJ file by merging the individual prefab OBJ files
    /// with appropriate transformations (rotation and translation) applied.
    /// It also handles copying referenced MTL files and textures into the output directory.
    /// </summary>
    public static bool ConvertToObj(Dictionary<Vector3, MapPrefabElement> rooms, string outputPath)
    {
        try
        {
            if (rooms == null || rooms.Count == 0)
                return false;

            var outDir = Path.GetDirectoryName(outputPath);
            if (string.IsNullOrEmpty(outDir)) outDir = Directory.GetCurrentDirectory();
            Directory.CreateDirectory(outDir);

            // cache parsed prefab data
            var modelCache = new Dictionary<string, (List<Vector3> verts, List<string> vts, List<Vector3> vns,
                List<string> others, string mtllib)>(StringComparer.OrdinalIgnoreCase);
            var mtllibs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Pre-scan and parse unique prefab files
            foreach (var kv in rooms)
            {
                var prefabPath = kv.Value.PrefabPath;
                if (string.IsNullOrEmpty(prefabPath))
                {
                    var prefDir = Path.Combine(Directory.GetCurrentDirectory(), "prefabs");
                    if (Directory.Exists(prefDir))
                    {
                        var files = Directory.GetFiles(prefDir, kv.Value.Name + "*.obj");
                        if (files.Length > 0) prefabPath = files[0];
                    }
                }

                if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath))
                    continue;

                if (modelCache.ContainsKey(prefabPath))
                    continue;

                var verts = new List<Vector3>();
                var vts = new List<string>();
                var vns = new List<Vector3>();
                var others = new List<string>();
                string mtllib = null;

                var lines = File.ReadAllLines(prefabPath);
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("mtllib ", StringComparison.Ordinal))
                    {
                        mtllib = line.Substring(7).Trim();
                        continue;
                    }
                    if (line.StartsWith("v ", StringComparison.Ordinal))
                    {
                        var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length >= 4 && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var vx) &&
                            float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var vy) &&
                            float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var vz))
                        {
                            verts.Add(new Vector3(vx, vy, vz));
                        }
                        continue;
                    }
                    if (line.StartsWith("vt ", StringComparison.Ordinal))
                    {
                        vts.Add(line.Substring(3).Trim());
                        continue;
                    }
                    if (line.StartsWith("vn ", StringComparison.Ordinal))
                    {
                        var p = line.Substring(3).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (p.Length >= 3 && float.TryParse(p[0],
                            NumberStyles.Float, CultureInfo.InvariantCulture, out var nx) &&
                            float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var ny) &&
                            float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var nz))
                        {
                            vns.Add(new Vector3(nx, ny, nz));
                        }
                        continue;
                    }
                    if (line.StartsWith("f ", StringComparison.Ordinal) ||
                            line.StartsWith("usemtl ", StringComparison.Ordinal) ||
                                line.StartsWith("g ", StringComparison.Ordinal) ||
                                    line.StartsWith("o ", StringComparison.Ordinal))
                    {
                        others.Add(line);
                    }
                }

                // copy mtllib and referenced textures into output directory
                if (!string.IsNullOrEmpty(mtllib))
                {
                    var prefabDir = Path.GetDirectoryName(prefabPath) ?? string.Empty;
                    var mtlPath = Path.Combine(prefabDir, mtllib);
                    if (File.Exists(mtlPath))
                    {
                        try
                        {
                            var mtlLines = File.ReadAllLines(mtlPath);
                            var outMtl = new List<string>();
                            foreach (var ml in mtlLines)
                            {
                                var trimmed = ml.Trim();
                                if (trimmed.Length == 0) { outMtl.Add(ml); continue; }
                                var parts = trimmed.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                if (parts.Length >= 2 && (parts[0].StartsWith("map_") ||
                                        parts[0].Equals("map", StringComparison.Ordinal) ||
                                            parts[0].Equals("bump", StringComparison.Ordinal)))
                                {
                                    var texToken = parts[1].Trim().Trim('"');
                                    var texSource = Path.Combine(prefabDir, texToken);
                                    var texName = Path.GetFileName(texToken);
                                    if (File.Exists(texSource))
                                    {
                                        try { File.Copy(texSource, Path.Combine(outDir, texName), true); } catch { }
                                        outMtl.Add(parts[0] + " " + texName);
                                        continue;
                                    }
                                }
                                outMtl.Add(ml);
                            }
                            File.WriteAllLines(Path.Combine(outDir, mtllib), outMtl);
                            mtllibs.Add(mtllib);
                        }
                        catch { }
                    }
                }

                modelCache[prefabPath] = (verts, vts, vns, others, mtllib);
            }

            // write merged OBJ
            using (var w = new StreamWriter(outputPath, false))
            {
                w.WriteLine("# merged map obj");
                w.WriteLine("o map");

                // write mtllib references at top
                foreach (var m in mtllibs)
                    w.WriteLine($"mtllib {m}");

                int vertOffset = 0;
                int uvOffset = 0;
                int normOffset = 0;

                foreach (var kv in rooms)
                {
                    var pos = kv.Key;
                    float offX = pos.X;
                    float offY = pos.Y;
                    float offZ = pos.Z;

                    var prefabPath = kv.Value.PrefabPath;
                    // if prefab path is not set, try to find by name in prefabs directory
                    if (string.IsNullOrEmpty(prefabPath))
                    {
                        var prefDir = Path.Combine(Directory.GetCurrentDirectory(), "prefabs");
                        if (Directory.Exists(prefDir))
                        {
                            var files = Directory.GetFiles(prefDir, kv.Value.Name + "*.obj");
                            if (files.Length > 0) prefabPath = files[0];
                        }
                    }

                    if (string.IsNullOrEmpty(prefabPath) || !modelCache.ContainsKey(prefabPath))
                    {
                        Console.WriteLine($"Warning: prefab not found for '{kv.Value.Name}'");
                        continue;
                    }

                    var model = modelCache[prefabPath];

                    // rotation applied to this room when it was placed on the map
                    float angle = kv.Value.AppliedRotation;

                    // write rotated + translated vertices
                    foreach (var v in model.verts)
                    {
                        var rv = RotateY(v, angle);
                        var tx = rv.X + offX;
                        var ty = rv.Y + offY;
                        var tz = rv.Z + offZ;
                        w.WriteLine($"v {tx.ToString(CultureInfo.InvariantCulture)} {ty.ToString(CultureInfo.InvariantCulture)} {tz.ToString(CultureInfo.InvariantCulture)}");
                    }

                    // write vt lines
                    foreach (var vt in model.vts)
                        w.WriteLine($"vt {vt}");

                    // write rotated vn lines (normals rotate but are not translated)
                    foreach (var vn in model.vns)
                    {
                        var rn = RotateY(vn, angle);
                        w.WriteLine($"vn {rn.X.ToString(CultureInfo.InvariantCulture)} {rn.Y.ToString(CultureInfo.InvariantCulture)} {rn.Z.ToString(CultureInfo.InvariantCulture)}");
                    }

                    // write other lines (usemtl, f, g, o). Adjust indices for faces.
                    foreach (var ol in model.others)
                    {
                        if (ol.StartsWith("f ", StringComparison.Ordinal))
                        {
                            var parts = ol.Substring(2).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            var outParts = new List<string>();
                            foreach (var p in parts)
                            {
                                var comps = p.Split('/');
                                int vi = 0, vti = 0, vni = 0;

                                if (comps.Length >= 1 && int.TryParse(comps[0], out var tmpVi)) vi = tmpVi + vertOffset;
                                if (comps.Length >= 2 && !string.IsNullOrEmpty(comps[1]) && int.TryParse(comps[1],
                                    out var tmpVti)) vti = tmpVti + uvOffset;
                                if (comps.Length >= 3 && !string.IsNullOrEmpty(comps[2]) && int.TryParse(comps[2],
                                    out var tmpVni)) vni = tmpVni + normOffset;

                                if (comps.Length == 1) outParts.Add(vi.ToString());
                                else if (comps.Length == 2) outParts.Add(vi + "/" + (vti > 0 ? vti.ToString() : ""));
                                else outParts.Add(vi + "/" + (vti > 0 ? vti.ToString() : "") + "/" + (vni > 0 ? vni.ToString() : ""));
                            }
                            w.WriteLine("f " + string.Join(" ", outParts));
                        }
                        else
                        {
                            w.WriteLine(ol);
                        }
                    }

                    vertOffset += model.verts.Count;
                    uvOffset += model.vts.Count;
                    normOffset += model.vns.Count;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
    
    public void SetRoom(float x, float y, float z, MapPrefabElement prefab)
    {
        _rooms[new Vector3(x, y, z)] = prefab;
    }

    public const int RoomWidth = 3;
    public const int RoomHeight = 3;

    public void RenderConsole()
    {
        if (_rooms == null || _rooms.Count == 0)
        {
            Console.WriteLine("(no rooms)");
            return;
        }
        var xIndices = _rooms.Keys.Select(k => (int)Math.Floor(k.X / RoomWidth)).Distinct().OrderBy(i => i).ToList();
        var zIndices = _rooms.Keys.Select(k => (int)Math.Floor(k.Z / RoomHeight)).Distinct().OrderBy(i => i).ToList();

        int width = xIndices.Count;
        int height = zIndices.Count;

        var xMap = new Dictionary<int, int>();
        for (int i = 0; i < xIndices.Count; i++) xMap[xIndices[i]] = i;
        var zMap = new Dictionary<int, int>();
        for (int i = 0; i < zIndices.Count; i++) zMap[zIndices[i]] = i;

        var grid = new char[height, width];
        for (int r = 0; r < height; r++)
            for (int c = 0; c < width; c++)
                grid[r, c] = '.';

        foreach (var kv in _rooms)
        {
            int origX = (int)Math.Floor(kv.Key.X / RoomWidth);
            int origZ = (int)Math.Floor(kv.Key.Z / RoomHeight);
            if (!xMap.TryGetValue(origX, out var cx) || !zMap.TryGetValue(origZ, out var cz))
                continue;
            char ch = 'R';
            if (!string.IsNullOrEmpty(kv.Value.Name)) ch = kv.Value.Name[0];
            grid[cz, cx] = ch;
        }

        // Print from top (max Z) to bottom (min Z)
        for (int r = height - 1; r >= 0; r--)
        {
            for (int c = 0; c < width; c++)
            {
                Console.Write(grid[r, c]);
                Console.Write(' ');
            }
            Console.WriteLine();
        }
    }
}