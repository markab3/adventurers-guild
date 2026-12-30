using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AdventurersGuild.Core;

public enum ProblemSeverity { Error, Warning }

/// <summary>
/// One problem found in a city file. <see cref="Path"/> is a JSON path such as <c>$.districts[3].polygon[2]</c>,
/// <see cref="DistrictId"/> the id of the district it concerns (null for problems of the whole file), <see cref="Code"/> a stable
/// machine-readable name (the constants of <see cref="CityFile"/>).
/// </summary>
public sealed record CityProblem(ProblemSeverity Severity, string Code, string Path, string? DistrictId, string Message)
{
    /// <summary>One line for people: "path (district 'id'): message".</summary>
    public string Describe() => DistrictId == null ? $"{Path}: {Message}" : $"{Path} (district '{DistrictId}'): {Message}";

    public override string ToString() => $"{(Severity == ProblemSeverity.Error ? "ERROR" : "WARNING")} [{Code}] {Describe()}";
}

/// <summary>
/// The outcome of checking a city file: every error and warning found (not just the first), and the loaded map when there
/// is no error. Warnings never block loading.
/// </summary>
public sealed class CityFileReport
{
    public CityFileReport(IReadOnlyList<CityProblem> errors, IReadOnlyList<CityProblem> warnings, CityMap? map)
    {
        Errors = errors;
        Warnings = warnings;
        Map = map;
    }

    public IReadOnlyList<CityProblem> Errors { get; }
    public IReadOnlyList<CityProblem> Warnings { get; }
    /// <summary>The loaded city; null when <see cref="Errors"/> is not empty.</summary>
    public CityMap? Map { get; }
    public bool IsValid => Errors.Count == 0;
    /// <summary>The first error, as one line (what the New Game map list shows for a bad file); empty when valid.</summary>
    public string FirstProblem => Errors.Count == 0 ? "" : Errors[0].Describe();
}

/// <summary>
/// The city file: strict loader with full problem list, and the writer. One JSON file holds a whole city
/// (format in docs/city-files.md, JSON Schema in docs/city-file.schema.json). Plain C#, no Godot.
/// <see cref="Validate"/> reports ALL problems; <see cref="ToJson"/> writes any loaded <see cref="CityMap"/> with a fixed key order
/// and one point per line so exports diff cleanly in git. The limits below are chosen, owner may change.
/// </summary>
public static class CityFile
{
    public const int CurrentFormatVersion = 1;
    /// <summary>Fewest districts a city needs (chosen): a New Game places the player and up to five rivals, one district each, so 6 would be the bare minimum; 8 leaves free districts.</summary>
    public const int MinDistricts = 8;
    public const int MaxDistricts = 200;
    public const int MaxShortNameLength = 12;
    public const int MaxNameLength = 40;
    public const int MaxIdLength = 40;
    public const int MaxFlavorLength = 2000;
    /// <summary>Largest width or height of the map space.</summary>
    public const double MaxMapSize = 20000;
    /// <summary>Smallest district area, in map units squared: smaller polygons cannot be tapped.</summary>
    public const double MinDistrictArea = 100;
    /// <summary>Longest file text accepted.</summary>
    public const int MaxFileChars = 4_000_000;

    // Problem codes (errors).
    public const string InvalidJson = "InvalidJson";
    public const string FileTooLarge = "FileTooLarge";
    public const string WrongType = "WrongType";
    public const string MissingField = "MissingField";
    public const string UnsupportedFormatVersion = "UnsupportedFormatVersion";
    public const string InvalidId = "InvalidId";
    public const string DuplicateId = "DuplicateId";
    public const string BadValue = "BadValue";
    public const string UnknownType = "UnknownType";
    public const string ShortNameTooLong = "ShortNameTooLong";
    public const string TooFewDistricts = "TooFewDistricts";
    public const string TooManyDistricts = "TooManyDistricts";
    public const string PolygonTooFewPoints = "PolygonTooFewPoints";
    public const string DuplicatePoint = "DuplicatePoint";
    public const string PolygonSelfIntersects = "PolygonSelfIntersects";
    public const string TinyArea = "TinyArea";
    public const string OutOfBounds = "OutOfBounds";
    public const string LabelOutsideDistrict = "LabelOutsideDistrict";
    public const string DistrictsOverlap = "DistrictsOverlap";
    public const string UnknownDistrict = "UnknownDistrict";
    // Warning codes.
    public const string NoFlavorText = "NoFlavorText";
    public const string NoRewardDistrict = "NoRewardDistrict";
    public const string GapsBetweenDistricts = "GapsBetweenDistricts";
    public const string UnknownField = "UnknownField";

    static readonly Regex IdPattern = new("^[a-z0-9_]+$", RegexOptions.Compiled);

    /// <summary>Checks a city file. Never throws for bad content: every problem is in the report.</summary>
    public static CityFileReport Validate(string json, DistrictTypeCatalogue? types = null) =>
        new Validator(types ?? DistrictTypeCatalogue.Default).Run(json);

    // ---------------------------------------------------------------- the validator

    sealed class Validator
    {
        readonly DistrictTypeCatalogue _types;
        readonly List<CityProblem> _errors = new();
        readonly List<CityProblem> _warnings = new();
        double _w, _h;
        bool _sizeOk;

        public Validator(DistrictTypeCatalogue types) { _types = types; }

        void Err(string code, string path, string? did, string message) =>
            _errors.Add(new CityProblem(ProblemSeverity.Error, code, path, did, message));

        void Warn(string code, string path, string? did, string message) =>
            _warnings.Add(new CityProblem(ProblemSeverity.Warning, code, path, did, message));

        public CityFileReport Run(string json)
        {
            if (json == null) { Err(InvalidJson, "$", null, "The file is empty."); return Done(json); }
            if (json.Length > MaxFileChars)
            {
                Err(FileTooLarge, "$", null, $"The file is {json.Length:N0} characters; the limit is {MaxFileChars:N0}.");
                return Done(json);
            }
            JsonDocument doc;
            try { doc = JsonDocument.Parse(json); }
            catch (JsonException e)
            {
                Err(InvalidJson, "$", null, "Not valid JSON: " + e.Message);
                return Done(json);
            }
            using (doc)
            {
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    Err(WrongType, "$", null, "The file must be one JSON object.");
                    return Done(json);
                }
                CheckRoot(root);
            }
            return Done(json);
        }

        CityFileReport Done(string? json)
        {
            CityMap? map = null;
            if (_errors.Count == 0 && json != null)
            {
                try { map = CityMap.FromJson(json); }
                catch (FormatException e) { Err(BadValue, "$", null, "The file could not be loaded: " + e.Message); }
            }
            return new CityFileReport(_errors, _warnings, _errors.Count == 0 ? map : null);
        }

        // ---- whole file

        static readonly string[] RootKeys =
        {
            "formatVersion", "id", "name", "author", "notes", "mock", "width", "height", "sea", "river", "walls", "gates",
            "markers", "cliffs", "districts",
        };

        void CheckRoot(JsonElement root)
        {
            Unknown(root, RootKeys, "$", null);

            if (!root.TryGetProperty("formatVersion", out var fv)) Err(MissingField, "$.formatVersion", null, $"Missing \"formatVersion\" (use {CurrentFormatVersion}).");
            else if (fv.ValueKind != JsonValueKind.Number || !fv.TryGetInt32(out int ver)) Err(WrongType, "$.formatVersion", null, "\"formatVersion\" must be a whole number.");
            else if (ver != CurrentFormatVersion) Err(UnsupportedFormatVersion, "$.formatVersion", null, $"This game reads formatVersion {CurrentFormatVersion}; the file says {ver}.");

            if (Str(root, "id", "$", null, true, out string id))
                CheckId(id, "$.id", null);
            if (Str(root, "name", "$", null, true, out string name))
            {
                if (name.Trim().Length == 0) Err(BadValue, "$.name", null, "\"name\" is empty.");
                else if (name.Length > 60) Err(BadValue, "$.name", null, $"\"name\" is {name.Length} characters; the limit is 60.");
            }
            Str(root, "author", "$", null, false, out _);
            Str(root, "notes", "$", null, false, out _);
            if (root.TryGetProperty("mock", out var mock) && mock.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                Err(WrongType, "$.mock", null, "\"mock\" must be true or false.");

            bool wOk = Num(root, "width", "$", null, true, out _w);
            bool hOk = Num(root, "height", "$", null, true, out _h);
            if (wOk && (_w <= 0 || _w > MaxMapSize)) { Err(BadValue, "$.width", null, $"\"width\" must be above 0 and at most {MaxMapSize:0}."); wOk = false; }
            if (hOk && (_h <= 0 || _h > MaxMapSize)) { Err(BadValue, "$.height", null, $"\"height\" must be above 0 and at most {MaxMapSize:0}."); hOk = false; }
            _sizeOk = wOk && hOk;

            var drafts = new List<Draft>();
            if (!root.TryGetProperty("districts", out var arr)) Err(MissingField, "$.districts", null, "Missing the \"districts\" list.");
            else if (arr.ValueKind != JsonValueKind.Array) Err(WrongType, "$.districts", null, "\"districts\" must be a list.");
            else
            {
                int i = 0;
                var seen = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var e in arr.EnumerateArray())
                    drafts.Add(CheckDistrict(e, i++, seen));
                if (i < MinDistricts)
                    Err(TooFewDistricts, "$.districts", null, $"The city has {i} districts; a New Game needs at least {MinDistricts}.");
                if (i > MaxDistricts)
                    Err(TooManyDistricts, "$.districts", null, $"The city has {i} districts; the limit is {MaxDistricts}.");
            }

            var ids = new HashSet<string>(drafts.Where(d => d.Id != null).Select(d => d.Id!), StringComparer.Ordinal);
            CheckDecoration(root, ids);
            if (_sizeOk) CheckGeometry(drafts);
            CheckRewards(ids);
        }

        // ---- one district

        sealed class Draft
        {
            public int Index;
            public string Path = "";
            public string? Id;
            public List<MapPoint>? Polygon;
            public MapPoint? Label;
            public District? Built;
        }

        static readonly string[] DistrictKeys = { "id", "name", "shortName", "type", "label", "polygon", "flavor", "elevation" };

        Draft CheckDistrict(JsonElement e, int index, Dictionary<string, int> seen)
        {
            string path = $"$.districts[{index}]";
            var draft = new Draft { Index = index, Path = path };
            if (e.ValueKind != JsonValueKind.Object)
            {
                Err(WrongType, path, null, "A district must be an object.");
                return draft;
            }
            string? did = null;
            if (Str(e, "id", path, null, true, out string id))
            {
                CheckId(id, path + ".id", id.Length > 0 ? id : null);
                if (id.Length > 0)
                {
                    did = id;
                    if (!seen.TryAdd(id, index))
                        Err(DuplicateId, path + ".id", id, $"Duplicate district id '{id}' (first used by $.districts[{seen[id]}]).");
                }
            }
            draft.Id = did;
            Unknown(e, DistrictKeys, path, did);

            if (Str(e, "name", path, did, true, out string name))
            {
                if (name.Trim().Length == 0) Err(BadValue, path + ".name", did, "\"name\" is empty.");
                else if (name.Length > MaxNameLength) Err(BadValue, path + ".name", did, $"\"name\" is {name.Length} characters; the limit is {MaxNameLength}.");
            }
            if (Str(e, "shortName", path, did, true, out string sn))
            {
                if (sn.Trim().Length == 0) Err(BadValue, path + ".shortName", did, "\"shortName\" is empty.");
                else if (sn.Length > MaxShortNameLength) Err(ShortNameTooLong, path + ".shortName", did, $"\"shortName\" '{sn}' is {sn.Length} characters; the limit is {MaxShortNameLength}.");
            }
            if (Str(e, "type", path, did, true, out string type) && !_types.Contains(type))
                Err(UnknownType, path + ".type", did,
                    $"Unknown district type '{type}'. Allowed: {string.Join(", ", _types.Types.Select(t => t.Id))} (game/data/district_types.json).");

            bool hasFlavor = false;
            if (e.TryGetProperty("flavor", out var fl))
            {
                if (fl.ValueKind != JsonValueKind.String) Err(WrongType, path + ".flavor", did, "\"flavor\" must be text.");
                else
                {
                    string f = fl.GetString() ?? "";
                    hasFlavor = f.Trim().Length > 0;
                    if (f.Length > MaxFlavorLength) Err(BadValue, path + ".flavor", did, $"\"flavor\" is {f.Length} characters; the limit is {MaxFlavorLength}.");
                }
            }
            if (!hasFlavor && !_errors.Any(p => p.Path == path + ".flavor"))
                Warn(NoFlavorText, path + ".flavor", did, "The district has no flavor text (nothing is shown for it).");

            if (e.TryGetProperty("elevation", out var el))
            {
                if (el.ValueKind != JsonValueKind.Number || !el.TryGetDouble(out double ev) || double.IsNaN(ev) || ev < 0 || ev > 100)
                    Err(BadValue, path + ".elevation", did, "\"elevation\" must be a number from 0 to 100.");
            }

            if (!e.TryGetProperty("label", out var lab)) Err(MissingField, path + ".label", did, "Missing \"label\" ([x, y], where the name is drawn).");
            else if (Point(lab, path + ".label", did, out var lp)) draft.Label = lp;

            if (!e.TryGetProperty("polygon", out var poly)) Err(MissingField, path + ".polygon", did, "Missing \"polygon\" (a list of [x, y] points).");
            else
            {
                var pts = Points(poly, path + ".polygon", did, 3, PolygonTooFewPoints, "A polygon needs at least 3 points");
                if (pts != null && pts.Count >= 3) draft.Polygon = pts;
            }
            return draft;
        }

        bool CheckId(string id, string path, string? did)
        {
            if (id.Length == 0) { Err(InvalidId, path, did, "The id is empty."); return false; }
            if (id.Length > MaxIdLength || !IdPattern.IsMatch(id))
            {
                Err(InvalidId, path, did ?? id, $"The id '{id}' must be 1 to {MaxIdLength} characters of a-z, 0-9 and _ (no capitals, spaces or punctuation).");
                return false;
            }
            return true;
        }

        // ---- decoration

        void CheckDecoration(JsonElement root, HashSet<string> districtIds)
        {
            if (root.TryGetProperty("sea", out var sea))
            {
                if (sea.ValueKind != JsonValueKind.Array) Err(WrongType, "$.sea", null, "\"sea\" must be a list of polygons.");
                else
                {
                    int i = 0;
                    foreach (var s in sea.EnumerateArray())
                    {
                        var ring = Points(s, $"$.sea[{i}]", null, 3, PolygonTooFewPoints, "A sea polygon needs at least 3 points");
                        BoundsAll(ring, $"$.sea[{i}]", null);
                        if (ring != null && ring.Count >= 3) _sea.Add(ring);
                        i++;
                    }
                }
            }
            if (root.TryGetProperty("river", out var river))
            {
                if (river.ValueKind != JsonValueKind.Object) Err(WrongType, "$.river", null, "\"river\" must be an object {\"width\": w, \"points\": [...]}.");
                else
                {
                    if (Num(river, "width", "$.river", null, true, out double rw) && rw <= 0) Err(BadValue, "$.river.width", null, "The river width must be above 0.");
                    if (!river.TryGetProperty("points", out var rp)) Err(MissingField, "$.river.points", null, "Missing the river's \"points\".");
                    else BoundsAll(Points(rp, "$.river.points", null, 2, BadValue, "The river needs at least 2 points"), "$.river.points", null);
                }
            }
            Items(root, "walls", "$.walls", (w, p) =>
            {
                Str(w, "id", p, null, true, out _);
                _wallCount++;
                if (!w.TryGetProperty("points", out var wp)) Err(MissingField, p + ".points", null, "Missing the wall's \"points\".");
                else BoundsAll(Points(wp, p + ".points", null, 2, BadValue, "A wall needs at least 2 points"), p + ".points", null);
            }, "id");
            Items(root, "gates", "$.gates", (g, p) =>
            {
                Str(g, "id", p, null, true, out _);
                Str(g, "name", p, null, true, out _);
                CheckHost(g, p, districtIds, out string? did);
                if (!g.TryGetProperty("point", out var gp)) Err(MissingField, p + ".point", did, "Missing \"point\" ([x, y]).");
                else if (Point(gp, p + ".point", did, out var pt)) Bounds(pt, p + ".point", did);
            }, "id");
            Items(root, "markers", "$.markers", (m, p) =>
            {
                Str(m, "kind", p, null, true, out _);
                Str(m, "name", p, null, true, out _);
                CheckHost(m, p, districtIds, out string? did);
                if (!m.TryGetProperty("point", out var mp)) Err(MissingField, p + ".point", did, "Missing \"point\" ([x, y]).");
                else if (Point(mp, p + ".point", did, out var pt)) Bounds(pt, p + ".point", did);
            }, null);
            if (root.TryGetProperty("cliffs", out var cliffs))
            {
                if (cliffs.ValueKind != JsonValueKind.Array) Err(WrongType, "$.cliffs", null, "\"cliffs\" must be a list of lines.");
                else
                {
                    int i = 0;
                    foreach (var c in cliffs.EnumerateArray())
                    {
                        BoundsAll(Points(c, $"$.cliffs[{i}]", null, 2, BadValue, "A cliff line needs at least 2 points"), $"$.cliffs[{i}]", null);
                        i++;
                    }
                }
            }
        }

        void CheckHost(JsonElement e, string path, HashSet<string> districtIds, out string? did)
        {
            did = null;
            if (!Str(e, "districtId", path, null, true, out string host)) return;
            did = host;
            if (!districtIds.Contains(host))
                Err(UnknownDistrict, path + ".districtId", host, $"There is no district with the id '{host}'.");
        }

        void Items(JsonElement root, string key, string path, Action<JsonElement, string> check, string? uniqueKey)
        {
            if (!root.TryGetProperty(key, out var arr)) return;
            if (arr.ValueKind != JsonValueKind.Array) { Err(WrongType, path, null, $"\"{key}\" must be a list."); return; }
            int i = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in arr.EnumerateArray())
            {
                string p = $"{path}[{i++}]";
                if (e.ValueKind != JsonValueKind.Object) { Err(WrongType, p, null, "Must be an object."); continue; }
                check(e, p);
                if (uniqueKey != null && e.TryGetProperty(uniqueKey, out var u) && u.ValueKind == JsonValueKind.String && !seen.Add(u.GetString() ?? ""))
                    Err(DuplicateId, p + "." + uniqueKey, null, $"Duplicate {key} id '{u.GetString()}'.");
            }
        }

        void BoundsAll(List<MapPoint>? pts, string path, string? did)
        {
            if (pts == null) return;
            for (int i = 0; i < pts.Count; i++) Bounds(pts[i], $"{path}[{i}]", did);
        }

        void Bounds(MapPoint p, string path, string? did)
        {
            if (!_sizeOk) return;
            const double tol = 0.01;
            if (p.X < -tol || p.X > _w + tol || p.Y < -tol || p.Y > _h + tol)
                Err(OutOfBounds, path, did, $"The point [{Fmt(p.X)}, {Fmt(p.Y)}] is outside the map (0 to {Fmt(_w)} across, 0 to {Fmt(_h)} down).");
        }

        // ---- geometry across the whole city

        const int GridAcross = 250;

        void CheckGeometry(List<Draft> drafts)
        {
            foreach (var d in drafts)
            {
                if (d.Polygon != null) BoundsAll(d.Polygon, d.Path + ".polygon", d.Id);
                if (d.Label is { } lbl) Bounds(lbl, d.Path + ".label", d.Id);
            }

            var good = new List<Draft>();
            foreach (var d in drafts)
            {
                if (d.Polygon == null) continue;
                var poly = d.Polygon;
                string pp = d.Path + ".polygon";
                bool simple = true;
                for (int i = 0; i < poly.Count; i++)
                {
                    int j = (i + 1) % poly.Count;
                    if (poly[i] == poly[j]) { Err(DuplicatePoint, $"{pp}[{i}]", d.Id, $"Points {i} and {j} are the same."); simple = false; }
                }
                if (simple)
                {
                    for (int i = 0; i < poly.Count; i++)
                        for (int j = i + 2; j < poly.Count; j++)
                        {
                            if (i == 0 && j == poly.Count - 1) continue;
                            var a = poly[i]; var b = poly[(i + 1) % poly.Count]; var c = poly[j]; var e = poly[(j + 1) % poly.Count];
                            if (Geo.ProperCross(a, b, c, e))
                            { Err(PolygonSelfIntersects, pp, d.Id, $"The polygon crosses itself: the edge from point {i} to {(i + 1) % poly.Count} crosses the edge from point {j} to {(j + 1) % poly.Count}."); simple = false; }
                        }
                    // A corner lying on a non-neighbouring edge (a figure eight pinched at a point).
                    for (int k = 0; k < poly.Count && simple; k++)
                        for (int i = 0; i < poly.Count; i++)
                        {
                            int j = (i + 1) % poly.Count;
                            if (i == k || j == k) continue;
                            if (Geo.SegDist(poly[i], poly[j], poly[k].X, poly[k].Y) < 1e-6)
                            { Err(PolygonSelfIntersects, pp, d.Id, $"The polygon touches itself: point {k} lies on the edge from point {i} to {j}."); simple = false; break; }
                        }
                }
                double area = Math.Abs(Geo.SignedArea(poly));
                if (area < MinDistrictArea)
                    Err(TinyArea, pp, d.Id, $"The area is {area:0.##} square map units; the least allowed is {MinDistrictArea:0}.");
                if (d.Id != null)
                {
                    try { d.Built = new District(d.Id, "x", "x", "x", poly, d.Label ?? poly[0]); }
                    catch (ArgumentException) { }
                }
                if (simple && d.Built != null) good.Add(d);
                if (d.Built != null && d.Label is { } l && !d.Built.Contains(l.X, l.Y))
                    Err(LabelOutsideDistrict, d.Path + ".label", d.Id, $"The label point [{Fmt(l.X)}, {Fmt(l.Y)}] is not inside the district's polygon.");
            }

            // Overlaps and gaps: by edges, by corners and by a grid of sample points.
            var overlapping = new HashSet<(int, int)>();
            void Overlap(Draft a, Draft b, string where)
            {
                int lo = Math.Min(a.Index, b.Index), hi = Math.Max(a.Index, b.Index);
                if (!overlapping.Add((lo, hi))) return;
                var first = a.Index < b.Index ? a : b;
                var second = ReferenceEquals(first, a) ? b : a;
                Err(DistrictsOverlap, first.Path + ".polygon", first.Id, $"The district overlaps district '{second.Id}' ({second.Path}) {where}.");
            }
            var boxes = good.Select(d => Box(d.Polygon!)).ToList();
            for (int x = 0; x < good.Count; x++)
                for (int y = x + 1; y < good.Count; y++)
                {
                    if (!Meets(boxes[x], boxes[y])) continue;
                    var A = good[x]; var B = good[y];
                    bool found = false;
                    for (int i = 0; i < A.Polygon!.Count && !found; i++)
                        for (int j = 0; j < B.Polygon!.Count && !found; j++)
                            if (Geo.ProperCross(A.Polygon[i], A.Polygon[(i + 1) % A.Polygon.Count], B.Polygon[j], B.Polygon[(j + 1) % B.Polygon.Count]))
                            { Overlap(A, B, "(their borders cross)"); found = true; }
                    if (found) continue;
                    foreach (var p in A.Polygon!)
                        if (B.Built!.Contains(p.X, p.Y) && Geo.RingDist(B.Polygon!, p.X, p.Y) > 0.05) { Overlap(A, B, $"(a corner at [{Fmt(p.X)}, {Fmt(p.Y)}] lies inside it)"); found = true; break; }
                    if (found) continue;
                    foreach (var p in B.Polygon!)
                        if (A.Built!.Contains(p.X, p.Y) && Geo.RingDist(A.Polygon, p.X, p.Y) > 0.05) { Overlap(A, B, $"(a corner at [{Fmt(p.X)}, {Fmt(p.Y)}] lies inside it)"); break; }
                }

            double step = Math.Max(_w, _h) / GridAcross;
            int nx = (int)Math.Ceiling(_w / step), ny = (int)Math.Ceiling(_h / step);
            var owner = new int[nx * ny];
            var covered = new bool[nx * ny];
            Array.Fill(owner, -1);
            for (int di = 0; di < good.Count; di++)
            {
                var d = good[di];
                var bx = boxes[di];
                int x0 = Math.Max(0, (int)Math.Floor((bx.MinX - 0.37 * step) / step)), x1 = Math.Min(nx - 1, (int)Math.Ceiling((bx.MaxX - 0.37 * step) / step));
                int y0 = Math.Max(0, (int)Math.Floor((bx.MinY - 0.61 * step) / step)), y1 = Math.Min(ny - 1, (int)Math.Ceiling((bx.MaxY - 0.61 * step) / step));
                for (int gx = x0; gx <= x1; gx++)
                    for (int gy = y0; gy <= y1; gy++)
                    {
                        double px = (gx + 0.37) * step, py = (gy + 0.61) * step;
                        if (px > _w || py > _h || !d.Built!.Contains(px, py)) continue;
                        int k = gx * ny + gy;
                        covered[k] = true;
                        if (Geo.RingDist(d.Polygon!, px, py) < 0.05) continue;
                        if (owner[k] < 0) owner[k] = di;
                        else Overlap(good[owner[k]], d, $"(both contain [{Fmt(px)}, {Fmt(py)}])");
                    }
            }
            // When the city has walls, open ground outside them is not a gap: uncovered, non-sea cells that connect to the
            // map edge through other uncovered, non-sea cells are land outside the wall (nothing there can be tapped on purpose).
            var open = new bool[nx * ny];
            bool IsUncovered(int gx, int gy)
            {
                double px = (gx + 0.37) * step, py = (gy + 0.61) * step;
                if (px > _w || py > _h) return false;
                int k = gx * ny + gy;
                return !covered[k] && !_sea.Any(s => Geo.InRing(s, px, py) || Geo.RingDist(s, px, py) < 0.05);
            }
            if (_wallCount > 0)
            {
                var queue = new Queue<(int, int)>();
                for (int gx = 0; gx < nx; gx++)
                    for (int gy = 0; gy < ny; gy++)
                        if ((gx == 0 || gy == 0 || gx == nx - 1 || gy == ny - 1) && IsUncovered(gx, gy) && !open[gx * ny + gy])
                        {
                            open[gx * ny + gy] = true;
                            queue.Enqueue((gx, gy));
                        }
                while (queue.Count > 0)
                {
                    var (cx, cy) = queue.Dequeue();
                    foreach (var (ddx, ddy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int qx = cx + ddx, qy = cy + ddy;
                        if (qx < 0 || qy < 0 || qx >= nx || qy >= ny || open[qx * ny + qy] || !IsUncovered(qx, qy)) continue;
                        open[qx * ny + qy] = true;
                        queue.Enqueue((qx, qy));
                    }
                }
            }
            int total = 0, gaps = 0;
            MapPoint? firstGap = null;
            for (int gx = 0; gx < nx; gx++)
                for (int gy = 0; gy < ny; gy++)
                {
                    double px = (gx + 0.37) * step, py = (gy + 0.61) * step;
                    if (px > _w || py > _h) continue;
                    total++;
                    int k = gx * ny + gy;
                    if (covered[k] || open[k]) continue;
                    if (_sea.Any(s => Geo.InRing(s, px, py) || Geo.RingDist(s, px, py) < 0.05)) continue;
                    gaps++;
                    firstGap ??= new MapPoint(px, py);
                }
            if (total > 0 && gaps > total * 0.002 && good.Count == drafts.Count)
                Warn(GapsBetweenDistricts, "$.districts", null,
                    $"About {100.0 * gaps / total:0.#}% of the map is covered by no district and no sea (first near [{Fmt(firstGap!.Value.X)}, {Fmt(firstGap.Value.Y)}]). Gaps are allowed but nobody can tap them.");
        }

        // Sea polygons only tell water from a gap in the gap check.
        readonly List<List<MapPoint>> _sea = new();
        int _wallCount;

        static (double MinX, double MinY, double MaxX, double MaxY) Box(List<MapPoint> p) =>
            (p.Min(q => q.X), p.Min(q => q.Y), p.Max(q => q.X), p.Max(q => q.Y));

        static bool Meets((double MinX, double MinY, double MaxX, double MaxY) a, (double MinX, double MinY, double MaxX, double MaxY) b) =>
            a.MinX <= b.MaxX && b.MinX <= a.MaxX && a.MinY <= b.MaxY && b.MinY <= a.MaxY;

        // ---- rewards

        void CheckRewards(HashSet<string> ids)
        {
            var rewarded = DistrictRewardTable.Default.Rewards.Select(r => r.DistrictId).ToList();
            if (!rewarded.Any(ids.Contains))
                Warn(NoRewardDistrict, "$.districts", null,
                    $"No district has the id {string.Join(" or ", rewarded.Select(r => "'" + r + "'"))}: the monthly district rewards then do not apply to this city. The rewards are not in the city file; they are keyed by district id (Data/district_rewards.json).");
        }

        // ---- readers

        void Unknown(JsonElement obj, string[] known, string path, string? did)
        {
            foreach (var p in obj.EnumerateObject())
                if (!known.Contains(p.Name, StringComparer.Ordinal))
                    Warn(UnknownField, $"{path}.{p.Name}", did, $"Unknown field \"{p.Name}\" is ignored (a typo? known fields: {string.Join(", ", known)}).");
        }

        bool Str(JsonElement obj, string key, string path, string? did, bool required, out string value)
        {
            value = "";
            string p = path + "." + key;
            if (!obj.TryGetProperty(key, out var e))
            {
                if (required) Err(MissingField, p, did, $"Missing \"{key}\".");
                return false;
            }
            if (e.ValueKind != JsonValueKind.String) { Err(WrongType, p, did, $"\"{key}\" must be text."); return false; }
            value = e.GetString() ?? "";
            return true;
        }

        bool Num(JsonElement obj, string key, string path, string? did, bool required, out double value)
        {
            value = 0;
            string p = path + "." + key;
            if (!obj.TryGetProperty(key, out var e))
            {
                if (required) Err(MissingField, p, did, $"Missing \"{key}\".");
                return false;
            }
            if (e.ValueKind != JsonValueKind.Number || !e.TryGetDouble(out value) || double.IsNaN(value) || double.IsInfinity(value))
            { Err(WrongType, p, did, $"\"{key}\" must be a number."); return false; }
            return true;
        }

        bool Point(JsonElement e, string path, string? did, out MapPoint point)
        {
            point = default;
            if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() != 2
                || e[0].ValueKind != JsonValueKind.Number || e[1].ValueKind != JsonValueKind.Number
                || !e[0].TryGetDouble(out double x) || !e[1].TryGetDouble(out double y) || !double.IsFinite(x) || !double.IsFinite(y))
            {
                Err(WrongType, path, did, "A point must be two numbers [x, y].");
                return false;
            }
            point = new MapPoint(x, y);
            return true;
        }

        /// <summary>Reads a list of points; null when it is not a list or a point is bad (already reported). Fewer than <paramref name="min"/> is reported with <paramref name="shortCode"/>.</summary>
        List<MapPoint>? Points(JsonElement e, string path, string? did, int min, string shortCode, string shortMessage)
        {
            if (e.ValueKind != JsonValueKind.Array) { Err(WrongType, path, did, "Must be a list of [x, y] points."); return null; }
            var list = new List<MapPoint>();
            bool ok = true;
            int i = 0;
            foreach (var p in e.EnumerateArray())
            {
                if (Point(p, $"{path}[{i}]", did, out var pt)) list.Add(pt); else ok = false;
                i++;
            }
            if (i < min) Err(shortCode, path, did, $"{shortMessage}; this one has {i}.");
            return ok ? list : null;
        }
    }

    internal static string Fmt(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------- the writer

    /// <summary>
    /// Writes a city as pretty-printed JSON in a fixed key order (formatVersion, id, name, author, notes, mock, width, height, sea, river,
    /// walls, gates, markers, cliffs, districts), districts in map order, one point per line, a trailing newline. The same city always
    /// gives the same text, so exports diff cleanly in git. The map's own id is written; a legacy map without one gets <paramref name="idFallback"/>.
    /// </summary>
    public static string ToJson(CityMap map, string? idFallback = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        var sb = new StringBuilder();
        string id = map.Id.Length > 0 ? map.Id : idFallback ?? "";
        sb.Append("{\n");
        sb.Append($"  \"formatVersion\": {CurrentFormatVersion},\n");
        sb.Append($"  \"id\": {Str(id)},\n");
        sb.Append($"  \"name\": {Str(map.Name)},\n");
        if (map.Author.Length > 0) sb.Append($"  \"author\": {Str(map.Author)},\n");
        if (map.Notes.Length > 0) sb.Append($"  \"notes\": {Str(map.Notes)},\n");
        if (map.Mock) sb.Append("  \"mock\": true,\n");
        sb.Append($"  \"width\": {Num(map.Width)},\n");
        sb.Append($"  \"height\": {Num(map.Height)},\n");

        var dec = map.Decoration;
        sb.Append("  \"sea\": ");
        Lines(sb, dec.Sea, 2);
        sb.Append(",\n");
        if (dec.River.Count > 0 || dec.RiverWidth > 0)
        {
            sb.Append($"  \"river\": {{\n    \"width\": {Num(dec.RiverWidth)},\n    \"points\": ");
            Points(sb, dec.River, 4);
            sb.Append("\n  },\n");
        }
        sb.Append("  \"walls\": ");
        Objects(sb, dec.Walls, (b, w) => { b.Append($"      \"id\": {Str(w.Id)},\n      \"points\": "); Points(b, w.Points, 6); b.Append('\n'); });
        sb.Append(",\n  \"gates\": ");
        Objects(sb, dec.Gates, (b, g) => b.Append($"      \"id\": {Str(g.Id)},\n      \"name\": {Str(g.Name)},\n      \"districtId\": {Str(g.DistrictId)},\n      \"point\": [{Num(g.Point.X)}, {Num(g.Point.Y)}]\n"));
        sb.Append(",\n  \"markers\": ");
        Objects(sb, dec.Markers, (b, m) => b.Append($"      \"kind\": {Str(m.Kind)},\n      \"name\": {Str(m.Name)},\n      \"districtId\": {Str(m.DistrictId)},\n      \"point\": [{Num(m.Point.X)}, {Num(m.Point.Y)}]\n"));
        sb.Append(",\n  \"cliffs\": ");
        Lines(sb, dec.Cliffs, 2);
        sb.Append(",\n  \"districts\": ");
        Objects(sb, map.Districts, (b, d) =>
        {
            b.Append($"      \"id\": {Str(d.Id)},\n      \"name\": {Str(d.Name)},\n      \"shortName\": {Str(d.ShortName)},\n      \"type\": {Str(d.DistrictType)},\n");
            if (d.Elevation is { } el) b.Append($"      \"elevation\": {Num(el)},\n");
            b.Append($"      \"label\": [{Num(d.Label.X)}, {Num(d.Label.Y)}],\n      \"flavor\": {Str(d.Flavor)},\n      \"polygon\": ");
            Points(b, d.Polygon, 6);
            b.Append('\n');
        });
        sb.Append("\n}\n");
        return sb.ToString();
    }

    static readonly JsonSerializerOptions StringOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    static string Str(string s) => JsonSerializer.Serialize(s, StringOptions);

    static string Num(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    static void Points(StringBuilder sb, IReadOnlyList<MapPoint> pts, int indent)
    {
        if (pts.Count == 0) { sb.Append("[]"); return; }
        string pad = new(' ', indent + 2);
        sb.Append("[\n");
        for (int i = 0; i < pts.Count; i++)
            sb.Append(pad).Append('[').Append(Num(pts[i].X)).Append(", ").Append(Num(pts[i].Y)).Append(']').Append(i < pts.Count - 1 ? ",\n" : "\n");
        sb.Append(new string(' ', indent)).Append(']');
    }

    static void Lines(StringBuilder sb, IReadOnlyList<IReadOnlyList<MapPoint>> lines, int indent)
    {
        if (lines.Count == 0) { sb.Append("[]"); return; }
        string pad = new(' ', indent + 2);
        sb.Append("[\n");
        for (int i = 0; i < lines.Count; i++)
        {
            sb.Append(pad);
            Points(sb, lines[i], indent + 2);
            sb.Append(i < lines.Count - 1 ? ",\n" : "\n");
        }
        sb.Append(new string(' ', indent)).Append(']');
    }

    static void Objects<T>(StringBuilder sb, IReadOnlyList<T> items, Action<StringBuilder, T> body)
    {
        if (items.Count == 0) { sb.Append("[]"); return; }
        sb.Append("[\n");
        for (int i = 0; i < items.Count; i++)
        {
            sb.Append("    {\n");
            // body writes its own trailing field lines at 6 spaces; the last field must not end in a comma, which
            // each body guarantees by writing the last field without one.
            body(sb, items[i]);
            sb.Append("    }").Append(i < items.Count - 1 ? ",\n" : "\n");
        }
        sb.Append("  ]");
    }
}

/// <summary>Plane geometry shared by the city file checks.</summary>
internal static class Geo
{
    public static double SignedArea(IReadOnlyList<MapPoint> p)
    {
        double a = 0;
        for (int i = 0; i < p.Count; i++)
        {
            var q = p[(i + 1) % p.Count];
            a += p[i].X * q.Y - q.X * p[i].Y;
        }
        return a / 2;
    }

    static double Orient(MapPoint a, MapPoint b, MapPoint c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    /// <summary>True when segments p1-p2 and p3-p4 cross at a point interior to both.</summary>
    public static bool ProperCross(MapPoint p1, MapPoint p2, MapPoint p3, MapPoint p4) =>
        Orient(p3, p4, p1) * Orient(p3, p4, p2) < -1e-9 && Orient(p1, p2, p3) * Orient(p1, p2, p4) < -1e-9;

    public static double SegDist(MapPoint a, MapPoint b, double x, double y)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, l2 = dx * dx + dy * dy;
        double t = l2 == 0 ? 0 : Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy) / l2, 0, 1);
        double ex = x - a.X - t * dx, ey = y - a.Y - t * dy;
        return Math.Sqrt(ex * ex + ey * ey);
    }

    public static double RingDist(IReadOnlyList<MapPoint> ring, double x, double y)
    {
        double best = double.MaxValue;
        for (int i = 0; i < ring.Count; i++) best = Math.Min(best, SegDist(ring[i], ring[(i + 1) % ring.Count], x, y));
        return best;
    }

    public static bool InRing(IReadOnlyList<MapPoint> p, double x, double y)
    {
        bool inside = false;
        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
            if ((p[j].Y > y) != (p[i].Y > y) && x < (p[i].X - p[j].X) * (y - p[j].Y) / (p[i].Y - p[j].Y) + p[j].X) inside = !inside;
        return inside;
    }
}
