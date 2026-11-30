// mcs -out:t.exe Runtime/Animation/AnimCore.cs Tests~/AnimCoreTest.cs && mono t.exe
using System;
using System.Collections.Generic;
using UITKExtras;

static class T
{
    static int fails;
    static void Ok(bool c, string w) { if (!c) { fails++; Console.WriteLine("FALLA: " + w); } else Console.WriteLine("ok     " + w); }
    static bool Near(float a, float b, float e = 0.01f) { return Math.Abs(a - b) < e; }

    static void Main()
    {
        bool fin;
        // ejemplo del usuario: 300ms, delay 0, 1 iteración, normal, forwards
        Ok(Near(AnimCore.Progress(0.15f, 0, 0.3f, 1, "normal", "forwards", out fin), 0.5f) && !fin, "a mitad => 0.5");
        float p = AnimCore.Progress(0.5f, 0, 0.3f, 1, "normal", "forwards", out fin);
        Ok(fin && Near(p, 1), "terminada con forwards => se queda en 1");
        p = AnimCore.Progress(0.5f, 0, 0.3f, 1, "normal", "none", out fin);
        Ok(fin && p < 0, "terminada sin forwards => -1 (se restaura)");

        Ok(AnimCore.Progress(0.05f, 0.1f, 0.3f, 1, "normal", "none", out fin) < 0 && !fin, "antes del delay sin backwards => -1");
        Ok(Near(AnimCore.Progress(0.05f, 0.1f, 0.3f, 1, "normal", "backwards", out fin), 0), "antes del delay con backwards => 0");
        Ok(Near(AnimCore.Progress(0.075f, 0, 0.3f, 1, "reverse", "none", out fin), 0.75f), "reverse");
        Ok(Near(AnimCore.Progress(0.4f, 0, 0.3f, float.PositiveInfinity, "alternate", "none", out fin), 0.6667f, 0.02f) && !fin, "alternate infinito, 2ª vuelta va hacia atrás");
        p = AnimCore.Progress(1.0f, 0, 0.3f, 2, "alternate", "forwards", out fin);
        Ok(fin && Near(p, 0), "2 iteraciones alternate + forwards termina en 0");
        Ok(Near(AnimCore.Progress(0.45f, 0, 0.3f, 2, "normal", "none", out fin), 0.5f) && !fin, "2ª iteración normal");

        // keyframes del ejemplo: opacity 0 -> 1
        var f0 = new Frame { T = 0 }; f0.V["opacity"] = new[] { 0f }; f0.V["scale"] = new[] { 0.8f, 0.8f };
        var f1 = new Frame { T = 1 }; f1.V["opacity"] = new[] { 1f }; f1.V["scale"] = new[] { 1f, 1f };
        var frames = new List<Frame> { f0, f1 };
        Ok(Near(AnimCore.Sample(frames, "opacity", 0.5f, "linear", new[] { 1f })[0], 0.5f), "linear: opacity a 0.5 => 0.5");
        Ok(Near(AnimCore.Sample(frames, "opacity", 0.5f, "ease", new[] { 1f })[0], 0.80f, 0.03f), "ease: a 0.5 => ~0.80 (CSS)");
        var sc = AnimCore.Sample(frames, "scale", 0.5f, "linear", new[] { 1f, 1f });
        Ok(Near(sc[0], 0.9f) && Near(sc[1], 0.9f), "scale 0.8 -> 1 a mitad = 0.9");
        Ok(Near(AnimCore.Sample(frames, "opacity", 1f, "ease", new[] { 1f })[0], 1f) && Near(AnimCore.Sample(frames, "opacity", 0f, "ease", new[] { 1f })[0], 0f), "extremos exactos");

        // falta el keyframe 0: usa el valor base del elemento
        var only1 = new List<Frame> { new Frame { T = 1 } }; only1[0].V["opacity"] = new[] { 1f };
        Ok(Near(AnimCore.Sample(only1, "opacity", 0.5f, "linear", new[] { 0.2f })[0], 0.6f), "sin keyframe 0 => parte del valor base");

        // easing propio del tramo y 3 keyframes
        var a = new Frame { T = 0, Ease = "linear" }; a.V["rotate"] = new[] { 0f };
        var b = new Frame { T = 0.5f, Ease = "ease-in" }; b.V["rotate"] = new[] { 100f };
        var c = new Frame { T = 1 }; c.V["rotate"] = new[] { 0f };
        var three = new List<Frame> { a, b, c };
        Ok(Near(AnimCore.Sample(three, "rotate", 0.25f, "ease", new[] { 0f })[0], 50f), "tramo 0->0.5 con easing linear propio");
        Ok(Near(AnimCore.Sample(three, "rotate", 0.5f, "ease", new[] { 0f })[0], 100f), "en el keyframe 0.5 vale 100");
        Ok(AnimCore.Sample(three, "rotate", 0.75f, "linear", new[] { 0f })[0] < 100f, "tramo 0.5->1 vuelve a bajar");

        // color desde transparente no pasa por negro
        var t0 = new Frame { T = 0 }; t0.V["backgroundColor"] = new[] { 0f, 0f, 0f, 0f };
        var t1 = new Frame { T = 1 }; t1.V["backgroundColor"] = new[] { 1f, 0f, 0f, 1f };
        var col = AnimCore.Sample(new List<Frame> { t0, t1 }, "backgroundColor", 0.5f, "linear", new[] { 0f, 0f, 0f, 0f });
        Ok(Near(col[0], 1f) && Near(col[3], 0.5f), "transparente -> rojo conserva el rojo (a=0.5)");

        // cubic-bezier propio
        Ok(Near(AnimCore.Ease("cubic-bezier(0,0,1,1)", 0.3f), 0.3f, 0.02f), "cubic-bezier lineal");

        Console.WriteLine(fails == 0 ? "\nTODO OK" : "\nFALLOS: " + fails);
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
