using System.Collections.Generic;

namespace UITKExtras
{
    // Quién manda sobre cada propiedad de cada elemento. Si dos animaciones tocan la misma propiedad del mismo
    // elemento (p. ej. "grow" y "shrink" en un hover), manda la última que arrancó; la otra deja de escribir.
    public sealed class OwnerMap<TEl, TOwner> where TOwner : class
    {
        readonly Dictionary<TEl, Dictionary<string, TOwner>> map = new Dictionary<TEl, Dictionary<string, TOwner>>();

        public int Count { get { return map.Count; } }

        public void Claim(TEl el, string prop, TOwner owner)
        {
            Dictionary<string, TOwner> d;
            if (!map.TryGetValue(el, out d)) map[el] = d = new Dictionary<string, TOwner>();
            d[prop] = owner;
        }

        // true si es el dueño, o si nadie la reclama.
        public bool Owns(TEl el, string prop, TOwner owner)
        {
            Dictionary<string, TOwner> d;
            TOwner o;
            return !map.TryGetValue(el, out d) || !d.TryGetValue(prop, out o) || o == owner;
        }

        // Solo libera si sigue siendo el dueño.
        public void Release(TEl el, string prop, TOwner owner)
        {
            Dictionary<string, TOwner> d;
            TOwner o;
            if (!map.TryGetValue(el, out d) || !d.TryGetValue(prop, out o) || o != owner) return;
            d.Remove(prop);
            if (d.Count == 0) map.Remove(el);
        }
    }
}
