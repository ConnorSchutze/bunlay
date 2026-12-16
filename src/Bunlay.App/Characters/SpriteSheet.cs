using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bunlay.Core.Characters;

using FrameMap = System.Collections.Generic.Dictionary<
    (string Direction, int Frame),
    System.Windows.Media.Imaging.BitmapSource>;

namespace Bunlay.App.Characters;

/// <summary>Serves single-frame bitmaps from a character's sheets. The
/// decoded set follows the engine state: a state start decodes its group
/// and releases the rest. A mirrored direction comes from a horizontal
/// flip of its drawn opposite.</summary>
internal sealed class SpriteSheet(CharacterManifest manifest)
{
    private readonly Dictionary<string, FrameMap> _decoded = [];

    /// <summary>Selects 1 frame image. An animation outside the decoded
    /// set decodes here.</summary>
    /// <returns>The bitmap for the animation, direction, and frame.</returns>
    /// <exception cref="KeyNotFoundException">The character has no such
    /// frame.</exception>
    public ImageSource Frame(string animation, string direction, int index)
    {
        if (!_decoded.TryGetValue(animation, out FrameMap? frames))
        {
            frames = Decode(manifest.Animations[animation]);
            _decoded[animation] = frames;
        }
        return frames[(direction, index)];
    }

    /// <summary>Decodes the animation group of 1 engine state and
    /// releases every animation outside it.</summary>
    /// <exception cref="KeyNotFoundException">The character has no such
    /// state.</exception>
    public void LoadState(string state)
    {
        HashSet<string> group = Group(state);
        foreach (string name in _decoded.Keys.Except(group).ToList())
        {
            _decoded.Remove(name);
        }
        foreach (string name in group)
        {
            if (!_decoded.ContainsKey(name))
            {
                _decoded[name] = Decode(manifest.Animations[name]);
            }
        }
    }

    /// <summary>Collects the animations that can show inside 1 state.</summary>
    /// <returns>The state animation, its follow animation, the fidgets
    /// that play during the state, and idle.</returns>
    private HashSet<string> Group(string state)
    {
        HashSet<string> group = [ManifestLoader.RequiredAnimation, state];
        if (manifest.Behaviors.TryGetValue(state, out BehaviorSpec? behavior)
            && behavior.Then is string then)
        {
            group.Add(then);
        }
        if (manifest.Fidgets is not null)
        {
            foreach ((string name, FidgetSpec fidget) in manifest.Fidgets)
            {
                if (fidget.Behaviors.Contains(state))
                {
                    group.Add(name);
                }
            }
        }
        return group;
    }

    /// <summary>Decodes 1 animation sheet and cuts it into frames.</summary>
    /// <returns>The frames of the animation.</returns>
    private FrameMap Decode(AnimationSpec animation)
    {
        BitmapImage sheet = new();
        sheet.BeginInit();
        sheet.UriSource = new Uri(animation.Sheet);
        sheet.CacheOption = BitmapCacheOption.OnLoad;
        sheet.EndInit();
        sheet.Freeze();

        FrameMap frames = [];
        for (int row = 0; row < animation.Directions.Count; row++)
        {
            for (int column = 0; column < animation.Frames; column++)
            {
                CroppedBitmap frame = new(sheet, new Int32Rect(
                    column * manifest.FrameWidth,
                    row * manifest.FrameHeight,
                    manifest.FrameWidth,
                    manifest.FrameHeight));
                frame.Freeze();
                frames[(animation.Directions[row], column)] = frame;
            }
        }

        if (animation.MirroredDirection is string mirrored)
        {
            string source = mirrored == "left" ? "right" : "left";
            ScaleTransform flip = new(-1, 1);
            for (int column = 0; column < animation.Frames; column++)
            {
                TransformedBitmap frame = new(frames[(source, column)], flip);
                frame.Freeze();
                frames[(mirrored, column)] = frame;
            }
        }
        return frames;
    }
}
