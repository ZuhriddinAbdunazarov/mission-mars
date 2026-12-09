using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Quizzes here and there: the first time you touch a machine (solar panel, MOXIE, the ice...),
    /// one short question from the Junior Astronaut Handbook pops up. Right on the first try = a bonus star.
    /// The book gives the theory, the game lets you practise it.</summary>
    public class Quiz : MonoBehaviour
    {
        static Quiz I;
        /// <summary>Test mode: the quiz answers itself (right on the first try).</summary>
        public static bool AutoAnswer;
        static readonly Dictionary<Interactable, (string id, string topic, Puzzle pz)> spots = new Dictionary<Interactable, (string, string, Puzzle)>();
        static readonly HashSet<string> asked = new HashSet<string>();
        readonly Queue<(string id, string topic, Puzzle pz)> queue = new Queue<(string, string, Puzzle)>();
        bool running; float wait;

        public static void Reset() { spots.Clear(); asked.Clear(); }

        /// <summary>Ask this question the first time the player uses this thing.</summary>
        public static void Attach(Interactable it, string id, string topic, Puzzle pz)
        {
            return; // (Plan 5) no more pop-up questions: machines ask one question when you switch them on, and the NASA fact cards ask the rest
#pragma warning disable CS0162
            if (!it || pz == null) return;
            if (!I) { var g = new GameObject("Quiz"); I = g.AddComponent<Quiz>(); }
            spots[it] = (id, topic, pz);
#pragma warning restore CS0162
        }

        /// <summary>MACHINE CALIBRATION: a machine asks one easy question when you switch it on. A wrong answer only gives a hint;
        /// right the first time = a bonus star. The machine switches on after the right answer.</summary>
        public static IEnumerator Calibrate(string machine, Puzzle pz, string id)
        {
            if (!Screens.I || pz == null) yield break;
            while (UIState.Modal) yield return null;
            bool firstTry = false;
            if (AutoAnswer && Game.Runner) Game.Runner.StartCoroutine(Answer());
            yield return Screens.I.RunQuiz(machine, pz, ok => firstTry = ok, "MACHINE CALIBRATION  ·  RIGHT FIRST TIME = BONUS STAR");
            if (firstTry) AstroPass.Award("calib_" + id, "Calibrated: " + machine, 1);
        }

        /// <summary>Called by the Interactor after the player used something.</summary>
        public static void Used(Interactable it)
        {
            if (!I || !it || !spots.TryGetValue(it, out var q) || asked.Contains(q.id)) return;
            asked.Add(q.id);
            I.queue.Enqueue(q); I.wait = 1.2f; // let the thing finish what it does first
        }

        void Update()
        {
            if (running || queue.Count == 0 || !Screens.I) return;
            // only when nothing else is on the screen and the player is free
            bool free = !UIState.Modal && !UIState.Cinematic && !Game.InMenu && !Game.Paused && Game.Player && !Game.Player.Frozen;
            if (!free) { wait = Mathf.Max(wait, 0.6f); return; }
            wait -= Time.deltaTime; if (wait > 0) return;
            StartCoroutine(Run(queue.Dequeue()));
        }

        IEnumerator Run((string id, string topic, Puzzle pz) q)
        {
            running = true;
            bool firstTry = false;
            if (AutoAnswer) StartCoroutine(Answer());
            yield return Screens.I.RunQuiz(q.topic, q.pz, ok => firstTry = ok);
            if (firstTry) AstroPass.Award("quiz_" + q.id, "Quiz: " + q.topic, 1);
            running = false;
        }

        /// <summary>Test mode: answer the quiz that is about to open.</summary>
        public static IEnumerator AnswerSoon() => Answer();
        static IEnumerator Answer()
        {
            yield return new WaitForSecondsRealtime(1.2f); Screens.I.TourAnswer();
            yield return new WaitForSecondsRealtime(0.8f); Screens.I.TourContinue();
        }

        // ------------------------------------------------------------------ the questions (all answers are in the Handbook)
        public static readonly Puzzle SolarPanel = new Puzzle("Why do solar panels make LESS power on Mars than on Earth?",
            new[] { "Mars is farther from the Sun, and dust covers the panels", "Mars has two suns", "The panels are smaller", "Mars is too hot" }, 0,
            "How far is Mars from the Sun?", "Mars gets only about half of Earth's sunlight, and dust storms make it even less. Dust ended the Opportunity and InSight missions.");
        public static readonly Puzzle Battery = new Puzzle("What does the BATTERY do at night?",
            new[] { "It makes sunlight", "It keeps the power from the day for the night", "It makes oxygen", "It heats the soil" }, 1,
            "Solar panels make no power in the dark…", "The battery stores the solar power of the day, so the base has power all night.");
        public static readonly Puzzle Moxie = new Puzzle("What is Mars air mostly made of?",
            new[] { "Oxygen", "Carbon dioxide", "Helium", "Water" }, 1,
            "It is the gas we breathe OUT.", "Mars air is about 95% carbon dioxide. MOXIE splits it to make oxygen. NASA tested it on Mars in 2021!");
        public static readonly Puzzle Water = new Puzzle("Where do astronauts find water on Mars?",
            new[] { "In rivers", "From rain", "Ice under the ground", "In the oceans" }, 2,
            "NASA's orbiters found it with radar.", "Mars has lots of ice under the ground. Phoenix found ice just a few centimetres down!");
        public static readonly Puzzle Ice = new Puzzle("Why does Mars ice hide UNDER the ground?",
            new[] { "The air is so thin that ice on top turns into gas", "Robots buried it", "Ice is heavy and sinks", "It rains ice" }, 0,
            "Mars air is less than 1% as thick as Earth's.", "In thin, dry air, ice in the open turns straight into gas. A layer of soil keeps it safe and frozen.");
        public static readonly Puzzle Rover = new Puzzle("How tall a rock can NASA's Perseverance rover drive over?",
            new[] { "As tall as a house", "About as tall as its wheel (half a metre)", "Only flat ground", "Any rock" }, 1,
            "Look at the wheels!", "Its rocker-bogie wheels climb rocks about as tall as one wheel: 52 cm. Bigger rocks: drive around!");
        public static readonly Puzzle Plants = new Puzzle("Which light colours do plants use the most?",
            new[] { "Green and yellow", "Red and blue", "Only white", "Black" }, 1,
            "Mix red and blue and you get… pink!", "Plants use mostly red and blue light. That is why NASA's Veggie garden glows pink.");
        public static readonly Puzzle Food = new Puzzle("With less gravity on Mars, what pushes food through your body?",
            new[] { "Gravity only", "The muscles of your stomach and gut", "Nothing: you can't eat on Mars", "Your spacesuit" }, 1,
            "Astronauts on the Space Station eat in zero gravity!", "Muscles squeeze food along in waves. Astronauts eat normal food even in zero gravity.");
        public static readonly Puzzle Shield = new Puzzle("Why is the shelter covered with Mars soil?",
            new[] { "To keep it warm only", "Soil blocks space radiation", "It looks nice", "To hide it from robots" }, 1,
            "Mars has no magnetic shield like Earth.", "About 1 to 2 metres of soil blocks most space radiation. Glass does NOT stop it.");
        public static readonly Puzzle Sol = new Puzzle("What do we call one day on Mars?",
            new[] { "A moon", "A sol", "An orbit", "A week" }, 1,
            "It sounds like the Latin word for Sun.", "A sol is 24 hours and 39 minutes, a little longer than an Earth day.");
        public static readonly Puzzle Weather = new Puzzle("How thick is Mars air compared to Earth's?",
            new[] { "The same", "Twice as thick", "Less than 1%", "Half" }, 2,
            "A storm on Mars feels like a light breeze.", "Mars air is less than 1% as thick as Earth's. That is why you need a spacesuit outside.");
    }
}
