using System;
using System.Collections.Generic;

namespace UITKExtras
{
    public class Frame
    {
        public float T;       // 0..1
        public string Ease;   // easing propio del tramo que empieza en este keyframe (opcional)
        public Dictionary<string, float[]> V = new Dictionary<string, float[]>();
    }

    // Lógica de tiempo e interpolación. No depende de Unity.
    public static class AnimCore
    {
        // Progreso 0..1 de la iteración actual (con direction aplicada).
        // Devuelve -1 si la animación no afecta en ese instante (antes del delay sin backwards, o ya terminada sin forwards).
        // finished = true cuando ya pasó el final (y no es infinita).
        public static float Progress(float t, float delay, float duration, float iterations, string direction, string fill, out bool finished)
        {
            finished = false;
            bool back = fill == "backwards" || fill == "both";
            bool fwd = fill == "forwards" || fill == "both";
            float local = t - delay;
            if (local < 0) return back ? Dir(0, 0, direction) : -1;
            if (duration <= 0 || (!float.IsInfinity(iterations) && local >= duration * iterations))
            {
                finished = true;
                if (!fwd) return -1;
                int last = Math.Max(0, (int)Math.Ceiling(iterations) - 1);
                return Dir(Math.Min(1, iterations - last), last, direction);
            }
            float it = local / duration;
            int idx = (int)Math.Floor(it);
            return Dir(it - idx, idx, direction);
        }

        static float Dir(float f, int idx, string d)
        {
            switch (d)
            {
                case "reverse": return 1 - f;
                case "alternate": return idx % 2 == 1 ? 1 - f : f;
                case "alternate-reverse": return idx % 2 == 0 ? 1 - f : f;
                default: return f;
            }
        }

        // Valor de una propiedad en el progreso p. Si falta el keyframe 0 o 1, se usa el valor base del elemento.
        public static float[] Sample(List<Frame> frames, string prop, float p, string defEase, float[] baseV)
        {
            var ts = new List<float>(); var vs = new List<float[]>(); var es = new List<string>();
            foreach (var f in frames)
            {
                float[] v;
                if (f.V.TryGetValue(prop, out v)) { ts.Add(f.T); vs.Add(v); es.Add(f.Ease); }
            }
            if (ts.Count == 0) return baseV;
            if (ts[0] > 0) { ts.Insert(0, 0); vs.Insert(0, baseV); es.Insert(0, null); }
            if (ts[ts.Count - 1] < 1) { ts.Add(1); vs.Add(baseV); es.Add(null); }
            for (int i = 0; i < ts.Count - 1; i++)
            {
                if (p > ts[i + 1] && i < ts.Count - 2) continue;
                float span = ts[i + 1] - ts[i];
                float u = span <= 0 ? 1 : Math.Min(1, Math.Max(0, (p - ts[i]) / span));
                float e = Ease(es[i] ?? defEase ?? "ease", u);
                var from = (float[])vs[i].Clone();
                var to = (float[])vs[i + 1].Clone();
                FixAlpha(from, to);
                var r = new float[from.Length];
                for (int k = 0; k < r.Length; k++) r[k] = from[k] + (to[k] - from[k]) * e;
                return r;
            }
            return baseV;
        }

        // Colores: si un extremo es transparente, toma el RGB del otro (evita pasar por negro).
        static void FixAlpha(float[] from, float[] to)
        {
            if (from.Length != 4) return;
            if (from[3] <= 0) { from[0] = to[0]; from[1] = to[1]; from[2] = to[2]; }
            if (to[3] <= 0) { to[0] = from[0]; to[1] = from[1]; to[2] = from[2]; }
        }

        // ¿Es un easing válido? (linear, ease, ease-in, ease-out, ease-in-out o cubic-bezier(a,b,c,d))
        public static bool IsEasing(string e)
        {
            if (string.IsNullOrEmpty(e)) return false;
            switch (e)
            {
                case "linear": case "ease": case "ease-in": case "ease-out": case "ease-in-out": return true;
            }
            if (!e.StartsWith("cubic-bezier(") || !e.EndsWith(")")) return false;
            var a = e.Substring(13, e.Length - 14).Split(',');
            if (a.Length != 4) return false;
            foreach (var x in a)
            {
                float f;
                if (!float.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return false;
            }
            return true;
        }

        public static float Ease(string e, float t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            switch (e)
            {
                case "linear": return t;
                case "ease-in": return Bez(.42f, 0, 1, 1, t);
                case "ease-out": return Bez(0, 0, .58f, 1, t);
                case "ease-in-out": return Bez(.42f, 0, .58f, 1, t);
            }
            if (e.StartsWith("cubic-bezier("))
            {
                var a = e.Substring(13).TrimEnd(')').Split(',');
                float x1, y1, x2, y2;
                if (a.Length == 4
                    && float.TryParse(a[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x1)
                    && float.TryParse(a[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y1)
                    && float.TryParse(a[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x2)
                    && float.TryParse(a[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y2))
                    return Bez(x1, y1, x2, y2, t);
            }
            return Bez(.25f, .1f, .25f, 1, t); // ease
        }

        static float Bez(float x1, float y1, float x2, float y2, float x)
        {
            float lo = 0, hi = 1, t = x;
            for (int i = 0; i < 24; i++)
            {
                t = (lo + hi) / 2;
                float cx = 3 * (1 - t) * (1 - t) * t * x1 + 3 * (1 - t) * t * t * x2 + t * t * t;
                if (cx < x) lo = t; else hi = t;
            }
            return 3 * (1 - t) * (1 - t) * t * y1 + 3 * (1 - t) * t * t * y2 + t * t * t;
        }
    }
}
