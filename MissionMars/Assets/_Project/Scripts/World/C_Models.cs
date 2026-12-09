using UnityEngine;

namespace MissionMars
{
    /// <summary>Slots for the team's own 3D models (made with ChatGPT / an image-to-3D tool, not in git).
    /// Put them in Assets/Paid/Resources/Paid/Models/ as  lander.glb, rocket_stages.glb, part_engine.glb, part_valve.glb,
    /// part_computer.glb, habitat_chair.glb. When a file is missing the game keeps its
    /// own shapes made in code, so nothing breaks.</summary>
    public static class C_Models
    {
        public static GameObject Prefab(string name) => R.Model("P_Models/" + name);
        public static bool Has(string name) => Prefab(name);

        /// <summary>A copy of the model, standing on groundPos (its lowest point on it), its biggest side 'size' metres.
        /// Null (and nothing made) when the file is not there.</summary>
        public static GameObject Spawn(string name, Transform parent, Vector3 groundPos, float size, float yaw = 0, bool collider = false)
        {
            if (!Has(name) || size <= 0) return null;
            var g = Util.PlaceModel("P_Models/" + name, groundPos, size, yaw, parent, false, collider);
            g.name = name;
            return g;
        }
    }
}
