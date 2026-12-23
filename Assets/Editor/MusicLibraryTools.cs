using System.Linq;
using UnityEditor;
using UnityEngine;

// Study Sim > Build Music Library: groups the tracks in Assets/Audio into playlists with cover photos, prices
// and unlock levels, replacing whatever was there (the old placeholder playlists pointed at these same files
// under names like "WhiteNoise"). Safe to run again: it rebuilds the same playlists.
public static class MusicLibraryTools
{
    const string LibraryPath = "Assets/Scripts/Audio/PlaylistLibrary.asset";

    // The square cover photos in Assets/ART/UI ("Rectangle N.png"), by number.
    static Sprite Cover(int n) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/ART/UI/Rectangle {n}.png");

    // file name contains -> title, artist, cover photo number
    static readonly (string key, string title, string artist, int cover)[] Tracks =
    {
        ("emotional-piano", "Emotional Piano", "_Music_for_Creators_", 50), ("whispering-vinyl", "Whispering Vinyl", "RibhavAgrawal", 47), ("once-in-paris", "Once in Paris", "Pumpupthemind", 37),
        ("city-in-the-rearview", "City In The Rearview", "HoliznaCC0", 45), ("families", "Families", "HoliznaCC0", 46), ("opinions", "Opinions", "HoliznaCC0", 51),
        ("old-age", "Old Age", "HoliznaCC0", 42), ("dream-pop", "Dream Pop", "HoliznaCC0", 43), ("autumn", "Autumn", "HoliznaCC0", 41),
        ("blue-skies", "Blue Skies", "HoliznaCC0", 40), ("letting-go-of-the-past", "Letting Go Of The Past", "HoliznaCC0", 44), ("clouds", "Clouds", "HoliznaCC0", 37),
        ("puppy-love", "Puppy Love", "HoliznaCC0", 47), ("tad-cue", "Cue", "TAD", 50), ("tad-bartender", "Bartender", "TAD", 39),
    };

    // title, price, unlock level, cover photo number, track titles
    static readonly (string title, int price, int level, int cover, string[] songs)[] Lists =
    {
        ("Quiet Focus", 0, 0, 46, new[] { "Emotional Piano", "City In The Rearview", "Families", "Opinions", "Cue" }),
        ("Lofi Cafe", 200, 2, 40, new[] { "Whispering Vinyl", "Blue Skies", "Autumn", "Puppy Love" }),
        ("Daydream", 300, 4, 44, new[] { "Once in Paris", "Clouds", "Letting Go Of The Past" }),
        ("Late Night", 500, 6, 39, new[] { "Dream Pop", "Old Age", "Bartender" }),
    };

    [MenuItem("Study Sim/Build Music Library")]
    public static void Build()
    {
        var library = AssetDatabase.LoadAssetAtPath<PlaylistLibrary>(LibraryPath);
        if (library == null) { Debug.LogError("No playlist library at " + LibraryPath); return; }
        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" })
            .Select(g => AssetDatabase.GUIDToAssetPath(g)).Select(p => (path: p, clip: AssetDatabase.LoadAssetAtPath<AudioClip>(p))).ToList();

        library.playlists.Clear();
        foreach (var list in Lists)
        {
            var playlist = new Playlist { title = list.title, coverArt = Cover(list.cover), price = list.price, unlockLevel = list.level };
            foreach (string songTitle in list.songs)
            {
                var track = Tracks.First(t => t.title == songTitle);
                var file = clips.FirstOrDefault(c => c.path.ToLowerInvariant().Contains(track.key));
                if (file.clip == null) { Debug.LogWarning("No audio file for " + songTitle); continue; }
                playlist.songs.Add(new Song { title = track.title, artist = track.artist, audioClip = file.clip, coverArt = Cover(track.cover) });
            }
            library.playlists.Add(playlist);
        }
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log($"Music library now has {library.playlists.Count} playlists.");
    }
}
