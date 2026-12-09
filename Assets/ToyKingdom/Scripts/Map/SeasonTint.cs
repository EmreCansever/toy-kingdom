using System.Collections.Generic;
using UnityEngine;

namespace ToyKingdom
{
    /// <summary>
    /// Haritanın yeşil vadisini mevsime göre boyar: sonbaharda çimen ve ağaçlar sararır, kışın soğuk ve solgun olur.
    /// Çöl ve kar bölgesi, yollar, nehirler, evler ve kaleler olduğu gibi kalır. Geçiş birkaç saniyede yumuşakça olur.
    /// </summary>
    public class SeasonTint : MonoBehaviour
    {
        readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        readonly List<Color> originals = new List<Color>();
        Color current = Color.white, from = Color.white, to = Color.white;
        float t = 1f;
        int target = -1;

        public int Target
        {
            get => target;
            set
            {
                if (value == target) return;
                bool first = target < 0;
                target = value;
                from = current;
                to = Season.Tint(value);
                t = first ? 1f : 0f;
                if (first) Apply(to);
            }
        }

        public static SeasonTint Attach()
        {
            var world = GameObject.Find("World");
            var art = GameArt.Instance;
            if (world == null || art == null) return null;
            var spring = art.Biome(Biome.Spring);
            if (spring == null) return null;

            // sadece yeşil vadiye özgü zemin ve doğa parçaları (başka bölgede de kullanılanlar hariç)
            var own = new HashSet<Sprite>();
            void Add(Sprite s) { if (s != null) own.Add(s); }
            void AddAll(Sprite[] arr) { if (arr != null) foreach (var s in arr) Add(s); }
            Add(spring.ground);
            AddAll(spring.details);
            AddAll(spring.trees);
            AddAll(spring.stones);
            foreach (var b in new[] { Biome.Desert, Biome.Winter })
            {
                var o = art.Biome(b);
                if (o == null) continue;
                own.Remove(o.ground);
                if (o.details != null) foreach (var s in o.details) own.Remove(s);
                if (o.trees != null) foreach (var s in o.trees) own.Remove(s);
                if (o.stones != null) foreach (var s in o.stones) own.Remove(s);
            }

            var st = world.AddComponent<SeasonTint>();
            // zemin, doğa ve şehirlerin çevresine dikilmiş ağaçlar: hepsi dünyanın altında
            foreach (var sr in world.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null || !own.Contains(sr.sprite)) continue;
                st.renderers.Add(sr);
                st.originals.Add(sr.color);
            }
            return st;
        }

        void Apply(Color c)
        {
            current = c;
            for (int i = 0; i < renderers.Count; i++)
                if (renderers[i] != null) renderers[i].color = originals[i] * c;
        }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 3f);
            Apply(Color.Lerp(from, to, t));
        }
    }
}
