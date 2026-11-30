using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace UITKExtras
{
    // Los elementos <Animation>, <Keyframe> y <Property> son solo datos: no deben tocar el layout.
    // display:none + position:absolute + tamaño 0, y se reaplica al entrar en el panel.
    static class Invisible
    {
        public static void Apply(VisualElement e)
        {
            e.style.display = DisplayStyle.None;
            e.style.position = Position.Absolute;
            e.style.width = 0f;
            e.style.height = 0f;
            e.pickingMode = PickingMode.Ignore;
        }

        public static void Setup(VisualElement e)
        {
            Apply(e);
            e.RegisterCallback<AttachToPanelEvent>(ev => Apply(e));
        }
    }

    // <ux:Property name="opacity" value="0" />   (name = propiedad, value = valor)
    // Propiedades: opacity, scale ("1" o "x y"), rotate (grados), translate ("x y" en px),
    //              backgroundColor, color (#RRGGBB, #RRGGBBAA o nombre)
    [UxmlElement]
    public partial class Property : VisualElement
    {
        [UxmlAttribute("value")] public string Value { get; set; }

        public Property() { Invisible.Setup(this); }
    }

    // <ux:Keyframe time="0"> ... </ux:Keyframe>   time: 0..1 o "50%"; easing opcional para el tramo que empieza aquí
    [UxmlElement]
    public partial class Keyframe : VisualElement
    {
        [UxmlAttribute("time")] public string At { get; set; } = "0";
        [UxmlAttribute("easing")] public string Easing { get; set; }

        public Keyframe() { Invisible.Setup(this); }
    }

    // Adaptador VisualElement -> ISelectNode para el motor de selectores.
    sealed class VENode : ISelectNode
    {
        readonly VisualElement e;
        public VENode(VisualElement e) { this.e = e; }
        public string Name { get { return e.name; } }
        public string TypeName { get { return e.GetType().Name; } }
        public bool HasClass(string c) { return e.ClassListContains(c); }
        public ISelectNode Parent { get { return e.hierarchy.parent == null ? null : new VENode(e.hierarchy.parent); } }
        public int Index { get { return e.hierarchy.parent == null ? 0 : e.hierarchy.parent.hierarchy.IndexOf(e); } }
        public int Count { get { return e.hierarchy.parent == null ? 1 : e.hierarchy.parent.hierarchy.childCount; } }
    }

    // <ux:Animation targets="#panel" play="auto" duration="300ms" ...> keyframes </ux:Animation>
    //
    // targets   selector USS-like: "#id", ".clase", "Tipo", "*", ".a .b", ".a > .b", ".a:first-child", listas con comas. Vacío = el padre.
    // play      "auto" (al aparecer en pantalla, por defecto) o "manual" (Play() o <ux:On>). Las animaciones que dispara un evento van en "manual".
    // use       nombre de otra <Animation name="..."> de la que tomar keyframes y tiempos. Lo que pongas aquí arriba manda.
    //           (la definición se escribe con play="manual" y sin targets, para que no anime nada por sí misma)
    // duration  300ms | 0.3s            delay    0ms            stagger  retraso extra entre targets consecutivos (0ms)
    // iterations 1 | número | infinite  direction normal | reverse | alternate | alternate-reverse
    // fillMode  none | forwards | backwards | both
    // easing    linear | ease | ease-in | ease-out | ease-in-out | cubic-bezier(a,b,c,d)
    // watch     true = sigue vigilando el árbol y anima también a los elementos que aparezcan más tarde.
    // debug     true = escribe en consola targets, propiedades y reproducción.
    //
    // Mientras la animación corre, los targets se reevalúan cada 0,1 s: los nuevos se unen (con su propio inicio),
    // los que dejan de casar o desaparecen se sueltan.
    [UxmlElement]
    public partial class Animation : VisualElement
    {
        [UxmlAttribute("targets")] public string Targets { get; set; } = "";
        [UxmlAttribute("play")] public string Mode { get; set; } = "auto";
        [UxmlAttribute("use")] public string Use { get; set; } = "";
        [UxmlAttribute("duration")] public string Duration { get; set; } = "";
        [UxmlAttribute("delay")] public string Delay { get; set; } = "";
        [UxmlAttribute("stagger")] public string Stagger { get; set; } = "";
        [UxmlAttribute("iterations")] public string Iterations { get; set; } = "";
        [UxmlAttribute("direction")] public string Direction { get; set; } = "";
        [UxmlAttribute("fillMode")] public string FillMode { get; set; } = "";
        [UxmlAttribute("easing")] public string Easing { get; set; } = "";
        [UxmlAttribute("watch")] public bool Watch { get; set; }
        [UxmlAttribute("debug")] public bool DebugLog { get; set; }

        sealed class TState
        {
            public VisualElement El;
            public float T0;                          // instante (reloj de la animación) en que este target empieza
            public Dictionary<string, float[]> Base;  // valores del elemento al unirse
            public bool Done;
            public bool Explicit;                     // añadido con PlayOn: no depende del selector
        }

        const float Poll = 0.1f;
        readonly Dictionary<VisualElement, TState> states = new Dictionary<VisualElement, TState>();
        List<Frame> frames;
        HashSet<string> props;
        SelectorList selector;
        string selectorSrc;
        IVisualElementScheduledItem tick;
        float last, elapsed, nextPoll, duration, delay, stagger, iterations;
        string direction, fill, easing;
        bool paused, wasActive, selectorMode, built;
        int gen; // sube con cada arranque: permite detectar que un handler de Finished reinició la animación
        static readonly OwnerMap<VisualElement, Animation> Owners = new OwnerMap<VisualElement, Animation>();

        public event Action Started;   // al arrancar (Play)
        public event Action Finished;  // cuando todos los targets activos terminan; nunca con iterations="infinite"; no se lanza con Stop()
        public bool IsPlaying { get { return tick != null && !paused; } }

        public Animation()
        {
            Invisible.Setup(this);
            RegisterCallback<AttachToPanelEvent>(e => { if (Mode != "manual") Play(); });
            RegisterCallback<DetachFromPanelEvent>(e => Halt());
        }

        // ---------- control ----------
        // Reinicia y reproduce la animación.
        public void Play()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) { Log("no se anima fuera de Play Mode (UI Builder / editor)."); return; }
#endif
            if (panel == null) { Log("sin panel, no se puede reproducir."); return; }
            Stop();
            Build();
            selectorMode = true;
            gen++;
            elapsed = 0;
            last = Time.realtimeSinceStartup;
            nextPoll = Poll;
            paused = false;
            Sync();
            Log("Play: " + states.Count + " target(s)");
            if (states.Count == 0 && !Watch)
            {
                Debug.LogWarning("[UITKExtras] <Animation targets=\"" + Targets + "\"> no encontró ningún elemento.");
                return;
            }
            var started = Started;
            if (started != null) started();
            tick = schedule.Execute(Step).Every(16);
            Step();
        }

        // Congela la animación donde está; Resume() la continúa.
        public void Pause() { if (tick != null && !paused) { paused = true; Log("Pause"); } }

        public void Resume()
        {
            if (tick == null || !paused) return;
            paused = false;
            last = Time.realtimeSinceStartup;
            Log("Resume");
        }

        // Para y devuelve los elementos a su estilo normal.
        public void Stop()
        {
            Halt();
            foreach (var st in states.Values) foreach (var p in props) Unput(st.El, p);
            if (states.Count > 0) Log("Stop");
            states.Clear();
            wasActive = false;
            selectorMode = false;
        }

        void Halt() { if (tick != null) { tick.Pause(); tick = null; } paused = false; }

        // Reproduce la animación solo sobre este elemento, sin tocar a los demás (lo usa <ux:On>).
        // Si otra animación está tocando la misma propiedad de ese elemento, manda esta (la última que arranca).
        public void PlayOn(VisualElement el)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return;
#endif
            if (el == null || el.panel == null || panel == null) return;
            if (!built) Build();
            gen++;
            if (tick == null) { elapsed = 0; last = Time.realtimeSinceStartup; nextPoll = Poll; paused = false; }
            TState old;
            states.TryGetValue(el, out old);
            var b = old != null ? old.Base : ReadBase(el);
            foreach (var p in props) Owners.Claim(el, p, this);
            states[el] = new TState { El = el, T0 = elapsed, Base = b, Explicit = true };
            Log("PlayOn: " + Describe(el));
            if (!wasActive)
            {
                wasActive = true;
                var started = Started;
                if (started != null) started();
            }
            if (tick == null) tick = schedule.Execute(Step).Every(16);
            Step();
        }

        // Para la animación en este elemento y le devuelve su estilo normal.
        public void StopOn(VisualElement el)
        {
            TState st;
            if (el == null || !states.TryGetValue(el, out st)) return;
            states.Remove(el);
            foreach (var p in props) Unput(el, p);
            Log("StopOn: " + Describe(el));
        }

        internal static Animation FindByName(VisualElement from, string n)
        {
            if (from.panel == null) return null;
            Animation found = null;
            from.panel.visualTree.Query<Animation>().ForEach(a => { if (found == null && a.name == n) found = a; });
            return found;
        }

        // Escribe / limpia una propiedad solo si esta animación es la dueña.
        void Put(VisualElement el, string prop, float[] v) { if (Owners.Owns(el, prop, this)) Apply(el, prop, v); }

        void Unput(VisualElement el, string prop)
        {
            if (!Owners.Owns(el, prop, this)) return;
            Clear(el, prop);
            Owners.Release(el, prop, this);
        }

        Dictionary<string, float[]> ReadBase(VisualElement el)
        {
            var b = new Dictionary<string, float[]>();
            foreach (var p in props)
            {
                var v = Read(el, p);
                if (HasNaN(v)) v = FirstValue(p); // p. ej. width/height aún sin layout: sin valor base, parte del primer keyframe
                b[p] = v;
            }
            return b;
        }

        void DropDetached()
        {
            List<VisualElement> dead = null;
            foreach (var kv in states)
                if (kv.Value.Explicit && kv.Key.panel == null) { if (dead == null) dead = new List<VisualElement>(); dead.Add(kv.Key); }
            if (dead == null) return;
            foreach (var el in dead)
            {
                states.Remove(el);
                foreach (var p in props) Owners.Release(el, p, this);
            }
        }

        // ---------- preparación ----------
        // Cadena de herencia: esta animación, la que nombra en "use", la que esa nombre...
        List<Animation> Chain()
        {
            var chain = new List<Animation> { this };
            var a = this;
            for (int i = 0; i < 5 && !string.IsNullOrEmpty(a.Use); i++)
            {
                var d = FindDefinition(a.Use, a);
                if (d == null) { Debug.LogWarning("[UITKExtras] <Animation use=\"" + a.Use + "\">: no existe ninguna <Animation name=\"" + a.Use + "\">."); break; }
                if (chain.Contains(d)) { Debug.LogWarning("[UITKExtras] <Animation use=\"" + a.Use + "\">: referencia circular."); break; }
                chain.Add(d);
                a = d;
            }
            return chain;
        }

        Animation FindDefinition(string n, Animation except)
        {
            Animation found = null;
            panel.visualTree.Query<Animation>().ForEach(a => { if (found == null && a != except && a.name == n) found = a; });
            return found;
        }

        static string Eff(List<Animation> chain, Func<Animation, string> get, string def)
        {
            foreach (var a in chain)
            {
                var v = get(a);
                if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            }
            return def;
        }

        bool HasKeyframes()
        {
            foreach (var c in Children()) if (c is Keyframe) return true;
            return false;
        }

        void Build()
        {
            var chain = Chain();
            duration = ParseTime(Eff(chain, a => a.Duration, "300ms"));
            delay = ParseTime(Eff(chain, a => a.Delay, "0ms"));
            stagger = ParseTime(Eff(chain, a => a.Stagger, "0ms"));
            string it = Eff(chain, a => a.Iterations, "1");
            iterations = it == "infinite" ? float.PositiveInfinity : ParseFloat(it, 1);
            direction = Eff(chain, a => a.Direction, "normal");
            fill = Eff(chain, a => a.FillMode, "none");
            easing = Eff(chain, a => a.Easing, "ease");
            built = true;

            Animation src = null;
            foreach (var a in chain) if (a.HasKeyframes()) { src = a; break; }

            frames = new List<Frame>();
            props = new HashSet<string>();
            if (src != null)
                foreach (var c in src.Children())
                {
                    var kf = c as Keyframe;
                    if (kf == null) continue;
                    var f = new Frame { T = Mathf.Clamp01(ParsePercent(kf.At)), Ease = string.IsNullOrEmpty(kf.Easing) ? null : kf.Easing };
                    foreach (var pc in kf.Children())
                    {
                        var pr = pc as Property;
                        if (pr == null) continue;
                        var v = ParseValue(pr.name, pr.Value);
                        if (v == null) { Debug.LogWarning("[UITKExtras] Property no válida: " + pr.name + "=\"" + pr.Value + "\""); continue; }
                        f.V[pr.name] = v;
                        props.Add(pr.name);
                    }
                    frames.Add(f);
                }
            frames.Sort((a, b) => a.T.CompareTo(b.T));

            if (selectorSrc != Targets)
            {
                selectorSrc = Targets;
                selector = SelectorList.Parse(Targets);
                if (selector.Error != null) Debug.LogWarning("[UITKExtras] targets=\"" + Targets + "\": " + selector.Error);
            }

            if (frames.Count == 0 || props.Count == 0) Debug.LogWarning("[UITKExtras] <Animation> sin <Keyframe>/<Property> válidos.");
            if (DebugLog)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var f in frames) sb.Append(f.T).Append(" [").Append(string.Join(", ", new List<string>(f.V.Keys))).Append("]  ");
                Log("cadena: " + chain.Count + " (" + (src == null ? "sin keyframes" : "keyframes de " + (src == this ? "esta animación" : "\"" + src.name + "\"")) + ")");
                Log("duración " + duration + "s, delay " + delay + "s, stagger " + stagger + "s, iteraciones " + iterations + ", " + direction + ", fill " + fill + ", easing " + easing);
                Log("keyframes: " + sb);
            }
        }

        // ---------- targets dinámicos ----------
        // Reevalúa el selector: añade los elementos nuevos y suelta los que ya no casan o salieron del panel.
        void Sync()
        {
            if (panel == null) return;
            var list = Resolve();
            var found = new HashSet<VisualElement>(list);

            List<VisualElement> gone = null;
            foreach (var kv in states)
                if (!kv.Value.Explicit && !found.Contains(kv.Key)) { if (gone == null) gone = new List<VisualElement>(); gone.Add(kv.Key); }
            if (gone != null)
                foreach (var el in gone)
                {
                    states.Remove(el);
                    foreach (var p in props)
                    {
                        if (el.panel != null) Unput(el, p); else Owners.Release(el, p, this);
                    }
                    Log("target eliminado: " + Describe(el));
                }

            int k = 0; // posición dentro de este lote de targets nuevos, para el stagger
            foreach (var el in list)
            {
                if (states.ContainsKey(el)) continue;
                var b = ReadBase(el);
                foreach (var p in props) Owners.Claim(el, p, this);
                states[el] = new TState { El = el, T0 = elapsed + k * stagger, Base = b };
                k++;
                wasActive = true;
                Log("target añadido: " + Describe(el) + " (propiedades: " + string.Join(", ", new List<string>(props)) + ")");
            }
            if (states.Count == 0) wasActive = false;
        }

        static bool HasNaN(float[] v)
        {
            foreach (var x in v) if (float.IsNaN(x)) return true;
            return false;
        }

        float[] FirstValue(string prop)
        {
            foreach (var f in frames)
            {
                float[] v;
                if (f.V.TryGetValue(prop, out v)) return v;
            }
            return new float[1];
        }

        // ponytail: reevaluar recorre el árbol y crea adaptadores; a 10 Hz es barato. Si hiciera falta, sustituir por eventos.
        // Devuelve los targets en orden de documento (el que usa stagger).
        List<VisualElement> Resolve()
        {
            var res = new List<VisualElement>();
            if (string.IsNullOrWhiteSpace(Targets))
            {
                if (parent != null && parent.panel != null) res.Add(parent);
                return res;
            }
            if (selector.IsEmpty) return res;
            panel.visualTree.Query<VisualElement>().ForEach(e =>
            {
                if (e is Animation || e is Keyframe || e is Property) return; // son datos, no targets
                if (selector.Matches(new VENode(e))) res.Add(e);
            });
            return res;
        }

        // ---------- por frame ----------
        void Step()
        {
            float now = Time.realtimeSinceStartup;
            if (!paused) elapsed += now - last;
            last = now;
            if (elapsed >= nextPoll)
            {
                nextPoll = elapsed + Poll;
                if (selectorMode) Sync();
                DropDetached();
            }

            int active = 0;
            foreach (var st in states.Values)
            {
                if (st.Done) continue;
                bool fin;
                float p = AnimCore.Progress(elapsed - st.T0, delay, duration, iterations, direction, fill, out fin);
                if (p >= 0)
                    foreach (var prop in props)
                        Put(st.El, prop, AnimCore.Sample(frames, prop, p, easing, st.Base[prop]));
                if (!fin) { active++; continue; }
                st.Done = true;
                if (p < 0) foreach (var prop in props) Unput(st.El, prop); // sin forwards: vuelve al estilo normal
            }

            if (active > 0) { wasActive = true; return; }
            if (wasActive)
            {
                wasActive = false;
                Log("Finished");
                int g = gen;
                var done = Finished;
                if (done != null) done();
                if (g != gen) return; // un handler reinició la animación: no la pares
            }
            if (!Watch) Halt();
        }

        void Log(string m)
        {
            if (DebugLog) Debug.Log("[UITKExtras] Animation" + (string.IsNullOrEmpty(name) ? "" : " \"" + name + "\"") + ": " + m);
        }

        internal static string Describe(VisualElement e)
        {
            string s = e.GetType().Name;
            if (!string.IsNullOrEmpty(e.name)) s += "#" + e.name;
            foreach (var c in e.GetClasses()) s += "." + c;
            return s;
        }

        // ---------- valores ----------
        static float ParseFloat(string s, float def)
        {
            float f;
            return s != null && float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : def;
        }

        // "300ms", "0.3s"; sin unidad = milisegundos. Devuelve segundos.
        static float ParseTime(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            s = s.Trim();
            if (s.EndsWith("ms")) return ParseFloat(s.Substring(0, s.Length - 2), 0) / 1000f;
            if (s.EndsWith("s")) return ParseFloat(s.Substring(0, s.Length - 1), 0);
            return ParseFloat(s, 0) / 1000f;
        }

        static float ParsePercent(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            s = s.Trim();
            return s.EndsWith("%") ? ParseFloat(s.Substring(0, s.Length - 1), 0) / 100f : ParseFloat(s, 0);
        }

        // Propiedades: opacity, scale ("1" o "x y"), rotate (grados), translate ("x y" px), width, height (px; animar layout es más caro),
        //              borderRadius (px), backgroundColor, color, borderColor (#RRGGBB, #RRGGBBAA o nombre).
        static float[] ParseValue(string prop, string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (prop == "backgroundColor" || prop == "color" || prop == "borderColor")
            {
                Color c;
                return ColorUtility.TryParseHtmlString(s.Trim(), out c) ? new[] { c.r, c.g, c.b, c.a } : null;
            }
            var a = s.Replace("deg", "").Replace("px", "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0) return null;
            var n = new float[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                if (!float.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i])) return null;
            }
            switch (prop)
            {
                case "opacity":
                case "rotate":
                case "width":
                case "height":
                case "borderRadius": return new[] { n[0] };
                case "scale": return new[] { n[0], n.Length > 1 ? n[1] : n[0] };
                case "translate": return new[] { n[0], n.Length > 1 ? n[1] : 0f };
            }
            return null;
        }

        static float[] Read(VisualElement e, string prop)
        {
            var r = e.resolvedStyle;
            switch (prop)
            {
                case "opacity": return new[] { r.opacity };
                case "scale": return new[] { r.scale.value.x, r.scale.value.y };
                case "rotate": return new[] { r.rotate.angle.ToDegrees() };
                case "translate": return new[] { r.translate.x, r.translate.y };
                case "width": return new[] { r.width };
                case "height": return new[] { r.height };
                case "borderRadius": return new[] { r.borderTopLeftRadius };
                case "backgroundColor": { var c = r.backgroundColor; return new[] { c.r, c.g, c.b, c.a }; }
                case "color": { var c = r.color; return new[] { c.r, c.g, c.b, c.a }; }
                case "borderColor": { var c = r.borderTopColor; return new[] { c.r, c.g, c.b, c.a }; }
            }
            return new float[1];
        }

        static void Apply(VisualElement e, string prop, float[] v)
        {
            switch (prop)
            {
                case "opacity": e.style.opacity = v[0]; break;
                case "scale": e.style.scale = new Scale(new Vector3(v[0], v[1], 1)); break;
                case "rotate": e.style.rotate = new Rotate(new Angle(v[0], AngleUnit.Degree)); break;
                case "translate": e.style.translate = new Translate(v[0], v[1]); break;
                case "width": e.style.width = v[0]; break;
                case "height": e.style.height = v[0]; break;
                case "borderRadius":
                    e.style.borderTopLeftRadius = v[0]; e.style.borderTopRightRadius = v[0];
                    e.style.borderBottomLeftRadius = v[0]; e.style.borderBottomRightRadius = v[0];
                    break;
                case "backgroundColor": e.style.backgroundColor = new Color(v[0], v[1], v[2], v[3]); break;
                case "color": e.style.color = new Color(v[0], v[1], v[2], v[3]); break;
                case "borderColor":
                    {
                        var c = new Color(v[0], v[1], v[2], v[3]);
                        e.style.borderTopColor = c; e.style.borderRightColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c;
                        break;
                    }
            }
        }

        static void Clear(VisualElement e, string prop)
        {
            switch (prop)
            {
                case "opacity": e.style.opacity = StyleKeyword.Null; break;
                case "scale": e.style.scale = StyleKeyword.Null; break;
                case "rotate": e.style.rotate = StyleKeyword.Null; break;
                case "translate": e.style.translate = StyleKeyword.Null; break;
                case "width": e.style.width = StyleKeyword.Null; break;
                case "height": e.style.height = StyleKeyword.Null; break;
                case "borderRadius":
                    e.style.borderTopLeftRadius = StyleKeyword.Null; e.style.borderTopRightRadius = StyleKeyword.Null;
                    e.style.borderBottomLeftRadius = StyleKeyword.Null; e.style.borderBottomRightRadius = StyleKeyword.Null;
                    break;
                case "backgroundColor": e.style.backgroundColor = StyleKeyword.Null; break;
                case "color": e.style.color = StyleKeyword.Null; break;
                case "borderColor":
                    e.style.borderTopColor = StyleKeyword.Null; e.style.borderRightColor = StyleKeyword.Null;
                    e.style.borderBottomColor = StyleKeyword.Null; e.style.borderLeftColor = StyleKeyword.Null;
                    break;
            }
        }
    }
}
