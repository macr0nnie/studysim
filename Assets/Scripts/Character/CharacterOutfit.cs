using System;
using System.Collections.Generic;
using UnityEngine;

// StudyGirl's swappable parts (one mesh each in StudyGirl.fbx): which one is worn per slot, saved with the game.
// Settings > Character picks them; StudyGirlTools uses the same data for the prefab's default outfit.
public class CharacterOutfit : MonoBehaviour
{
    public struct Slot
    {
        public string name;
        public string[] parts, labels; // parts[i] == null means "none"
    }

    public static readonly Slot[] Slots =
    {
        new Slot { name = "Hair", parts = new[] { "Hair_01", "Hair_02", "Hair_03", "Hair_04" }, labels = new[] { "Messy bun", "Twin buns", "Bob", "Ponytail" } },
        new Slot { name = "Top", parts = new[] { "Top_01", "Top_02", "Top_03" }, labels = new[] { "Cardigan", "Hoodie", "Turtleneck" } },
        new Slot { name = "Bottoms", parts = new[] { "Bottom_01", "Bottom_02", "Bottom_03" }, labels = new[] { "Leggings", "Shorts", "Joggers" } },
        new Slot { name = "Shoes", parts = new[] { "Shoes_01", "Shoes_02", "Shoes_03" }, labels = new[] { "Fuzzy socks", "Slippers", "Sneakers" } },
        new Slot { name = "Glasses", parts = new[] { "Glasses_01", "Glasses_02", null }, labels = new[] { "Round", "Square", "None" } },
        new Slot { name = "Headphones", parts = new[] { "Phones_01", "Phones_02", null }, labels = new[] { "Round the neck", "On the head", "None" } },
        // shortcut: Acc_01 (wrist scrunchie) is left out, its skin weights put it ~0.9 m behind her; add it back once re-exported.
        new Slot { name = "Extra", parts = new[] { "Acc_02", "Acc_03", null }, labels = new[] { "Pencil in bun", "Hair clip", "None" } },
    };

    // Body regions a part covers, hidden under it so the skin never pokes through (the Blender "hides" prop).
    private static readonly Dictionary<string, string[]> Hides = new Dictionary<string, string[]>
    {
        { "Top_01", new[] { "Body_Torso", "Body_Arms" } }, { "Top_02", new[] { "Body_Torso", "Body_Arms" } }, { "Top_03", new[] { "Body_Torso", "Body_Arms" } },
        { "Bottom_01", new[] { "Body_Legs" } }, { "Bottom_03", new[] { "Body_Legs" } },
        { "Shoes_01", new[] { "Body_Feet" } }, { "Shoes_02", new[] { "Body_Feet" } }, { "Shoes_03", new[] { "Body_Feet" } },
    };

    private const string Key = "CharacterOutfit"; // in SaveSystem's keys, so each save slot keeps its own outfit
    public static event Action Changed;

    // The choice per slot; a missing or unknown save falls back to the first option (the default outfit).
    public static int[] Choices
    {
        get
        {
            string[] saved = PlayerPrefs.GetString(Key, "").Split(',');
            var choices = new int[Slots.Length];
            for (int i = 0; i < Slots.Length; i++)
                choices[i] = i < saved.Length && int.TryParse(saved[i], out int c) && c >= 0 && c < Slots[i].parts.Length ? c : 0;
            return choices;
        }
    }

    public static void Pick(int slot, int choice)
    {
        int[] choices = Choices;
        choices[slot] = (choice % Slots[slot].parts.Length + Slots[slot].parts.Length) % Slots[slot].parts.Length;
        PlayerPrefs.SetString(Key, string.Join(",", choices));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    private void Awake()
    {
        Apply(gameObject, Choices);
        Changed += OnChanged;
    }

    private void OnDestroy() => Changed -= OnChanged;
    private void OnChanged() => Apply(gameObject, Choices);

    // Shows the chosen parts and the body regions they leave bare; meshes that are not outfit parts are left alone.
    public static void Apply(GameObject character, int[] choices)
    {
        var worn = new HashSet<string>();
        for (int i = 0; i < Slots.Length; i++) if (Slots[i].parts[choices[i]] is string part) worn.Add(part);
        if (!worn.Contains("Hair_01")) worn.Remove("Acc_02"); // the pencil sits in the messy bun; with other hair it floats
        var hidden = new HashSet<string>();
        foreach (string p in worn) if (Hides.TryGetValue(p, out string[] regions)) hidden.UnionWith(regions);
        var parts = new HashSet<string> { "Acc_01" }; // out of the picker for now, but still hidden
        foreach (Slot s in Slots) foreach (string p in s.parts) if (p != null) parts.Add(p);
        foreach (SkinnedMeshRenderer r in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string n = r.gameObject.name;
            if (n.StartsWith("Body_")) r.gameObject.SetActive(!hidden.Contains(n));
            else if (parts.Contains(n)) r.gameObject.SetActive(worn.Contains(n));
        }
    }
}
