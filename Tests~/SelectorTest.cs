// mcs -out:t.exe Runtime/Animation/Selectors.cs Tests~/SelectorTest.cs && mono t.exe
using System;
using System.Collections.Generic;
using UITKExtras;

class N : ISelectNode
{
    public string Name { get; set; }
    public string TypeName { get; set; }
    public List<string> Cls = new List<string>();
    public N P; public List<N> Kids = new List<N>();
    public bool HasClass(string c) { return Cls.Contains(c); }
    public ISelectNode Parent { get { return P; } }
    public int Index { get { return P == null ? 0 : P.Kids.IndexOf(this); } }
    public int Count { get { return P == null ? 1 : P.Kids.Count; } }
    public static N Make(N parent, string type, string name, params string[] cls)
    {
        var n = new N { TypeName = type, Name = name, P = parent };
        n.Cls.AddRange(cls);
        if (parent != null) parent.Kids.Add(n);
        return n;
    }
}

static class T
{
    static int fails;
    static List<N> all = new List<N>();
    static void Ok(bool c, string w) { if (!c) { fails++; Console.WriteLine("FALLA: " + w); } else Console.WriteLine("ok     " + w); }
    static string Hits(string sel)
    {
        var l = SelectorList.Parse(sel);
        var r = new List<string>();
        foreach (var n in all) if (l.Matches(n)) r.Add(n.Name);
        return string.Join(",", r);
    }

    static void Main()
    {
        var root = N.Make(null, "VisualElement", "root");
        var panel = N.Make(root, "VisualElement", "panel", "card");
        var title = N.Make(panel, "Label", "title", "t");
        var list = N.Make(panel, "VisualElement", "list", "list");
        var i0 = N.Make(list, "Button", "i0", "item", "primary");
        var i1 = N.Make(list, "Button", "second", "item");
        var i2 = N.Make(list, "Button", "i2", "item");
        all.AddRange(new[] { root, panel, title, list, i0, i1, i2 });

        Ok(Hits("#panel") == "panel", "#id");
        Ok(Hits(".item") == "i0,second,i2", ".clase");
        Ok(Hits("Button") == "i0,second,i2", "Tipo");
        Ok(Hits("Label") == "title", "Tipo Label");
        Ok(Hits("*").Split(',').Length == 7, "* = todos");
        Ok(Hits(".item.primary") == "i0", "dos clases");
        Ok(Hits("Button.item#second") == "second", "tipo + clase + id");
        Ok(Hits(".card .item") == "i0,second,i2", "descendiente");
        Ok(Hits(".card > .item") == "", "hijo directo no salta niveles");
        Ok(Hits(".list > .item") == "i0,second,i2", "hijo directo");
        Ok(Hits(".list>.item") == "i0,second,i2", "hijo directo sin espacios");
        Ok(Hits(".list > .item:first-child") == "i0", ":first-child");
        Ok(Hits(".item:last-child") == "i2", ":last-child");
        Ok(Hits("#title, #second") == "title,second", "lista con comas");
        Ok(Hits(".card Label, .list Button.primary") == "title,i0", "lista de selectores compuestos");

        // errores: no revientan, avisan y no casan
        foreach (var bad in new[] { ">", ".a >", ".", ":hover", "#a#b", "Bu$tton" })
        {
            var l = SelectorList.Parse(bad);
            Ok(l.Error != null && l.IsEmpty, "selector inválido \"" + bad + "\" => Error: " + l.Error);
        }
        var mixed = SelectorList.Parse(".item, :hover");
        Ok(mixed.Error != null && !mixed.IsEmpty && mixed.Matches(i0), "lista con una parte mala conserva la buena");

        // ampliable: pseudo propio
        SelectorList.Pseudos["even"] = n => n.Index % 2 == 0;
        Ok(Hits(".item:even") == "i0,i2", "pseudo-clase registrada por el usuario (:even)");

        Console.WriteLine(fails == 0 ? "\nTODO OK" : "\nFALLOS: " + fails);
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
