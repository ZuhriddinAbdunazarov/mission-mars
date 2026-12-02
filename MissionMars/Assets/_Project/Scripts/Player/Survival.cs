using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    public class Item
    {
        public string Id, Name, Icon; public Color Color; public bool Heavy;
        /// <summary>How many are in this bag slot (potatoes, ice and meals stack: one slot, many of them).</summary>
        public int Count = 1; public bool Stack;
        public Item(string id, string name, string icon, Color c, bool heavy = false, int count = 1, bool stack = false) { Id = id; Name = name; Icon = icon; Color = c; Heavy = heavy; Count = count; Stack = stack; }
    }

    /// <summary>Oxygen, water, health and radiation. Forgiving by design: hitting zero never ends the game,
    /// the robot drags you back to the bunker and gives a tip.</summary>
    public class Survival : MonoBehaviour
    {
        public float O2 = 100, Water = 100, Health = 100, Energy = 85;
        /// <summary>Suit water goes down outside (about 4 minutes of play), energy faster when you work hard.</summary>
        public float SuitWaterDrain = 0.4f, EnergyDrain = 0.11f; float WorkBoost;
        public float DoseMSv;                // accumulated dose
        public bool Inside;                  // inside the bunker
        public bool Underground;             // in the ice mine: rock blocks the radiation, but there is no air (suit on)
        public bool Active;                  // systems ticking
        public bool MoxieOn, WaterOn;        // machines installed in the bunker
        public float Storm;                  // 0..1 solar storm strength outside right now
        public float SunGlare;               // 0..1 how much the player is looking into the sun
        public float O2Drain = 0.32f, WaterDrain = 0f; // O2 is now LIFE SUPPORT (air + water together)
        public System.Action<string> OnCollapse;
        public readonly List<Item> Items = new List<Item>();
        public int Selected;
        bool collapsed;

        public const int Slots = 6;

        public float DoseRate // mSv per sol shown on HUD
        {
            get
            {
                if (Inside || Underground) return 0.02f;
                return 0.67f + Storm * 60f; // Curiosity RAD: ~0.67 mSv per sol on the surface
            }
        }

        public bool Has(string id) { foreach (var i in Items) if (i.Id == id) return true; return false; }
        public Item Get(string id) { foreach (var i in Items) if (i.Id == id) return i; return null; }
        public bool CarryingHeavy { get { foreach (var i in Items) if (i.Heavy) return true; return false; } }
        public bool Add(Item it)
        {
            if (it.Stack)
                for (int k = 0; k < Items.Count; k++)
                    if (Items[k].Id == it.Id) { Items[k].Count += it.Count; Selected = k; if (Game.Hud) Game.Hud.RefreshHotbar(true, k); return true; }
            if (Items.Count >= Slots) return false;
            Items.Add(it); Selected = Items.Count - 1;
            if (Game.Hud) Game.Hud.RefreshHotbar(true);
            return true;
        }
        /// <summary>How many of this thing are in the bag.</summary>
        public int CountOf(string id) { int n = 0; foreach (var i in Items) if (i.Id == id) n += i.Count; return n; }
        public void Remove(string id)
        {
            Items.RemoveAll(i => i.Id == id);
            Selected = Mathf.Clamp(Selected, 0, Mathf.Max(0, Items.Count - 1));
            if (Game.Hud) Game.Hud.RefreshHotbar(false);
        }
        /// <summary>Take n of a stack out of the bag (the slot empties when none are left).</summary>
        public void Take(string id, int n)
        {
            for (int k = Items.Count - 1; k >= 0 && n > 0; k--)
            {
                if (Items[k].Id != id) continue;
                int use = Mathf.Min(n, Items[k].Count); Items[k].Count -= use; n -= use;
                if (Items[k].Count <= 0) Items.RemoveAt(k);
            }
            Selected = Mathf.Clamp(Selected, 0, Mathf.Max(0, Items.Count - 1));
            if (Game.Hud) Game.Hud.RefreshHotbar(false);
        }

        void Update()
        {
            var p = Game.Player;
            // a heavy machine slows you down; so does a dust storm: you cannot see far, so you walk carefully
            float stormDust = Game.Sky && !Inside ? Game.Sky.DustStorm : 0;
            if (p) p.SpeedMul = (CarryingHeavy ? 0.72f : 1f) * Mathf.Lerp(1f, 0.62f, stormDust);
            for (int k = 0; k < Slots; k++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + k) && k < Items.Count) { Selected = k; Sfx.Play("click", 0.4f); Game.Hud?.RefreshHotbar(false); }
            if (Items.Count > 0 && Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f && !UIState.Modal && !PlayerController.ThirdPerson) // in the back view the wheel zooms
            {
                Selected = (Selected + (Input.mouseScrollDelta.y < 0 ? 1 : -1) + Items.Count) % Items.Count; Game.Hud?.RefreshHotbar(false);
            }

            if (!Active || UIState.Modal) return;
            float dt = Time.deltaTime;

            // how much are we staring at the sun?
            SunGlare = 0;
            if (!Inside && Game.Sky && Game.Cam)
            {
                float d = Vector3.Dot(Game.Cam.transform.forward, Game.Sky.SunDir);
                SunGlare = Mathf.Clamp01((d - 0.9f) / 0.09f) * Game.Sky.Day;
            }

            // hard work (running, carrying, digging) burns energy and needs more air
            float work = (p && p.Speed01 > 0.7f ? 1.4f : 1f) * (CarryingHeavy ? 1.4f : 1f) + WorkBoost;
            WorkBoost = Mathf.MoveTowards(WorkBoost, 0, dt * 0.5f);
            if (!Inside)
            {
                // the SUIT: a real one holds air for about 8 hours and only about 1 litre of water (in the game the clock runs fast)
                O2 = Mathf.Max(0, O2 - O2Drain * work * dt * (Upgrades.Has("air") ? 0.75f : 1f)); // BIGGER AIR TANK upgrade
                Water = Mathf.Max(0, Water - SuitWaterDrain * dt);
                Energy = Mathf.Max(0, Energy - EnergyDrain * work * dt);
                if (!Underground) Health = Mathf.Max(0, Health - Storm * 2.6f * dt - SunGlare * Storm * 3f * dt);
            }
            else
            {
                if (BaseExpedition.I) { if(!BaseExpedition.I.CabinReady) O2=Mathf.Max(0,O2-O2Drain*dt); }
                else { float dust = Game.Sky ? Game.Sky.DustStorm : 0; float make = MoxieOn ? 7f * (1 - 0.65f * dust) : 0; O2 = make > 0 ? Mathf.Min(100, O2 + make * dt) : O2 < 70 ? Mathf.Min(70, O2 + 2f * dt) : O2; } // before MOXIE: the small emergency air tank (fills the suit to 70%)
                // the water machine refills the suit's water bag; food only comes from eating
                Water = Mathf.Min(100, Water + (WaterOn ? 4f : 1.5f) * dt); // (before the water machine: the small emergency tank)
                Energy = Mathf.Max(0, Energy - EnergyDrain * 0.25f * dt);
                if (O2 > 30 && Water > 10 && Energy > 10) Health = Mathf.Min(100, Health + 2.5f * dt);
            }
            if (O2 <= 0) Health = Mathf.Max(0, Health - 6f * dt);
            if (Water <= 0) Health = Mathf.Max(0, Health - 3f * dt);
            if (Energy <= 0) Health = Mathf.Max(0, Health - 2f * dt);
            bool shielded = Inside || Underground;
            DoseMSv += (shielded ? 0.02f : 0.67f) * dt / (Game.Story ? Game.Story.SecondsPerDay : 1f) + (shielded ? 0 : Storm * 1.2f * dt); // Curiosity RAD: ~0.67 mSv per sol; a big flare adds ~30 mSv (May 2024 event)

            if (p) p.Sway = Mathf.Clamp01((40 - Health) / 40f) * 0.7f;

            if (!collapsed && Health <= 0)
            {
                collapsed = true;
                string why = O2 <= 0 ? "air" : Water <= 0 ? "water" : Energy <= 0 ? "food" : "radiation";
                OnCollapse?.Invoke(why);
            }
        }

        public void Restore(float o2, float water, float health) { O2 = Mathf.Max(O2, o2); Water = Mathf.Max(Water, water); Energy = Mathf.Max(Energy, Mathf.Min(water, 70)); Health = Mathf.Max(Health, health); collapsed = false; }
        /// <summary>Drink water: fills the SUIT WATER bar.</summary>
        public void Drink(float amt) { Water = Mathf.Min(100, Water + amt); }
        /// <summary>Eat: fills the ENERGY bar.</summary>
        public void Eat(float amt) { Energy = Mathf.Min(100, Energy + amt); }
        /// <summary>A burst of hard work (digging, laying cable): energy and air go down faster for a moment.</summary>
        public void Work(float amount) { WorkBoost = Mathf.Min(2f, WorkBoost + amount); }
    }
}
