using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DynaK.Sim
{
    /// <summary>
    /// Deterministic JSON codec for <see cref="LevelSpec"/>. No Unity or System.Text.Json dependency —
    /// the same bytes load under <c>dotnet test</c> and in the Unity player/editor.
    /// Numbers are written with invariant culture; object key order is fixed so round-trips are stable.
    /// </summary>
    public static class LevelSpecJson
    {
        public static string ToJson(LevelSpec spec, bool pretty = true)
        {
            if (spec == null) throw new ArgumentNullException("spec");
            var sb = new StringBuilder(1024);
            WriteObject(sb, pretty, 0, w =>
            {
                WriteString(w, pretty, 1, "id", spec.Id ?? "");
                WriteString(w, pretty, 1, "displayName", spec.DisplayName ?? "");
                WriteNumber(w, pretty, 1, "startX", spec.StartX);
                WriteNumber(w, pretty, 1, "startY", spec.StartY);
                WriteNumber(w, pretty, 1, "initialHeadingDeg", spec.InitialHeadingDeg);
                WriteNumber(w, pretty, 1, "initialSpeed", spec.InitialSpeed);
                WriteNumber(w, pretty, 1, "targetX", spec.TargetX);
                WriteNumber(w, pretty, 1, "targetY", spec.TargetY);
                WriteNumber(w, pretty, 1, "targetRadius", spec.TargetRadius);
                WriteNumber(w, pretty, 1, "boundsMinX", spec.BoundsMinX);
                WriteNumber(w, pretty, 1, "boundsMinY", spec.BoundsMinY);
                WriteNumber(w, pretty, 1, "boundsMaxX", spec.BoundsMaxX);
                WriteNumber(w, pretty, 1, "boundsMaxY", spec.BoundsMaxY);
                WriteWalls(w, pretty, 1, spec.Walls);
                WriteParams(w, pretty, 1, spec.Params);
                WriteNumber(w, pretty, 1, "suggestedMaxNodes", spec.SuggestedMaxNodes);
                WriteNumber(w, pretty, 1, "maxPlanDuration", spec.MaxPlanDuration);
                WriteNumber(w, pretty, 1, "previewCamMinX", spec.PreviewCamMinX);
                WriteNumber(w, pretty, 1, "previewCamMinY", spec.PreviewCamMinY);
                WriteNumber(w, pretty, 1, "previewCamMaxX", spec.PreviewCamMaxX);
                WriteNumber(w, pretty, 1, "previewCamMaxY", spec.PreviewCamMaxY);
                WriteNumber(w, pretty, 1, "previewCamDistance", spec.PreviewCamDistance);
                WriteNumber(w, pretty, 1, "previewCamPitchDeg", spec.PreviewCamPitchDeg);
                WriteNumber(w, pretty, 1, "previewCamYawDeg", spec.PreviewCamYawDeg);
                WriteNumber(w, pretty, 1, "wallHeight", spec.WallHeight, last: true);
            });
            return sb.ToString();
        }

        public static LevelSpec Parse(string json)
        {
            if (json == null) throw new ArgumentNullException("json");
            var p = new Parser(json);
            p.SkipWs();
            p.Expect('{');
            var spec = new LevelSpec();
            bool first = true;
            while (true)
            {
                p.SkipWs();
                if (p.Peek() == '}')
                {
                    p.Read();
                    break;
                }

                if (!first)
                {
                    p.Expect(',');
                    p.SkipWs();
                }

                first = false;
                string key = p.ReadString();
                p.SkipWs();
                p.Expect(':');
                p.SkipWs();
                switch (key)
                {
                    case "id": spec.Id = p.ReadString(); break;
                    case "displayName": spec.DisplayName = p.ReadString(); break;
                    case "startX": spec.StartX = p.ReadNumber(); break;
                    case "startY": spec.StartY = p.ReadNumber(); break;
                    case "initialHeadingDeg": spec.InitialHeadingDeg = p.ReadNumber(); break;
                    case "initialSpeed": spec.InitialSpeed = p.ReadNumber(); break;
                    case "targetX": spec.TargetX = p.ReadNumber(); break;
                    case "targetY": spec.TargetY = p.ReadNumber(); break;
                    case "targetRadius": spec.TargetRadius = p.ReadNumber(); break;
                    case "boundsMinX": spec.BoundsMinX = p.ReadNumber(); break;
                    case "boundsMinY": spec.BoundsMinY = p.ReadNumber(); break;
                    case "boundsMaxX": spec.BoundsMaxX = p.ReadNumber(); break;
                    case "boundsMaxY": spec.BoundsMaxY = p.ReadNumber(); break;
                    case "walls": ReadWalls(p, spec.Walls); break;
                    case "params": spec.Params = ReadParams(p); break;
                    case "suggestedMaxNodes": spec.SuggestedMaxNodes = (int)Math.Round(p.ReadNumber(), MidpointRounding.AwayFromZero); break;
                    case "maxPlanDuration": spec.MaxPlanDuration = p.ReadNumber(); break;
                    case "previewCamMinX": spec.PreviewCamMinX = p.ReadNumber(); break;
                    case "previewCamMinY": spec.PreviewCamMinY = p.ReadNumber(); break;
                    case "previewCamMaxX": spec.PreviewCamMaxX = p.ReadNumber(); break;
                    case "previewCamMaxY": spec.PreviewCamMaxY = p.ReadNumber(); break;
                    case "previewCamDistance": spec.PreviewCamDistance = p.ReadNumber(); break;
                    case "previewCamPitchDeg": spec.PreviewCamPitchDeg = p.ReadNumber(); break;
                    case "previewCamYawDeg": spec.PreviewCamYawDeg = p.ReadNumber(); break;
                    case "wallHeight": spec.WallHeight = p.ReadNumber(); break;
                    default: p.SkipValue(); break;
                }
            }

            p.SkipWs();
            if (!p.Eof)
            {
                throw p.Error("trailing content after level object");
            }

            return spec;
        }

        // ---- write helpers ----

        private delegate void ObjectWriter(Writer w);

        private sealed class Writer
        {
            public readonly StringBuilder Sb;
            public bool NeedComma;

            public Writer(StringBuilder sb)
            {
                Sb = sb;
            }

            public void Sep(bool pretty, int indent)
            {
                if (NeedComma)
                {
                    Sb.Append(',');
                }

                if (pretty)
                {
                    Sb.Append('\n');
                    for (int i = 0; i < indent; i++)
                    {
                        Sb.Append("  ");
                    }
                }

                NeedComma = true;
            }
        }

        private static void WriteObject(StringBuilder sb, bool pretty, int indent, ObjectWriter body)
        {
            sb.Append('{');
            var w = new Writer(sb);
            body(w);
            if (pretty)
            {
                sb.Append('\n');
                for (int i = 0; i < indent; i++)
                {
                    sb.Append("  ");
                }
            }

            sb.Append('}');
        }

        private static void WriteKey(Writer w, bool pretty, int indent, string key)
        {
            w.Sep(pretty, indent);
            w.Sb.Append('"').Append(Escape(key)).Append('"').Append(pretty ? ": " : ":");
        }

        private static void WriteString(Writer w, bool pretty, int indent, string key, string value)
        {
            WriteKey(w, pretty, indent, key);
            w.Sb.Append('"').Append(Escape(value)).Append('"');
        }

        private static void WriteNumber(Writer w, bool pretty, int indent, string key, double value, bool last = false)
        {
            WriteKey(w, pretty, indent, key);
            w.Sb.Append(FormatNumber(value));
            if (last)
            {
                // no-op; NeedComma already set for a possible following field that is not written
            }
        }

        private static void WriteWalls(Writer w, bool pretty, int indent, List<LevelSpec.SegmentMeters> walls)
        {
            WriteKey(w, pretty, indent, "walls");
            w.Sb.Append('[');
            for (int i = 0; i < walls.Count; i++)
            {
                if (i > 0)
                {
                    w.Sb.Append(',');
                }

                if (pretty)
                {
                    w.Sb.Append('\n');
                    for (int k = 0; k < indent + 1; k++)
                    {
                        w.Sb.Append("  ");
                    }
                }

                LevelSpec.SegmentMeters s = walls[i];
                w.Sb.Append('[');
                w.Sb.Append(FormatNumber(s.Ax)).Append(',')
                    .Append(pretty ? " " : "")
                    .Append(FormatNumber(s.Ay)).Append(',')
                    .Append(pretty ? " " : "")
                    .Append(FormatNumber(s.Bx)).Append(',')
                    .Append(pretty ? " " : "")
                    .Append(FormatNumber(s.By));
                w.Sb.Append(']');
            }

            if (pretty && walls.Count > 0)
            {
                w.Sb.Append('\n');
                for (int k = 0; k < indent; k++)
                {
                    w.Sb.Append("  ");
                }
            }

            w.Sb.Append(']');
        }

        private static void WriteParams(Writer w, bool pretty, int indent, LevelSpec.ParamsOverride o)
        {
            if (o == null)
            {
                return;
            }

            WriteKey(w, pretty, indent, "params");
            WriteObject(w.Sb, pretty, indent, inner =>
            {
                bool any = false;
                void Field(string key, bool has, double value, bool isInt = false)
                {
                    if (!has)
                    {
                        return;
                    }

                    WriteKey(inner, pretty, indent + 1, key);
                    inner.Sb.Append(isInt
                        ? ((int)Math.Round(value, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture)
                        : FormatNumber(value));
                    any = true;
                }

                Field("ticksPerSecond", o.HasTicksPerSecond, o.TicksPerSecond, true);
                Field("maxTicks", o.HasMaxTicks, o.MaxTicks, true);
                Field("cellSize", o.HasCellSize, o.CellSize);
                Field("dryMass", o.HasDryMass, o.DryMass);
                Field("propellantMass0", o.HasPropellantMass0, o.PropellantMass0);
                Field("maxThrust", o.HasMaxThrust, o.MaxThrust);
                Field("massFlowAtMax", o.HasMassFlowAtMax, o.MassFlowAtMax);
                Field("maxLateralForce", o.HasMaxLateralForce, o.MaxLateralForce);
                Field("turnSpeedFloor", o.HasTurnSpeedFloor, o.TurnSpeedFloor);
                Field("missileRadius", o.HasMissileRadius, o.MissileRadius);
                Field("minImpactSpeed", o.HasMinImpactSpeed, o.MinImpactSpeed);
                if (!any)
                {
                    // empty object is fine
                }
            });
        }

        private static string FormatNumber(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
            {
                throw new ArgumentException("level numbers must be finite");
            }

            // Round-trip friendly; trim redundant trailing zeros while keeping a leading digit.
            string s = v.ToString("G17", CultureInfo.InvariantCulture);
            return s;
        }

        private static string Escape(string s)
        {
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            return sb.ToString();
        }

        // ---- parse helpers ----

        private static void ReadWalls(Parser p, List<LevelSpec.SegmentMeters> walls)
        {
            walls.Clear();
            p.Expect('[');
            bool first = true;
            while (true)
            {
                p.SkipWs();
                if (p.Peek() == ']')
                {
                    p.Read();
                    return;
                }

                if (!first)
                {
                    p.Expect(',');
                    p.SkipWs();
                }

                first = false;
                p.Expect('[');
                p.SkipWs();
                double ax = p.ReadNumber();
                p.SkipWs();
                p.Expect(',');
                p.SkipWs();
                double ay = p.ReadNumber();
                p.SkipWs();
                p.Expect(',');
                p.SkipWs();
                double bx = p.ReadNumber();
                p.SkipWs();
                p.Expect(',');
                p.SkipWs();
                double by = p.ReadNumber();
                p.SkipWs();
                p.Expect(']');
                walls.Add(new LevelSpec.SegmentMeters(ax, ay, bx, by));
            }
        }

        private static LevelSpec.ParamsOverride ReadParams(Parser p)
        {
            var o = new LevelSpec.ParamsOverride();
            p.Expect('{');
            bool first = true;
            while (true)
            {
                p.SkipWs();
                if (p.Peek() == '}')
                {
                    p.Read();
                    return o;
                }

                if (!first)
                {
                    p.Expect(',');
                    p.SkipWs();
                }

                first = false;
                string key = p.ReadString();
                p.SkipWs();
                p.Expect(':');
                p.SkipWs();
                double v = p.ReadNumber();
                switch (key)
                {
                    case "ticksPerSecond": o.HasTicksPerSecond = true; o.TicksPerSecond = (int)Math.Round(v, MidpointRounding.AwayFromZero); break;
                    case "maxTicks": o.HasMaxTicks = true; o.MaxTicks = (int)Math.Round(v, MidpointRounding.AwayFromZero); break;
                    case "cellSize": o.HasCellSize = true; o.CellSize = v; break;
                    case "dryMass": o.HasDryMass = true; o.DryMass = v; break;
                    case "propellantMass0": o.HasPropellantMass0 = true; o.PropellantMass0 = v; break;
                    case "maxThrust": o.HasMaxThrust = true; o.MaxThrust = v; break;
                    case "massFlowAtMax": o.HasMassFlowAtMax = true; o.MassFlowAtMax = v; break;
                    case "maxLateralForce": o.HasMaxLateralForce = true; o.MaxLateralForce = v; break;
                    case "turnSpeedFloor": o.HasTurnSpeedFloor = true; o.TurnSpeedFloor = v; break;
                    case "missileRadius": o.HasMissileRadius = true; o.MissileRadius = v; break;
                    case "minImpactSpeed": o.HasMinImpactSpeed = true; o.MinImpactSpeed = v; break;
                    default: break;
                }
            }
        }

        private sealed class Parser
        {
            private readonly string _s;
            private int _i;

            public Parser(string s)
            {
                _s = s;
            }

            public bool Eof
            {
                get { return _i >= _s.Length; }
            }

            public char Peek()
            {
                if (Eof) throw Error("unexpected end of input");
                return _s[_i];
            }

            public char Read()
            {
                char c = Peek();
                _i++;
                return c;
            }

            public void Expect(char c)
            {
                if (Read() != c)
                {
                    throw Error("expected '" + c + "'");
                }
            }

            public void SkipWs()
            {
                while (!Eof)
                {
                    char c = _s[_i];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
                    {
                        _i++;
                    }
                    else
                    {
                        return;
                    }
                }
            }

            public string ReadString()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (true)
                {
                    if (Eof) throw Error("unterminated string");
                    char c = Read();
                    if (c == '"')
                    {
                        return sb.ToString();
                    }

                    if (c == '\\')
                    {
                        if (Eof) throw Error("unterminated escape");
                        char e = Read();
                        switch (e)
                        {
                            case '"':
                            case '\\':
                            case '/': sb.Append(e); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_i + 4 > _s.Length) throw Error("bad unicode escape");
                                int code = int.Parse(_s.Substring(_i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                                _i += 4;
                                sb.Append((char)code);
                                break;
                            default: throw Error("unknown escape");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
            }

            public double ReadNumber()
            {
                int start = _i;
                if (!Eof && (_s[_i] == '-' || _s[_i] == '+'))
                {
                    _i++;
                }

                while (!Eof && char.IsDigit(_s[_i]))
                {
                    _i++;
                }

                if (!Eof && _s[_i] == '.')
                {
                    _i++;
                    while (!Eof && char.IsDigit(_s[_i]))
                    {
                        _i++;
                    }
                }

                if (!Eof && (_s[_i] == 'e' || _s[_i] == 'E'))
                {
                    _i++;
                    if (!Eof && (_s[_i] == '-' || _s[_i] == '+'))
                    {
                        _i++;
                    }

                    while (!Eof && char.IsDigit(_s[_i]))
                    {
                        _i++;
                    }
                }

                if (start == _i)
                {
                    throw Error("expected number");
                }

                return double.Parse(_s.Substring(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            public void SkipValue()
            {
                SkipWs();
                char c = Peek();
                if (c == '"')
                {
                    ReadString();
                }
                else if (c == '{')
                {
                    Read();
                    bool first = true;
                    while (true)
                    {
                        SkipWs();
                        if (Peek() == '}')
                        {
                            Read();
                            return;
                        }

                        if (!first)
                        {
                            Expect(',');
                            SkipWs();
                        }

                        first = false;
                        ReadString();
                        SkipWs();
                        Expect(':');
                        SkipValue();
                    }
                }
                else if (c == '[')
                {
                    Read();
                    bool first = true;
                    while (true)
                    {
                        SkipWs();
                        if (Peek() == ']')
                        {
                            Read();
                            return;
                        }

                        if (!first)
                        {
                            Expect(',');
                        }

                        first = false;
                        SkipValue();
                    }
                }
                else if (c == 't' || c == 'f' || c == 'n')
                {
                    while (!Eof && char.IsLetter(_s[_i]))
                    {
                        _i++;
                    }
                }
                else
                {
                    ReadNumber();
                }
            }

            public Exception Error(string msg)
            {
                return new FormatException("LevelSpec JSON at " + _i + ": " + msg);
            }
        }
    }
}
