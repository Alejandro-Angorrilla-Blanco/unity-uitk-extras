// mcs -out:t.exe Runtime/Events/OnCore.cs Runtime/Animation/OwnerMap.cs Tests~/EventsTest.cs && mono t.exe
using System;
using UITKExtras;

static class T
{
    static int fails;
    static void Ok(bool c, string w) { if (!c) { fails++; Console.WriteLine("FALLA: " + w); } else Console.WriteLine("ok     " + w); }

    static void Main()
    {
        string err;
        var a = OnCore.ParseActions("play:fadeIn", out err);
        Ok(err == null && a.Count == 1 && a[0].Verb == "play" && a[0].Arg == "fadeIn", "una acción");

        a = OnCore.ParseActions("play:a; addClass:hot ;  emit:start-game;", out err);
        Ok(err == null && a.Count == 3 && a[1].Verb == "addclass" && a[1].Arg == "hot" && a[2].Arg == "start-game", "varias acciones, verbo en minúsculas, argumento intacto");

        a = OnCore.ParseActions("jump:x; play:ok", out err);
        Ok(err != null && a.Count == 1 && a[0].Arg == "ok", "verbo desconocido avisa y conserva el resto (" + err + ")");

        a = OnCore.ParseActions("play", out err);
        Ok(err != null && a.Count == 0, "sin argumento avisa (" + err + ")");

        a = OnCore.ParseActions("", out err);
        Ok(err == null && a.Count == 0, "vacío no es error");

        Ok(OnCore.NormalizeEvent(" Hover ") == "pointerenter", "hover = pointerenter");
        Ok(OnCore.NormalizeEvent("CLICK") == "click", "mayúsculas");
        Ok(OnCore.IsKnownEvent("submit") && !OnCore.IsKnownEvent("foo"), "eventos conocidos");
        Ok(OnCore.IsAnimationEvent("finished") && !OnCore.IsAnimationEvent("click"), "eventos de animación");

        // OwnerMap: manda la última que reclama
        var m = new OwnerMap<string, object>();
        object grow = new object(), shrink = new object();
        Ok(m.Owns("btn", "scale", grow), "sin dueño = libre");
        m.Claim("btn", "scale", grow);
        m.Claim("btn", "scale", shrink);
        Ok(!m.Owns("btn", "scale", grow) && m.Owns("btn", "scale", shrink), "la última que reclama manda");
        Ok(m.Owns("btn", "opacity", grow), "otras propiedades siguen libres");
        m.Release("btn", "scale", grow);
        Ok(m.Owns("btn", "scale", shrink) && !m.Owns("btn", "scale", grow), "liberar sin ser dueño no hace nada");
        m.Release("btn", "scale", shrink);
        Ok(m.Count == 0 && m.Owns("btn", "scale", grow), "al liberar queda libre y sin basura");

        Console.WriteLine(fails == 0 ? "\nTODO OK" : "\nFALLOS: " + fails);
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
