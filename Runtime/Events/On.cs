using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UITKExtras
{
    // Puente hacia el código del juego. <ux:On event="click" targets="#play" do="emit:start-game" /> llama a:
    //   UXEvents.Emitted += (nombre, origen) => { if (nombre == "start-game") ...; };
    public static class UXEvents
    {
        public static event Action<string, VisualElement> Emitted;
        internal static void Raise(string name, VisualElement source) { var h = Emitted; if (h != null) h(name, source); }
    }

    // <ux:On event="pointerenter" targets=".btn" do="play:grow" />
    //
    // event    click | pointerenter (hover) | pointerleave | pointerdown | pointerup | focus | blur | submit | cancel
    //          | attach (el elemento aparece) | started | finished (de una <ux:Animation>; targets = "#nombre-de-la-animación")
    // targets  selector (los mismos que <ux:Animation>). Se reevalúa cada 0,1 s: los elementos que aparecen se enganchan solos.
    // do       acciones separadas por ";":
    //            play:nombre  stop:nombre       reproduce / para la <ux:Animation name="nombre"> sobre el elemento del evento
    //            pause:nombre resume:nombre     pausa / continúa esa animación
    //            addClass:x removeClass:x toggleClass:x
    //            emit:nombre                    avisa al código (UXEvents.Emitted)
    // to       sobre qué elemento actúan las acciones. Vacío = el elemento que lanzó el evento. Un selector = esos elementos.
    //          "@own" = play/stop usan los targets de la propia animación.
    //          Con started/finished no hay elemento de evento: sin "to", play/stop usan los targets de la animación.
    // debug    true = escribe en consola qué se engancha y qué se dispara.
    [UxmlElement]
    public partial class On : VisualElement
    {
        [UxmlAttribute("event")] public string Event { get; set; } = "";
        [UxmlAttribute("targets")] public string Targets { get; set; } = "";
        [UxmlAttribute("do")] public string Do { get; set; } = "";
        [UxmlAttribute("to")] public string To { get; set; } = "";
        [UxmlAttribute("debug")] public bool DebugLog { get; set; }

        const long PollMs = 100;
        readonly Dictionary<VisualElement, Action> bound = new Dictionary<VisualElement, Action>();
        List<UxAction> actions;
        SelectorList selector, toSelector;
        string ev;
        bool toOwn;
        IVisualElementScheduledItem poll;

        public On()
        {
            Invisible.Setup(this);
            RegisterCallback<AttachToPanelEvent>(e => Begin());
            RegisterCallback<DetachFromPanelEvent>(e => End());
        }

        void Begin()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return; // en UI Builder no se engancha nada
#endif
            End();
            ev = OnCore.NormalizeEvent(Event);
            if (!OnCore.IsKnownEvent(ev))
            {
                Debug.LogWarning("[UITKExtras] <On event=\"" + Event + "\">: evento desconocido. Válidos: " + string.Join(", ", OnCore.Events));
                return;
            }
            string err;
            actions = OnCore.ParseActions(Do, out err);
            if (err != null) Debug.LogWarning("[UITKExtras] <On do=\"" + Do + "\">: " + err);
            if (actions.Count == 0) { Debug.LogWarning("[UITKExtras] <On event=\"" + Event + "\"> sin acciones válidas."); return; }

            selector = SelectorList.Parse(Targets);
            if (selector.Error != null) Debug.LogWarning("[UITKExtras] <On targets=\"" + Targets + "\">: " + selector.Error);
            if (selector.IsEmpty) { Debug.LogWarning("[UITKExtras] <On event=\"" + Event + "\"> sin targets."); return; }

            toOwn = To.Trim() == "@own";
            toSelector = string.IsNullOrWhiteSpace(To) || toOwn ? null : SelectorList.Parse(To);
            if (toSelector != null && toSelector.Error != null) Debug.LogWarning("[UITKExtras] <On to=\"" + To + "\">: " + toSelector.Error);

            Sync();
            poll = schedule.Execute(Sync).Every(PollMs);
        }

        void End()
        {
            if (poll != null) { poll.Pause(); poll = null; }
            foreach (var unbind in bound.Values) if (unbind != null) unbind();
            bound.Clear();
        }

        // ---------- enganche dinámico ----------
        void Sync()
        {
            if (panel == null || selector == null) return;
            var found = Resolve(selector, OnCore.IsAnimationEvent(ev));
            var set = new HashSet<VisualElement>(found);

            List<VisualElement> gone = null;
            foreach (var kv in bound)
                if (!set.Contains(kv.Key)) { if (gone == null) gone = new List<VisualElement>(); gone.Add(kv.Key); }
            if (gone != null)
                foreach (var el in gone)
                {
                    var unbind = bound[el];
                    if (unbind != null) unbind();
                    bound.Remove(el);
                    Log("desenganchado: " + Animation.Describe(el));
                }

            foreach (var el in found)
            {
                if (bound.ContainsKey(el)) continue;
                var unbind = Bind(el);
                if (unbind == null)
                {
                    Debug.LogWarning("[UITKExtras] <On event=\"" + ev + "\">: " + Animation.Describe(el) + " no puede lanzar ese evento.");
                    bound[el] = null; // no reintentar en cada vuelta
                    continue;
                }
                bound[el] = unbind;
                Log("enganchado: " + Animation.Describe(el));
                if (ev == "attach") Fire(el);
            }
        }

        // ponytail: como en <ux:Animation>, reevaluar recorre el árbol a 10 Hz. Barato; se cambiaría por eventos si hiciera falta.
        List<VisualElement> Resolve(SelectorList sel, bool allowAnimations)
        {
            var res = new List<VisualElement>();
            panel.visualTree.Query<VisualElement>().ForEach(e =>
            {
                if (e is On || e is Keyframe || e is Property) return; // son datos, no targets
                if (e is Animation && !allowAnimations) return;
                if (sel.Matches(new VENode(e))) res.Add(e);
            });
            return res;
        }

        // Devuelve la acción que desengancha, o null si el elemento no puede lanzar ese evento.
        Action Bind(VisualElement el)
        {
            switch (ev)
            {
                case "click": return Reg<ClickEvent>(el);
                case "pointerenter": return Reg<PointerEnterEvent>(el);
                case "pointerleave": return Reg<PointerLeaveEvent>(el);
                case "pointerdown": return Reg<PointerDownEvent>(el);
                case "pointerup": return Reg<PointerUpEvent>(el);
                case "focus": return Reg<FocusEvent>(el);
                case "blur": return Reg<BlurEvent>(el);
                case "submit": return Reg<NavigationSubmitEvent>(el);
                case "cancel": return Reg<NavigationCancelEvent>(el);
                case "attach": return () => { };
                case "started":
                    {
                        var a = el as Animation;
                        if (a == null) return null;
                        Action h = () => Fire(null);
                        a.Started += h;
                        return () => a.Started -= h;
                    }
                case "finished":
                    {
                        var a = el as Animation;
                        if (a == null) return null;
                        Action h = () => Fire(null);
                        a.Finished += h;
                        return () => a.Finished -= h;
                    }
            }
            return null;
        }

        Action Reg<T>(VisualElement el) where T : EventBase<T>, new()
        {
            EventCallback<T> cb = e => Fire(el);
            el.RegisterCallback(cb);
            return () => el.UnregisterCallback(cb);
        }

        // ---------- acciones ----------
        void Fire(VisualElement source)
        {
            Log("evento " + ev + (source != null ? " en " + Animation.Describe(source) : ""));
            foreach (var a in actions) Exec(a, source);
        }

        // null = usar los targets de la propia animación.
        List<VisualElement> Dest(VisualElement source)
        {
            if (toOwn) return null;
            if (toSelector != null) return Resolve(toSelector, false);
            return source != null ? new List<VisualElement> { source } : null;
        }

        void Exec(UxAction a, VisualElement source)
        {
            switch (a.Verb)
            {
                case "emit":
                    Log("emit " + a.Arg);
                    UXEvents.Raise(a.Arg, source);
                    return;

                case "pause":
                case "resume":
                    {
                        var an = Animation.FindByName(this, a.Arg);
                        if (an == null) { NoAnimation(a.Arg); return; }
                        if (a.Verb == "pause") an.Pause(); else an.Resume();
                        return;
                    }

                case "play":
                case "stop":
                    {
                        var an = Animation.FindByName(this, a.Arg);
                        if (an == null) { NoAnimation(a.Arg); return; }
                        var dest = Dest(source);
                        if (dest == null) { if (a.Verb == "play") an.Play(); else an.Stop(); return; }
                        foreach (var el in dest) { if (a.Verb == "play") an.PlayOn(el); else an.StopOn(el); }
                        return;
                    }

                case "addclass":
                case "removeclass":
                case "toggleclass":
                    {
                        var dest = Dest(source);
                        if (dest == null) { Debug.LogWarning("[UITKExtras] <On do=\"" + a.Verb + ":" + a.Arg + "\"> necesita un elemento: usa to=\"selector\"."); return; }
                        foreach (var el in dest)
                        {
                            if (a.Verb == "addclass") el.AddToClassList(a.Arg);
                            else if (a.Verb == "removeclass") el.RemoveFromClassList(a.Arg);
                            else el.ToggleInClassList(a.Arg);
                        }
                        return;
                    }
            }
        }

        void NoAnimation(string n) { Debug.LogWarning("[UITKExtras] <On>: no existe ninguna <Animation name=\"" + n + "\">."); }

        void Log(string m)
        {
            if (DebugLog) Debug.Log("[UITKExtras] On " + ev + (string.IsNullOrEmpty(name) ? "" : " \"" + name + "\"") + ": " + m);
        }
    }
}
