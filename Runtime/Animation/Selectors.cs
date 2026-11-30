using System;
using System.Collections.Generic;

namespace UITKExtras
{
    // Lo mínimo que el motor de selectores necesita saber de un elemento. No depende de Unity.
    public interface ISelectNode
    {
        string Name { get; }          // #id
        string TypeName { get; }      // Button, Label...
        bool HasClass(string c);
        ISelectNode Parent { get; }
        int Index { get; }            // posición entre sus hermanos (0 = primero)
        int Count { get; }            // nº de hermanos, incluido él
    }

    // Selectores estilo USS: "#id", ".clase", "Tipo", "*", combinables ("Button.primary#ok"),
    // descendiente (".a .b"), hijo directo (".a > .b"), listas (".a, #b") y pseudo ":first-child" / ":last-child".
    // Ampliar: pseudo nuevos en SelectorList.Pseudos; combinadores nuevos en Comb + Match().
    public sealed class SelectorList
    {
        enum Comb { Descendant, Child }

        sealed class Compound
        {
            public string Type, Id;
            public List<string> Classes = new List<string>();
            public List<Func<ISelectNode, bool>> Tests = new List<Func<ISelectNode, bool>>();
            public Comb Comb; // cómo se une al compuesto anterior (el de su izquierda)
        }

        public static readonly Dictionary<string, Func<ISelectNode, bool>> Pseudos = new Dictionary<string, Func<ISelectNode, bool>>
        {
            { "first-child", n => n.Index == 0 },
            { "last-child", n => n.Index == n.Count - 1 },
        };

        readonly List<List<Compound>> alternatives = new List<List<Compound>>();

        public string Error { get; private set; }              // null si todo bien; si no, qué partes se descartaron
        public bool IsEmpty { get { return alternatives.Count == 0; } }

        public static SelectorList Parse(string src)
        {
            var list = new SelectorList();
            foreach (var part in (src ?? "").Split(','))
            {
                string s = part.Trim();
                if (s.Length == 0) continue;
                string err;
                var seq = ParseSequence(s, out err);
                if (seq == null) { list.Error = list.Error == null ? err : list.Error + "; " + err; continue; }
                list.alternatives.Add(seq);
            }
            return list;
        }

        public bool Matches(ISelectNode n)
        {
            foreach (var seq in alternatives) if (Match(seq, seq.Count - 1, n)) return true;
            return false;
        }

        // ---------- matching (de derecha a izquierda) ----------
        static bool Match(List<Compound> seq, int i, ISelectNode n)
        {
            if (!Test(seq[i], n)) return false;
            if (i == 0) return true;
            var p = n.Parent;
            if (seq[i].Comb == Comb.Child) return p != null && Match(seq, i - 1, p);
            for (; p != null; p = p.Parent) if (Match(seq, i - 1, p)) return true;
            return false;
        }

        static bool Test(Compound c, ISelectNode n)
        {
            if (c.Type != null && c.Type != n.TypeName) return false;
            if (c.Id != null && c.Id != n.Name) return false;
            foreach (var k in c.Classes) if (!n.HasClass(k)) return false;
            foreach (var t in c.Tests) if (!t(n)) return false;
            return true;
        }

        // ---------- parser ----------
        static List<Compound> ParseSequence(string s, out string err)
        {
            err = null;
            var seq = new List<Compound>();
            var toks = s.Replace(">", " > ").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var comb = Comb.Descendant;
            bool expect = true; // se espera un compuesto
            foreach (var t in toks)
            {
                if (t == ">")
                {
                    if (expect) { err = "'>' inesperado en \"" + s + "\""; return null; }
                    comb = Comb.Child; expect = true;
                    continue;
                }
                var c = ParseCompound(t, out err);
                if (c == null) return null;
                c.Comb = comb; comb = Comb.Descendant; expect = false;
                seq.Add(c);
            }
            if (seq.Count == 0 || expect) { err = "selector incompleto: \"" + s + "\""; return null; }
            return seq;
        }

        static Compound ParseCompound(string t, out string err)
        {
            err = null;
            var c = new Compound();
            int i = 0;
            while (i < t.Length && t[i] != '.' && t[i] != '#' && t[i] != ':') i++;
            if (i > 0)
            {
                string type = t.Substring(0, i);
                if (type != "*" && !IsIdent(type)) { err = "tipo no válido \"" + type + "\" en \"" + t + "\""; return null; }
                c.Type = type == "*" ? null : type;
            }
            while (i < t.Length)
            {
                char k = t[i++];
                int j = i;
                while (j < t.Length && t[j] != '.' && t[j] != '#' && t[j] != ':') j++;
                string name = t.Substring(i, j - i);
                i = j;
                if (!IsIdent(name)) { err = "nombre no válido tras '" + k + "' en \"" + t + "\""; return null; }
                if (k == '.') c.Classes.Add(name);
                else if (k == '#')
                {
                    if (c.Id != null) { err = "dos #id en \"" + t + "\""; return null; }
                    c.Id = name;
                }
                else
                {
                    Func<ISelectNode, bool> f;
                    if (!Pseudos.TryGetValue(name, out f)) { err = "pseudo-clase no soportada ':" + name + "'"; return null; }
                    c.Tests.Add(f);
                }
            }
            return c;
        }

        static bool IsIdent(string s)
        {
            if (s.Length == 0) return false;
            foreach (char ch in s) if (!char.IsLetterOrDigit(ch) && ch != '-' && ch != '_') return false;
            return true;
        }
    }
}
