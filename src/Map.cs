using System.Numerics;
using System.Globalization;
using System.Linq;
using System.Text;

public class Map
{
    private Dictionary<Vector3, MapPrefabElement> _rooms;

    private sealed class PrefabObjModel
    {
        public string PrefabPath { get; }
        public List<Vector3> Vertices { get; } = new();
        public List<string> TextureCoordinates { get; } = new();
        public List<Vector3> Normals { get; } = new();
        public List<string> DrawCommands { get; } = new();
        public List<string> MaterialLibraries { get; } = new();
        public HashSet<string> UsedMaterials { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> OutputMaterialNames { get; } = new(StringComparer.Ordinal);

        public PrefabObjModel(string prefabPath)
        {
            PrefabPath = prefabPath;
        }
    }

    private sealed class MaterialDefinition
    {
        public string SourceDirectory { get; }
        public List<string> Lines { get; } = new();

        public MaterialDefinition(string sourceDirectory)
        {
            SourceDirectory = sourceDirectory;
        }
    }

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
    /// It also writes a combined MTL file so every room keeps its own UV layout and material names.
    /// Missing source MTL/PNG files are tolerated; placeholder material entries are emitted instead.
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

            var outputMtlName = Path.GetFileNameWithoutExtension(outputPath) + ".mtl";
            var outputMtlPath = Path.Combine(outDir, outputMtlName);
            var modelCache = new Dictionary<string, PrefabObjModel>(StringComparer.OrdinalIgnoreCase);
            var outputMaterials = new List<string>();
            var usedOutputMaterialNames = new HashSet<string>(StringComparer.Ordinal);
            var copiedTextures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var kv in rooms)
            {
                var prefabPath = ResolvePrefabPath(kv.Value);
                if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath))
                    continue;

                if (modelCache.ContainsKey(prefabPath))
                    continue;

                var model = ParsePrefabObj(prefabPath);
                RegisterMaterials(model, outDir, outputMaterials, usedOutputMaterialNames, copiedTextures);
                modelCache[prefabPath] = model;
            }

            if (outputMaterials.Count > 0)
                File.WriteAllLines(outputMtlPath, outputMaterials);

            using (var w = new StreamWriter(outputPath, false))
            {
                w.WriteLine("# merged map obj");
                w.WriteLine("o map");

                if (outputMaterials.Count > 0)
                    w.WriteLine($"mtllib {outputMtlName}");

                int vertOffset = 0;
                int uvOffset = 0;
                int normOffset = 0;
                int roomIndex = 0;

                foreach (var kv in rooms)
                {
                    roomIndex++;
                    var pos = kv.Key;
                    float offX = pos.X;
                    float offY = pos.Y;
                    float offZ = pos.Z;

                    var prefabPath = ResolvePrefabPath(kv.Value);
                    if (string.IsNullOrEmpty(prefabPath) || !modelCache.ContainsKey(prefabPath))
                    {
                        Console.WriteLine($"Warning: prefab not found for '{kv.Value.Name}'");
                        continue;
                    }

                    var model = modelCache[prefabPath];
                    w.WriteLine();
                    w.WriteLine($"g {BuildObjectName(kv.Value.Name, roomIndex)}");

                    float angle = kv.Value.AppliedRotation;

                    foreach (var v in model.Vertices)
                    {
                        var rv = RotateY(v, angle);
                        var tx = rv.X + offX;
                        var ty = rv.Y + offY;
                        var tz = rv.Z + offZ;
                        w.WriteLine($"v {tx.ToString(CultureInfo.InvariantCulture)} {ty.ToString(CultureInfo.InvariantCulture)} {tz.ToString(CultureInfo.InvariantCulture)}");
                    }

                    foreach (var vt in model.TextureCoordinates)
                        w.WriteLine($"vt {vt}");

                    foreach (var vn in model.Normals)
                    {
                        var rn = RotateY(vn, angle);
                        w.WriteLine($"vn {rn.X.ToString(CultureInfo.InvariantCulture)} {rn.Y.ToString(CultureInfo.InvariantCulture)} {rn.Z.ToString(CultureInfo.InvariantCulture)}");
                    }

                    foreach (var ol in model.DrawCommands)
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
                                if (comps.Length >= 2 && !string.IsNullOrEmpty(comps[1]) && int.TryParse(comps[1], out var tmpVti)) vti = tmpVti + uvOffset;
                                if (comps.Length >= 3 && !string.IsNullOrEmpty(comps[2]) && int.TryParse(comps[2], out var tmpVni)) vni = tmpVni + normOffset;

                                if (comps.Length == 1) outParts.Add(vi.ToString());
                                else if (comps.Length == 2) outParts.Add(vi + "/" + (vti > 0 ? vti.ToString() : ""));
                                else outParts.Add(vi + "/" + (vti > 0 ? vti.ToString() : "") + "/" + (vni > 0 ? vni.ToString() : ""));
                            }
                            w.WriteLine("f " + string.Join(" ", outParts));
                        }
                        else if (ol.StartsWith("usemtl ", StringComparison.Ordinal))
                        {
                            var sourceMaterialName = ol.Substring(7).Trim();
                            if (model.OutputMaterialNames.TryGetValue(sourceMaterialName, out var outputMaterialName))
                                w.WriteLine($"usemtl {outputMaterialName}");
                            else
                                w.WriteLine(ol);
                        }
                        else
                        {
                            w.WriteLine(ol);
                        }
                    }

                    vertOffset += model.Vertices.Count;
                    uvOffset += model.TextureCoordinates.Count;
                    normOffset += model.Normals.Count;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? ResolvePrefabPath(MapPrefabElement prefab)
    {
        var prefabPath = prefab.PrefabPath;
        if (!string.IsNullOrEmpty(prefabPath))
            return prefabPath;

        var prefDir = Path.Combine(Directory.GetCurrentDirectory(), "prefabs");
        if (!Directory.Exists(prefDir))
            return null;

        var files = Directory.GetFiles(prefDir, prefab.Name + "*.obj");
        return files.Length > 0 ? files[0] : null;
    }

    private static PrefabObjModel ParsePrefabObj(string prefabPath)
    {
        var model = new PrefabObjModel(prefabPath);
        var lines = File.ReadAllLines(prefabPath);

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0)
                continue;

            if (line.StartsWith("mtllib ", StringComparison.Ordinal))
            {
                var libraryName = line.Substring(7).Trim().Trim('"');
                if (libraryName.Length > 0)
                    model.MaterialLibraries.Add(libraryName);
                continue;
            }

            if (line.StartsWith("v ", StringComparison.Ordinal))
            {
                var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 4 &&
                    float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var vx) &&
                    float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var vy) &&
                    float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var vz))
                {
                    model.Vertices.Add(new Vector3(vx, vy, vz));
                }
                continue;
            }

            if (line.StartsWith("vt ", StringComparison.Ordinal))
            {
                model.TextureCoordinates.Add(line.Substring(3).Trim());
                continue;
            }

            if (line.StartsWith("vn ", StringComparison.Ordinal))
            {
                var p = line.Substring(3).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 3 &&
                    float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var nx) &&
                    float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var ny) &&
                    float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var nz))
                {
                    model.Normals.Add(new Vector3(nx, ny, nz));
                }
                continue;
            }

            if (line.StartsWith("usemtl ", StringComparison.Ordinal))
            {
                var materialName = line.Substring(7).Trim();
                if (materialName.Length > 0)
                    model.UsedMaterials.Add(materialName);
                model.DrawCommands.Add(line);
                continue;
            }

            if (line.StartsWith("f ", StringComparison.Ordinal) ||
                line.StartsWith("g ", StringComparison.Ordinal) ||
                line.StartsWith("o ", StringComparison.Ordinal) ||
                line.StartsWith("s ", StringComparison.Ordinal))
            {
                model.DrawCommands.Add(line);
            }
        }

        return model;
    }

    private static void RegisterMaterials(
        PrefabObjModel model,
        string outputDirectory,
        List<string> outputMaterials,
        HashSet<string> usedOutputMaterialNames,
        Dictionary<string, string> copiedTextures)
    {
        if (model.UsedMaterials.Count == 0)
            return;

        var sourceMaterials = LoadSourceMaterials(model);
        var sourcePrefix = SanitizeMaterialName(Path.GetFileNameWithoutExtension(model.PrefabPath));

        foreach (var sourceMaterialName in model.UsedMaterials.OrderBy(n => n, StringComparer.Ordinal))
        {
            var outputMaterialName = MakeUniqueMaterialName(
                $"{sourcePrefix}_{SanitizeMaterialName(sourceMaterialName)}",
                usedOutputMaterialNames);

            model.OutputMaterialNames[sourceMaterialName] = outputMaterialName;
            outputMaterials.Add($"# Source: {model.PrefabPath} -> {sourceMaterialName}");

            outputMaterials.Add($"newmtl {outputMaterialName}");
            if (sourceMaterials.TryGetValue(sourceMaterialName, out var sourceMaterial) && sourceMaterial.Lines.Count > 0)
            {
                foreach (var line in sourceMaterial.Lines)
                    outputMaterials.Add(RewriteMaterialLine(line, sourceMaterial.SourceDirectory, outputDirectory, copiedTextures));
            }
            else
            {
                outputMaterials.Add("Ka 1 1 1");
                outputMaterials.Add("Kd 1 1 1");
                outputMaterials.Add("Ks 0 0 0");
            }

            outputMaterials.Add(string.Empty);
        }
    }

    private static Dictionary<string, MaterialDefinition> LoadSourceMaterials(PrefabObjModel model)
    {
        var materials = new Dictionary<string, MaterialDefinition>(StringComparer.Ordinal);
        var prefabDirectory = Path.GetDirectoryName(model.PrefabPath) ?? string.Empty;

        foreach (var libraryName in model.MaterialLibraries)
        {
            var materialPath = Path.Combine(prefabDirectory, libraryName);
            if (!File.Exists(materialPath))
                continue;

            MaterialDefinition? current = null;
            foreach (var rawLine in File.ReadAllLines(materialPath))
            {
                var line = rawLine.Trim();
                if (line.StartsWith("newmtl ", StringComparison.Ordinal))
                {
                    var materialName = line.Substring(7).Trim();
                    current = new MaterialDefinition(prefabDirectory);
                    materials[materialName] = current;
                    continue;
                }

                current?.Lines.Add(rawLine);
            }
        }

        return materials;
    }

    private static string RewriteMaterialLine(
        string line,
        string sourceDirectory,
        string outputDirectory,
        Dictionary<string, string> copiedTextures)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0)
            return line;

        var firstSpace = trimmed.IndexOf(' ');
        if (firstSpace < 0)
            return line;

        var keyword = trimmed.Substring(0, firstSpace);
        if (!IsTextureMapStatement(keyword))
            return line;

        var tokens = SplitObjTokens(trimmed.Substring(firstSpace + 1));
        if (tokens.Count == 0)
            return line;

        var textureTokenIndex = tokens.Count - 1;
        var textureReference = tokens[textureTokenIndex].Trim('"');
        if (string.IsNullOrWhiteSpace(textureReference))
            return line;

        var texturePath = Path.Combine(sourceDirectory, textureReference);
        if (!File.Exists(texturePath))
            return line;

        if (!copiedTextures.TryGetValue(texturePath, out var outputTextureName))
        {
            outputTextureName = MakeUniqueTextureName(texturePath, copiedTextures.Values);
            File.Copy(texturePath, Path.Combine(outputDirectory, outputTextureName), true);
            copiedTextures[texturePath] = outputTextureName;
        }

        tokens[textureTokenIndex] = QuoteIfNeeded(outputTextureName);
        return $"{keyword} {string.Join(" ", tokens)}";
    }

    private static bool IsTextureMapStatement(string keyword)
    {
        return keyword.StartsWith("map_", StringComparison.Ordinal) ||
               keyword.Equals("map", StringComparison.Ordinal) ||
               keyword.Equals("bump", StringComparison.Ordinal) ||
               keyword.Equals("disp", StringComparison.Ordinal) ||
               keyword.Equals("decal", StringComparison.Ordinal) ||
               keyword.Equals("refl", StringComparison.Ordinal);
    }

    private static List<string> SplitObjTokens(string value)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var c in value)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                current.Append(c);
                continue;
            }

            if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                }
                continue;
            }

            current.Append(c);
        }

        if (current.Length > 0)
            tokens.Add(current.ToString());

        return tokens;
    }

    private static string MakeUniqueMaterialName(string baseName, HashSet<string> usedNames)
    {
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "material";

        var candidate = baseName;
        var index = 2;
        while (!usedNames.Add(candidate))
        {
            candidate = $"{baseName}_{index}";
            index++;
        }

        return candidate;
    }

    private static string MakeUniqueTextureName(string texturePath, IEnumerable<string> usedNames)
    {
        var fileName = Path.GetFileName(texturePath);
        var extension = Path.GetExtension(fileName);
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var used = new HashSet<string>(usedNames, StringComparer.OrdinalIgnoreCase);
        var candidate = fileName;
        var index = 2;

        while (used.Contains(candidate))
        {
            candidate = $"{stem}_{index}{extension}";
            index++;
        }

        return candidate;
    }

    private static string BuildObjectName(string roomName, int roomIndex)
    {
        var name = string.IsNullOrWhiteSpace(roomName) ? "room" : roomName;
        return $"{SanitizeMaterialName(name)}_{roomIndex}";
    }

    private static string SanitizeMaterialName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "material";

        var chars = value.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray();
        var sanitized = new string(chars).Trim('_');
        return sanitized.Length == 0 ? "material" : sanitized;
    }

    private static string QuoteIfNeeded(string value)
    {
        return value.Any(char.IsWhiteSpace) ? $"\"{value}\"" : value;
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
