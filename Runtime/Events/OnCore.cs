using System.Collections.Generic;

namespace UITKExtras
{
    public sealed class UxAction
    {
        public string Verb;   // en minúsculas: play, stop, pause, resume, emit, addclass, removeclass, toggleclass
        public string Arg;    // tal cual lo escribió el usuario
    }

    // Parseo de <ux:On event="..." do="play:fadeIn; addClass:hot">. No depende de Unity.
    public static class OnCore
    {
        public static readonly string[] Events =
        {
            "click", "pointerenter", "pointerleave", "pointerdown", "pointerup",
            "focus", "blur", "submit", "cancel", "attach", "started", "finished"
        };

        static readonly HashSet<string> Verbs = new HashSet<string> { "play", "stop", "pause", "resume", "emit", "addclass", "removeclass", "toggleclass" };

        public static string NormalizeEvent(string e)
        {
            e = (e ?? "").Trim().ToLowerInvariant();
            return e == "hover" ? "pointerenter" : e;
        }

        public static bool IsKnownEvent(string e) { return System.Array.IndexOf(Events, e) >= 0; }

        // started / finished vienen de una <ux:Animation>, no de un elemento de la interfaz.
        public static bool IsAnimationEvent(string e) { return e == "started" || e == "finished"; }

        public static List<UxAction> ParseActions(string src, out string error)
        {
            error = null;
            var list = new List<UxAction>();
            foreach (var part in (src ?? "").Split(';'))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                int c = s.IndexOf(':');
                string verb = (c < 0 ? s : s.Substring(0, c)).Trim().ToLowerInvariant();
                string arg = c < 0 ? "" : s.Substring(c + 1).Trim();
                if (!Verbs.Contains(verb)) { Add(ref error, "acción desconocida '" + verb + "'"); continue; }
                if (arg.Length == 0) { Add(ref error, "'" + verb + "' necesita un argumento (" + verb + ":nombre)"); continue; }
                list.Add(new UxAction { Verb = verb, Arg = arg });
            }
            return list;
        }

        static void Add(ref string error, string m) { error = error == null ? m : error + "; " + m; }
    }
}
