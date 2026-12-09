using UnityEngine;

namespace ToyKingdom
{
    /// <summary>
    /// Mevsimler ve yıllar: oynanan her 6 dakika bir mevsimdir, dört mevsim bir yıl.
    /// Sonbaharda hasat geliri artırır, kışın gelir düşer, ordunun karnı pahalıya doyar ve halk huzursuzlanır;
    /// yazın krallar sefere çıkar, kışın kışlada kalır. Her yılın başında yıl kıtlık ya da bolluk yılı çıkabilir.
    /// Sadece oyun açıkken akar (kapalıyken dünya durur).
    /// </summary>
    public static class Season
    {
        public const float SeasonMinutes = 6f;
        public const int Spring = 0, Summer = 1, Autumn = 2, Winter = 3;
        public const int YearNormal = 0, YearFamine = 1, YearPlenty = 2;

        static readonly string[] Names = { "İlkbahar", "Yaz", "Sonbahar", "Kış" };

        public static int Index(SaveData d) => d == null ? 0 : Mathf.FloorToInt(d.playMinutes / SeasonMinutes) % 4;
        public static int Year(SaveData d) => d == null ? 1 : Mathf.FloorToInt(d.playMinutes / (SeasonMinutes * 4f)) + 1;
        public static string Name(SaveData d) => Names[Index(d)];
        public static string Name(int i) => Names[Mathf.Clamp(i, 0, 3)];

        /// <summary>Mevsimin ne kadarı geçti (0..1).</summary>
        public static float Progress(SaveData d) => d == null ? 0f : Mathf.Repeat(d.playMinutes, SeasonMinutes) / SeasonMinutes;

        public static int YearKind(SaveData d) => d != null && d.yearKindYear == Year(d) ? d.yearKind : YearNormal;
        public static bool Famine(SaveData d) => YearKind(d) == YearFamine;
        public static bool Plenty(SaveData d) => YearKind(d) == YearPlenty;

        public static float IncomeMult(SaveData d)
        {
            if (d == null) return 1f;
            float m;
            switch (Index(d))
            {
                case Summer: m = 1.1f; break;
                case Autumn: m = 1.25f; break;
                case Winter: m = 0.8f; break;
                default: m = 1f; break;
            }
            if (Famine(d)) m *= 0.75f;
            else if (Plenty(d)) m *= 1.15f;
            return m;
        }

        /// <summary>Kışın ordu ve valiler daha pahalıya doyar; kıtlıkta daha da pahalı.</summary>
        public static float UpkeepMult(SaveData d)
        {
            if (d == null) return 1f;
            float m = Index(d) == Winter ? 1.15f : 1f;
            if (Famine(d)) m *= 1.1f;
            return m;
        }

        /// <summary>Huzursuzluğa mevsimin dakikalık katkısı.</summary>
        public static float UnrestDrift(SaveData d)
        {
            if (d == null) return 0f;
            float r;
            switch (Index(d))
            {
                case Spring: r = -0.1f; break;
                case Autumn: r = -0.2f; break;   // hasat şenliği
                case Winter: r = 0.2f; break;
                default: r = 0f; break;
            }
            if (Famine(d)) r += 0.3f;
            else if (Plenty(d)) r -= 0.1f;
            return r;
        }

        /// <summary>Rakiplerin sefer hızı: yazın sık, kışın seyrek saldırırlar.</summary>
        public static float WarPace(SaveData d)
        {
            if (d == null) return 1f;
            switch (Index(d))
            {
                case Summer: return 1.25f;
                case Winter: return 0.6f;
                default: return 1f;
            }
        }

        /// <summary>Kısa açıklama (dokununca gösterilir).</summary>
        public static string Info(SaveData d)
        {
            string s;
            switch (Index(d))
            {
                case Spring: s = "İlkbahar: yollar açıldı, halk umutlu (huzur hafifçe artar)."; break;
                case Summer: s = "Yaz: gelir +%10. Krallar sefere çıkar, saldırılar sıklaşır."; break;
                case Autumn: s = "Sonbahar: hasat zamanı! Gelir +%25, şenlikler halkı yatıştırır."; break;
                default: s = "Kış: gelir -%20, ordunun maaşı +%15, soğuk halkı huzursuzlaştırır. Krallar kışlada, saldırılar seyrek."; break;
            }
            if (Famine(d)) s += " <color=#FF9A8A>Kıtlık yılı: gelir -%25, huzursuzluk artar.</color>";
            else if (Plenty(d)) s += " <color=#BFF2A6>Bolluk yılı: gelir +%15.</color>";
            int left = Mathf.CeilToInt((1f - Progress(d)) * SeasonMinutes);
            return s + " Mevsim " + left + " dakika sonra değişir.";
        }

        /// <summary>Haritadaki yeşil vadinin mevsim rengi (zemin ve ağaçların rengi bununla çarpılır).</summary>
        public static Color Tint(int season)
        {
            switch (season)
            {
                case Summer: return new Color(1f, 0.97f, 0.84f);
                case Autumn: return new Color(1f, 0.8f, 0.52f);
                case Winter: return new Color(0.8f, 0.88f, 0.96f);
                default: return Color.white;
            }
        }

        // ------------------------------------------------------------------ yıl değişimi

        /// <summary>
        /// Yeni yıl başladıysa yılın kıtlık mı bolluk mu olduğunu belirler, vezir mektubu yazar.
        /// Mevsim değiştiyse haber döndürür.
        /// </summary>
        public static string Tick(SaveData d)
        {
            if (d == null) return null;
            int year = Year(d), season = Index(d);
            string msg = null;
            if (d.lastSeasonYear != year || d.lastSeason != season)
            {
                bool first = d.lastSeasonYear == 0;
                if (!first) msg = Name(season) + " geldi" + (season == Spring ? "  ·  " + year + ". yıl" : "");
                d.lastSeason = season;
                d.lastSeasonYear = year;
            }
            if (d.yearKindYear != year)
            {
                d.yearKindYear = year;
                d.yearKind = YearNormal;
                if (year >= 2)
                {
                    float roll = Random.value;
                    if (roll < 0.2f) StartFamine(d, year);
                    else if (roll < 0.35f)
                    {
                        d.yearKind = YearPlenty;
                        Court.Reply(d, "court", "Bolluk yılı",
                            "Müjdeler olsun efendim! Kahinler bu yılın bereketli geçeceğini söylüyor; ambarlar şimdiden dolmaya başladı, pazarlarda fiyatlar düştü.\n\n" +
                            "Bu yıl hazineye her zamankinden fazla altın girecek. Halk da hükümdarına dua ediyor.");
                    }
                }
            }
            return msg;
        }

        static void StartFamine(SaveData d, int year)
        {
            d.yearKind = YearFamine;
            int owned = 0;
            foreach (var c in d.cities) if (d.Holds(c)) owned++;
            int cost = 60 + 25 * owned;
            Court.FamineLetter(d, year, cost);
        }
    }
}
