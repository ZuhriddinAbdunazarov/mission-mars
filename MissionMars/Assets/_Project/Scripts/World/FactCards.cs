using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>One NASA FACT CARD: a real NASA photo, one short true fact and one question.</summary>
    public class CardDef
    {
        public string Id, Title, Fact, Photo, Where; public Puzzle Q;
        public CardDef(string id, string title, string photo, string where, string fact, Puzzle q) { Id = id; Title = title; Photo = photo; Where = where; Fact = fact; Q = q; }
    }

    /// <summary>8 glowing NASA FACT CARDS hidden around the map. They are optional: no mission needs them.
    /// Answer a card's question right and it turns GOLD in your album (C key); wrong and it is SILVER (try again from the album).
    /// Gold cards unlock real UPGRADES (see <see cref="Upgrades"/>).</summary>
    public static class FactCards
    {
        public static readonly CardDef[] All =
        {
            new CardDef("phobos", "PHOBOS, THE MOON", "Tex/Cards/card_phobos", "near the place where you woke up",
                "Phobos is the bigger of the two moons of Mars, only about 22 km wide. It flies around Mars 3 times every day!",
                new Puzzle("How many moons does Mars have?", new[] { "None", "One", "Two", "Ten" }, 2,
                    "The small one is called Deimos.", "Mars has two small moons: Phobos and Deimos.")),
            new CardDef("sol", "A DAY ON MARS", "Tex/Cards/card_sol", "next to the shelter",
                "A day on Mars is called a SOL: 24 hours and 39 minutes. A year on Mars is 687 Earth days, almost two of our years. NASA's Curiosity rover photographed this blue Mars sunset.",
                new Puzzle("How long is one year on Mars?", new[] { "687 Earth days", "365 days", "30 days", "10 years" }, 0,
                    "It is almost two Earth years.", "Mars goes around the Sun more slowly than Earth: one Mars year is 687 Earth days.")),
            new CardDef("air", "THIN AIR", "Tex/Cards/card_air", "next to our lander",
                "Long ago Mars had thicker air. NASA's MAVEN spacecraft found that the solar wind blew most of it away into space. Today Mars air is less than 1% as thick as Earth's.",
                new Puzzle("Why do astronauts need a spacesuit on Mars?", new[] { "It is too wet outside", "The air is very thin and has almost no oxygen", "It is too windy", "To look cool" }, 1,
                    "Think about breathing!", "Mars air is very thin and mostly carbon dioxide, so a spacesuit gives you air and the right pressure.")),
            new CardDef("dust", "DUST STORMS", "Tex/Cards/card_dust", "next to the solar panels",
                "In 2018 a dust storm covered the whole planet for months. Dust covered the solar panels of NASA's Opportunity rover, and it stopped after almost 15 years on Mars.",
                new Puzzle("What does dust do to solar panels?", new[] { "It cleans them", "It covers them, so they make less power", "It makes them bigger", "Nothing at all" }, 1,
                    "Panels need sunlight on them.", "Dust blocks the sunlight, so dusty panels make much less power. That is why we cleaned ours!")),
            new CardDef("ingenuity", "INGENUITY", "Tex/Cards/card_ingenuity", "where the helicopter flies",
                "Ingenuity weighed only 1.8 kg. In 2021 it made the first powered flight on another planet, and then 71 more flights. Here it stands next to Perseverance.",
                new Puzzle("Why does Ingenuity need very big, very fast blades?", new[] { "Mars air is so thin that it must push a lot of air", "To look like a bird", "Mars has no gravity", "To cut rocks" }, 0,
                    "Thin air is hard to push against.", "In thin air a helicopter must spin its blades very fast, about 2,500 times a minute, to fly.")),
            new CardDef("percy", "PERSEVERANCE", "Tex/Cards/card_percy", "on the rover's road around the base",
                "Perseverance is about as big as a car. It drills rock cores and keeps them in tubes like this one, so scientists can look for signs of ancient life.",
                new Puzzle("What does Perseverance keep in its sample tubes?", new[] { "Water bottles", "Pieces of rock", "Snow", "Dinosaur bones" }, 1,
                    "Look at the photo on the card.", "It collects rock cores. A future mission could bring them to Earth.")),
            new CardDef("radiation", "SPACE RADIATION", "Tex/Cards/card_radiation", "near the ice mine",
                "Mars has no magnetic shield and only thin air, so space radiation reaches the ground. NASA's Curiosity rover measures it every day with its RAD instrument.",
                new Puzzle("What protects astronauts from space radiation on Mars?", new[] { "Sunglasses", "A thick layer of soil or rock", "A tent", "Glass windows" }, 1,
                    "Why is our shelter under the ground?", "About 1 to 2 metres of soil or rock block most space radiation. That is why the shelter and the mine are underground.")),
            new CardDef("earth", "EARTH IS FAR AWAY", "Tex/Cards/card_earth", "by the launch pad",
                "Earth and Mars are between 55 and 400 million km apart. A rocket needs about 7 months to get there, and a radio message 3 to 22 minutes. This is Earth, photographed from Mars by NASA's Spirit rover.",
                new Puzzle("How long does a trip from Earth to Mars take?", new[] { "1 day", "1 week", "About 7 months", "50 years" }, 2,
                    "Look at the start of the game!", "About 7 months, and only when Earth and Mars line up, about every 26 months.")),
        };
        public static int Count => All.Length;
        public static readonly bool[] Gold = new bool[8], Silver = new bool[8];
        public static int GoldCount { get { int n = 0; foreach (var g in Gold) if (g) n++; return n; } }
        public static bool Found(int i) => Gold[i] || Silver[i];
        public static readonly GameObject[] Spots = new GameObject[8];
        /// <summary>Called when a card turns gold (CardView shows the upgrades, the story saves the game).</summary>
        public static System.Action Changed;

        public static int Mask(bool[] a) { int m = 0; for (int i = 0; i < a.Length; i++) if (a[i]) m |= 1 << i; return m; }
        public static void Restore(int gold, int silver)
        {
            for (int i = 0; i < Count; i++) { Gold[i] = (gold & (1 << i)) != 0; Silver[i] = !Gold[i] && (silver & (1 << i)) != 0; if (Found(i) && Spots[i]) Spots[i].SetActive(false); }
            Upgrades.Apply(false);
        }

        // ---- the cards in the world: a slowly turning golden hologram with a light beam
        public static void Build()
        {
            var parent = new GameObject("FactCards").transform; parent.SetParent(MarsWorld.Root.transform, false);
            Physics.SyncTransforms();
            var loop = BaseLoop.Get();
            Vector3 At(Vector2 xz) => MarsWorld.G(xz);
            var anchors = new Vector3[]
            {
                At(new Vector2(-5, -12)),                                                     // on the way from the wake spot to the shelter
                MarsWorld.BunkerOutside + MarsWorld.Bunker.right * 9f,                         // shelter
                At(MarsWorld.CrashXZ + new Vector2(-14, 4)),                                   // crash site
                MarsWorld.SolarPanel ? MarsWorld.SolarPanel.position + Vector3.right * 6f : At(new Vector2(10, -20)), // solar panels
                loop[Mathf.Min(loop.Count - 1, loop.Count / 4)],                               // helicopter area
                loop[Mathf.Min(loop.Count - 1, loop.Count * 3 / 4)],                           // rover road
                At(MarsWorld.IceXZ[MarsWorld.CaveIndex] + new Vector2(7, 7)),                  // ice mine
                At(MarsWorld.PadXZ + new Vector2(-12, 10)),                                    // launch pad
            };
            var frame = R.Holo(new Color(1f, 0.82f, 0.35f), 1.8f, 0.35f);
            var face = R.Holo(new Color(1f, 0.9f, 0.6f), 0.9f, 0.18f);
            var beamM = R.Holo(new Color(1f, 0.8f, 0.3f), 1.1f, 0.16f, 1f);
            for (int i = 0; i < Count; i++)
            {
                var p = FindSpot(anchors[i]);
                var g = new GameObject("FactCard_" + All[i].Id); g.transform.SetParent(parent, false); g.transform.position = p;
                var card = new GameObject("Card").transform; card.SetParent(g.transform, false); card.localPosition = new Vector3(0, 1.3f, 0);
                ProcMesh.Prim(PrimitiveType.Cube, "Face", card, Vector3.zero, new Vector3(0.62f, 0.86f, 0.02f), face, null, false);
                foreach (var (pos, size) in new[] { (new Vector3(0, 0.44f, 0), new Vector3(0.68f, 0.03f, 0.04f)), (new Vector3(0, -0.44f, 0), new Vector3(0.68f, 0.03f, 0.04f)),
                                                    (new Vector3(0.325f, 0, 0), new Vector3(0.03f, 0.9f, 0.04f)), (new Vector3(-0.325f, 0, 0), new Vector3(0.03f, 0.9f, 0.04f)) })
                    ProcMesh.Prim(PrimitiveType.Cube, "Frame", card, pos, size, frame, null, false);
                ProcMesh.Prim(PrimitiveType.Sphere, "Star", card, new Vector3(0, 0.12f, -0.02f), Vector3.one * 0.16f, frame, null, false);
                card.gameObject.AddComponent<Spin>().Speed = 60; card.gameObject.AddComponent<Bob>();
                var beam = ProcMesh.Prim(PrimitiveType.Cylinder, "Beacon", g.transform, new Vector3(0, 14, 0), new Vector3(0.18f, 14, 0.18f), beamM, null, false);
                beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up * 1.4f;
                l.type = LightType.Point; l.range = 6; l.intensity = 2.4f; l.color = new Color(1f, 0.82f, 0.4f); l.shadows = LightShadows.None;
                var bc = g.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.2f, 0); bc.size = new Vector3(1.6f, 2.2f, 1.6f); bc.isTrigger = true;
                int idx = i;
                var it = Interactable.Add(g, "Open", "a NASA FACT CARD", () => CardView.Open(idx)); it.Range = 4.5f;
                Spots[i] = g;
            }
        }

        static Vector3 FindSpot(Vector3 a)
        {
            for (float r = 0; r <= 16; r += 2)
                for (int k = 0; k < (r == 0 ? 1 : 10); k++)
                {
                    float ang = k * Mathf.PI * 2 / 10f + r;
                    var p = new Vector3(a.x + Mathf.Cos(ang) * r, 0, a.z + Mathf.Sin(ang) * r); p.y = MarsTerrain.H(p.x, p.z);
                    if (BaseLoop.IsClear(p, 1.6f)) return p;
                }
            a.y = MarsTerrain.H(a.x, a.z); return a;
        }

        /// <summary>The nearest card not found yet (for the CARD FINDER upgrade and NOVA's tips).</summary>
        public static GameObject Nearest(Vector3 from)
        {
            GameObject best = null; float bd = 1e9f;
            for (int i = 0; i < Count; i++) if (!Found(i) && Spots[i] && Spots[i].activeSelf) { float d = Vector3.Distance(from, Spots[i].transform.position); if (d < bd) { bd = d; best = Spots[i]; } }
            return best;
        }
        public static int IndexOf(GameObject g) { for (int i = 0; i < Count; i++) if (Spots[i] == g) return i; return -1; }
    }

    /// <summary>UPGRADES that gold fact cards unlock. Each one really changes the game.</summary>
    public static class Upgrades
    {
        public static readonly (int need, string id, string name, string info, string icon, string nova)[] List =
        {
            (2, "turbo",  "ROVER TURBO",      "Hold SHIFT while you drive the rover.",          "play",
                "Our rover's batteries are full of Sun power. Hold SHIFT while you drive to go faster!"),
            (3, "air",    "BIGGER AIR TANK",  "Your suit air lasts a quarter longer.",          "air",
                "A real spacesuit carries air for about 8 hours outside. Now your tank is bigger too!"),
            (4, "finder", "CARD FINDER",      "A gold marker shows the nearest card.",          "science",
                "NASA maps Mars from space with its orbiters. Now a gold marker shows you the nearest card!"),
            (6, "drill",  "FASTER ICE DRILL", "A block of ice every 20 seconds, not 30.",       "drill",
                "A sharper drill bit cuts the frozen ground faster. Now the ice drill fills the bin every 20 seconds!"),
            (8, "expert", "NASA EXPERT",      "The NASA EXPERT badge and NOVA's rainbow light.", "science",
                "All 8 cards! You know Mars like a real NASA scientist. Look at my rainbow light!"),
        };
        static readonly HashSet<string> shown = new HashSet<string>();
        public static bool Has(string id) { foreach (var u in List) if (u.id == id) return FactCards.GoldCount >= u.need; return false; }

        /// <summary>Switch on what is unlocked. announce = show the big "UPGRADE UNLOCKED" for new ones.</summary>
        public static void Apply(bool announce)
        {
            foreach (var u in List)
            {
                if (FactCards.GoldCount < u.need) continue;
                bool isNew = shown.Add(u.id);
                if (u.id == "turbo" && MarsWorld.TheRover) MarsWorld.TheRover.Turbo = true;
                if (u.id == "expert") { if (Game.Bot) Game.Bot.Party = true; if (isNew && announce) AstroPass.Award("expert", "NASA Expert: all 8 fact cards", 3); }
                if (isNew && announce) CardView.Unlocked(u.name, u.info, u.icon, u.nova);
            }
        }
    }
}
